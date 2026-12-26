// CRIMESIGHT Revival - saved replays.
//
// The game has its own replay viewer (ReplayManager + ReplayPlayPanel): after a match, the Results screen asks the
// server for the match (user.GetReplay), adds it to what the game recorded itself and shows its Replay button. The
// original game could only watch the match just played.
//
// Here, each match's replay is saved on the PC as soon as the game has it all (ReplayManager.SuccessGetUserReplay),
// in %APPDATA%/CrimeSightRevival/replays: the newest 10, plus any the player keeps (the lock: "_fav" at the end of the
// file name; kept ones don't count in the 10 and are never removed on their own). A "Replays" button in the Play menu,
// a copy of "Search room by ID" beside it, lists them with who played; each has a lock toggle and, unless locked, a
// Delete button (asks first). Picking one puts it back into ReplayManager and starts the game's own viewer
// (ReplayManager.BootReplay), the same way the Results screen's Replay button does. Leaving the viewer comes back home,
// without the Results screen. Each replay is one file that carries the mods of its match, and is seen with them
// (CrimeSightRevivalReplayLook.cs).
//
// The viewer sets the match up with the match counts the game has NOW (MatchSettings: fuse boxes, passage plans, wild
// dogs, gas leaks). A real match copies them from its room settings when it starts (GameStartRegister.OnStart); a replay
// doesn't, so it gets the last match's. A replay from a room with other settings had items the game didn't make,
// crashed in ReplayManager.IsReplayWeaponItem and played on as a live match. So each replay keeps its match's counts
// ("counts") and watching one puts them back right before the game makes the match's items (CreateMatchItemList, after
// the stage has set its own). Replays saved before that only get the fuse box count, worked out from their items.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static partial class Replays
    {
        const int Keep = 10;
        const string HelpId = "csr_replays_help";
        // in Revival's own folder (%APPDATA%\CrimeSightRevival, the launcher's), not BepInEx's: removing BepInEx from the
        // launcher deletes its whole folder
        static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CrimeSightRevival", "replays");

        // game languages (TextManager.GetLangType): ja, en, fr, it, de, es, pt, ru, ko, zh-cn, zh-tw
        static readonly string[] Help = { "最近の10対戦と、保存したリプレイを見る。", "Watch your last 10 matches again, and the ones you keep.",
            "Revoir vos 10 dernières parties, et celles que vous gardez.", "Rivedi le tue ultime 10 partite e quelle che conservi.",
            "Sieh dir deine letzten 10 Spiele und die behaltenen noch einmal an.",
            "Vuelve a ver tus últimas 10 partidas y las que guardes.", "Reveja suas últimas 10 partidas e as que você guardar.",
            "Посмотреть последние 10 партий и сохранённые.", "최근 대전 10개와 보관한 대전을 다시 봅니다.",
            "重看最近 10 场对战和你保留的对战。", "重看最近 10 場對戰和你保留的對戰。" };
        static readonly string[] Empty = { "リプレイはまだありません。対戦を終えるとここに保存されます。",
            "No replays yet. Each match you finish is saved here.", "Aucun replay pour l'instant. Chaque partie terminée est enregistrée ici.",
            "Nessun replay per ora. Ogni partita conclusa viene salvata qui.", "Noch keine Wiederholungen. Jedes beendete Spiel wird hier gespeichert.",
            "Aún no hay repeticiones. Cada partida que termines se guarda aquí.", "Ainda não há replays. Cada partida concluída é salva aqui.",
            "Повторов пока нет. Каждая завершённая партия сохраняется здесь.", "아직 리플레이가 없습니다. 끝낸 대전이 여기에 저장됩니다.",
            "还没有回放。每场结束的对战都会保存在这里。", "還沒有重播。每場結束的對戰都會保存在這裡。" };

        static void Sfx(Action play) { try { play(); } catch { } }

        /// <summary>ReplayManager holds a whole match (the game's own check, quietly).</summary>
        static bool Whole()
        {
            bool log = false;
            return ReplayManager.IsEnableReplayData(ref log);
        }

        public static void Init(Harmony h)
        {
            Patch(h, typeof(ReplayManager), "SuccessGetUserReplay", post: nameof(AfterReplayFromServer));
            CleanUp();
            Patch(h, typeof(OutGameSelectGameMenu), "Start", post: nameof(AfterMenuStart));
            Patch(h, typeof(OutGameManager), "ReplayResult", pre: nameof(BeforeReplayResult));
            Patch(h, typeof(ReplayManager), "BootReplay", pre: nameof(BeforeBootReplay), fin: nameof(BootReplayFailed));
            Patch(h, typeof(OutGameManager), "SetRootPhase", post: nameof(AfterRootPhase));
            Patch(h, typeof(Home), "Awake", pre: nameof(BeforeHome));
            Patch(h, typeof(GameStartRegister), "OnStart", pre: nameof(BeforeRealMatch));
            Patch(h, typeof(ItemManager), "CreateMatchItemList", pre: nameof(BeforeItemList));
            // the ending's scene (CrimeSightRevivalReplayScene.cs)
            Patch(h, typeof(GameManager), "PlayKillScene", pre: nameof(BeforeKillScene));
            Patch(h, typeof(GameManager), "PlayKillPrevendScene", pre: nameof(BeforeStoppedScene));
            Patch(h, typeof(GameManager), "GoToResult", pre: nameof(BeforeGoToResult));
            Patch(h, typeof(CameraManager), "RestoreZoom", pre: nameof(BeforeRestoreZoom));
            Patch(h, typeof(SteamSystem), "AddCountToUserStat", pre: nameof(BeforeCountStat));
            Patch(h, typeof(InGameLogManager), "Regist", pre: nameof(BeforeLogLine), args: 3);
        }

        /// <summary>args: how many it takes, where several have that name.</summary>
        static void Patch(Harmony h, Type t, string method, string pre = null, string post = null, string fin = null, int args = -1)
        {
            try
            {
                var m = args < 0 ? AccessTools.Method(t, method) : AccessTools.GetDeclaredMethods(t).Find(x => x.Name == method && x.GetParameters().Length == args);
                if (m == null) { Plugin.L.LogWarning("[Replays] cannot find " + t.Name + "." + method); return; }
                HarmonyMethod Hm(string n) => n == null ? null : new HarmonyMethod(typeof(Replays).GetMethod(n,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
                h.Patch(m, prefix: Hm(pre), postfix: Hm(post), finalizer: Hm(fin));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] " + t.Name + "." + method + ": " + e.Message); }
        }

        // ================================================================ saving
        // Right after this, the game has the whole match (its own recording plus the server's turns).
        static void AfterReplayFromServer(Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object> dict)
        {
            try
            {
                _who = Who(dict);
                var rm = ReplayManager.Instance;
                if (rm == null || rm.isReplay || string.IsNullOrEmpty(rm.replayStageName) || !Whole()) return;
                Hold(rm.replayRandomSeed);
                var look = ToSave();                               // the match's mods, with the files it carries
                _match = Write(rm, look);
                Directory.CreateDirectory(Dir);
                string tag = "_" + rm.replayRandomSeed.ToString(CultureInfo.InvariantCulture);
                // already saved (the Results screen asked again), kept or not
                if (Directory.GetFiles(Dir, "*" + tag + Ext).Length + Directory.GetFiles(Dir, "*" + tag + Fav + Ext).Length > 0) return;
                string path = Path.Combine(Dir, DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + tag + Ext);
                SaveFile(path, _match, look);
                int n = 0;
                foreach (var e in Saved(read: false))
                    if (!e.kept && ++n > Keep) try { File.Delete(e.path); } catch { }
                Plugin.L.LogInfo("[Replays] saved " + Path.GetFileName(path) + " (" + rm.registReplayData.Count + " entries, " +
                                 rm.replayMaxTurn + " turns, " + (look?.files.Count ?? 0) + " mod file(s))");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] could not save the replay: " + e); }
        }

        static List<(string role, string name)> _who = new();

        /// <summary>Every player's role and name, from our server's csrPlayers (the game keeps one player per role,
        /// and not every name). The game reads replay_data; csrPlayers sits beside its keys.</summary>
        static List<(string role, string name)> Who(Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object> dict)
        {
            var list = new List<(string, string)>();
            try
            {
                Il2CppSystem.Object o = null;
                if (dict != null && !dict.TryGetValue("csrPlayers", out o) && dict.TryGetValue("replay_data", out var rd))
                    rd?.TryCast<Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>>()?.TryGetValue("csrPlayers", out o);
                var arr = o?.TryCast<Il2CppSystem.Collections.Generic.List<Il2CppSystem.Object>>();
                if (arr == null) { Plugin.L.LogInfo("[Replays] the server sent no player list"); return list; }
                foreach (var item in arr)
                {
                    var d = item?.TryCast<Il2CppSystem.Collections.Generic.Dictionary<string, Il2CppSystem.Object>>();
                    if (d == null) continue;
                    string Str(string k) => d.TryGetValue(k, out var v) && v != null ? v.ToString() : "";
                    list.Add((Str("role"), Str("name")));
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] player list: " + e.Message); }
            return list;
        }

        static string Result()
        {
            try
            {
                var ri = GameManager.instance?.resultInfo;
                if (ri == null) return "";
                return ri.resultType == ResultInfo.ResultType.WIN ? "win" : ri.resultType == ResultInfo.ResultType.LOSE ? "lose"
                     : ri.resultType.ToString().ToLowerInvariant().Contains("draw") ? "draw" : "";
            }
            catch { return ""; }
        }

        static byte[] Write(ReplayManager rm, Look look)
        {
            using var ms = new MemoryStream();
            using (var w = new Utf8JsonWriter(ms))
            {
                w.WriteStartObject();
                w.WriteNumber("v", 1);
                w.WriteString("result", Result());
                w.WriteBoolean("murder", EndedInMurder(GameManager.instance?.resultInfo));
                w.WriteNumber("weapon", _murderWeapon);            // the murder's (item id), or -1
                w.WriteBoolean("scene", _hadScene);
                // a custom stage's own id (the game has its base's: StageLab loads that one in its place)
                w.WriteString("stage", look != null && look.json.TryGetValue(StageId, out var custom) ? custom : rm.replayStageName);
                w.WriteNumber("maxTurn", rm.replayMaxTurn);
                w.WriteNumber("seed", rm.replayRandomSeed);
                w.WriteString("killer", rm.replayKillerPawnName ?? "");
                w.WriteString("target", rm.replayTargetPawnName ?? "");
                w.WriteBoolean("isSherlock", rm.isSherlock);
                w.WriteBoolean("isMoriarty", rm.isMoriarty);
                w.WriteBoolean("isIrene", rm.isIrene);
                w.WriteBoolean("isWatson", rm.isWatson);
                w.WriteNumber("ownPlayerId", rm.ownPlayerId);
                w.WriteNumber("sherlockPlayerId", rm.sherlockPlayerId);
                w.WriteNumber("moriartyPlayerId", rm.moriartyPlayerId);
                w.WriteNumber("irenePlayerId", rm.irenePlayerId);
                w.WriteNumber("watsonPlayerId", rm.watsonPlayerId);
                w.WriteStartObject("players");
                if (rm.playerNameList != null)
                    foreach (var kv in rm.playerNameList) w.WriteString(kv.Key.ToString(CultureInfo.InvariantCulture), kv.Value ?? "");
                w.WriteEndObject();
                w.WriteStartArray("who");                          // for the list: [role, name] of every player
                foreach (var (role, name) in _who) { w.WriteStartArray(); w.WriteStringValue(role); w.WriteStringValue(name); w.WriteEndArray(); }
                w.WriteEndArray();
                w.WriteStartObject("searchObjectPos");
                if (rm.searchObjectPos != null)
                    foreach (var kv in rm.searchObjectPos)
                    {
                        w.WriteStartArray(kv.Key.ToString(CultureInfo.InvariantCulture));
                        w.WriteNumberValue(kv.Value.x); w.WriteNumberValue(kv.Value.y); w.WriteNumberValue(kv.Value.z);
                        w.WriteEndArray();
                    }
                w.WriteEndObject();
                WriteFlags(w, "pawnKiller", rm.pawnKiller);
                WriteFlags(w, "pawnTarget", rm.pawnTarget);
                w.WriteStartObject("pawnHaveWeaponTurn");
                if (rm.pawnHaveWeaponTurn != null)
                    foreach (var kv in rm.pawnHaveWeaponTurn) w.WriteNumber(kv.Key, kv.Value);
                w.WriteEndObject();
                w.WriteStartObject("counts");                      // the match's MatchSettings (see the top of the file)
                foreach (var name in CountNames) w.WriteNumber(name, (int)CountProp(name).GetValue(null));
                w.WriteEndObject();
                w.WriteStartArray("itemIdTable");
                if (rm.itemIdTable != null) foreach (int n in rm.itemIdTable) w.WriteNumberValue(n);
                w.WriteEndArray();
                // each entry: [dataType, nameId, turn, gridId, playerIndex, pingType, x, y, z, objectIndex, uniqId,
                //              isActive, isKiller, isTarget, notKillerPawnIndex]
                w.WriteStartArray("data");
                foreach (var d in rm.registReplayData)
                {
                    w.WriteStartArray();
                    w.WriteNumberValue((int)d.dataType); w.WriteStringValue(d.nameId ?? ""); w.WriteNumberValue(d.turn);
                    w.WriteNumberValue(d.gridId); w.WriteNumberValue(d.playerIndex); w.WriteNumberValue((int)d.pingType);
                    w.WriteNumberValue(d.pingPos.x); w.WriteNumberValue(d.pingPos.y); w.WriteNumberValue(d.pingPos.z);
                    w.WriteNumberValue(d.objectIndex); w.WriteNumberValue(d.uniqId);
                    w.WriteNumberValue(d.isActive ? 1 : 0); w.WriteNumberValue(d.isKiller ? 1 : 0); w.WriteNumberValue(d.isTarget ? 1 : 0);
                    w.WriteNumberValue(d.notKillerPawnIndex);
                    w.WriteEndArray();
                }
                w.WriteEndArray();
                WriteLook(w, look);
                w.WriteEndObject();
            }
            return ms.ToArray();
        }

        static readonly string[] RoleOrder = { "sherlock", "moriarty", "irene", "watson" };

        static void WriteFlags(Utf8JsonWriter w, string name, Il2CppSystem.Collections.Generic.Dictionary<string, bool> d)
        {
            w.WriteStartObject(name);
            if (d != null) foreach (var kv in d) w.WriteBoolean(kv.Key, kv.Value);
            w.WriteEndObject();
        }

        const string Fav = "_fav";      // a kept replay's file name ends with it

        class Entry
        {
            public string path, stage, stageName, role, result;
            public DateTime at;
            public bool kept;
            public readonly List<(string role, string name)> who = new();   // Sherlock, Moriarty, Irene, Watson order
        }

        /// <summary>The saved replays, newest first; read: with what the list shows (else only the file names).</summary>
        static List<Entry> Saved(bool read = true)
        {
            var list = new List<Entry>();
            if (!Directory.Exists(Dir)) return list;
            var files = Directory.GetFiles(Dir, "*" + Ext);
            Array.Sort(files, StringComparer.Ordinal);
            Array.Reverse(files);
            foreach (var f in files)
            {
                var e = new Entry { path = f, stage = "", role = "", result = "" };
                string name = Path.GetFileNameWithoutExtension(f);
                e.kept = name.EndsWith(Fav, StringComparison.Ordinal);
                int us = name.IndexOf('_');
                DateTime.TryParseExact(us > 0 ? name.Substring(0, us) : name, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
                                       DateTimeStyles.AssumeLocal, out e.at);
                if (read)
                    try
                    {
                        using var doc = JsonDocument.Parse(ReadJson(f));
                        var r = doc.RootElement;
                        e.stage = r.GetProperty("stage").GetString() ?? "";
                        e.stageName = StageName(r);
                        e.result = r.TryGetProperty("result", out var res) ? res.GetString() ?? "" : "";
                        e.role = r.GetProperty("isMoriarty").GetBoolean() ? "moriarty" : r.GetProperty("isIrene").GetBoolean() ? "irene"
                               : r.GetProperty("isWatson").GetBoolean() ? "watson" : "sherlock";
                        if (r.TryGetProperty("who", out var who))
                        {
                            foreach (var p in who.EnumerateArray()) e.who.Add((p[0].GetString() ?? "", p[1].GetString() ?? ""));
                            e.who.Sort((a, b) => Array.IndexOf(RoleOrder, a.role).CompareTo(Array.IndexOf(RoleOrder, b.role)));
                        }
                    }
                    catch (Exception x) { Plugin.L.LogWarning("[Replays] " + Path.GetFileName(f) + ": " + x.Message); continue; }
                list.Add(e);
            }
            return list;
        }

        // ================================================================ watching one
        static bool _ours;          // the replay running was started from the list (not from the Results screen)
        static bool _fromList;      // the next BootReplay is the list's (set right before it, taken by it)

        static void Boot(string path)
        {
            try
            {
                var rm = ReplayManager.Instance;
                if (rm == null || rm.isReplay) return;
                using var doc = JsonDocument.Parse(ReadJson(path));
                var r = doc.RootElement;
                Load(r, rm);
                if (!Whole())
                {
                    Plugin.L.LogWarning("[Replays] " + Path.GetFileName(path) + " is not a whole replay");
                    MatchBack();
                    return;
                }
                UseCountsOf(r);
                _bootLook = ReadLook(r, path);
                _fromList = true;
                Plugin.L.LogInfo("[Replays] watching " + Path.GetFileName(path) + " (" + rm.registReplayData.Count + " entries, " + rm.replayMaxTurn + " turns)");
                ReplayManager.BootReplay();
                _matchResult = rm.savedResultInfo;                 // (the game took the last match's)
                ReadEnding(r, rm);
            }
            catch (Exception e)
            {
                _fromList = false; _bootLook = null; _wantItems = -1;
                Plugin.L.LogWarning("[Replays] could not start the replay: " + e);
                MatchBack();
            }
        }

        // The game has one place for a replay's match and for how it ended, the last match's, which Profile's last result
        // shows too: one from the list takes it while it is watched.
        static byte[] _match;               // the last match's (a replay's json), from its Results screen
        static ResultInfo _matchResult;     // how it ended, while one from the list plays

        /// <summary>The last match again, after one from the list.</summary>
        static void MatchBack()
        {
            try
            {
                if (_matchResult != null && GameManager.instance != null) GameManager.instance.resultInfo = _matchResult;
                _matchResult = null;
                if (_match == null) return;
                using var doc = JsonDocument.Parse(_match);
                Load(doc.RootElement, ReplayManager.Instance);
                NoteEnding(doc.RootElement, false);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] the last match: " + e.Message); }
        }

        /// <summary>A saved match into the game's place for it.</summary>
        static void Load(JsonElement r, ReplayManager rm)
        {
            var data = new Il2CppSystem.Collections.Generic.List<ReplayData>();
            foreach (var a in r.GetProperty("data").EnumerateArray())
            {
                var d = new ReplayData();
                d.dataType = (ReplayData.DataType)a[0].GetInt32();
                d.nameId = a[1].GetString();
                d.turn = a[2].GetInt32();
                d.gridId = a[3].GetInt32();
                d.playerIndex = a[4].GetInt32();
                d.pingType = (Ping.Type)a[5].GetInt32();
                d.pingPos = new Vector3(a[6].GetSingle(), a[7].GetSingle(), a[8].GetSingle());
                d.objectIndex = a[9].GetInt32();
                d.uniqId = a[10].GetInt32();
                d.isActive = a[11].GetInt32() != 0;
                d.isKiller = a[12].GetInt32() != 0;
                d.isTarget = a[13].GetInt32() != 0;
                d.notKillerPawnIndex = a[14].GetInt32();
                data.Add(d);
            }
            rm.registReplayData = data;
            rm.checkReplayData = new Il2CppSystem.Collections.Generic.List<ReplayData>();
            rm.replayStageName = r.GetProperty("stage").GetString();
            rm.replayMaxTurn = r.GetProperty("maxTurn").GetInt32();
            rm.replayRandomSeed = r.GetProperty("seed").GetInt32();
            rm.replayKillerPawnName = r.GetProperty("killer").GetString();
            rm.replayTargetPawnName = r.GetProperty("target").GetString();
            rm.isSherlock = r.GetProperty("isSherlock").GetBoolean();
            rm.isMoriarty = r.GetProperty("isMoriarty").GetBoolean();
            rm.isIrene = r.GetProperty("isIrene").GetBoolean();
            rm.isWatson = r.GetProperty("isWatson").GetBoolean();
            rm.ownPlayerId = r.GetProperty("ownPlayerId").GetInt32();
            rm.sherlockPlayerId = r.GetProperty("sherlockPlayerId").GetInt32();
            rm.moriartyPlayerId = r.GetProperty("moriartyPlayerId").GetInt32();
            rm.irenePlayerId = r.GetProperty("irenePlayerId").GetInt32();
            rm.watsonPlayerId = r.GetProperty("watsonPlayerId").GetInt32();
            var names = new Il2CppSystem.Collections.Generic.Dictionary<int, string>();
            foreach (var p in r.GetProperty("players").EnumerateObject()) names[int.Parse(p.Name, CultureInfo.InvariantCulture)] = p.Value.GetString();
            rm.playerNameList = names;
            var pos = new Il2CppSystem.Collections.Generic.Dictionary<int, Vector3>();
            foreach (var p in r.GetProperty("searchObjectPos").EnumerateObject())
                pos[int.Parse(p.Name, CultureInfo.InvariantCulture)] = new Vector3(p.Value[0].GetSingle(), p.Value[1].GetSingle(), p.Value[2].GetSingle());
            rm.searchObjectPos = pos;
            rm.pawnKiller = Flags(r.GetProperty("pawnKiller"));
            rm.pawnTarget = Flags(r.GetProperty("pawnTarget"));
            var weapon = new Il2CppSystem.Collections.Generic.Dictionary<string, int>();
            foreach (var p in r.GetProperty("pawnHaveWeaponTurn").EnumerateObject()) weapon[p.Name] = p.Value.GetInt32();
            rm.pawnHaveWeaponTurn = weapon;
            var items = new Il2CppStructArray<int>(Math.Max(100, r.GetProperty("itemIdTable").GetArrayLength()));
            int i = 0;
            foreach (var n in r.GetProperty("itemIdTable").EnumerateArray()) items[i++] = n.GetInt32();
            rm.itemIdTable = items;
            // what the viewer fills in itself as it goes
            rm.replayThreat = new Il2CppReferenceArray<Threat>(rm.replayThreat?.Length ?? 8);
            rm.replayGaspipe = new Il2CppReferenceArray<Gaspipe>(rm.replayGaspipe?.Length ?? 8);
            rm.replayByway = new Il2CppReferenceArray<Byway>(rm.replayByway?.Length ?? 8);
            rm.replayDropItem = new Il2CppReferenceArray<DropItem>(rm.replayDropItem?.Length ?? 30);
            rm.addDropItemIndex = 0;
            rm.replayTurn = rm.replayTurnPre = 0;
            rm.isPingDisplay = true;
        }

        // the saved replay being started: its counts and how many items it has, until the game makes its item list
        static Dictionary<string, int> _counts;
        static int _wantItems = -1;

        static readonly string[] CountNames = { "boardCount", "bywaySketchCount", "maxThreatSpawnCount", "maxGaspipeSpawnCount" };

        static void UseCountsOf(JsonElement r)
        {
            var seen = new HashSet<int>();
            foreach (var n in r.GetProperty("itemIdTable").EnumerateArray()) seen.Add(n.GetInt32());
            _wantItems = seen.Count;
            _counts = null;
            if (r.TryGetProperty("counts", out var c))
            {
                _counts = new Dictionary<string, int>();
                foreach (var p in c.EnumerateObject()) _counts[p.Name] = p.Value.GetInt32();
            }
        }

        /// <summary>Right before the game makes the match's items (after the stage set its counts): the replay's counts
        /// (see the top of the file).</summary>
        static void BeforeItemList()
        {
            if (_wantItems < 0) return;
            try
            {
                Plugin.L.LogInfo("[Replays] counts before: " + Counts());
                if (_counts != null)
                    foreach (var kv in _counts) SetCount(kv.Key, kv.Value);
                // older replay (or anything else off): as many fuse boxes as the replay's items need
                int diff = _wantItems - MatchSettings.GetNeedSearchItemCount();
                if (diff != 0) MatchSettings.boardCount = Math.Max(0, MatchSettings.boardCount + diff);
                Plugin.L.LogInfo("[Replays] counts for the replay: " + Counts() + "; items " + MatchSettings.GetNeedSearchItemCount() +
                                 " (the replay has " + _wantItems + ")");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] counts: " + e.Message); }
            _wantItems = -1;
        }

        static System.Reflection.PropertyInfo CountProp(string name) =>
            typeof(MatchSettings).GetProperty(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);

        static void SetCount(string name, int value) => CountProp(name)?.SetValue(null, value);

        static string Counts()
        {
            var sb = new StringBuilder();
            foreach (var p in typeof(MatchSettings).GetProperties(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public))
                if (p.PropertyType == typeof(int) && p.Name.EndsWith("Count", StringComparison.Ordinal))
                    sb.Append(p.Name).Append('=').Append(p.GetValue(null)).Append(' ');
            return sb.ToString().TrimEnd();
        }

        static Il2CppSystem.Collections.Generic.Dictionary<string, bool> Flags(JsonElement o)
        {
            var d = new Il2CppSystem.Collections.Generic.Dictionary<string, bool>();
            foreach (var p in o.EnumerateObject()) d[p.Name] = p.Value.GetBoolean();
            return d;
        }

        // Leaving the viewer, the game goes back to the Results screen it came from: one from the list goes home.
        static bool BeforeReplayResult()
        {
            EndLook();
            _wantItems = -1;            // never into a real match
            if (!_ours) return true;
            _ours = false;
            Plugin.L.LogInfo("[Replays] back from a saved replay: home, without the Results screen");
            return false;
        }

        // ================================================================ the Play menu button
        // A copy of "Search room by ID" beside it. Every frame it follows the original (the menu's entry and exit
        // animations), except while the mouse is over either of the two, when each one plays its own.
        static OutGameSelectGameMenu _menu;
        static GameObject _src, _btn, _setposCopy;
        static Transform _srcButton, _copyButton;
        static TextMeshProUGUI _label;
        static Transform[] _ts, _td;
        static Graphic[] _gs, _gd;
        static CanvasGroup[] _cs, _cd;
        static UnityEngine.Events.UnityAction _onClick;
        static float _hotUntil;
        const float Smaller = 0.75f;
        // the drawn diamond's half height, as a share of the menu's diagonal step (the diamonds nearly touch)
        const float DiamondShare = 0.88f;
        static bool _failed;

        static void AfterMenuStart(OutGameSelectGameMenu __instance)
        {
            _menu = __instance;
            if (_btn != null) { try { UnityEngine.Object.Destroy(_btn); } catch { } }
            if (_setposCopy != null) { try { UnityEngine.Object.Destroy(_setposCopy); } catch { } }
            _btn = _setposCopy = null;
            _failed = false;
        }

        static readonly string[] Name = { "リプレイ", "Replays", "Replays", "Replay", "Wiederholungen", "Repeticiones",
            "Replays", "Повторы", "리플레이", "回放", "重播" };
        static string Label() => Name[GameLang.Index()];

        static void CreateButton()
        {
            var m = _menu;
            var button = m.SearchRoomButton;
            if (button == null) { _failed = true; return; }
            _src = button.gameObject;
            _srcButton = button.transform;
            var copy = UnityEngine.Object.Instantiate(_src, _src.transform.parent, false);
            copy.name = "CSR_ReplaysButton";
            copy.transform.SetSiblingIndex(_src.transform.GetSiblingIndex() + 1);
            _btn = copy;
            _copyButton = copy.transform;
            var b = copy.GetComponent<Button>();
            if (b != null)
            {
                try
                {
                    var sp = m.setposRoomIdSearchButton;
                    if (sp != null)
                    {
                        _setposCopy = UnityEngine.Object.Instantiate(sp, sp.transform.parent, false);
                        _setposCopy.name = "CSR_ReplaysSetpos";
                        var tm = TextManager.Instance;
                        if (tm != null && tm.LangText != null) tm.LangText[HelpId] = Help[GameLang.Index()];
                        m.SetButtonEnterEvent(b, _setposCopy, HelpId);
                    }
                }
                catch (Exception e) { Plugin.L.LogWarning("[Replays] highlight: " + e.Message); }
                b.onClick = new Button.ButtonClickedEvent();
                _onClick ??= DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction>(new Action(OpenList));
                b.onClick.AddListener(_onClick);
                b.interactable = true;
                try { UIScriptingHelper.SetMouseOverSoundEvent(b); } catch { }     // the copy loses the game's hover sound
            }
            SetIcon(copy);
            var lt = m.SearchRoomTMP != null ? Find(copy.transform, _src.transform, m.SearchRoomTMP.transform) : null;
            _label = lt != null ? lt.GetComponent<TextMeshProUGUI>() : copy.GetComponentInChildren<TextMeshProUGUI>(true);

            var ts = new List<Transform>(); var td = new List<Transform>();
            var all = new List<Transform>(_src.GetComponentsInChildren<Transform>(true));
            var allc = new List<Transform>(copy.GetComponentsInChildren<Transform>(true));
            if (all.Count == allc.Count) for (int i = 1; i < all.Count; i++) { ts.Add(all[i]); td.Add(allc[i]); }
            _ts = ts.ToArray(); _td = td.ToArray();
            var gs = new List<Graphic>(_src.GetComponentsInChildren<Graphic>(true));
            var gd = new List<Graphic>(copy.GetComponentsInChildren<Graphic>(true));
            if (gs.Count != gd.Count) { gs.Clear(); gd.Clear(); }
            _gs = gs.ToArray(); _gd = gd.ToArray();
            var cs = new List<CanvasGroup>(_src.GetComponentsInChildren<CanvasGroup>(true));
            var cd = new List<CanvasGroup>(copy.GetComponentsInChildren<CanvasGroup>(true));
            if (cs.Count != cd.Count) { cs.Clear(); cd.Clear(); }
            _cs = cs.ToArray(); _cd = cd.ToArray();
            Place();
        }

        // The menu's icons are one picture each (owl, diamond and symbol together) and the game has none for replays:
        // the copy gets "Search by ID"'s picture with the magnifier taken out and the game's fast-forward symbol (the
        // "High Speed Mode" room rule) in its place. Both come from the game, so it is made here, once.
        const string SearchIcon = "Outgame_GameMenu_ic_002", FastForward = "IconGameRule_HightSpeedMode";
        static Sprite _icon;

        static void SetIcon(GameObject copy)
        {
            try
            {
                Image img = null;
                foreach (var c in copy.GetComponentsInChildren<Image>(true))
                    if (c.sprite != null && c.sprite.name == SearchIcon) { img = c; break; }
                if (img == null) { Plugin.L.LogWarning("[Replays] the button has no " + SearchIcon + " picture"); return; }
                if (_icon == null)
                {
                    Sprite ff = null;
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
                    {
                        var s = o.TryCast<Sprite>();
                        if (s != null && s.name == FastForward) { ff = s; break; }
                    }
                    if (ff == null) { Plugin.L.LogWarning("[Replays] the game's " + FastForward + " symbol is not loaded"); return; }
                    _icon = Compose(img.sprite, ff);
                }
                img.sprite = _icon;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] icon: " + e.Message); }
        }

        static Sprite Compose(Sprite baseSp, Sprite glyphSp)
        {
            var tex = Roster.SpriteToTex(baseSp);
            var glyph = Roster.SpriteToTex(glyphSp);
            int w = tex.width, h = tex.height;
            // where the magnifier is, measured on the 256 x 256 picture (from the bottom left)
            float cx = w * 124f / 256f, cy = h * 82f / 256f, clear = w * 36f / 256f, half = w * 30f / 256f;
            float m = 2f / glyph.width;                     // the symbol's empty edge
            var px = tex.GetPixels32();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy > clear * clear) continue;
                    var c = new Color32(0, 0, 0, 0);
                    if (Math.Abs(dx) <= half && Math.Abs(dy) <= half)
                    {
                        float u = m + (dx + half) / (2f * half) * (1f - 2f * m), v = m + (dy + half) / (2f * half) * (1f - 2f * m);
                        c = glyph.GetPixelBilinear(u, v);
                    }
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            UnityEngine.Object.Destroy(glyph);
            var r = baseSp.rect;
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(baseSp.pivot.x / r.width, baseSp.pivot.y / r.height), baseSp.pixelsPerUnit);
            sp.hideFlags = HideFlags.DontUnloadUnusedAsset;
            sp.name = "CSR_ReplayIcon";
            return sp;
        }

        static Transform Find(Transform copy, Transform root, Transform child)
        {
            if (child == root) return copy;
            if (!child.IsChildOf(root)) return null;
            var path = new List<string>();
            for (var t = child; t != null && t != root; t = t.parent) path.Insert(0, t.name);
            return copy.Find(string.Join("/", path));
        }

        static bool Hot(Transform t)
        {
            var rt = t != null ? t.TryCast<RectTransform>() : null;
            if (rt == null) return false;
            var canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
        }

        public static void Frame()
        {
            if (_list != null) ListFrame();
            SceneFrame();
            if ((object)_menu == null || _failed) return;
            try
            {
                if (_menu == null) { _menu = null; return; }
                if (_btn == null) { CreateButton(); return; }
                Place();
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("[Replays] button: " + e);
                _failed = true;
                if (_btn != null) { try { UnityEngine.Object.Destroy(_btn); } catch { } _btn = null; }
            }
        }

        static void Place()
        {
            if (_src == null) { _menu = null; return; }
            bool show = _src.activeSelf;
            if (_btn.activeSelf != show) _btn.SetActive(show);
            if (!show) return;
            if (Hot(_copyButton) || Hot(_srcButton)) _hotUntil = Time.unscaledTime + 0.6f;
            if (Time.unscaledTime >= _hotUntil)
            {
                for (int i = 0; i < _ts.Length; i++)
                {
                    var a = _ts[i]; var d = _td[i];
                    if (a == null || d == null) continue;
                    if (d.localPosition != a.localPosition) d.localPosition = a.localPosition;
                    if (d.localScale != a.localScale) d.localScale = a.localScale;
                    if (d.localRotation != a.localRotation) d.localRotation = a.localRotation;
                    if (d.gameObject.activeSelf != a.gameObject.activeSelf) d.gameObject.SetActive(a.gameObject.activeSelf);
                }
                for (int i = 0; i < _gs.Length; i++)
                    if (_gs[i] != null && _gd[i] != null && _gd[i].color != _gs[i].color) _gd[i].color = _gs[i].color;
            }
            for (int i = 0; i < _cs.Length; i++)
            {
                // the button's own fades (its hover glow) are its own; only the whole button's follows the original
                if (_cs[i] == null || _cd[i] == null || (_cs[i].transform != _src.transform && Time.unscaledTime < _hotUntil)) continue;
                if (_cd[i].alpha != _cs[i].alpha) _cd[i].alpha = _cs[i].alpha;
            }
            var root = _btn.transform; var sr = _src.transform;
            var scale = sr.localScale * Smaller;
            if (root.localScale != scale) root.localScale = scale;
            if (root.localRotation != sr.localRotation) root.localRotation = sr.localRotation;
            // in the free diamond down-left of the original, on the same 45 degree line as its edges: the menu's
            // own diagonal step (Create Room -> Room Selection, down-right) gives the distance. Smaller (so it stays
            // above the line at the bottom of the screen), around its top corner, so its two upper edges stay where
            // a full-size one would have them.
            var step = _menu.SelectRoomButton.transform.position - _menu.CreateRoomButton.transform.position;
            float diag = (Math.Abs(step.x) + Math.Abs(step.y)) / 2f;
            float top = diag * DiamondShare;                                   // centre to top corner
            var want = sr.position + new Vector3(-diag, -diag + top * (1f - Smaller), 0f);
            if ((root.position - want).sqrMagnitude > 1e-6f) root.position = want;
            // Where the help text shows: the game copies this marker's localPosition onto the help box (which has
            // another parent), so the marker is moved by what the box should move, in the box's own space: as far
            // as the button moved, less what its right corner (where the box hangs) came in by shrinking.
            var help = _menu.HelpButtonObject;
            if (_setposCopy != null && _menu.setposRoomIdSearchButton != null && help != null && help.transform.parent != null)
            {
                var move = want - sr.position - new Vector3(top * (1f - Smaller), 0f, 0f);
                var lp = _menu.setposRoomIdSearchButton.transform.localPosition + help.transform.parent.InverseTransformVector(move);
                if (_setposCopy.transform.localPosition != lp) _setposCopy.transform.localPosition = lp;
            }
            if (_label != null) { string t = Label(); if (_label.text != t) _label.text = t; }
        }

        // ================================================================ the list
        static readonly string[] DeleteLabel = { "削除", "Delete", "Supprimer", "Elimina", "Löschen", "Eliminar", "Excluir",
            "Удалить", "삭제", "删除", "刪除" };
        static readonly string[] Ask = { "このリプレイを削除しますか？元に戻せません。", "Delete this replay? This can't be undone.",
            "Supprimer ce replay ? C'est définitif.", "Eliminare questo replay? Non si può annullare.",
            "Diese Wiederholung löschen? Das lässt sich nicht rückgängig machen.", "¿Eliminar esta repetición? No se puede deshacer.",
            "Excluir este replay? Não é possível desfazer.", "Удалить этот повтор? Это нельзя отменить.",
            "이 리플레이를 삭제할까요? 되돌릴 수 없습니다.", "删除这个回放？此操作无法撤销。", "刪除這個重播？此操作無法復原。" };

        // _hot: row i = i, its lock = KeepBase + i, its Delete = DelBase + i, Close, Yes, No; -1 = none
        const int DelBase = 1000, KeepBase = 2000, CloseHot = 100, YesHot = 200, NoHot = 201;
        static GameObject _list;
        static GameWindow _gw;
        static readonly List<(RectTransform rt, RectTransform keep, RectTransform del, Entry e)> _rows = new();
        static RectTransform _closeRect, _yesRect, _noRect;
        static Entry _asking;       // the replay the "Delete?" window is about
        static int _hot = -1;

        static GameWindow NewWindow()
        {
            _list = new GameObject("CSR_Replays");
            UnityEngine.Object.DontDestroyOnLoad(_list);
            UiParts.Layer(_list, 32000, true);
            UiParts.Dim(_list.transform);
            _gw = GameWindow.Create(_list.transform);
            if (_gw != null) _gw.SetText(_gw.Title, Label());
            _hot = -1;
            return _gw;
        }

        static void OpenList()
        {
            Sfx(AudioManager.PlayOutGameDecideClick);
            ShowList();
            if (_list != null) PopupAnim.Open(_list, _gw, PopupAnim.Kind.Small);     // comes in as Search by ID
        }

        /// <summary>scrollTo: where the rows start scrolled (a lock toggle rebuilds the list where it was).</summary>
        static void ShowList(float scrollTo = 0f)
        {
            CloseList();
            try
            {
                // every saved one: an unlocked replay past the newest 10 stays until the next match is saved
                var saved = Saved();
                var gw = NewWindow();
                if (gw == null) { CloseList(); return; }
                // a button's rect is about twice as tall as what it draws: rows sit RowStep of their height apart.
                // Shown rows at a time; more scroll (wheel, or the D-pad going past the edge)
                float gap = 8f;
                float rowH = gw.BtnSize.y * 1.4f;
                float step = rowH * RowStep;
                _step = step;
                int visible = Math.Min(saved.Count, Shown);
                float boxW = Math.Max(gw.BodyBox.rect.width, 1250f);
                float boxH = visible * step + 60f;
                gw.Resize(new Vector2(boxW, Math.Max(boxH, gw.BodyBox.rect.height)));
                var box = gw.BodyBox;
                float bw = box.rect.width * 0.94f;
                float delW = Math.Min(gw.BtnSize.x * 0.55f, 190f), lockW = rowH * 0.6f, rowW = bw - delW - lockW - 2f * gap;
                if (saved.Count == 0) gw.SetText(gw.Body, Empty[GameLang.Index()]);
                else
                {
                    gw.SetText(gw.Body, "");
                    float viewH = visible * step;
                    _view = UiParts.Box("Rows", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                         new Vector2(box.rect.width, viewH));
                    _view.gameObject.AddComponent<RectMask2D>();
                    _content = UiParts.Box("Content", _view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                            new Vector2(box.rect.width, viewH));
                    float top = (visible - 1) * step / 2f;
                    for (int i = 0; i < saved.Count; i++)
                    {
                        float y = top - i * step;
                        gw.AddButton("", false, _content, new Vector2(-bw / 2f + rowW / 2f, y),
                                     new Vector2(rowW, rowH), null, out var rt, out var lab);
                        RowCells(gw, rt, lab, saved[i], rowW, rowH);
                        float dh = rowH * 0.6f;
                        // Keep: a small light button with the game's lock, faded until the replay is kept
                        gw.AddButton("", false, _content, new Vector2(-bw / 2f + rowW + gap + lockW / 2f, y),
                                     new Vector2(lockW, dh), null, out var keep, out _);
                        LockIcon(keep, dh, saved[i].kept);
                        // Delete: a smaller light button with red text (the solid red one is the "Delete?" window's Yes).
                        // A locked replay has none: it can't be deleted until it's unlocked
                        RectTransform del = null;
                        if (!saved[i].kept)
                        {
                            float dw = delW * 0.85f;
                            gw.AddButton(DeleteLabel[GameLang.Index()], false, _content, new Vector2(bw / 2f - delW / 2f, y),
                                         new Vector2(dw, dh), null, out del, out var dlab);
                            Fill(dlab, dw, dh);
                            if (dlab != null) dlab.color = DeleteRed;
                        }
                        _rows.Add((rt, keep, del, saved[i]));
                    }
                    _maxScroll = (saved.Count - visible) * step;
                    _scroll = 0f;
                    if (_maxScroll > 0f)
                    {
                        // a thin scroll bar in the box's right margin
                        float x = box.rect.width / 2f - (box.rect.width - bw) / 4f;
                        var track = UiParts.Box("Track", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                 new Vector2(x, 0f), new Vector2(6f, viewH));
                        track.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.12f);
                        _thumb = UiParts.Box("Thumb", track, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero,
                                              new Vector2(6f, viewH * visible / saved.Count));
                        _thumb.pivot = new Vector2(0.5f, 1f);
                        _thumb.gameObject.AddComponent<Image>().color = new Color(0.33f, 0.32f, 0.30f, 0.8f);
                    }
                    Scroll(scrollTo);
                }
                gw.AddBottomButton(GameLang.Game("ctg_system_button_text_close"), false, 0, 1, null, out _closeRect, out _);
                Sfx(AudioManager.PlayOutGameWindowOpen);
                Plugin.L.LogInfo("[Replays] list: " + saved.Count + " saved");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] could not show the list: " + e); CloseList(); }
        }

        const int Shown = 4;
        static readonly Color DeleteRed = new Color(0.78f, 0.06f, 0.06f, 1f);
        static RectTransform _view, _content, _thumb;
        static float _scroll, _maxScroll;

        /// <summary>Scrolls the rows to this offset (0 = first row on top).</summary>
        static void Scroll(float to)
        {
            _scroll = Math.Max(0f, Math.Min(_maxScroll, to));
            if (_content != null) _content.anchoredPosition = new Vector2(0f, _scroll);
            if (_thumb != null && _maxScroll > 0f)
            {
                float track = _thumb.parent.GetComponent<RectTransform>().rect.height;
                _thumb.anchoredPosition = new Vector2(0f, -(track - _thumb.rect.height) * _scroll / _maxScroll);
            }
        }

        /// <summary>Scrolls just enough for row i to be fully in view.</summary>
        static void ScrollTo(int i)
        {
            if (_view == null || _step <= 0f) return;
            int first = (int)Math.Round(_scroll / _step);
            if (i < first) Scroll(i * _step);
            else if (i >= first + Shown) Scroll((i - Shown + 1) * _step);
        }

        /// <summary>A button's label over the button's whole drawn part, centred (the game's is offset).</summary>
        static void Fill(TextMeshProUGUI t, float w, float h)
        {
            if (t == null) return;
            var r = t.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(w * 0.1f, h * 0.22f);
            r.offsetMax = new Vector2(-w * 0.1f, -h * 0.22f);
            t.margin = Vector4.zero;
            t.alignment = TextAlignmentOptions.Center;
        }

        static void ShowAsk(Entry e)
        {
            CloseList();
            try
            {
                var gw = NewWindow();
                if (gw == null) { CloseList(); return; }
                _asking = e;
                gw.SetText(gw.Body, AskText(e));
                // the game's text box covers only the top of the window: over all of it, centred
                var br = gw.Body.rectTransform;
                br.SetParent(gw.BodyBox, false);
                br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.pivot = new Vector2(0.5f, 0.5f);
                br.offsetMin = new Vector2(30f, 20f); br.offsetMax = new Vector2(-30f, -20f);
                gw.Body.alignment = TextAlignmentOptions.Center;
                gw.AddBottomButton(GameLang.Game("ctg_name_button_text_yes"), true, 0, 2, null, out _yesRect, out _);
                gw.AddBottomButton(GameLang.Game("ctg_name_button_text_no"), false, 1, 2, null, out _noRect, out _);
                Sfx(AudioManager.PlayOutGameWindowOpen);
            }
            catch (Exception x) { Plugin.L.LogWarning("[Replays] could not ask: " + x); CloseList(); }
        }

        static string Sub(string s) => "\n<size=82%>" + s + "</size>";
        static string Stage(Entry e) => e.stageName ?? GameLang.Game("ctg_name_stageName_" + e.stage, e.stage);
        static string Result(Entry e) => e.result == "" ? "" : GameLang.Game("ctg_name_result_victoryOrDefeat_" + e.result, e.result);
        /// <summary>Who played which role, two per line.</summary>
        static string Who(Entry e)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < e.who.Count; i++)
            {
                if (i > 0) sb.Append(i % 2 == 0 ? "\n" : "     ");
                sb.Append(GameLang.Game("ctg_name_" + e.who[i].role, e.who[i].role)).Append(": ").Append(e.who[i].name);
            }
            return sb.ToString();
        }

        /// <summary>The "Delete?" window's text: the question, then the replay (in grey).</summary>
        static string AskText(Entry e)
        {
            var parts = new List<string>();
            if (e.at != default) parts.Add(e.at.ToString("g", CultureInfo.CurrentCulture));
            parts.Add(GameLang.Game("ctg_name_" + e.role, e.role));
            if (e.result != "") parts.Add(Result(e));
            return Ask[GameLang.Index()] + "\n\n<color=#55524C>" + Stage(e) + Sub(string.Join("  —  ", parts)) +
                   (e.who.Count == 0 ? "" : "\n<size=60%> </size>" + Sub(Who(e))) + "</color>";   // a half line before who played
        }

        // ---------------------------------------------------------------- a row
        // [your role's badge] stage / date · time / result | who played, two per line, each with their role's emblem.
        // The badge is a diamond in the role's colour with the role's white emblem (the game's IconX_S), like the game's
        // own role diamonds (iconRhombus_X). The game has none for Watson, so all four are made the same way here.
        static readonly Dictionary<string, Color> RoleColor = new()
        {
            ["sherlock"] = new Color32(0, 151, 134, 255),       // iconRhombus_Sherlock
            ["moriarty"] = new Color32(255, 85, 85, 255),       // iconRhombus_Moriarty
            ["irene"] = new Color32(205, 175, 5, 255),          // iconRhombus_Irene
            ["watson"] = new Color32(68, 105, 186, 255),        // the game's Watson blue (role select, role announcement)
        };
        static readonly Dictionary<string, string> Emblem = new()
        {
            ["sherlock"] = "IconSherlock_S", ["moriarty"] = "IconMoriarty_S", ["irene"] = "IconIrene_S", ["watson"] = "IconWatson_S",
        };
        const string Grey = "#6E685F", Win = "#1E783C", Lose = "#AA2828";
        static readonly Dictionary<string, Sprite> _sprites = new();
        static readonly HashSet<string> _missing = new();       // logged once
        static Sprite _diamond;

        /// <summary>One of the game's sprites by name (once found, kept); null if the game hasn't loaded it.</summary>
        static Sprite GameSprite(string name)
        {
            if (_sprites.TryGetValue(name, out var s) && s != null) return s;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
            {
                var sp = o.TryCast<Sprite>();
                if (sp != null && sp.name == name) { _sprites[name] = sp; return sp; }
            }
            if (_missing.Add(name)) Plugin.L.LogWarning("[Replays] the game's " + name + " is not loaded");
            return null;
        }

        /// <summary>A white diamond with soft edges, to tint (made once).</summary>
        static Sprite Diamond()
        {
            if (_diamond != null) return _diamond;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float a = Mathf.Clamp01(c - (Math.Abs(x - c) + Math.Abs(y - c)) + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _diamond = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            _diamond.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return _diamond;
        }

        static Image Picture(Transform parent, string name, Sprite sp, Vector2 pos, Vector2 size, Color color)
        {
            var rt = UiParts.Box(name, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = color;
            return img;
        }

        static Color RoleCol(string role) => RoleColor.TryGetValue(role, out var c) ? c : new Color(0.43f, 0.41f, 0.37f, 1f);
        static Sprite EmblemOf(string role) => Emblem.TryGetValue(role, out var n) ? GameSprite(n) : null;

        /// <summary>Fills a row (the game's light button): your role's badge, then stage, date and result, a thin line, and
        /// who played. Texts are copies of the button's own label (the game's font); positions are from the row's left.</summary>
        static void RowCells(GameWindow gw, RectTransform row, TextMeshProUGUI lab, Entry e, float rowW, float rowH)
        {
            if (lab == null) return;
            float x0 = rowW * 0.06f, x1 = rowW * 0.95f, w = x1 - x0;
            float drawn = rowH * 0.56f;                                 // the button's drawn part (its rect is about twice as tall)
            float size = Math.Min(lab.fontSize, rowH * 0.13f);

            TextMeshProUGUI Text(float from, float to, float top, float bottom, string text, TextAlignmentOptions align, float scale = 1f)
            {
                var go = UnityEngine.Object.Instantiate(lab.gameObject, row, false);
                go.SetActive(true);                                     // the label itself is hidden once copied
                var t = go.GetComponent<TextMeshProUGUI>();
                var r = t.rectTransform;
                r.anchorMin = new Vector2(0f, 0.5f); r.anchorMax = new Vector2(0f, 0.5f); r.pivot = new Vector2(0f, 0.5f);
                r.sizeDelta = new Vector2(to - from, top - bottom);
                r.anchoredPosition = new Vector2(from, (top + bottom) / 2f);
                r.localScale = Vector3.one;
                t.margin = Vector4.zero;
                t.enableWordWrapping = false;
                // one line each: a long one shrinks a little, then ends in "..." (it can't push the next line out)
                t.enableAutoSizing = true;
                t.fontSizeMax = size * scale;
                t.fontSizeMin = size * scale * 0.78f;
                t.overflowMode = TextOverflowModes.Ellipsis;
                t.alignment = align;
                t.richText = true;
                gw.SetText(t, text);
                return t;
            }

            // your role's badge
            float badge = drawn * 0.86f, bx = x0 + badge / 2f;
            Picture(row, "Badge", Diamond(), new Vector2(bx, 0f), new Vector2(badge, badge), RoleCol(e.role));
            var mine = EmblemOf(e.role);
            if (mine != null) Picture(row, "Emblem", mine, new Vector2(bx, 0f), new Vector2(badge * 0.56f, badge * 0.56f), Color.white);

            // stage, then date · time, then the result: a line each, centred together
            float tx = x0 + badge + w * 0.025f, sep = x0 + w * 0.47f, tw = sep - w * 0.02f;
            var lines = new List<(string text, float scale)> { ("<b>" + Stage(e) + "</b>", 1f) };
            if (e.at != default)
                lines.Add(("<color=" + Grey + ">" + e.at.ToString("d", CultureInfo.CurrentCulture) + "  ·  " +
                           e.at.ToString("t", CultureInfo.CurrentCulture) + "</color>", 0.86f));
            if (e.result != "")
                lines.Add(("<b><color=" + (e.result == "win" ? Win : e.result == "lose" ? Lose : Grey) + ">" + Result(e) +
                           "</color></b>", 0.9f));
            float lh = drawn * 0.29f, y = lh * lines.Count / 2f;
            foreach (var (text, scale) in lines)
            {
                Text(tx, tw, y, y - lh, text, TextAlignmentOptions.Left, scale);
                y -= lh;
            }
            lab.gameObject.SetActive(false);                            // the button's own label: copies take its place

            if (e.who.Count == 0) return;
            // a thin line, then who played: two per line, each with their role's emblem in the role's colour
            var line = UiParts.Box("Line", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(sep, 0f),
                                    new Vector2(2f, drawn * 0.7f));
            var li = line.gameObject.AddComponent<Image>();
            li.color = new Color(0.43f, 0.41f, 0.37f, 0.35f);
            li.raycastTarget = false;
            int perCol = (e.who.Count + 1) / 2;
            float lineH = drawn * 0.8f / Math.Max(2, perCol), colW = (x1 - sep - w * 0.04f) / 2f, icon = lineH * 0.8f;
            for (int i = 0; i < e.who.Count; i++)
            {
                float cx = sep + w * 0.04f + (i % 2) * colW;
                float cy = drawn * 0.4f - lineH * (i / 2 + 0.5f) - (drawn * 0.8f - lineH * perCol) / 2f;
                var em = EmblemOf(e.who[i].role);
                if (em != null) Picture(row, "Who", em, new Vector2(cx + icon / 2f, cy), new Vector2(icon, icon), RoleCol(e.who[i].role));
                Text(cx + icon * 1.35f, cx + colW - w * 0.01f, cy + lineH / 2f, cy - lineH / 2f, e.who[i].name, TextAlignmentOptions.Left);
            }
        }

        const float RowStep = 0.62f;
        static float _step;

        /// <summary>Over a row's drawn part only (the rects of neighbouring rows overlap).</summary>
        static bool OverRow(RectTransform r, Vector2 m) => Over(r, m) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(r, m, null, out var p) && Math.Abs(p.y - r.rect.center.y) <= _step / 2f;

        static bool Over(RectTransform r, Vector2 m) => r != null && RectTransformUtility.RectangleContainsScreenPoint(r, m, null);

        static int HotAt(Vector2 m)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (!Over(_view, m)) break;                            // scrolled out of view
                if (OverRow(_rows[i].rt, m)) return i;
                if (OverRow(_rows[i].keep, m)) return KeepBase + i;
                if (OverRow(_rows[i].del, m)) return DelBase + i;
            }
            return Over(_closeRect, m) ? CloseHot : Over(_yesRect, m) ? YesHot : Over(_noRect, m) ? NoHot : -1;
        }

        static void ListFrame()
        {
            if (_gw != null) _gw.KeepTexts();
            if (Pad.Active && _asking != null && _yesRect != null) Pad.Beside(_yesRect, "start");   // B, back, has no icon
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && _maxScroll > 0f) Scroll((float)Math.Round((_scroll - Math.Sign(wheel) * _step) / _step) * _step);
            int hot = HotAt(Input.mousePosition);
            if (hot != _hot) { _hot = hot; if (hot != -1) Sfx(AudioManager.PlayOutGameMouseOverButton); }
            if (!Input.GetMouseButtonDown(0) || hot == -1) return;
            if (hot == CloseHot || hot == NoHot) CancelList();
            else if (hot == YesHot) Delete(_asking);
            else if (hot >= KeepBase) ToggleKeep(hot - KeepBase);
            else if (hot >= DelBase) { Sfx(AudioManager.PlayOutGameDecideClick); ShowAsk(_rows[hot - DelBase].e); }
            else
            {
                string path = _rows[hot].e.path;
                Sfx(AudioManager.PlayOutGameDecideClick);
                CloseList(true);
                Boot(path);
            }
        }

        static void Delete(Entry e)
        {
            Sfx(AudioManager.PlayOutGameDecideClick);
            try { File.Delete(e.path); Plugin.L.LogInfo("[Replays] deleted " + Path.GetFileName(e.path)); }
            catch (Exception x) { Plugin.L.LogWarning("[Replays] could not delete " + Path.GetFileName(e.path) + ": " + x.Message); }
            ShowList();
        }

        /// <summary>Locks row i's replay (kept for good) or unlocks it (back among the newest 10): the file is renamed,
        /// and the list is rebuilt where it was, so the lock is back under the pointer (no hover sound for it).</summary>
        static void ToggleKeep(int i)
        {
            var e = _rows[i].e;
            string name = Path.GetFileNameWithoutExtension(e.path);
            string to = Path.Combine(Dir, (e.kept ? name.Substring(0, name.Length - Fav.Length) : name + Fav) + Ext);
            try
            {
                File.Move(e.path, to);
                Sfx(e.kept ? AudioManager.PlayOutGameCancel : AudioManager.PlayOutGameDecideClick);
                Plugin.L.LogInfo("[Replays] " + (e.kept ? "unlocked " : "locked ") + Path.GetFileName(to));
            }
            catch (Exception x) { Plugin.L.LogWarning("[Replays] could not rename " + Path.GetFileName(e.path) + ": " + x.Message); }
            ShowList(_scroll);
            if (i < _rows.Count) _hot = KeepBase + i;
        }

        const string LockSprite = "iconLock";       // the game's lock (System Settings' locked stamps)
        static readonly Color LockOn = new Color(0.20f, 0.19f, 0.18f, 1f), LockOff = new Color(0.33f, 0.32f, 0.30f, 0.28f);

        /// <summary>The game's lock in the middle of a button's drawn part: solid when kept, faded when not.</summary>
        static void LockIcon(RectTransform button, float h, bool kept)
        {
            var sp = GameSprite(LockSprite);
            if (sp == null) return;
            float side = h * 0.34f;
            var icon = UiParts.Box("Lock", button, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(side, side));
            var img = icon.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = kept ? LockOn : LockOff;
        }

        internal static bool IsOpen => _list != null;

        /// <summary>Gamepad D-pad up / down: the next (1) or previous (-1) row, Close after the last one; in the same
        /// column (a row, its lock or its Delete). In the "Delete?" window, Yes and No.</summary>
        internal static RectTransform PadStep(int dir)
        {
            if (_asking != null) return PadSide(dir);
            int col = _hot >= KeepBase ? 1 : _hot >= DelBase ? 2 : 0;
            int cur = col == 1 ? _hot - KeepBase : col == 2 ? _hot - DelBase : _hot;
            int n = _rows.Count + 1;                                    // the rows, then Close
            int at = cur >= 0 && cur < _rows.Count ? cur : _hot == CloseHot ? _rows.Count : (dir > 0 ? -1 : n);
            int to = ((at + dir) % n + n) % n;
            if (to >= _rows.Count) return _closeRect;
            ScrollTo(to);
            return col == 2 ? _rows[to].del ?? _rows[to].keep : col == 1 ? _rows[to].keep : _rows[to].rt;   // a locked row has no Delete
        }

        /// <summary>Gamepad D-pad left / right: a row, its lock, its Delete (round; a locked row has no Delete);
        /// Yes and No in the "Delete?" window.</summary>
        internal static RectTransform PadSide(int dir)
        {
            if (_asking != null) return _hot == YesHot ? _noRect : _hot == NoHot ? _yesRect : dir > 0 ? _noRect : _yesRect;
            int col = _hot >= KeepBase ? 1 : _hot >= DelBase ? 2 : _hot >= 0 && _hot < _rows.Count ? 0 : -1;
            if (col < 0) return null;
            int i = col == 1 ? _hot - KeepBase : col == 2 ? _hot - DelBase : _hot;
            int cols = _rows[i].del != null ? 3 : 2;
            int next = ((col + dir) % cols + cols) % cols;
            return next == 1 ? _rows[i].keep : next == 2 ? _rows[i].del : _rows[i].rt;
        }

        /// <summary>Gamepad Start: Yes in the "Delete?" window, as in the plugin's other questions.</summary>
        internal static void PadYes()
        {
            if (_asking != null) Delete(_asking);
        }

        /// <summary>Esc / right click / B (BackInput): the "Delete?" window goes back to the list, the list closes.</summary>
        internal static void CancelList()
        {
            Sfx(AudioManager.PlayOutGameCancel);
            if (_asking != null) ShowList();
            else CloseList(true);
        }

        /// <summary>animate: it goes as Search by ID (not when it gives way to the "Delete?" window or back).</summary>
        static void CloseList(bool animate = false)
        {
            if (_list != null)
            {
                if (animate) PopupAnim.Close(_list, _gw, PopupAnim.Kind.Small);
                else UnityEngine.Object.Destroy(_list);
            }
            _list = null; _gw = null; _closeRect = _yesRect = _noRect = null; _asking = null;
            _view = _content = _thumb = null; _scroll = _maxScroll = 0f;
            _rows.Clear();
        }
    }
}
