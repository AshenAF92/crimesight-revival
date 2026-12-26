// CRIMESIGHT Revival - new characters in the match (the Character Selection's cast).
//
// When the countdown starts, the server draws which characters appear (original and new) and the launcher writes
// csr_live/roster.json with what each seat (A..F) has in this match:
//   { "id": "...", "positions": { "PawnTypeData_C": { "id", "name", "talk": {situation: line}, "image", "model" },
//   ... },
//     "traitor": {...} | null }
// A null seat is the original character; a null traitor, the original traitor. The 3D model and animations (the
// traitor's too) already go in models.json (Models); a new traitor has nothing else in the match. For the seats, here:
//   - Name: the original's is swapped for the new one in every game text (log, dialogues, cards).
//   - Lines: the situations the new character has written replace the original's; the variants
//     of a situation (with another character, the first day...) use the same line. The rest stay.
//   - Image: the character's portraits (cards, icons, results...) are made with the character's image, the
//     same size as the originals (tinted green / purple on the injured / coma ones). Without an image, one is taken
//     from the 3D model. The name plate over the board is redone with the new name.
// When the cast changes (or on leaving the room) everything goes back to the original. The game doesn't notice: only
// its texts and images change, each seat plays the way the original does.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class Roster
    {
        internal static readonly string[] Pawns = { "PawnTypeData_A", "PawnTypeData_B", "PawnTypeData_C", "PawnTypeData_D", "PawnTypeData_E", "PawnTypeData_F" };
        internal const string Traitor = "ThreatTypeData_Traitor";
        static readonly string[] DefaultNames = { "Agatha", "Berkeley", "Catherine", "Dorothy", "Ellery", "Freeman" };

        internal class Entry { public string id, name, image, model, animFrom; public Dictionary<string, string> talk = new(), talkImages = new(); }
        internal static readonly Color PortraitBg = new Color(0.16f, 0.17f, 0.22f, 1f);
        class State { public string id = ""; public readonly Entry[] pos = new Entry[6]; public Entry traitor; }

        static string File_ => Path.Combine(LiveMods.LiveDir, "roster.json");
        static string _sig = "";
        static State _state;
        static float _next, _nextSprites, _nextTalk;

        // ------------------------------------------------------------ a single line in the introduction
        // In the match introduction some characters speak twice (once per companion they greet:
        // pawnGameStart03, pawnGameStart06...). A new character has a single line for that, so it only says the
        // first; the rest don't enter the game's dialogue queue.
        static readonly Dictionary<string, string> _introLine = new();   // "match|position" -> its line

        public static void Init(HarmonyLib.Harmony h)
        {
            DropOldPhotos();
            try
            {
                var m = HarmonyLib.AccessTools.DeclaredMethod(typeof(CharaTalkDialogue), "OpenTalkDialogue");
                if (m != null) h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Roster).GetMethod(nameof(BeforeOpenTalk),
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Characters] introduction: " + e.Message); }
            try
            {
                var m = HarmonyLib.AccessTools.DeclaredMethod(typeof(CharaTalkDialogue2way), "SetCharaImage");
                if (m != null) h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Roster).GetMethod(nameof(BeforeSetCharaImage),
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
            }
            catch (Exception e) { Plugin.L.LogWarning("[Characters] conversation: " + e.Message); }
        }

        static bool BeforeOpenTalk(object[] __args, ref bool __result)
        {
            try
            {
                if (_state == null || __args == null || __args.Length == 0) return true;
                var d = (__args[0] as Il2CppSystem.Object)?.TryCast<HintTalkData>() ?? __args[0] as HintTalkData;
                if (d == null) return true;
                string name = d.name ?? "";
                var m = TalkKey.Match(name);
                if (!m.Success || BaseSituation(m.Groups[2].Value) != "pawnGameStart") return true;
                int i = m.Groups[1].Value[0] - '1';
                if (_state.pos[i] == null) return true;
                string k = _state.id + "|" + i;
                // All the lines are requested at the start and the game queues them; when one closes, it takes out the
                // next by calling THIS same function AGAIN. That is why the chosen line must always be able to open,
                // and the rest aren't let into the queue (so the queue never gets to ask for them).
                if (!_introLine.TryGetValue(k, out var chosen)) { _introLine[k] = name; return true; }
                if (chosen == name) return true;
                Plugin.L.LogInfo("[Characters] introduction: " + (_state.pos[i].name ?? Pawns[i]) + " already speaks in " + chosen + ", removing " + name);
                __result = true;
                return false;
            }
            catch { return true; }
        }

        public static void Frame()
        {
            try { Snaps(); } catch (Exception e) { Warn("snap", "[Characters] " + e.Message); }
            try { SpriteJobs(); } catch (Exception e) { Warn("jobs", "[Characters] " + e.Message); }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            try
            {
                Read();
                ApplyText();
                if (Time.unscaledTime >= _nextSprites) { _nextSprites = Time.unscaledTime + 3f; ApplySprites(); ApplyBorrow(); }
                if (Time.unscaledTime >= _nextTalk) { _nextTalk = Time.unscaledTime + 5f; ApplyTalkPics(); }
                CacheOriginals();
                RulerArt.Frame();
            }
            catch (Exception e) { Warn("frame", "[Characters] " + e.Message); }
        }

        static readonly HashSet<string> _warned = new();
        static void Warn(string k, string m) { if (_warned.Add(k)) Plugin.L.LogWarning(m); }

        /// <summary>A replay is starting: its characters are read now (their models prepared), and put on as soon as
        /// the match appears.</summary>
        internal static void Now()
        {
            try { Read(); } catch (Exception e) { Warn("now", "[Characters] " + e.Message); }
            _next = _nextSprites = _nextTalk = 0f;
        }

        // ------------------------------------------------------------ roster.json
        static void Read()
        {
            string held = Replays.Held("roster.json");     // a replay: its match's
            string sig = "";
            if (held != null) sig = "held:" + held.Length + ":" + held.GetHashCode();
            else try { var fi = new FileInfo(File_); if (fi.Exists) sig = fi.Length + ":" + fi.LastWriteTimeUtc.Ticks; } catch { }
            if (sig == _sig) return;
            _sig = sig;
            State st = null;
            if (sig != "")
                try
                {
                    using var doc = JsonDocument.Parse(held ?? File.ReadAllText(File_, Encoding.UTF8));
                    var r = doc.RootElement;
                    st = new State { id = Str(r, "id") ?? "" };
                    if (r.TryGetProperty("positions", out var pos) && pos.ValueKind == JsonValueKind.Object)
                        for (int i = 0; i < 6; i++)
                            if (pos.TryGetProperty(Pawns[i], out var e)) st.pos[i] = ParseEntry(e);
                    if (r.TryGetProperty("traitor", out var tr)) st.traitor = ParseEntry(tr);
                    bool any = st.traitor != null;
                    foreach (var e in st.pos) any |= e != null;
                    if (!any) st = null;
                }
                catch (Exception e) { Plugin.L.LogWarning("[Characters] roster.json: " + e.Message); st = null; }
            RestoreSprites();
            RestoreTalkPics();
            _nextTalk = 0f;
            _state = st;
            if (st == null) { Plugin.L.LogInfo("[Characters] match with the original characters"); return; }
            var sb = new StringBuilder();
            for (int i = 0; i < 6; i++)
                if (st.pos[i] != null) sb.Append(sb.Length > 0 ? ", " : "").Append(DefaultNames[i]).Append(" -> ").Append(st.pos[i].name ?? st.pos[i].id);
            if (st.traitor != null) sb.Append(sb.Length > 0 ? ", " : "").Append("traitor -> ").Append(st.traitor.id);
            Plugin.L.LogInfo("[Characters] cast " + st.id + ": " + sb);
            foreach (var e in st.pos) if (e?.model != null) Models.Prefetch(e.model);      // read on another thread while the match loads
            if (st.traitor?.model != null) Models.Prefetch(st.traitor.model);
        }

        static string Str(JsonElement e, string k) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        static Entry ParseEntry(JsonElement e)
        {
            if (e.ValueKind != JsonValueKind.Object) return null;
            var en = new Entry { id = Str(e, "id") ?? "?", name = Str(e, "name"), image = Str(e, "image"), model = Str(e, "model"), animFrom = Str(e, "anim_from") };
            if (string.IsNullOrWhiteSpace(en.name)) en.name = null;
            if (e.TryGetProperty("talk_images", out var ti) && ti.ValueKind == JsonValueKind.Object)
                foreach (var p in ti.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString())) en.talkImages[p.Name] = p.Value.GetString();
            if (e.TryGetProperty("talk", out var t) && t.ValueKind == JsonValueKind.Object)
                foreach (var p in t.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString())) en.talk[p.Name] = p.Value.GetString();
            return en;
        }

        // ------------------------------------------------------------ another character's animations
        static string _borrowSig = "";
        /// <summary>Each new character moves like the game character chosen for it in the launcher, not like
        /// the one of the seat it takes (Models does the swap every frame).</summary>
        static void ApplyBorrow()
        {
            var map = new Dictionary<string, string>();
            if (_state != null)
                for (int i = 0; i < 6; i++)
                {
                    var e = _state.pos[i];
                    if (e?.animFrom != null && Array.IndexOf(Pawns, e.animFrom) >= 0 && e.animFrom != Pawns[i]) map[Pawns[i]] = e.animFrom;
                }
            var sb = new StringBuilder();
            foreach (var kv in map) sb.Append(kv.Key).Append('>').Append(kv.Value).Append(';');
            if (sb.ToString() == _borrowSig) return;
            _borrowSig = sb.ToString();
            Models.SetBorrow(map);
        }

        // ------------------------------------------------------------ texts (names and lines)
        const string Mark = "csr_roster_mark";
        static readonly Dictionary<string, string> _savedText = new();     // key -> original text
        static IntPtr _textDict;
        static string _textSig = "";
        static readonly Regex TalkKey = new(@"^ctg_talk_pwPawn0([1-6])_(.+)_p\d+_v\d+$");

        /// <summary>Seat i (0-5) has a new character with its own line for this situation (e.g. "dangerHasInvaded").</summary>
        internal static bool OwnLine(int i, string situation)
        {
            var cur = _state;
            var e = cur != null && i >= 0 && i < 6 ? cur.pos[i] : null;
            return e != null && e.talk.ContainsKey(situation);
        }

        /// <summary>The original name of a seat's character (even if it now has someone else's).</summary>
        internal static string OrigName(int i)
        {
            string k = "ctg_name_pawn0" + (i + 1);
            if (_savedText.TryGetValue(k, out var s)) return s;
            try
            {
                var lt = TextManager.Instance?.LangText;
                if (lt != null && lt.ContainsKey(k)) return lt[k];
            }
            catch { }
            return DefaultNames[i];
        }

        static string TextSig(State st)
        {
            if (st == null) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < 6; i++)
            {
                var e = st.pos[i];
                if (e == null || (e.name == null && e.talk.Count == 0)) continue;
                sb.Append(i).Append('=').Append(e.name).Append('|');
                foreach (var kv in e.talk) sb.Append(kv.Key).Append(':').Append(kv.Value.GetHashCode()).Append(',');
                sb.Append(';');
            }
            return sb.ToString();
        }

        /// <summary>The base situation of a line: "pawnGameStart04_gt01" -> "pawnGameStart", "x_toPawn03" ->
        /// "x".</summary>
        static string BaseSituation(string s)
        {
            s = Regex.Replace(s, @"_gt\d+$", "");
            s = Regex.Replace(s, @"_?(aloneWithPawn|toPawn|withPawn)\d+$", "");
            s = Regex.Replace(s, @"(?<=[A-Za-z])\d+$", "");
            return s;
        }

        static void ApplyText()
        {
            var tm = TextManager.Instance;
            var lt = tm != null ? tm.LangText : null;
            if (lt == null) return;
            bool fresh = lt.Pointer != _textDict || !lt.ContainsKey(Mark);    // another language: the game reloaded the texts
            string want = TextSig(_state);
            if (!fresh && want == _textSig) return;
            if (fresh) { _savedText.Clear(); _textDict = lt.Pointer; }
            else
            {
                foreach (var kv in _savedText) lt[kv.Key] = kv.Value;
                _savedText.Clear();
            }
            _textSig = want;
            lt[Mark] = "1";
            if (want == "") return;

            var names = new Dictionary<string, string>();                    // original name -> new
            var newName = new string[6];
            for (int i = 0; i < 6; i++)
            {
                var e = _state.pos[i];
                if (e?.name == null) continue;
                string k = "ctg_name_pawn0" + (i + 1);
                string orig = lt.ContainsKey(k) ? lt[k] : DefaultNames[i];
                newName[i] = e.name;
                if (!string.IsNullOrEmpty(orig)) names[orig] = e.name;
                if (orig != DefaultNames[i]) names[DefaultNames[i]] = e.name;
            }
            Regex rx = null;
            if (names.Count > 0)
            {
                var alts = new List<string>(names.Keys);
                alts.Sort((a, b) => b.Length.CompareTo(a.Length));
                var parts = new List<string>();
                foreach (var n in alts)
                {
                    bool ascii = Regex.IsMatch(n, @"^[A-Za-z .'-]+$");
                    parts.Add(ascii ? @"(?<![A-Za-z])" + Regex.Escape(n) + @"(?![A-Za-z])" : Regex.Escape(n));
                }
                rx = new Regex(string.Join("|", parts));
            }

            var changes = new List<(string k, string v, string nv)>();
            int talks = 0;
            foreach (var kv in lt)
            {
                string k = kv.Key, v = kv.Value;
                if (k == null || v == null || k == Mark) continue;
                string nv = null;
                var m = k.StartsWith("ctg_talk_pwPawn0", StringComparison.Ordinal) ? TalkKey.Match(k) : null;
                if (m != null && m.Success)
                {
                    int i = m.Groups[1].Value[0] - '1';
                    var e = _state.pos[i];
                    if (e != null && e.talk.Count > 0 && e.talk.TryGetValue(BaseSituation(m.Groups[2].Value), out var line)) { nv = line; talks++; }
                }
                if (nv == null)
                {
                    var mn = Regex.Match(k, @"^ctg_name_(?:characterIntroduction_)?pawn0([1-6])(?:_name)?$");
                    if (mn.Success && newName[mn.Groups[1].Value[0] - '1'] != null) nv = newName[mn.Groups[1].Value[0] - '1'];
                    else if (rx != null && rx.IsMatch(v)) nv = rx.Replace(v, mm => names.TryGetValue(mm.Value, out var r) ? r : mm.Value);
                }
                if (nv != null && nv != v) changes.Add((k, v, nv));
            }
            foreach (var (k, v, nv) in changes)
            {
                if (!_savedText.ContainsKey(k)) _savedText[k] = v;
                lt[k] = nv;
            }
            Plugin.L.LogInfo($"[Characters] texts: {changes.Count} changed ({talks} own line(s))");
        }

        // ------------------------------------------------------------ character images
        // PawnTypeData portraits: (name, tint) 0 normal, 1 injured (green), 2 coma (purple)
        static readonly (string name, int tint)[] SpriteFields =
        {
            ("charaInfoSprite", 0), ("charaInfoDamageSprite", 1), ("charaInfoComaSprite", 2), ("charaTelopSprite", 0),
            ("actoinPawnSprite", 0), ("actionPawnDamageSprite", 1), ("actionPawnComaSprite", 2),
            ("charaFinalReasoningSprite", 0), ("charaFinalReasoningKillerSprite", 0), ("charaFinalReasoningSelectedSprite", 0),
            ("resultKillerSprite", 0), ("resultTargetSprite", 0), ("outSideCharaIconNormal", 0), ("outSideCharaIconBad1", 1),
            ("outSideCharaIconBad2", 2), ("charaIntroLookIcon", 0), ("charaIntroFaceIcon", 0),
        };

        static Sprite GetSp(PawnTypeData d, string f) => f switch
        {
            "charaInfoSprite" => d.charaInfoSprite, "charaInfoDamageSprite" => d.charaInfoDamageSprite,
            "charaInfoComaSprite" => d.charaInfoComaSprite, "charaTelopSprite" => d.charaTelopSprite,
            "actoinPawnSprite" => d.actoinPawnSprite, "actionPawnDamageSprite" => d.actionPawnDamageSprite,
            "actionPawnComaSprite" => d.actionPawnComaSprite, "charaFinalReasoningSprite" => d.charaFinalReasoningSprite,
            "charaFinalReasoningKillerSprite" => d.charaFinalReasoningKillerSprite,
            "charaFinalReasoningSelectedSprite" => d.charaFinalReasoningSelectedSprite, "resultKillerSprite" => d.resultKillerSprite,
            "resultTargetSprite" => d.resultTargetSprite, "outSideCharaIconNormal" => d.outSideCharaIconNormal,
            "outSideCharaIconBad1" => d.outSideCharaIconBad1, "outSideCharaIconBad2" => d.outSideCharaIconBad2,
            "charaIntroLookIcon" => d.charaIntroLookIcon, "charaIntroFaceIcon" => d.charaIntroFaceIcon, _ => null,
        };

        static void SetSp(PawnTypeData d, string f, Sprite s)
        {
            switch (f)
            {
                case "charaInfoSprite": d.charaInfoSprite = s; break;
                case "charaInfoDamageSprite": d.charaInfoDamageSprite = s; break;
                case "charaInfoComaSprite": d.charaInfoComaSprite = s; break;
                case "charaTelopSprite": d.charaTelopSprite = s; break;
                case "actoinPawnSprite": d.actoinPawnSprite = s; break;
                case "actionPawnDamageSprite": d.actionPawnDamageSprite = s; break;
                case "actionPawnComaSprite": d.actionPawnComaSprite = s; break;
                case "charaFinalReasoningSprite": d.charaFinalReasoningSprite = s; break;
                case "charaFinalReasoningKillerSprite": d.charaFinalReasoningKillerSprite = s; break;
                case "charaFinalReasoningSelectedSprite": d.charaFinalReasoningSelectedSprite = s; break;
                case "resultKillerSprite": d.resultKillerSprite = s; break;
                case "resultTargetSprite": d.resultTargetSprite = s; break;
                case "outSideCharaIconNormal": d.outSideCharaIconNormal = s; break;
                case "outSideCharaIconBad1": d.outSideCharaIconBad1 = s; break;
                case "outSideCharaIconBad2": d.outSideCharaIconBad2 = s; break;
                case "charaIntroLookIcon": d.charaIntroLookIcon = s; break;
                case "charaIntroFaceIcon": d.charaIntroFaceIcon = s; break;
            }
        }

        class Swapped
        {
            public PawnTypeData d; public string key;
            public Queue<(string f, int tint)> todo; public string img, imgFull, imgKiller; public Vector2? neck, neckFull, neckKiller; public string who; public int done;
            public readonly Dictionary<string, Sprite> orig = new();
            public bool sprites, panel; public Texture panelOrig;
            public string f; public Sprite from; public Task<Canvas> now;      // the one being drawn
            public readonly List<UnityEngine.Object> made = new();
        }
        static readonly Dictionary<IntPtr, Swapped> _swapped = new();
        // Pictures made here (portraits and name plates), and the game's own ones for each character: an original is
        // never taken from a picture made here (e.g. a rematch with the same new character), and the game's own ones
        // are kept loaded while swapped out (see Keep).
        static readonly HashSet<IntPtr> _ours = new();
        static readonly Dictionary<string, Dictionary<string, Sprite>> _gameSprites = new();   // character -> field -> the game's
        static readonly Dictionary<string, Texture> _gamePanel = new();                         // character -> the game's name plate
        static readonly Dictionary<string, Texture2D> _images = new();      // image (its path) -> readable texture
        static readonly Dictionary<string, Texture2D> _panels = new();      // name -> plate
        static readonly HashSet<string> _panelAsked = new();
        static readonly Dictionary<string, int> _panelTries = new();

        static Dictionary<string, PawnTypeData> FindPawnData()
        {
            var r = new Dictionary<string, PawnTypeData>();
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<PawnTypeData>()))
            {
                var d = o.TryCast<PawnTypeData>();
                if (d != null && Array.IndexOf(Pawns, d.name) >= 0) r[d.name] = d;   // if there are several, the last one
            }
            return r;
        }

        static void ApplySprites()
        {
            if (_state == null) return;
            bool pending = false;
            for (int i = 0; i < 6; i++) if (_state.pos[i] != null) pending = true;
            if (!pending) return;
            var data = FindPawnData();
            for (int i = 0; i < 6; i++)
            {
                var e = _state.pos[i];
                if (e == null || !data.TryGetValue(Pawns[i], out var d)) continue;
                if (!_swapped.TryGetValue(d.Pointer, out var sw)) _swapped[d.Pointer] = sw = new Swapped { d = d, key = Pawns[i] };
                if (!sw.sprites && sw.todo == null)
                {
                    // its image (or the one taken from its model), fitted into the shape of each original portrait;
                    // without one, a silhouette in that shape.
                    // They are drawn on another thread (SpriteJobs) so the match start doesn't stutter.
                    string ip = ImagePath(e.image, e.model, PhotoBase(e.animFrom), out bool wait);
                    string fp = ImagePath(e.image, e.model, PhotoBase(e.animFrom), out bool waitFull, true);
                    string kp = ImagePath(e.image, e.model, PhotoBase(e.animFrom), out bool waitKiller, true, true);
                    if (wait || waitFull || waitKiller) continue;             // its portrait from the model is a moment away
                    sw.img = ip;
                    sw.neck = string.IsNullOrEmpty(e.image) ? NeckOf(ip) : null;
                    sw.imgFull = fp;
                    sw.imgKiller = kp;
                    if (string.IsNullOrEmpty(e.image)) { sw.neckFull = NeckOf(fp); sw.neckKiller = NeckOf(kp); }
                    sw.who = e.name ?? e.id;
                    sw.todo = new Queue<(string, int)>();
                    foreach (var ft in SpriteFields) if (GetSp(d, ft.name) != null) sw.todo.Enqueue(ft);
                }
                if (!sw.panel && e.name != null && d.namePanelTexture != null)
                {
                    var o = d.namePanelTexture;
                    if (_ours.Contains(o.Pointer)) { if (!_gamePanel.TryGetValue(Pawns[i], out o) || o == null) continue; }
                    else { _gamePanel[Pawns[i]] = o; Keep(o); }
                    var p = PanelFor(e.name, o);
                    if (p != null)
                    {
                        _ours.Add(p.Pointer);
                        sw.panelOrig = o;
                        d.namePanelTexture = p;
                        sw.panel = true;
                        RefreshNamePanels(d, p);
                    }
                }
            }
        }

        // ------------------------------------------------------------ dialogue portraits
        // Each character's lines (HintTalkData) carry their portrait (talk_chara_pawn0N, _impatient, _killer,
        // talk_chara_2way_pawn0N). With a new character in that seat, its dialogues carry its image (or the one taken
        // from its model, or the silhouette), in the shape of the original portrait, like the other portraits.
        static readonly Dictionary<IntPtr, (HintTalkData d, Sprite orig)> _talkSwapped = new();
        static readonly Dictionary<string, Pic> _talkMade = new();         // "original sprite|image" -> portrait
        static readonly List<UnityEngine.Object> _talkObjs = new();
        static int _talkSeen = -1;
        static readonly Regex TalkSprite = new(@"^talk_chara_(?:2way_)?pawn0([1-6])");

        static void ApplyTalkPics()
        {
            bool any = false;
            if (_state != null) foreach (var e in _state.pos) any |= e != null;
            if (!any) { RestoreTalkPics(); return; }
            try { Apply2way(CharaTalkDialogue2way.Instance); } catch (Exception ex) { Warn("2way", "[Characters] conversation: " + ex.Message); }
            var all = Resources.FindObjectsOfTypeAll(Il2CppType.Of<HintTalkData>());
            if (all.Length == _talkSeen) return;                              // nothing new loaded
            _talkSeen = all.Length;
            int n = 0;
            foreach (var o in all)
            {
                var d = o.TryCast<HintTalkData>();
                if (d == null || _talkSwapped.ContainsKey(d.Pointer)) continue;
                var sp = d.CharaImage;
                if (sp == null) continue;
                var m = TalkSprite.Match(sp.name);
                if (!m.Success) continue;
                var e = _state.pos[m.Groups[1].Value[0] - '1'];
                if (e == null) continue;
                string path = TalkImageOf(e, d.name, sp.name.EndsWith("_killer"), out bool wait);
                if (wait) { _talkSeen = -1; continue; }        // its portrait from the model: the next pass
                var ns = TalkPic(_talkMade, _talkObjs, sp, path, false, out wait);
                if (wait) { _talkSeen = -1; continue; }
                if (ns == null) continue;
                Keep(sp);
                _talkSwapped[d.Pointer] = (d, sp);
                d.CharaImage = ns;
                n++;
            }
            if (n > 0) Plugin.L.LogInfo($"[Characters] {n} dialogue(s) with the new character's portrait ({_talkMade.Count} image(s))");
        }

        /// <summary>A line's image (by its name, ctg_talk_pwPawn0N_situation_...): its own or the main one (ImagePath:
        /// wait while the one from its model is being taken).</summary>
        static string TalkImageOf(Entry e, string dataName, bool killer, out bool wait)
        {
            wait = false;
            var m = dataName != null ? TalkKey.Match(dataName) : null;
            if (m != null && m.Success && e.talkImages.Count > 0)
            {
                string sit = BaseSituation(m.Groups[2].Value);
                if (e.talkImages.TryGetValue(sit, out var p)) return Replays.LivePath(p);
                if (sit == "startAction")                                        // a single line for the three states
                    foreach (var k in new[] { "startAction_statusInjury", "startAction_statusHunger", "startAction_statusDying" })
                        if (e.talkImages.TryGetValue(k, out p)) return Replays.LivePath(p);
            }
            return ImagePath(e.image, e.model, PhotoBase(e.animFrom), out wait, false, killer);
        }

        /// <summary>Dialogue portrait: the whole image (without the transparent area around it), as big as fits in
        /// the game's, resting at the bottom and centred; without cutting it to the original's shape. At the bottom it
        /// fades like the game's (which blend into the text box, which stays in front). A small one is made twice as sharp as
        /// the game's, at the same size on the screen: a photo of a model is much sharper than that.</summary>
        static Canvas FitContain(Picture img, Shape orig)
        {
            int sharp = orig.fullH <= 512f && orig.fullW <= 512f ? 2 : 1;
            int w = Math.Max(4, Math.Min(2048, (int)orig.fullW * sharp)), h = Math.Max(4, Math.Min(2048, (int)orig.fullH * sharp));
            var src = img.px;
            int sw = img.w, sh = img.h, x0 = img.x0, y0 = img.y0, x1 = img.x1, y1 = img.y1;
            float bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            float k = Math.Min(w * 0.96f / bw, h * 0.98f / bh);
            float dw = bw * k, left = (w - dw) / 2f;
            // how visible the original is on each row (the most opaque of the row): that's how it fades at the bottom
            var fade = new float[h];
            int mw = orig.w, mh = orig.h;
            var rowMax = new float[mh];
            float most = 0;
            for (int y = 0; y < mh; y++)
            {
                int m = 0;
                for (int x = 0; x < mw; x++) { int a = orig.px[y * mw + x].a; if (a > m) m = a; }
                rowMax[y] = m / 255f;
                if (rowMax[y] > most) most = rowMax[y];
            }
            // from the bottom up, the curve only rises (the gaps in the figure don't count): the bottom part that fades
            float run = 0;
            for (int y = 0; y < h; y++)
            {
                run = Math.Max(run, most > 0 ? rowMax[Math.Min(mh - 1, (int)((y + 0.5f) * mh / h))] / most : 1f);
                fade[y] = run;
            }
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float sy = y0 + (y + 0.5f) / k - 0.5f;
                if (sy > y1 + 0.5f) continue;
                float f = fade[y];
                for (int x = 0; x < w; x++)
                {
                    float sx = x0 + (x - left + 0.5f) / k - 0.5f;
                    if (sx < x0 - 0.5f || sx > x1 + 0.5f) continue;
                    var c = Sample(src, sw, sh, sx, sy, 1f / k);
                    if (f < 1f) c.a = (byte)(c.a * f);
                    dst[y * w + x] = c;
                }
            }
            return new Canvas { px = dst, w = w, h = h, sharp = sharp };
        }

        // ------------------------------------------------------------ conversation illustrations
        // When two characters talk to each other (CharaTalkDialogue2way) they appear full-body on the sides. Those
        // images aren't each line's: the window has its own table (charaImageFor2way, "ctg_name_pawn0N" ->
        // CharaImagePawnA..F) and, for Berkeley on the left, RevCharaImagePawnB. With a new character in a seat,
        // its table gets its image or the one taken from its model (whole, resting at the bottom) or, if it has none,
        // the original's silhouette.
        static IntPtr _2wayInst;
        static readonly Sprite[] _2wayOrig = new Sprite[6];
        static Sprite _2wayRevOrig;
        static readonly List<UnityEngine.Object> _2wayObjs = new();
        static readonly Dictionary<string, Pic> _2wayMade = new();           // "original sprite|image" -> illustration

        static Sprite Get2way(CharaTalkDialogue2way d, int i) => i switch
        {
            0 => d.CharaImagePawnA, 1 => d.CharaImagePawnB, 2 => d.CharaImagePawnC,
            3 => d.CharaImagePawnD, 4 => d.CharaImagePawnE, _ => d.CharaImagePawnF,
        };
        static void Set2way(CharaTalkDialogue2way d, int i, Sprite sp)
        {
            switch (i)
            {
                case 0: d.CharaImagePawnA = sp; break; case 1: d.CharaImagePawnB = sp; break; case 2: d.CharaImagePawnC = sp; break;
                case 3: d.CharaImagePawnD = sp; break; case 4: d.CharaImagePawnE = sp; break; default: d.CharaImagePawnF = sp; break;
            }
            var dict = d.charaImageFor2way;
            string k = "ctg_name_pawn0" + (i + 1);
            if (dict != null && sp != null) dict[k] = sp;
        }

        /// <summary>now: they are about to be shown (one still being drawn is waited for).</summary>
        static void Apply2way(CharaTalkDialogue2way d, bool now = false)
        {
            if (d == null) return;
            if (_2wayInst != d.Pointer) { Array.Clear(_2wayOrig, 0, 6); _2wayRevOrig = null; _2wayInst = d.Pointer; }
            int n = 0;
            for (int i = 0; i < 6; i++)
            {
                var e = _state?.pos[i];
                if (e == null)
                {
                    if (_2wayOrig[i] != null) { Set2way(d, i, _2wayOrig[i]); if (i == 1 && _2wayRevOrig != null) d.RevCharaImagePawnB = _2wayRevOrig; }
                    continue;
                }
                var orig = _2wayOrig[i] ?? Get2way(d, i);
                if (orig == null) continue;
                string path = ImagePath(e.image, e.model, PhotoBase(e.animFrom), out bool wait, true);
                if (wait) continue;                             // its portrait from the model: the next call
                var ns = TalkPic(_2wayMade, _2wayObjs, orig, path, now, out _);
                if (ns == null) continue;
                _2wayOrig[i] = orig;
                if (i == 1 && _2wayRevOrig == null) _2wayRevOrig = d.RevCharaImagePawnB;
                bool changed = Get2way(d, i)?.Pointer != ns.Pointer;
                var dict = d.charaImageFor2way;
                string k = "ctg_name_pawn0" + (i + 1);
                if (!changed && dict != null && dict.ContainsKey(k) && dict[k]?.Pointer != ns.Pointer) changed = true;
                if (i == 1 && d.RevCharaImagePawnB?.Pointer != ns.Pointer) { d.RevCharaImagePawnB = ns; changed = true; }
                if (!changed) continue;
                Set2way(d, i, ns);
                n++;
            }
            if (n > 0) Plugin.L.LogInfo($"[Characters] conversations: {n} illustration(s) of the new character");
        }

        static void BeforeSetCharaImage(CharaTalkDialogue2way __instance)
        {
            try { if (_state != null) Apply2way(__instance, true); } catch (Exception ex) { Warn("2wayset", "[Characters] conversation: " + ex.Message); }
        }

        static void Restore2way()
        {
            try
            {
                var d = _2wayInst != IntPtr.Zero ? CharaTalkDialogue2way.Instance : null;
                if (d != null && d.Pointer == _2wayInst)
                {
                    for (int i = 0; i < 6; i++) if (_2wayOrig[i] != null) Set2way(d, i, _2wayOrig[i]);
                    if (_2wayRevOrig != null) d.RevCharaImagePawnB = _2wayRevOrig;
                }
            }
            catch { }
            Array.Clear(_2wayOrig, 0, 6); _2wayRevOrig = null; _2wayInst = IntPtr.Zero;
            foreach (var o in _2wayObjs) if (o != null) UnityEngine.Object.Destroy(o);
            _2wayObjs.Clear();
            _2wayMade.Clear();
        }

        static void RestoreTalkPics()
        {
            Restore2way();
            foreach (var v in _talkSwapped.Values) try { if (v.d != null) v.d.CharaImage = v.orig; } catch { }
            _talkSwapped.Clear();
            foreach (var o in _talkObjs) if (o != null) UnityEngine.Object.Destroy(o);
            _talkObjs.Clear();
            _talkMade.Clear();
            _drawing.Clear();
            _talkSeen = -1;
        }

        /// <summary>The name plates already on the board are repainted with the new one.</summary>
        static void RefreshNamePanels(PawnTypeData d, Texture tex)
        {
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Pawn>()))
                {
                    var p = o.TryCast<Pawn>();
                    if (p == null || p.pawnTypeData == null || p.pawnTypeData.Pointer != d.Pointer) continue;
                    foreach (var c in p.GetComponentsInChildren(Il2CppType.Of<NamePanel>(), true))
                    {
                        var np = c.TryCast<NamePanel>();
                        if (np != null) { var tt = tex; np.SetTexture(ref tt); }
                    }
                }
            }
            catch (Exception e) { Warn("panel", "[Characters] name plate: " + e.Message); }
        }

        // ------------------------------------------------------------ drawn on another thread
        // A new character has some twenty portraits, and drawing them takes a second: here only the originals' shapes are
        // read and the finished ones handed to the game. What draws them (Fitted, FitContain and what they use) can't call
        // Unity, not even a constructor or Mathf.

        /// <summary>An image's pixels (rows bottom to top) and its figure: what isn't transparent, and where the head is
        /// (centre of the top part).</summary>
        class Picture
        {
            public Color32[] px; public int w, h, x0, y0, x1, y1; public float hx;

            public Picture(Color32[] src, int sw, int sh)
            {
                px = src; w = sw; h = sh;
                x0 = sw; y0 = sh; x1 = -1; y1 = -1;
                for (int y = 0; y < sh; y++)
                    for (int x = 0; x < sw; x++)
                        if (src[y * sw + x].a > 16) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                if (x1 < 0) { x0 = 0; y0 = 0; x1 = sw - 1; y1 = sh - 1; }
                int band = Math.Max(1, (int)((y1 - y0 + 1) * 0.12f));
                double sx = 0; long n = 0;
                for (int y = y1; y > y1 - band && y >= 0; y--)                  // top rows (textures go bottom to top)
                    for (int x = x0; x <= x1; x++)
                        if (src[y * sw + x].a > 128) { sx += x; n++; }
                hx = n > 0 ? (float)(sx / n) : (x0 + x1) / 2f;
            }
        }

        /// <summary>One of the game's portraits: its visible part (w x h) and where that is in its whole frame.</summary>
        class Shape
        {
            public string name; public Color32[] px; public int w, h; public float fullW, fullH, offX, offY;
            public Task<Color32[]> under;                                    // results: the killer / target background
        }

        /// <summary>A finished portrait. sharp: how many of its pixels per pixel of the original.</summary>
        class Canvas { public Color32[] px; public int w, h; public float sharp; }

        static Color32[] _sil;                                                // the silhouette, 128 x 128

        static Shape ShapeOf(Sprite s)
        {
            var t = SpriteToTex(s);
            var r = s.rect; var off = s.textureRectOffset;
            var o = new Shape { name = s.name, px = Px.Get(t), w = t.width, h = t.height, fullW = r.width, fullH = r.height, offX = off.x, offY = off.y };
            UnityEngine.Object.Destroy(t);
            o.under = UnderFor(s, o.w, o.h);
            _sil ??= Px.Get(RosterUi.Silhouette());
            if (TileRed.IsMatch(o.name) || TileKiller.IsMatch(o.name)) LoadTileLabels();
            return o;
        }

        static Sprite ToSprite(Canvas c, Sprite orig, string kind, List<UnityEngine.Object> made)
        {
            if (c == null) return null;
            var r = orig.rect;
            var tex = Px.Make(c.w, c.h, c.px, kind + orig.name);
            var pivot = new Vector2(orig.pivot.x / Math.Max(1f, r.width), orig.pivot.y / Math.Max(1f, r.height));
            var s = Sprite.Create(tex, new Rect(0, 0, c.w, c.h), pivot, orig.pixelsPerUnit * c.sharp, 0, SpriteMeshType.FullRect);
            s.name = orig.name;
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            made.Add(s); made.Add(tex);
            return s;
        }

        static readonly Dictionary<string, Task<Picture>> _read = new();      // image (its path) -> its pixels

        /// <summary>An image, being read (null: there is none).</summary>
        static Task<Picture> ReadImage(string path)
        {
            if (path == null) return null;
            if (_read.TryGetValue(path, out var have)) return have;
            if (!File.Exists(path)) return null;
            if (TexDec.Reads(path))
                return _read[path] = Task.Run(() =>
                {
                    var px = TexDec.Pixels(File.ReadAllBytes(path), out int w, out int h);
                    if (TooBig(path, w, h)) px = Shrink(px, ref w, ref h);
                    return new Picture(px, w, h);
                });
            var t = LoadImage(path);                                          // (a JPG...: only the game can read it)
            if (t == null) return null;
            var got = Px.Get(t); int tw = t.width, th = t.height;
            return _read[path] = Task.Run(() => new Picture(got, tw, th));
        }

        /// <summary>A dialogue portrait, drawn or being drawn.</summary>
        class Pic { public Task<Canvas> task; public Sprite sprite; public bool whole; }
        static readonly List<Task> _drawing = new();

        /// <summary>wait: it is still being drawn (with now it's waited for here).</summary>
        static Sprite TalkPic(Dictionary<string, Pic> all, List<UnityEngine.Object> made, Sprite orig, string path, bool now, out bool wait)
        {
            wait = false;
            string key = orig.Pointer + "|" + path;
            try
            {
                if (!all.TryGetValue(key, out var p))
                {
                    all[key] = p = new Pic();
                    var shape = ShapeOf(orig);
                    var img = ReadImage(path);
                    p.whole = img != null;
                    p.task = Task.Run(async () => img != null ? FitContain(await img, shape) : Fitted(null, shape, 0));
                    _drawing.Add(p.task);
                }
                if (p.task == null) return p.sprite;
                if (!now && !p.task.IsCompleted) { wait = true; return null; }
                var t = p.task; p.task = null;
                return p.sprite = ToSprite(t.GetAwaiter().GetResult(), orig, p.whole ? "csr_talk_" : "csr_roster_", made);
            }
            catch (Exception ex) { Warn("talkfit" + path, "[Characters] dialogue: " + ex.Message); return null; }
        }

        /// <summary>Every frame: the portraits that are drawn go to the game, and the next ones start (one at a time for
        /// each character).</summary>
        static void SpriteJobs()
        {
            if (_drawing.Count > 0 && _drawing.TrueForAll(t => t.IsCompleted)) { _drawing.Clear(); _next = _nextTalk = 0f; _talkSeen = -1; }
            bool all = true;
            foreach (var sw in _swapped.Values)
            {
                if (sw.sprites) continue;
                all = false;
                if (sw.todo == null || sw.now != null && !sw.now.IsCompleted) continue;
                if (sw.now != null)
                {
                    try
                    {
                        var t = sw.now; sw.now = null;
                        var s = ToSprite(t.GetAwaiter().GetResult(), sw.from, "csr_roster_", sw.made);
                        if (s != null)
                        {
                            _ours.Add(s.Pointer);
                            sw.orig[sw.f] = sw.from;
                            SetSp(sw.d, sw.f, s);
                            sw.done++;
                        }
                    }
                    catch (Exception e) { Warn("fit" + sw.f, "[Characters] " + sw.f + ": " + e.Message); }
                }
                if (sw.todo.Count == 0)
                {
                    sw.sprites = true;
                    Plugin.L.LogInfo($"[Characters] {sw.key}: {sw.done} portrait(s) {(sw.img != null ? "with the image" : "with the silhouette")} of {sw.who}");
                    continue;
                }
                var (f, tint) = sw.todo.Dequeue();
                try
                {
                    var o = GetSp(sw.d, f);
                    if (o == null) continue;
                    if (_ours.Contains(o.Pointer)) { if (!GameSprite(sw.key, f, out o)) continue; }
                    else RememberGame(sw.key, f, o);
                    // the big pictures (busts, dialogue, full length) from the whole-body photo, framed like the
                    // game's; the small icons from the head-and-shoulders one
                    var full = f is "charaFinalReasoningKillerSprite" or "resultKillerSprite" ? sw.imgKiller : sw.imgFull;
                    bool big = o.rect.height >= 300f && full != null;
                    var neck = !big ? sw.neck : f == "resultKillerSprite" ? sw.neckKiller : f == "resultTargetSprite" ? sw.neckFull : null;
                    var img = ReadImage(big ? full : sw.img);
                    var shape = ShapeOf(o);
                    sw.f = f; sw.from = o;
                    sw.now = Task.Run(async () => Fitted(img != null ? await img : null, shape, tint, neck, f));
                }
                catch (Exception e) { Warn("fit" + f, "[Characters] " + f + ": " + e.Message); }
            }
            if (all) _read.Clear();                                           // (big: the ones needed again are read again)
        }

        static void RestoreSprites()
        {
            foreach (var sw in _swapped.Values)
            {
                try
                {
                    if (sw.d != null)
                    {
                        foreach (var kv in sw.orig) SetSp(sw.d, kv.Key, kv.Value);
                        if (sw.panel && sw.panelOrig != null) { sw.d.namePanelTexture = sw.panelOrig; RefreshNamePanels(sw.d, sw.panelOrig); }
                    }
                }
                catch { }
                foreach (var o in sw.made) if (o != null) UnityEngine.Object.Destroy(o);
            }
            _swapped.Clear();
            _read.Clear();
        }

        static void RememberGame(string key, string f, Sprite s)
        {
            Keep(s);
            if (!_gameSprites.TryGetValue(key, out var m)) _gameSprites[key] = m = new Dictionary<string, Sprite>();
            m[f] = s;
        }

        /// <summary>The game's own picture, swapped out for a new character's, is kept loaded. While swapped out nothing
        /// in the game uses it, and Unity unloads unused pictures when a match loads: putting it back afterwards then
        /// put back a deleted picture (a white portrait), and the name plate couldn't be put back at all.</summary>
        internal static void Keep(UnityEngine.Object o)
        {
            try
            {
                if ((object)o == null || o == null) return;
                o.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                var sp = o.TryCast<Sprite>();
                if (sp != null && sp.texture != null) sp.texture.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            }
            catch { }
        }

        static bool GameSprite(string key, string f, out Sprite s)
        {
            s = null;
            return _gameSprites.TryGetValue(key, out var m) && m.TryGetValue(f, out s) && s != null;
        }

        internal static Texture2D LoadImage(string path)
        {
            if (_images.TryGetValue(path, out var have) && have != null) return have;
            try
            {
                if (!File.Exists(path)) return null;
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "csr_roster_img", hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (!ImageConversion.LoadImage(t, File.ReadAllBytes(path), false)) { UnityEngine.Object.Destroy(t); return null; }
                int w = t.width, h = t.height;
                if (TooBig(path, w, h))
                {
                    var dst = Shrink(Px.Get(t), ref w, ref h);
                    UnityEngine.Object.Destroy(t);
                    t = Px.Make(w, h, dst, "csr_roster_img", true);
                }
                _images[path] = t;
                return t;
            }
            catch (Exception ex) { Warn("img" + path, "[Characters] " + path + ": " + ex.Message); return null; }
        }

        /// <summary>More isn't needed (the biggest portrait is 920), except in a whole-body photo, shown closer than it is.</summary>
        static bool TooBig(string path, int w, int h) => Math.Max(w, h) > 1024 && Path.GetFileName(path) is var n && !n.StartsWith("photo_") && !n.StartsWith("photofull_");

        static Color32[] Shrink(Color32[] src, ref int w, ref int h)
        {
            float k = 1024f / Math.Max(w, h);
            int nw = Math.Max(1, (int)(w * k)), nh = Math.Max(1, (int)(h * k));
            var dst = new Color32[nw * nh];
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nw; x++)
                    dst[y * nw + x] = Bilinear(src, w, h, (x + 0.5f) / k - 0.5f, (y + 0.5f) / k - 0.5f);
            w = nw; h = nh;
            return dst;
        }

        // ------------------------------------------------------------ background of the result photos
        // Result_SSKiller_* / Result_SSTarget_* are the character's figure over a background: a brownish grey gradient with
        // a pattern of dots (repeated every 6 pixels) and, on the right, the game's spider (killer) or a bullseye (target),
        // the same background but lighter. For a new character that background is made again with nobody: the gradient and
        // its dots from the first columns of the game's six photos (free in most of them), the drawing by its measurements.
        // Saved in csr_live/cache/back_<field>.png (only on this PC).
        const int Dots = 6;
        static readonly Dictionary<string, Task<Color32[]>> _under = new();

        /// <summary>That background, being read or made (null: not one of those photos).</summary>
        static Task<Color32[]> UnderFor(Sprite orig, int w, int h)
        {
            string n = orig.name ?? "";
            string field = n.StartsWith("Result_SSKiller_") ? "resultKillerSprite" : n.StartsWith("Result_SSTarget_") ? "resultTargetSprite" : null;
            if (field == null) return null;
            string key = field + "|" + w + "x" + h;
            if (_under.TryGetValue(key, out var have)) return have;
            Task<Color32[]> bg = null;
            string path = Path.Combine(LiveMods.LiveDir, "cache", "back_" + field + ".png");
            try
            {
                if (TexDec.Reads(path, w, h)) bg = Task.Run(() => TexDec.Pixels(File.ReadAllBytes(path), out _, out _));
                else
                {
                    var all = new List<Color32[]>();
                    foreach (var kv in FindPawnData())
                    {
                        Sprite sp = _swapped.TryGetValue(kv.Value.Pointer, out var sw) && sw.orig.TryGetValue(field, out var o) ? o : GetSp(kv.Value, field);
                        if (sp == null || !(sp.name ?? "").StartsWith("Result_SS")) continue;
                        var t = SpriteToTex(sp);
                        if (t.width == w && t.height == h) all.Add(Px.Get(t));
                        UnityEngine.Object.Destroy(t);
                    }
                    if (all.Count >= 4)
                    {
                        Plugin.L.LogInfo($"[Characters] {field} background made again ({all.Count} game pictures)");
                        bg = Task.Run(() =>
                        {
                            var px = CleanBackground(all, w, h, field == "resultTargetSprite" ? Bullseye : Spider);
                            try
                            {
                                Directory.CreateDirectory(Path.GetDirectoryName(path));
                                File.WriteAllBytes(path + ".part", TexDec.ToPng(px, w, h));
                                File.Move(path + ".part", path, true);
                            }
                            catch { }
                            return px;
                        });
                    }
                }
            }
            catch (Exception e) { Warn("under" + field, "[Characters] " + field + " background: " + e.Message); }
            return _under[key] = bg;
        }

        static Color32[] CleanBackground(List<Color32[]> all, int w, int h, Func<float, float, bool> drawing)
        {
            var bg = new Color32[w * h];
            var v = new byte[all.Count];
            byte Mid(Func<Color32, byte> of, int i)
            {
                for (int j = 0; j < v.Length; j++) v[j] = of(all[j][i]);
                Array.Sort(v);
                return v[v.Length / 2];
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (x < Dots) { bg[i] = Px.C(Mid(c => c.r, i), Mid(c => c.g, i), Mid(c => c.b, i), 255); continue; }
                    var g = bg[y * w + x % Dots];
                    int on = 0;                                              // (16 points per pixel: smooth edges)
                    for (int n = 0; n < 16; n++)
                        if (drawing((x + (n % 4 + 0.5f) / 4f) * 550f / w, (h - y - (n / 4 + 0.5f) / 4f) * 500f / h)) on++;
                    float k = 1f + 0.54f * on / 16f;
                    bg[i] = Px.C((byte)(g.r * k), (byte)(g.g * k), (byte)(g.b * k), 255);
                }
            return bg;
        }

        /// <summary>The spider of the killer's photo (550x500, from the top left).</summary>
        static bool Spider(float x, float y)
        {
            float u = Math.Abs(x - 437.5f), up = u + y, down = u - y;
            return u < 5f && y < 75f || u < 80f - Math.Abs(y - 144f) || y > 208f && u < 34f - Math.Abs(y - 241.5f)       // body
                || y < 64f && (u > 74f && down > 41.5f && down < 62.5f || u > 29.5f && down > -4.5f && down < 16.5f)     // front legs
                || y >= 64f && (y < 135f && up > 169.5f && up < 190.5f || y < 120f && up > 122.5f && up < 143.5f)
                || y > 144f && y < 196.8f && up < 299.5f && (y > 183f || up > 278.5f)                                    // back legs
                || y > 209f && y < 262.5f && down < -157.5f && (y < 222.7f || down > -179.5f);
        }

        /// <summary>The bullseye of the target's photo.</summary>
        static bool Bullseye(float x, float y)
        {
            float u = Math.Abs(x - 437.5f), v = Math.Abs(y - 128f), r = (float)Math.Sqrt(u * u + v * v);
            static bool Bar(float along, float across, float from, float to, float half)                    // with round ends
            {
                float d = along - FM.Clamp(along, from + half, to - half);
                return d * d + across * across < half * half;
            }
            return r > 121.8f && r < 143.8f && u > 30.5f && v > 30.5f
                || Bar(v, u, 51.5f, 155.5f, 11.5f) || Bar(u, v, 53.5f, 157.5f, 11.5f)
                || Bar(u, v, -23.5f, 23.5f, 5.5f) || Bar(v, u, -23.5f, 23.5f, 5.5f);
        }

        /// <summary>How dark the background's dots are, for the figure on it (they are over the whole photo).</summary>
        static float[] DotsOf(Color32[] bg, int w, int h)
        {
            var dots = new float[h * Dots];
            for (int y = 0; y < h; y++)
            {
                int y0 = FM.Clamp(y - Dots / 2, 0, h - Dots), sum = 0;
                for (int n = 0; n < Dots * Dots; n++) sum += bg[(y0 + n / Dots) * w + n % Dots].g;
                for (int x = 0; x < Dots; x++) dots[y * Dots + x] = bg[y * w + x].g * Dots * Dots / (float)Math.Max(1, sum);
            }
            return dots;
        }

        /// <summary>A portrait of the same size and shape as the original, with the image cropped to fill it (centred
        /// horizontally, leaning up, where the face usually is) and tinted if it is injured or in a coma. field: which
        /// of the character's pictures it is.</summary>
        static Canvas Fitted(Picture img, Shape orig, int tint, Vector2? neck = null, string field = null)
        {
            // the original's shape (its transparency): the new portrait doesn't go outside it
            var mask = orig.px;
            int w = orig.w, h = orig.h;
            if (w < 4 || h < 4 || w > 2048 || h > 2048) return null;
            Color32[] src = null; int sw = 0, sh = 0; float scale = 1, x0 = 0, y0 = 0;
            bool whole = false, ghost = false; float gScale = 1, gx0 = 0, gy0 = 0, mid = 0;
            if (img != null)
            {
                // the figure is framed (without the transparent area around it) from the top, centred across the
                // picture's whole frame (see below): in square or landscape portraits, from the head to mid-body; in a
                // taller one (the accusation's big picture), the whole figure
                src = img.px; sw = img.w; sh = img.h;
                var fg0 = img;
                float A = (float)w / h, bw = fg0.x1 - fg0.x0 + 1, bh = fg0.y1 - fg0.y0 + 1;
                float winW = bw, winH = bw / A;
                if (winH > bh) { winH = bh; winW = winH * A; }
                whole = A < 0.8f && bh > bw * 1.15f;                          // a taller picture: the whole figure
                if (whole) { winH = bh; winW = winH * A; }
                else if (A >= 0.8f && bh > bw * 1.15f && winH > bh * 0.62f) { winH = bh * 0.62f; winW = winH * A; }
                float above = whole ? 0.04f : 0.12f;                          // room above the head
                float? cx = null;
                if (field is "resultKillerSprite" or "resultTargetSprite" && (neck != null || bh > bw * 2f))
                {
                    // the results' pictures: a third of their height down to the neck, so the body shows to the thighs
                    // (without knowing where the neck is, the upper half of a whole body)
                    winH = neck is Vector2 at ? FM.Clamp((fg0.y1 + 1 - at.y) * 3f, bh * 0.35f, bh * 0.8f) : bh * 0.5f;
                    winW = winH * A;
                    above = 0.01f;
                    cx = neck?.x;
                }
                float top = fg0.y1 + 1 + winH * above;
                y0 = top - winH;
                scale = w / winW;
                mid = orig.fullW / 2f - FM.Clamp(orig.offX, 0f, Math.Max(0f, orig.fullW - w));
                x0 = (cx ?? (fg0.x0 + fg0.x1 + 1) / 2f) - mid / scale;
                ghost = whole && field != "charaIntroLookIcon";               // (the introduction has its own: its face picture)
                if (ghost)
                {
                    // behind it, like the game's: a large faint copy, from the head down, to its right
                    gScale = scale * 1.7f;
                    float gH = h / gScale;
                    gy0 = fg0.y1 + 1 + gH * 0.03f - gH;
                    gx0 = (fg0.x0 + fg0.x1 + 1) / 2f - (mid + orig.fullW * 0.2f) / gScale;
                }
            }
            var sil = _sil;
            int opaque = 0;
            for (int i = 0; i < mask.Length; i += 3) if (mask[i].a > 128) opaque++;
            bool cutout = opaque < mask.Length / 3 * 0.72f;                // the portrait is a character's cropped figure
            // an image that is itself a cut-out figure (the photos taken from a model, or a picture with a transparent
            // background) keeps its own outline there (cut to the original character's, it became a blob of colour),
            // within the original's outer outline (its convex hull), with the original's fade (Fade): the frame behind
            // it stays clear
            bool ownShape = false;
            if (src != null && cutout)
            {
                int clear = 0;
                for (int i = 0; i < src.Length; i += 3) if (src[i].a < 16) clear++;
                ownShape = clear > src.Length / 3 / 5;
            }
            // the accusation tiles, the off-screen icons and the action icons: drawn to the game's measurements
            var drawn = src != null ? DrawnTile(orig.name, mask, w, h, img, tint, neck) : null;
            // a whole figure (the accusation's big picture) in a frame larger than the original's picture (which only
            // keeps the part its character fills, a different part in each seat): drawn over the whole frame, so a
            // figure wider than the original's isn't cut at its edge; it fades out at the bottom like the original
            float[] rowFade = null;
            if (whole && drawn == null && (orig.fullW > w + 1 || orig.fullH > h + 1))
            {
                int frameW = Math.Max(w, (int)orig.fullW), frameH = Math.Max(h, (int)orig.fullH);
                int ox = FM.Clamp((int)orig.offX, 0, frameW - w), oy = FM.Clamp((int)orig.offY, 0, frameH - h);
                var rowMax = new int[h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) rowMax[y] = Math.Max(rowMax[y], mask[y * w + x].a);
                int partial = 0;
                for (int y = 0; y < h && rowMax[y] < 250; y++) if (rowMax[y] > 10) partial++;
                float bottom = partial > h * 0.05f ? FM.Clamp(partial * 3f, h * 0.05f, h * 0.3f) : 0f;
                rowFade = new float[frameH];
                for (int y = 0; y < frameH; y++) rowFade[y] = bottom > 0f ? FM.SmoothStep(0f, 1f, (y - oy) / bottom) : (y >= oy ? 1f : 0f);
                var full = new Color32[frameW * frameH];
                for (int y = 0; y < h; y++) Array.Copy(mask, y * w, full, (y + oy) * frameW + ox, w);
                mask = full;
                x0 -= ox / scale; y0 -= oy / scale; gx0 -= ox / gScale; gy0 -= oy / gScale;
                w = frameW; h = frameH;
            }
            var hull = ownShape && drawn == null && rowFade == null ? Hull(mask, w, h) : null;
            float[] hullL = null, hullR = null;
            float[] fade = null;
            Color32? tileBg = null;
            if (hull != null)
            {
                HullRows(hull, h, out hullL, out hullR);
                tileBg = TileBackground(mask, w, h, hullL, hullR);
                if (tileBg == null)
                {
                    // a figure: within everything the original shows (its faint parts too, like the faded copy beside
                    // the accusation's big picture), not just its solid part
                    var wide = Hull(mask, w, h, 16);
                    if (wide != null) HullRows(wide, h, out hullL, out hullR);
                    fade = Fade(mask, w, h);                                  // (a tile's soft frame isn't a fade)
                }
            }
            int sn = 128;
            float sSize = h * 0.86f, sLeft = (w - sSize) / 2f;
            var bg = Px.C(34, 36, 46, 255);
            var fg = Px.C(122, 128, 150, 255);
            var under = img != null ? orig.under?.Result : null;             // results: the killer / target background
            var dots = under != null ? DotsOf(under, w, h) : null;
            var dst = drawn ?? new Color32[w * h];
            for (int y = 0; drawn == null && y < h; y++)
            {
                float sy = y0 + (y + 0.5f) / scale - 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float edge = hull != null ? Math.Min(x + 0.5f - hullL[y], hullR[y] - x - 0.5f) : 0f;
                    bool frame = tileBg != null && edge < TileFrame(w, h);    // a tile's own frame, kept as it is
                    byte m = frame ? mask[y * w + x].a
                        : rowFade != null ? (byte)(255f * rowFade[y])
                        : hull != null && tileBg != null ? (byte)(FM.Clamp01(edge + 0.5f) * 255f)
                        : hull != null
                        ? (byte)(FM.Clamp01(Math.Min(x + 0.5f - hullL[y], hullR[y] - x - 0.5f) + 0.5f) * (fade != null ? fade[y * w + x] : 255f))
                        : mask[y * w + x].a;
                    if (m == 0) { dst[y * w + x] = Px.C(0, 0, 0, 0); continue; }
                    Color32 c;
                    if (src != null)
                    {
                        float sx = x0 + (x + 0.5f) / scale - 0.5f;
                        c = sx < -0.5f || sx > sw - 0.5f || sy < -0.5f || sy > sh - 0.5f ? Px.C(0, 0, 0, 0) : Sample(src, sw, sh, sx, sy, 1f / scale);
                        if (ghost)
                        {
                            float gx = gx0 + (x + 0.5f) / gScale - 0.5f, gy = gy0 + (y + 0.5f) / gScale - 0.5f;
                            if (gx >= -0.5f && gx <= sw - 0.5f && gy >= -0.5f && gy <= sh - 0.5f)
                            {
                                var g = Sample(src, sw, sh, gx, gy, 1f / gScale);
                                g.a = (byte)(g.a * 0.3f);
                                c = Over(c, g);
                            }
                        }
                        if (frame) { c = mask[y * w + x]; c.a = 255; }
                        else if (tileBg is Color32 t)                           // a framed tile: the figure on its background
                        {
                            float fa = c.a / 255f, ba = t.a / 255f * (1 - fa), oa = fa + ba;
                            c = oa <= 0f ? Px.C(0, 0, 0, 0)
                                : Px.C((byte)((c.r * fa + t.r * ba) / oa), (byte)((c.g * fa + t.g * ba) / oa), (byte)((c.b * fa + t.b * ba) / oa), (byte)(oa * 255f));
                        }
                    }
                    else if (cutout) c = bg;                                  // a character's silhouette, in dark
                    else
                    {
                        float u = (x - sLeft) / sSize * sn, v = y / sSize * sn;
                        float a = u >= 0 && v >= 0 && u < sn && v < sn ? Bilinear(sil, sn, sn, u, v).a / 255f : 0f;
                        c = Px.C((byte)(bg.r + (fg.r - bg.r) * a), (byte)(bg.g + (fg.g - bg.g) * a), (byte)(bg.b + (fg.b - bg.b) * a), 255);
                    }
                    if (under != null)
                    {
                        var u = under[y * w + x];
                        float ia = c.a / 255f;
                        // an old photo's brownish grey, like the game's
                        float l = 10f + 195f * (float)Math.Pow(Lum(c) / 255f, 0.85);
                        l *= 1f + (dots[y * Dots + x % Dots] - 1f) * FM.Clamp01((215f - l) / 100f);      // (hardly any on white)
                        c = Px.C((byte)(l * 1.04f), (byte)l, (byte)(l * 0.945f), c.a);
                        c = Px.C((byte)(c.r * ia + u.r * (1 - ia)), (byte)(c.g * ia + u.g * (1 - ia)), (byte)(c.b * ia + u.b * (1 - ia)), 255);
                    }
                    if (!frame) c = Wash(c, tint, h - 1 - y, h);              // (the original is already tinted)
                    if (field == "charaIntroFaceIcon") { byte l = (byte)Lum(c); c = Px.C(l, l, l, c.a); }   // black and white, like the game's
                    c.a = (byte)(c.a * m / 255);
                    dst[y * w + x] = c;
                }
            }
            // the original's picture is only its visible part of a larger frame (the accusation's big picture: 753x1015
            // in 1024x1024): the new one fills the same frame, at the same place, or the game stretches it over it
            int fw = Math.Max(w, (int)orig.fullW), fh = Math.Max(h, (int)orig.fullH);
            if (fw != w || fh != h)
            {
                int ox = FM.Clamp((int)orig.offX, 0, fw - w), oy = FM.Clamp((int)orig.offY, 0, fh - h);
                var full = new Color32[fw * fh];
                var ownFull = new Color32[fw * fh];
                for (int y = 0; y < h; y++)
                {
                    Array.Copy(dst, y * w, full, (y + oy) * fw + ox, w);
                    Array.Copy(mask, y * w, ownFull, (y + oy) * fw + ox, w);
                }
                dst = full; mask = ownFull; w = fw; h = fh;
            }
            if (img != null && BustSprite.IsMatch(orig.name))
            {
                // the letter from the seat's normal bust, made first (on Freeman's coma one the game washed it purple)
                string seat = orig.name.Substring(0, orig.name.Length - 2);
                if (orig.name.EndsWith("_1")) _bustLetter[seat] = mask;
                else if (_bustLetter.TryGetValue(seat, out var normal) && normal.Length == mask.Length) mask = normal;
                Badge(dst, mask, w, h);
            }
            return new Canvas { px = dst, w = w, h = h, sharp = w / Math.Max(1f, orig.fullW) };
        }

        /// <summary>The picture at (x, y), averaged over the step (source pixels per pixel) when it is shrunk a lot: a
        /// single sample of a big photo made a small icon ragged.</summary>
        internal static Color32 Sample(Color32[] px, int w, int h, float x, float y, float step)
        {
            if (step <= 1.5f) return Bilinear(px, w, h, x, y);
            int n = Math.Min(6, (int)Math.Ceiling(step));
            float r = 0, g = 0, b = 0, a = 0;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    var c = Bilinear(px, w, h, x + ((i + 0.5f) / n - 0.5f) * step, y + ((j + 0.5f) / n - 0.5f) * step);
                    float ca = c.a / 255f;
                    r += c.r * ca; g += c.g * ca; b += c.b * ca; a += ca;
                }
            if (a <= 0f) return Px.C(0, 0, 0, 0);
            return Px.C((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / (n * n) * 255f));
        }

        internal static Color32 Bilinear(Color32[] px, int w, int h, float x, float y)
        {
            if (x < 0) x = 0; else if (x > w - 1) x = w - 1;
            if (y < 0) y = 0; else if (y > h - 1) y = h - 1;
            int x0 = (int)x, y0 = (int)y, x1 = x0 + 1 < w ? x0 + 1 : x0, y1 = y0 + 1 < h ? y0 + 1 : y0;
            float fx = x - x0, fy = y - y0;
            float w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
            Color32 a = px[y0 * w + x0], b = px[y0 * w + x1], c = px[y1 * w + x0], d = px[y1 * w + x1];
            return Px.C((byte)(a.r * w00 + b.r * w10 + c.r * w01 + d.r * w11 + 0.5f), (byte)(a.g * w00 + b.g * w10 + c.g * w01 + d.g * w11 + 0.5f),
                        (byte)(a.b * w00 + b.b * w10 + c.b * w01 + d.b * w11 + 0.5f), (byte)(a.a * w00 + b.a * w10 + c.a * w01 + d.a * w11 + 0.5f));
        }

        /// <summary>The convex hull of a picture's visible part (alpha > min).</summary>
        static List<Vector2> Hull(Color32[] px, int w, int h, int min = 128)
        {
            var pts = new List<Vector2>();
            for (int y = 0; y < h; y++)
            {
                int lo = -1, hi = -1;
                for (int x = 0; x < w; x++) if (px[y * w + x].a > min) { if (lo < 0) lo = x; hi = x; }
                if (lo < 0) continue;
                foreach (int x in new[] { lo, hi + 1 }) { pts.Add(new Vector2 { x = x, y = y }); pts.Add(new Vector2 { x = x, y = y + 1 }); }
            }
            pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            var lower = new List<Vector2>(); var upper = new List<Vector2>();
            foreach (var p in pts)
            {
                while (lower.Count >= 2 && Cross(lower[^2], lower[^1], p) <= 0) lower.RemoveAt(lower.Count - 1);
                lower.Add(p);
            }
            for (int i = pts.Count - 1; i >= 0; i--)
            {
                var p = pts[i];
                while (upper.Count >= 2 && Cross(upper[^2], upper[^1], p) <= 0) upper.RemoveAt(upper.Count - 1);
                upper.Add(p);
            }
            if (lower.Count < 2) return null;
            lower.RemoveAt(lower.Count - 1); upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);
            return lower.Count >= 3 ? lower : null;
        }

        /// <summary>The original's fade, without its outline: where it fades out at its bottom, left or right edge,
        /// a smooth fade there, three times as long as its own (5-30% of the picture: busts from about the chest).</summary>
        static float[] Fade(Color32[] mask, int w, int h)
        {
            var rowMax = new int[h]; var colMax = new int[w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int a = mask[y * w + x].a;
                    if (a > rowMax[y]) rowMax[y] = a;
                    if (a > colMax[x]) colMax[x] = a;
                }
            // a fade: going in from that edge, a run of lines only partly opaque (over 5% of the size) before a solid
            // one; 0 if none
            static float FadeLength(int[] max, int from, int step)
            {
                int partial = 0;
                for (int i = from; i >= 0 && i < max.Length; i += step)
                {
                    if (max[i] >= 250) break;
                    if (max[i] > 10) partial++;
                }
                return partial > max.Length * 0.05f ? FM.Clamp(partial * 3f, max.Length * 0.05f, max.Length * 0.3f) : 0f;
            }
            float bottom = FadeLength(rowMax, 0, 1), left = FadeLength(colMax, 0, 1), right = FadeLength(colMax, w - 1, -1);
            var f = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = 255f;
                    if (bottom > 0) v *= FM.SmoothStep(0f, 1f, y / bottom);
                    if (left > 0) v *= FM.SmoothStep(0f, 1f, x / left);
                    if (right > 0) v *= FM.SmoothStep(0f, 1f, (w - 1 - x) / right);
                    f[y * w + x] = v;
                }
            return f;
        }

        static float TileFrame(int w, int h) => Math.Max(w, h) * 0.06f;

        static Color32 Over(Color32 f, Color32 b)
        {
            float fa = f.a / 255f, ba = b.a / 255f * (1 - fa), oa = fa + ba;
            return oa <= 0f ? Px.C(0, 0, 0, 0)
                : Px.C((byte)((f.r * fa + b.r * ba) / oa), (byte)((f.g * fa + b.g * ba) / oa), (byte)((f.b * fa + b.b * ba) / oa), (byte)(oa * 255f));
        }

        static bool White(Color32 c) => c.a > 128 && c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 185 && Math.Max(c.r, Math.Max(c.g, c.b)) - Math.Min(c.r, Math.Min(c.g, c.b)) < 40;
        static float Lum(Color32 c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

        // ------------------------------------------------------------ drawn tiles
        // The game has no empty accusation tile, off-screen icon or action icon (each has its character painted in), so
        // for a new character they are drawn here, in layers, to measurements taken from the game's own (in its pixels:
        // 512, 117 and 128 across): background, the figure, then the frame over it. Only the seat's letter and the
        // killer's spider are copied, from the picture being replaced; the accusation tile's labels (the same on every
        // tile, often partly behind its character) are built in (plugin/tile_labels.png).
        static readonly Regex TileRed = new(@"^final_chara_pawn0[1-6]$");
        static readonly Regex TileKiller = new(@"^final_chara_pawn0[1-6]_killer$");
        static readonly Regex TileOff = new(@"^InGameOutsideIconChara[A-F](Defo|Condition1|Condition2)$");
        static readonly Regex TileAct = new(@"^action_chara_pawn0[1-6]_[1-3]$");
        static readonly float Sqrt2 = (float)Math.Sqrt(2);

        // ------------------------------------------------------------ the hover bust's letter badge
        // The hover bust (bs_chara_pawn0N_1/2/3, also the picture of the "X is performing an action" notification)
        // has the seat's letter in a thin white diamond at its bottom left, with a soft dark shadow. For a new
        // character it is added: the diamond and the shadow drawn to the game's measurements (in a 380 frame), the
        // letter copied from the seat's own bust.
        static readonly Regex BustSprite = new(@"^bs_chara_pawn0[1-6]_[1-3]$");
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Color32[]> _bustLetter = new();  // "bs_chara_pawn0N" -> the game's normal bust

        static void Badge(Color32[] dst, Color32[] own, int w, int h)
        {
            float q = w / 380f, cx = 106.5f * q, cy = 300f * q, half = 58f * q;
            // the letter: the biggest white shape inside the diamond (rows top-down here; the buffers are bottom-up)
            int I(int x, int yt) => (h - 1 - yt) * w + x;
            int x0 = Math.Max(0, (int)(cx - half)), x1 = Math.Min(w - 1, (int)(cx + half));
            int y0 = Math.Max(0, (int)(cy - half)), y1 = Math.Min(h - 1, (int)(cy + half));
            bool In(int x, int yt) => Math.Abs(x + 0.5f - cx) + Math.Abs(yt + 0.5f - cy) < half - 8f * q;
            var seen = new bool[w * h];
            List<int> best = new();
            for (int yt = y0; yt <= y1; yt++)
                for (int x = x0; x <= x1; x++)
                {
                    if (seen[I(x, yt)] || !In(x, yt) || !White(own[I(x, yt)])) continue;
                    var comp = new List<int>(); var st = new Stack<(int, int)>();
                    seen[I(x, yt)] = true; st.Push((x, yt));
                    while (st.Count > 0)
                    {
                        var (px, py) = st.Pop(); comp.Add(I(px, py));
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = px + dx, ny = py + dy;
                                if (nx < x0 || nx > x1 || ny < y0 || ny > y1 || !In(nx, ny)) continue;
                                int ni = I(nx, ny);
                                if (!seen[ni] && White(own[ni])) { seen[ni] = true; st.Push((nx, ny)); }
                            }
                    }
                    if (comp.Count > best.Count) best = comp;
                }
            if (best.Count == 0) return;
            var letter = new bool[w * h];
            foreach (var i in best) letter[i] = true;
            var copy = new bool[w * h];                                       // the letter and its soft edge
            foreach (var i in best)
            {
                int bx = i % w, by = i / w;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = bx + dx, ny = by + dy;
                        if (nx >= 0 && ny >= 0 && nx < w && ny < h) copy[ny * w + nx] = true;
                    }
            }
            // the diamond's line, and the shadow: the line and the letter, blurred
            var line = new float[w * h];
            var sh = new float[w * h];
            for (int yt = 0; yt < h; yt++)
                for (int x = 0; x < w; x++)
                {
                    int i = I(x, yt);
                    float perp = (Math.Abs(x + 0.5f - cx) + Math.Abs(yt + 0.5f - cy) - half) / Sqrt2;
                    line[i] = FM.Clamp01(0.75f * q + 0.5f - Math.Abs(perp));
                    sh[i] = letter[i] ? 0.8f : line[i];
                }
            sh = Blur(sh, w, h, 6.5f * q);
            float peak = Math.Max(0.001f, sh[I((int)(cx - half) + 1, (int)cy)]);
            for (int i = 0; i < dst.Length; i++)
            {
                var c = dst[i];
                float a = Math.Min(255f, sh[i] / peak * 80f);
                if (a > 1f) c = Over(Px.C(33, 69, 62, (byte)a), c);
                if (line[i] > 0f) c = Over(Px.C(240, 245, 243, (byte)(170 * line[i])), c);
                if (copy[i]) c = Over(own[i], c);
                dst[i] = c;
            }
        }

        static Color32[] _labels;                                             // 512 x 512, bottom-up

        static void LoadTileLabels()
        {
            if (_labels != null) return;
            var sp = RoomInfo.DllSprite("TileLabels.png");
            if (sp == null) { _labels = new Color32[512 * 512]; return; }
            _labels = Px.Get(sp.texture);
            UnityEngine.Object.Destroy(sp.texture); UnityEngine.Object.Destroy(sp);
        }

        /// <summary>One of those pictures for a new character (top-down rows, like the measurements), or null if
        /// that name is none of them.</summary>
        static Color32[] DrawnTile(string name, Color32[] own, int w, int h, Picture fig, int tint, Vector2? neck)
        {
            // 1: the accusation tile, 4: its killer version (on the results), 2: the off-screen icon, 3: the action icon
            int kind = TileRed.IsMatch(name) ? 1 : TileKiller.IsMatch(name) ? 4 : TileOff.IsMatch(name) ? 2 : TileAct.IsMatch(name) ? 3 : 0;
            if (kind == 0 || w < 16 || Math.Abs(w - h) > 2) return null;
            bool killer = kind == 4;
            if (killer) kind = 1;
            float q = w / (kind == 1 ? 512f : kind == 2 ? 117f : 128f);
            var dst = new Color32[w * h];
            // the figure: centred, its body this wide, the top of its head this far down
            float wf = kind == 1 ? 0.5f : kind == 2 ? 0.62f : 0.8f, top = kind == 1 ? 0.17f * h : kind == 2 ? 0.14f * h : 11f * q;
            float k = w * wf / (fig.x1 - fig.x0 + 1), fcx = (fig.x0 + fig.x1 + 1) / 2f;
            // the icons show the face, down to the neck, like the game's (without knowing where the neck is, the body)
            if (kind != 1 && neck is Vector2 nk && fig.y1 - nk.y > (fig.y1 - fig.y0) * 0.1f && nk.x > fig.x0 && nk.x < fig.x1)
            {
                k = Math.Max(k, (h * (kind == 2 ? 0.67f : 0.8f) - top) / (fig.y1 + 1 - nk.y));
                fcx = nk.x;
            }
            Color32 Figure(int x, int yt)
            {
                float sx = fcx + (x + 0.5f - w / 2f) / k - 0.5f, sy = fig.y1 + 1 - (yt + 0.5f - top) / k - 0.5f;
                if (sx < -0.5f || sx > fig.w - 0.5f || sy < -0.5f || sy > fig.h - 0.5f) return Px.C(0, 0, 0, 0);
                return Wash(Sample(fig.px, fig.w, fig.h, sx, sy, 1f / k), tint, yt, h);
            }
            Color32 Own(int x, int yt) => own[(h - 1 - yt) * w + x];
            void Put(int x, int yt, Color32 c) => dst[(h - 1 - yt) * w + x] = c;

            if (kind == 3)
            {
                // the action icon: a square with two corners cut, see-through dark green, a soft shadow around it
                var poly = new[] { (59f, 13f), (113.5f, 13f), (113.5f, 88f), (88.5f, 114.5f), (13f, 114.5f), (13f, 59f) };
                for (int i = 0; i < poly.Length; i++) poly[i] = (poly[i].Item1 * q, poly[i].Item2 * q);
                var cov = new float[w * h];
                for (int yt = 0; yt < h; yt++)
                    for (int x = 0; x < w; x++)
                    {
                        int n = 0;
                        for (int sy = 0; sy < 4; sy++)
                            for (int sx = 0; sx < 4; sx++) if (InPoly(poly, x + (sx + 0.5f) / 4f, yt + (sy + 0.5f) / 4f)) n++;
                        cov[yt * w + x] = n / 16f;
                    }
                var shadow = Blur(cov, w, h, 9f * q);
                float sk = 102f / 255f / Math.Max(0.01f, shadow[(int)(64 * q) * w + (int)(12 * q)]);
                var letter = SeatLetter(own, w, h, (int)(8 * q), (int)(52 * q), (int)(76 * q), (int)(118 * q));
                for (int yt = 0; yt < h; yt++)
                    for (int x = 0; x < w; x++)
                    {
                        float cv = cov[yt * w + x];
                        var c = Px.C(0, 0, 0, (byte)(Math.Min(1f, shadow[yt * w + x] * sk) * (1 - cv) * 255f));
                        c = Over(Px.C(21, 40, 38, (byte)(177 * cv)), c);
                        // the head may reach a little over the top edge, like the game's characters' hair
                        float over = yt < 13 * q && x >= 59 * q && x <= 113 * q ? FM.Clamp01((yt - 8 * q) / (4 * q)) : 0f;
                        var f = Figure(x, yt);
                        f.a = (byte)(f.a * Math.Max(cv, over));
                        c = Over(f, c);
                        if (letter[(h - 1 - yt) * w + x]) c = Over(Own(x, yt), c);
                        Put(x, yt, c);
                    }
                return dst;
            }

            // the diamonds: their size, the frame line (where, how wide), its glow
            float c0 = w / 2f, a = kind == 1 ? 233f * q / Sqrt2 : (58.5f - 10f) * q / Sqrt2;
            float lc = (kind == 1 ? 1.1f : 0.95f) * q, hw = (kind == 1 ? 1.1f : 1f) * q;
            var inside = new float[w * h];                                    // how far inside the diamond (< 0: outside)
            var line = new float[w * h];
            for (int yt = 0; yt < h; yt++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - c0, dy = yt + 0.5f - c0, u = (dx + dy) / Sqrt2, v = (dx - dy) / Sqrt2;
                    float o = FM.Sqrt(FM.Pow(Math.Max(Math.Abs(u) - a, 0f), 2) + FM.Pow(Math.Max(Math.Abs(v) - a, 0f), 2));
                    float i = o > 0f ? -o : a - Math.Max(Math.Abs(u), Math.Abs(v));
                    inside[yt * w + x] = i;
                    line[yt * w + x] = FM.Clamp01(hw + 0.5f - Math.Abs(i - lc));
                }
            var glow = Blur(line, w, h, (kind == 1 ? 13f : 3f) * q);           // the glow: the line, blurred (round at the corners)
            float gk = kind == 1 ? 6f : 1f;

            // the accusation tile's inner lines (one, and the same turned round) and labels
            var lines = kind == 1 ? new[] { (220.5f, 58.5f), (357f, 195f), (377f, 195f), (463f, 281.5f) } : null;
            if (lines != null) for (int i = 0; i < lines.Length; i++) lines[i] = (lines[i].Item1 * q, lines[i].Item2 * q);
            float LineDist(float px, float py)
            {
                float best = float.MaxValue;
                for (int turn = 0; turn < 2; turn++)
                    for (int i = 0; i + 1 < lines.Length; i++)
                    {
                        var (ax, ay) = lines[i]; var (bx, by) = lines[i + 1];
                        if (turn == 1) { ax = w - ax; ay = h - ay; bx = w - bx; by = h - by; }
                        float ex = bx - ax, ey = by - ay, t = FM.Clamp01(((px - ax) * ex + (py - ay) * ey) / (ex * ex + ey * ey));
                        float ddx = px - (ax + ex * t), ddy = py - (ay + ey * t);
                        best = Math.Min(best, ddx * ddx + ddy * ddy);
                    }
                return FM.Sqrt(best);
            }
            // the labels: built in, in the tile's colour (fainter on the killer's)
            var labels = kind == 1 ? _labels : null;
            float Label(int x, int yt)
            {
                int lx = Math.Min(511, (int)(x / q)), ly = Math.Min(511, (int)(yt / q));
                return labels[(511 - ly) * 512 + lx].a / 255f * (killer ? 0.55f : 1f);
            }
            // the killer's own lines: along each top edge, just inside the frame, with a tick at each end (from the
            // frame at the top, down to the frame at the sides); the game's are not quite mirror images
            var inset = killer ? new[] { new[] { (53f, 288f), (53f, 236.3f), (209f, 80.3f), (209f, 70f) }, new[] { (460f, 288f), (460f, 237.3f), (304f, 81.3f), (304f, 70f) } } : null;
            float InsetDist(float px, float py)
            {
                float best = float.MaxValue;
                foreach (var pl in inset)
                    for (int i = 0; i + 1 < pl.Length; i++)
                    {
                        float ax = pl[i].Item1 * q, ay = pl[i].Item2 * q, bx = pl[i + 1].Item1 * q, by = pl[i + 1].Item2 * q;
                        float ex = bx - ax, ey = by - ay, t = FM.Clamp01(((px - ax) * ex + (py - ay) * ey) / (ex * ex + ey * ey));
                        float ddx = px - (ax + ex * t), ddy = py - (ay + ey * t);
                        best = Math.Min(best, ddx * ddx + ddy * ddy);
                    }
                return FM.Sqrt(best);
            }
            // the killer's spider, from its own tile: the white shape at the top corner
            bool[] spider = null;
            if (killer)
            {
                var white = new bool[w * h];
                for (int yt = (int)(28 * q); yt < 128 * q && yt < h; yt++)
                    for (int x = (int)(196 * q); x < 316 * q && x < w; x++)
                    {
                        var c = Own(x, yt);
                        white[yt * w + x] = c.g > 180 && c.b > 170;
                    }
                spider = new bool[w * h];
                for (int yt = 1; yt < h - 1; yt++)
                    for (int x = 1; x < w - 1; x++)
                        for (int d = 0; d < 9 && !spider[yt * w + x]; d++) spider[yt * w + x] = white[(yt + d / 3 - 1) * w + x + d % 3 - 1];
            }

            for (int yt = 0; yt < h; yt++)
                for (int x = 0; x < w; x++)
                {
                    int ii = yt * w + x;
                    float i = inside[ii];
                    var b = Px.C(0, 0, 0, 0);
                    if (i > lc)
                    {
                        if (kind == 1)
                        {
                            b = killer ? Px.C(189, 56, 49, 232) : Px.C(99, 17, 16, 168);
                            float lcv = FM.Clamp01(1.375f - LineDist(x + 0.5f, yt + 0.5f));
                            if (lcv > 0f) b = Over(killer ? Px.C(222, 89, 82, (byte)(242 * lcv)) : Px.C(156, 60, 57, (byte)(206 * lcv)), b);
                            float lab = Label(x, yt);
                            if (lab > 0f) b = Over(killer ? Px.C(239, 134, 123, (byte)(255 * lab)) : Px.C(173, 93, 90, (byte)(255 * lab)), b);
                        }
                        else
                        {
                            float t = FM.Clamp01((i - 1.8f * q) / (6f * q));
                            b = Px.C(0, (byte)(36 - 30 * t), (byte)(33 - 25 * t), (byte)(212 - 6 * t));
                        }
                    }
                    // the figure: inside the frame line; on the accusation tile, below the middle it goes past the
                    // frame, and it fades out towards the bottom
                    float fk = FM.Clamp01(i - lc - hw + 0.5f);
                    if (kind == 1)
                    {
                        fk += (1 - fk) * FM.Clamp01((yt - h * 0.45f) / (h * 0.1f));
                        fk *= FM.Pow(FM.Clamp01((h * 0.92f - yt) / (h * 0.35f)), 1.5f);
                    }
                    var f = Figure(x, yt);
                    f.a = (byte)(f.a * fk);
                    var c = Over(f, b);
                    // the frame: the glow outside, the line (light near the corners of the accusation tile)
                    var fr = i < lc ? (kind == 1 ? Px.C(186, 16, 16, (byte)Math.Min(255f, glow[ii] * 255f * gk)) : Px.C(0, 109, 107, (byte)Math.Min(255f, glow[ii] * 255f * gk))) : Px.C(0, 0, 0, 0);
                    if (line[ii] > 0f)
                    {
                        Color32 lcol;
                        if (kind == 1)
                        {
                            float dx = x + 0.5f - c0, dy = yt + 0.5f - c0;
                            float corner = a - Math.Min(Math.Abs((dx + dy) / Sqrt2), Math.Abs((dx - dy) / Sqrt2));
                            float t = FM.Clamp01((corner - 30f * q) / 2f);
                            lcol = Px.C((byte)(250 - 44 * t), (byte)(172 - 103 * t), (byte)(150 - 101 * t), (byte)(235 * line[ii]));
                        }
                        else lcol = Px.C(242, 248, 248, (byte)(225 * line[ii]));
                        fr = Over(lcol, fr);
                    }
                    c = Over(fr, c);
                    if (killer)
                    {
                        // the killer's: a bright red wash from the top corner (over the figure and the frame line), its
                        // lines and spider over that, and at the top a thin line at the very edge, light from the tip
                        // down the right side
                        float yp = yt / q, xp = x / q, side = Math.Min(xp, 511 - xp);
                        float ov = FM.Clamp01(i / q + 0.5f);
                        if (ov > 0f)
                        {
                            float wsh = FM.Pow(1 - FM.Clamp01((yp - 85f) / 115f), 1.6f);
                            c = Over(Px.C(255, 28, 16, (byte)(255 * ov * wsh)), c);
                            float icv = FM.Clamp01(1.5f - InsetDist(x + 0.5f, yt + 0.5f) / q);
                            if (icv > 0f)
                            {
                                float sv = 0.35f + 0.65f * FM.Clamp01((side - 55f) / 60f);
                                if (side < 56f && yp > 238f) sv = 0.28f - 0.18f * FM.Clamp01((yp - 238f) / 44f);
                                c = Over(Px.C(255, 180, 160, (byte)(255 * sv * icv)), c);
                            }
                            if (spider[ii]) c = Own(x, yt);
                        }
                        float tcv = FM.Clamp01(0.4f + 0.5f - Math.Abs(i / q + 0.4f));
                        if (tcv > 0f && xp >= 209f && xp <= 304f && yp < 90f)
                            c = Over(xp >= 256f && xp <= 278f ? Px.C(250, 160, 135, (byte)(240 * tcv)) : Px.C(231, 66, 49, (byte)(240 * tcv)), c);
                    }
                    Put(x, yt, c);
                }
            return dst;
        }

        static bool InPoly((float x, float y)[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }

        /// <summary>A Gaussian-like blur (three box blurs each way, each a running sum).</summary>
        internal static float[] Blur(float[] a, int w, int h, float sigma)
        {
            int r = Math.Max(1, (int)Math.Round((Math.Sqrt(4 * sigma * sigma + 1) - 1) / 2));
            float n = 2 * r + 1;
            var cur = (float[])a.Clone(); var tmp = new float[a.Length];
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < h; y++)
                {
                    int row = y * w; float sum = 0;
                    for (int d = 0; d <= r && d < w; d++) sum += cur[row + d];
                    for (int x = 0; x < w; x++)
                    {
                        tmp[row + x] = sum / n;
                        int add = x + r + 1, sub = x - r;
                        if (add < w) sum += cur[row + add];
                        if (sub >= 0) sum -= cur[row + sub];
                    }
                }
                for (int x = 0; x < w; x++)
                {
                    float sum = 0;
                    for (int d = 0; d <= r && d < h; d++) sum += tmp[d * w + x];
                    for (int y = 0; y < h; y++)
                    {
                        cur[y * w + x] = sum / n;
                        int add = y + r + 1, sub = y - r;
                        if (add < h) sum += tmp[add * w + x];
                        if (sub >= 0) sum -= tmp[sub * w + x];
                    }
                }
            }
            return cur;
        }

        /// <summary>The seat's letter on its own action icon (in the given corner, top-down): its biggest white shape
        /// and the dark outline around it. Indexed like the picture (rows from the bottom).</summary>
        static bool[] SeatLetter(Color32[] px, int w, int h, int x0, int x1, int yt0, int yt1)
        {
            var k = new bool[w * h];
            var seen = new bool[w * h];
            List<int> best = new();
            for (int yt = yt0; yt <= yt1 && yt < h; yt++)
                for (int x = x0; x <= x1 && x < w; x++)
                {
                    int s0 = (h - 1 - yt) * w + x;
                    if (seen[s0] || !White(px[s0])) continue;
                    var comp = new List<int>(); var st = new Stack<int>();
                    seen[s0] = true; st.Push(s0);
                    while (st.Count > 0)
                    {
                        int i = st.Pop(); comp.Add(i);
                        int cx = i % w, cyt = h - 1 - i / w;
                        foreach (var (ddx, ddy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int nx = cx + ddx, nyt = cyt + ddy;
                            if (nx < x0 || nx > x1 || nyt < yt0 || nyt > yt1 || nx >= w || nyt >= h) continue;
                            int ni = (h - 1 - nyt) * w + nx;
                            if (!seen[ni] && White(px[ni])) { seen[ni] = true; st.Push(ni); }
                        }
                    }
                    if (comp.Count > best.Count) best = comp;
                }
            foreach (var i in best) k[i] = true;
            var outline = new List<int>();
            foreach (var i in best)
            {
                int cx = i % w, cy = i / w;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        var c = px[ny * w + nx];
                        if (!k[ny * w + nx] && c.a > 128 && Lum(c) < 60) outline.Add(ny * w + nx);
                    }
            }
            foreach (var i in outline) k[i] = true;
            return k;
        }

        /// <summary>The game's tint for an injured (1, green) or coma (2, purple) picture: a wash of that colour rising
        /// from the bottom, fading out around the face. yt: the row from the top.</summary>
        static Color32 Wash(Color32 c, int tint, int yt, int h)
        {
            if (tint == 0) return c;
            float t = FM.Clamp01((yt - h * 0.375f) / (h * 0.5f));
            if (t <= 0f) return c;
            float l = Lum(c);
            float mr = tint == 1 ? 0.55f : 0.82f, mg = tint == 1 ? 1.25f : 0.85f, mb = tint == 1 ? 0.68f : 1.81f;
            return Px.C((byte)Math.Min(255f, c.r + (l * mr - c.r) * t), (byte)Math.Min(255f, c.g + (l * mg - c.g) * t), (byte)Math.Min(255f, c.b + (l * mb - c.b) * t), c.a);
        }

        /// <summary>A filled shape (a framed tile, not a figure): the colour (and opacity) just inside its frame, its
        /// background.</summary>
        static Color32? TileBackground(Color32[] mask, int w, int h, float[] hl, float[] hr)
        {
            long area = 0, opaque = 0; double r = 0, g = 0, b = 0, a = 0; int n = 0;
            float band = TileFrame(w, h);
            for (int y = 0; y < h; y++)
            {
                if (hr[y] < hl[y]) continue;
                for (int x = Math.Max(0, (int)hl[y]); x < Math.Min(w, (int)Math.Ceiling(hr[y])); x++)
                {
                    area++;
                    var c = mask[y * w + x];
                    if (c.a <= 128) continue;
                    opaque++;
                    float edge = Math.Min(x + 0.5f - hl[y], hr[y] - x - 0.5f);
                    if (edge >= band && edge < band * 2f) { r += c.r; g += c.g; b += c.b; a += c.a; n++; }
                }
            }
            if (area == 0 || opaque < area * 0.93f || n == 0) return null;     // a figure has gaps (the game's: <= 86%, tiles >= 96%)
            return Px.C((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
        }

        /// <summary>Where each row (at its middle) enters and leaves the hull (left > right: outside).</summary>
        static void HullRows(List<Vector2> hull, int h, out float[] left, out float[] right)
        {
            left = new float[h]; right = new float[h];
            for (int y = 0; y < h; y++)
            {
                float yy = y + 0.5f, lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < hull.Count; i++)
                {
                    Vector2 a = hull[i], b = hull[(i + 1) % hull.Count];
                    if ((yy < a.y && yy < b.y) || (yy > a.y && yy > b.y)) continue;
                    float x = a.y == b.y ? Math.Min(a.x, b.x) : a.x + (yy - a.y) / (b.y - a.y) * (b.x - a.x);
                    float x2 = a.y == b.y ? Math.Max(a.x, b.x) : x;
                    lo = Math.Min(lo, x); hi = Math.Max(hi, x2);
                }
                left[y] = lo; right[y] = hi;
            }
        }

        // ------------------------------------------------------------ name plate
        // The plate at a character's feet (name_<x>_multi, 512x128) is a mask: the game's shader colours each channel.
        //   R: a square box with the name's first letter, big
        //   G: the same box turned a little, the first letter, and the rest of the name on a band that follows the
        //      letters, all with a soft glow
        //   B: the knife diamond, the same on every plate (kept from the original)
        // A new character's plate is drawn the same way, measured on the game's six, in the game's name font
        // (Baskerville); letters that font doesn't have come from another of the game's fonts.
        const int PlateW = 512, PlateH = 128;                               // the game's plates (y up from here on)
        static readonly Vector2[] PlateGBox = { new(139.5f, 97f), new(224f, 110f), new(243f, 34.5f), new(158.5f, 20f) };
        const int PlateRx0 = 138, PlateRx1 = 242, PlateRy0 = 17, PlateRy1 = 111;
        const float PlateCapGx = 195f, PlateCapGy = 64.5f, PlateCapGh = 50f, PlateCapGw = 78f;
        const float PlateCapRx = 192f, PlateCapRy = 65f, PlateCapRh = 56f, PlateCapRw = 86f;
        const float PlateBase = 45f, PlateXh = 19f, PlateBand = 7.5f, PlateRight = 496f;
        const float PlateWide = 1.3f;                                       // the game's letters are drawn this much wider

        static Texture2D PanelFor(string name, Texture orig)
        {
            if (_panels.TryGetValue(name, out var have)) return have;
            if (!_panelAsked.Add(name)) return null;
            if (_panelTries.TryGetValue(name, out int tried) && tried >= 3) return null;
            var font = NameFont() ?? UiParts.GameFont();
            string cap = System.Globalization.StringInfo.GetNextTextElement(name, 0), rest = name.Substring(cap.Length);
            // letters the font doesn't have: from another of the game's fonts, for these photos only
            var extra = new List<TMP_FontAsset>();
            if (font != null)
                foreach (char c in name)
                {
                    if (char.IsWhiteSpace(c) || font.HasCharacter(c, true, true)) continue;
                    var f = FontWith(c, font, extra);
                    if (f != null) extra.Add(f);
                }
            if (extra.Count > 0)
            {
                if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>();
                foreach (var f in extra) font.fallbackFontAssetTable.Add(f);
            }
            Action restore = () =>
            {
                try { foreach (var f in extra) font.fallbackFontAssetTable.Remove(f); } catch { }
                _panelAsked.Remove(name);           // (after its last picture) asked again on the next pass if not made, up to 3 times
            };
            _panelTries[name] = (_panelTries.TryGetValue(name, out int tries) ? tries : 0) + 1;
            Plugin.L.LogInfo("[Characters] name plate of " + name + " in " + (font != null ? font.name : "?")
                + (extra.Count > 0 ? " (some letters in " + string.Join(", ", extra.ConvertAll(f => f.name)) + ")" : ""));
            Texture2D capShot = null;
            bool hasRest = rest.Trim().Length > 0;
            Action<Texture2D> make = restShot =>
            {
                try
                {
                    if (capShot == null) return;
                    var px = PlatePixels(Px.Get(capShot), capShot.width, capShot.height,
                        restShot != null ? Px.Get(restShot) : null, restShot?.width ?? 0, restShot?.height ?? 0, TexPixels(orig, PlateW, PlateH));
                    if (px == null) { Warn("plate" + name, "[Characters] name plate of " + name + ": no letters"); return; }
                    var tex = new Texture2D(PlateW, PlateH, TextureFormat.RGBA32, true)
                    { name = "csr_plate", hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Clamp, mipMapBias = -0.5f };
                    tex.SetPixels32(px);
                    tex.Apply(true, false);
                    _panels[name] = tex;
                }
                finally
                {
                    if (capShot != null) UnityEngine.Object.Destroy(capShot);
                    if (restShot != null) UnityEngine.Object.Destroy(restShot);
                }
            };
            var capMade = new List<UnityEngine.Object>();
            Snap(PlateText(cap, font, 1f, capMade), capMade, 256, 256, -1f, Color.black, shot => { capShot = shot; if (!hasRest) make(null); }, hasRest ? null : restore);
            // "x" first: its height and foot give the font's size and baseline in the photo
            var restMade = new List<UnityEngine.Object>();
            if (hasRest) Snap(PlateText("x  " + rest, font, 8f, restMade), restMade, 2048, 256, -1f, Color.black, make, restore);
            return null;
        }

        static GameObject PlateText(string text, TMP_FontAsset font, float aspect, List<UnityEngine.Object> made)
        {
            var go = new GameObject("CSR_NamePlate");
            go.layer = Rig.Layer;
            var t = go.AddComponent<TextMeshPro>();
            if (font != null)
            {
                t.font = font;
                if (font.material != null)
                {
                    // the letters alone: the font's material has an outline and a glow, which would make them fatter
                    var m = new Material(font.material) { name = "csr_plate_letters" };
                    foreach (var k in new[] { "OUTLINE_ON", "UNDERLAY_ON", "UNDERLAY_INNER", "GLOW_ON", "BEVEL_ON" }) m.DisableKeyword(k);
                    foreach (var f in new[] { "_OutlineWidth", "_OutlineSoftness", "_FaceDilate", "_UnderlayDilate", "_UnderlaySoftness", "_GlowOuter", "_GlowInner" })
                        if (m.HasProperty(f)) m.SetFloat(f, 0f);
                    if (m.HasProperty("_FaceColor")) m.SetColor("_FaceColor", Color.white);
                    t.fontSharedMaterial = m;
                    made.Add(m);
                }
            }
            t.richText = false;
            t.text = text;
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false;
            t.enableAutoSizing = true;
            t.fontSizeMin = 1; t.fontSizeMax = 500;
            t.color = Color.white;
            t.rectTransform.sizeDelta = new Vector2(aspect * 2f, 2f);         // same aspect as the photo
            t.margin = new Vector4(0.1f, 0.1f, 0.1f, 0.1f);
            t.ForceMeshUpdate();
            return go;
        }

        static TMP_FontAsset _nameFont;
        /// <summary>The game's font for names (Baskerville). It comes in with the game's NameBoard (Resources),
        /// which isn't loaded in a match.</summary>
        static TMP_FontAsset NameFont()
        {
            if (_nameFont != null) return _nameFont;
            FindNameFont();
            if (_nameFont == null)
            {
                try { Resources.Load("NameBoard"); } catch { }
                FindNameFont();
            }
            if (_nameFont != null) Keep(_nameFont);
            return _nameFont;
        }

        static void FindNameFont()
        {
            int rank = 9;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
            {
                var f = o.TryCast<TMP_FontAsset>();
                string n = f?.name ?? "";
                int r = n == "BaskervillePro-Bold SDF Alphabet" ? 0 : n == "BaskervillePro-Bold SDF Name" ? 1 : n.StartsWith("BaskervillePro-Bold SDF") ? 2 : 9;
                if (r < rank) { rank = r; _nameFont = f; }
            }
        }

        /// <summary>Another loaded font of the game with this letter (the UI font first).</summary>
        static TMP_FontAsset FontWith(char c, TMP_FontAsset not, List<TMP_FontAsset> have)
        {
            foreach (var f in have) if (f.HasCharacter(c, true, true)) return null;
            var ui = UiParts.GameFont();
            if (ui != null && ui.Pointer != not.Pointer && ui.HasCharacter(c, true, true)) return ui;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
            {
                var f = o.TryCast<TMP_FontAsset>();
                if (f != null && f.Pointer != not.Pointer && f.HasCharacter(c, true, true)) return f;
            }
            return null;
        }

        internal static Color32[] TexPixels(Texture src, int w, int h)
        {
            try
            {
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(src, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                t.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                var px = Px.Get(t);
                UnityEngine.Object.Destroy(t);
                return px;
            }
            catch { return null; }
        }

        /// <summary>The plate's pixels from the photos of the first letter and of "x  rest" (white on black). null
        /// if a photo has no letters.</summary>
        static Color32[] PlatePixels(Color32[] cap, int cw, int ch, Color32[] rest, int rw, int rh, Color32[] orig)
        {
            const int W = PlateW, N = PlateW * PlateH;
            var ink = Ink(cap, cw, ch, 0, cw);
            if (ink.x1 < 0) return null;
            float iw = ink.x1 + 1 - ink.x0, ih = ink.y1 + 1 - ink.y0;
            var capG = new float[N]; var capR = new float[N]; var restG = new float[N];
            float sg = Math.Min(PlateCapGh / ih, PlateCapGw / (iw * PlateWide)), sr = Math.Min(PlateCapRh / ih, PlateCapRw / (iw * PlateWide));
            float capRight = StampTurned(capG, cap, cw, ch, ink.x0, ink.y0, iw, ih, PlateCapGx, PlateCapGy, sg);
            Stamp(capR, cap, cw, ch, ink.x0, ink.y0, PlateCapRx - iw * sr * PlateWide / 2f, PlateCapRy - ih * sr / 2f, sr, iw, ih);
            bool band = false;
            if (rest != null)
            {
                var x = Ink(rest, rw, rh, 0, rw);                               // the "x": the first letters' columns
                int xr = x.x0;
                while (xr < rw && ColumnInk(rest, rw, rh, xr)) xr++;
                var r = Ink(rest, rw, rh, xr, rw);
                if (x.x1 < 0 || r.x1 < 0) return null;
                x = Ink(rest, rw, rh, x.x0, xr);
                float s = PlateXh / (x.y1 + 1 - x.y0), rwid = r.x1 + 1 - r.x0;
                float left = capRight + 2f;
                s = Math.Min(s, (PlateRight - left) / (rwid * PlateWide));
                Stamp(restG, rest, rw, rh, r.x0, r.y0, left, PlateBase - (x.y0 - r.y0) * s, s, rwid, r.y1 + 1 - r.y0);
                band = true;
            }
            // G: the turned box, and the band around the rest of the name
            var shapeG = new bool[N];
            float[] toRest = band ? Distance(Array.ConvertAll(restG, v => v > 0.3f)) : null;
            for (int i = 0; i < N; i++)
                shapeG[i] = InQuad(PlateGBox, i % W + 0.5f, i / W + 0.5f) || (toRest != null && toRest[i] <= PlateBand);
            var shapeR = new bool[N];
            for (int y = PlateRy0; y <= PlateRy1; y++)
                for (int x = PlateRx0; x <= PlateRx1; x++) shapeR[y * W + x] = true;
            var g = Channel(shapeG, capG, restG);
            var rr = Channel(shapeR, capR, null);
            var px = new Color32[N];
            for (int i = 0; i < N; i++) px[i] = Px.C(rr[i], g[i], orig != null ? orig[i].b : (byte)0, 255);
            return px;
        }

        /// <summary>The box of the ink (r > 40) between columns x0 and x1 (x1 &lt; 0 if none).</summary>
        static (int x0, int y0, int x1, int y1) Ink(Color32[] p, int w, int h, int fromX, int toX)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = fromX; x < toX; x++)
                {
                    if (p[y * w + x].r <= 40) continue;
                    if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
            return (x0, y0, x1, y1);
        }

        static bool ColumnInk(Color32[] p, int w, int h, int x)
        {
            for (int y = 0; y < h; y++) if (p[y * w + x].r > 40) return true;
            return false;
        }

        /// <summary>Puts the photo's part from (sx, sy), iw x ih, at (dx, dy) of the plate, scale s (PlateWide times
        /// that across; averaging what falls in each pixel).</summary>
        static void Stamp(float[] cov, Color32[] p, int w, int h, float sx, float sy, float dx, float dy, float s, float iw, float ih)
        {
            float sw = s * PlateWide;
            int x0 = Math.Max(0, (int)dx), x1 = Math.Min(PlateW - 1, (int)Math.Ceiling(dx + iw * sw));
            int y0 = Math.Max(0, (int)dy), y1 = Math.Min(PlateH - 1, (int)Math.Ceiling(dy + ih * s));
            int n = Math.Max(1, Math.Min(6, (int)Math.Ceiling(1f / s)));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float sum = 0;
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++)
                        {
                            float u = sx + (x + (i + 0.5f) / n - dx) / sw, v = sy + (y + (j + 0.5f) / n - dy) / s;
                            if (u < sx || v < sy || u > sx + iw || v > sy + ih) continue;
                            sum += Bilinear(p, w, h, u - 0.5f, v - 0.5f).r;
                        }
                    float a = sum / (n * n * 255f);
                    if (a > cov[y * PlateW + x]) cov[y * PlateW + x] = a;
                }
        }

        // G's first letter is turned with its box: its across along the box's top edge, its up along its left side
        static readonly Vector2 PlateAcross = (PlateGBox[1] - PlateGBox[0]).normalized, PlateUp = (PlateGBox[0] - PlateGBox[3]).normalized;

        /// <summary>Stamp, turned with G's box, centred on (cx, cy); returns the rightmost x it reaches.</summary>
        static float StampTurned(float[] cov, Color32[] p, int w, int h, float sx, float sy, float iw, float ih, float cx, float cy, float s)
        {
            Vector2 ex = PlateAcross * (s * PlateWide), ey = PlateUp * s;             // one photo pixel across / up
            float det = ex.x * ey.y - ey.x * ex.y;
            float ucx = sx + iw / 2f, ucy = sy + ih / 2f;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (var (du, dv) in new[] { (-iw / 2f, -ih / 2f), (iw / 2f, -ih / 2f), (-iw / 2f, ih / 2f), (iw / 2f, ih / 2f) })
            {
                float X = cx + du * ex.x + dv * ey.x, Y = cy + du * ex.y + dv * ey.y;
                minX = Math.Min(minX, X); maxX = Math.Max(maxX, X); minY = Math.Min(minY, Y); maxY = Math.Max(maxY, Y);
            }
            int n = Math.Max(1, Math.Min(6, (int)Math.Ceiling(1f / s)));
            for (int y = Math.Max(0, (int)minY); y <= Math.Min(PlateH - 1, (int)Math.Ceiling(maxY)); y++)
                for (int x = Math.Max(0, (int)minX); x <= Math.Min(PlateW - 1, (int)Math.Ceiling(maxX)); x++)
                {
                    float sum = 0;
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++)
                        {
                            float X = x + (i + 0.5f) / n - cx, Y = y + (j + 0.5f) / n - cy;
                            float du = (X * ey.y - ey.x * Y) / det, dv = (ex.x * Y - X * ex.y) / det;
                            float u = ucx + du, v = ucy + dv;
                            if (u < sx || v < sy || u > sx + iw || v > sy + ih) continue;
                            sum += Bilinear(p, w, h, u - 0.5f, v - 0.5f).r;
                        }
                    float a = sum / (n * n * 255f);
                    if (a > cov[y * PlateW + x]) cov[y * PlateW + x] = a;
                }
            return maxX;
        }

        static bool InQuad(Vector2[] q, float x, float y)
        {
            bool neg = false, pos = false;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = q[i], b = q[(i + 1) % 4];
                float c = (b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x);
                if (c < 0) neg = true; else if (c > 0) pos = true;
            }
            return !(neg && pos);
        }

        /// <summary>Each pixel's distance (px) to the nearest marked one (chamfer 3-4).</summary>
        static float[] Distance(bool[] on)
        {
            const int W = PlateW, H = PlateH, Far = 1 << 20;
            var d = new int[W * H];
            for (int i = 0; i < d.Length; i++) d[i] = on[i] ? 0 : Far;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, v = d[i];
                    if (x > 0) v = Math.Min(v, d[i - 1] + 3);
                    if (y > 0)
                    {
                        v = Math.Min(v, d[i - W] + 3);
                        if (x > 0) v = Math.Min(v, d[i - W - 1] + 4);
                        if (x < W - 1) v = Math.Min(v, d[i - W + 1] + 4);
                    }
                    d[i] = v;
                }
            for (int y = H - 1; y >= 0; y--)
                for (int x = W - 1; x >= 0; x--)
                {
                    int i = y * W + x, v = d[i];
                    if (x < W - 1) v = Math.Min(v, d[i + 1] + 3);
                    if (y < H - 1)
                    {
                        v = Math.Min(v, d[i + W] + 3);
                        if (x < W - 1) v = Math.Min(v, d[i + W + 1] + 4);
                        if (x > 0) v = Math.Min(v, d[i + W - 1] + 4);
                    }
                    d[i] = v;
                }
            return Array.ConvertAll(d, v => v / 3f);
        }

        /// <summary>One channel: the shape in grey (a lighter rim), a glow around it, the letters in white.</summary>
        static byte[] Channel(bool[] shape, float[] a, float[] b)
        {
            const int W = PlateW, H = PlateH;
            var dist = Distance(shape);
            var outp = new byte[W * H];
            for (int i = 0; i < outp.Length; i++)
            {
                int x = i % W, y = i / W;
                float v;
                if (shape[i])
                {
                    bool rim = (x > 0 && !shape[i - 1]) || (x < W - 1 && !shape[i + 1]) || (y > 0 && !shape[i - W]) || (y < H - 1 && !shape[i + W]);
                    v = rim ? 102f : 93f;
                }
                else v = dist[i] < 20f ? 48f * FM.Exp(-dist[i] / 5.8f) : 0f;
                float l = Math.Max(a[i], b != null ? b[i] : 0f);
                outp[i] = (byte)FM.Clamp(v + (255f - v) * l, 0f, 255f);
            }
            return outp;
        }

        // ------------------------------------------------------------ original portraits for the Selector
        // Only on this PC (csr_live/cache), to show them in the waiting room, where the game doesn't have them yet:
        //   mono_<X>.png  the face from the character's introduction (black and white in the game)
        //   color_<X>.png the same drawing in colour (the one from its dialogues), when the game has it loaded
        //   face3_ThreatTypeData_Traitor.png  the traitor's face, taken from its 3D model (cut out like the game's)
        static float _nextCache;
        static bool _traitorAsked;
        internal static string MonoPath(string key) => Path.Combine(LiveMods.LiveDir, "cache", "mono_" + key + ".png");
        internal static string ColorPath(string key) => Path.Combine(LiveMods.LiveDir, "cache", "color_" + key + ".png");
        internal static string FacePath(string key) => Path.Combine(LiveMods.LiveDir, "cache", "face3_" + key + ".png");

        // ------------------------------------------------------------ portraits from the model
        // A new character without an image of its own gets a portrait taken from its 3D model, like the original
        // traitor's face (SnapTraitorFace). Saved per model in csr_live/cache/photo_<model>.png (head and shoulders) and
        // photofull_<model>.png (whole body, for the game's full-length pictures, and closer in its dialogues'): a model is
        // named by its file's content (rm_<sha>), so every game in a room (and a replay) takes the same ones, and only once
        // per PC.
        // The game's pictures of the killer (accusation, results, its lines after the murder) have the murder scene's eyes:
        // for those, the same two photos with the model's eyes like that (_killer).
        // Beside each, a .txt says where the model's neck is in it: the game's smallest icons show only the face, and the
        // results' pictures are framed by the size of the head.
        // While one is being taken the portraits wait for it (up to AutoWait; then the silhouette).
        internal static string AutoPath(string model, bool full = false, bool killer = false) =>
            Path.Combine(LiveMods.LiveDir, "cache", (full ? "photofull_" : "photo_") + model + (killer ? "_killer" : "") + ".png");
        static string NeckPath(string photo) => Path.ChangeExtension(photo, ".txt");

        /// <summary>Where the neck is in a photo taken from a model (pixels, from the bottom left), or null.</summary>
        static Vector2? NeckOf(string photo)
        {
            try
            {
                if (photo == null || !File.Exists(NeckPath(photo))) return null;
                var at = File.ReadAllText(NeckPath(photo)).Split(' ');
                return at.Length >= 2 ? new Vector2(int.Parse(at[0]), int.Parse(at[1])) : null;
            }
            catch { return null; }
        }

        static readonly Dictionary<string, float> _autoFirst = new();     // photo path -> when it was first wanted
        static readonly HashSet<string> _autoTaking = new(), _autoFailed = new();   // photo paths
        const float AutoWait = 10f;

        /// <summary>At startup: the photos of models taken by another build of the plugin (they are taken again, with the look
        /// they have now) or over a month ago (a model still in use gets new ones).</summary>
        static void DropOldPhotos()
        {
            try
            {
                string cache = Path.Combine(LiveMods.LiveDir, "cache"), mark = Path.Combine(cache, "photos_build.txt");
                string build = typeof(Roster).Module.ModuleVersionId.ToString();
                bool other = !File.Exists(mark) || File.ReadAllText(mark) != build;
                Directory.CreateDirectory(cache);
                foreach (var kind in new[] { "photo_*", "photofull_*", "ruler_*" })
                    foreach (var f in Directory.GetFiles(cache, kind))
                        if (other || File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-30)) File.Delete(f);
                if (other) File.WriteAllText(mark, build);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Characters] old photos: " + e.Message); }
        }

        /// <summary>The character the photo is taken on (its skeleton and idle pose): the one it takes its animations
        /// from, the same in every seat (as RosterUi.BaseOf).</summary>
        internal static string PhotoBase(string animFrom) => Array.IndexOf(Pawns, animFrom) >= 0 ? animFrom : Pawns[0];

        /// <summary>A character's portrait image: its own; without one, the one taken from its model once it's made;
        /// null for the silhouette. wait: it is being taken (wait for it rather than showing the silhouette). full: the
        /// whole body (for the game's full-length pictures). killer: with the murder scene's eyes (or, if it can't be
        /// taken, the usual one).</summary>
        internal static string ImagePath(string image, string model, string photoBase, out bool wait, bool full = false, bool killer = false)
        {
            string path = Photo(image, model, photoBase, out wait, full, killer);
            return path == null && killer && !wait ? Photo(image, model, photoBase, out wait, full, false) : path;
        }

        static string Photo(string image, string model, string photoBase, out bool wait, bool full, bool killer)
        {
            wait = false;
            if (!string.IsNullOrEmpty(image)) return Replays.LivePath(image);
            if (string.IsNullOrEmpty(model)) return null;
            string path = AutoPath(model, full, killer);
            if (_autoFailed.Contains(path)) return null;
            if (File.Exists(path)) return path;
            if (!_autoFirst.TryGetValue(path, out var first)) _autoFirst[path] = first = Time.unscaledTime;
            wait = Time.unscaledTime - first < AutoWait;
            if (_autoTaking.Contains(path)) return null;
            if (!Models.Prefit(model, photoBase)) return null;          // read on another thread first (no stutter)
            // on the game's character, in its idle pose: only once the game has it loaded (a model alone is often in
            // the pose it was made in, arms out, and the photo is kept)
            var pv = Models.PreviewChar(photoBase, model, Rig.Layer);
            if (pv == null) return null;
            Models.PreviewTick(pv, 0f);                     // the idle pose's first frame: the same photo on every PC
            if (killer) Models.PreviewKiller(pv);
            Take(pv, path, 1200, full ? 3000 : 1320, full ? 1f : 0.2f, (full ? "full-length " : "") + (killer ? "killer " : "") + "portrait taken from the model " + model);
            return null;
        }

        static readonly List<(string path, string what, System.Threading.Tasks.Task task)> _saving = new();

        /// <summary>The photos that are saved by now: the portraits waiting for them are made.</summary>
        static void Saved()
        {
            for (int i = _saving.Count - 1; i >= 0; i--)
            {
                var (path, what, task) = _saving[i];
                if (!task.IsCompleted) continue;
                _saving.RemoveAt(i);
                _autoTaking.Remove(path);
                if (task.Exception == null) Plugin.L.LogInfo("[Characters] " + what);
                else { Warn("auto" + path, "[Characters] " + what + ": " + task.Exception.InnerException?.Message); _autoFailed.Add(path); }
                _nextSprites = _nextTalk = 0f;
                _talkSeen = -1;
                RosterUi.PicsReady();
            }
        }

        /// <summary>pose: one of RulerPose's, seen as in its picture (close: only the face), instead of standing.</summary>
        static void Take(Models.Preview pv, string path, int w, int h, float frac, string what, string pose = null, bool close = false)
        {
            _autoTaking.Add(path);
            Vector2? at = null, eyes = null;
            var hand = new List<Vector2>();
            float size = 0f, perMetre = 0f;
            Snap(pv.holder, null, w, h, frac, new Color(PortraitBg.r, PortraitBg.g, PortraitBg.b, 0f), shot =>
            {
                var px = Px.Get(shot);
                UnityEngine.Object.Destroy(shot);
                if (at is Vector2 n && pose != null) eyes ??= new Vector2(n.x, n.y + size * perMetre * 0.45f);
                var bg = (Color32)PortraitBg;
                // cut out and saved on another thread (Saved): it takes a tenth of a second
                _saving.Add((path, what, System.Threading.Tasks.Task.Run(() =>
                {
                    var cut = CutOut(px, w, h, bg, out int cw, out int ch, out int cutX, out int cutY, pose == null);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    string P(Vector2 v) => (int)(v.x - cutX) + " " + (int)(v.y - cutY);
                    File.WriteAllText(NeckPath(path), at is Vector2 v ? P(v) + (eyes is Vector2 e ? " " + P(e) : "") + (pose != null ? " " + (int)(size * perMetre) + " 0" : "") + string.Concat(hand.ConvertAll(v => " " + P(v))) : "");
                    File.WriteAllBytes(path + ".part", TexDec.ToPng(cut, cw, ch));
                    File.Move(path + ".part", path, true);
                })));
            }, () =>
            {
                try
                {
                    if (Models.PreviewNeck(pv) is Vector3 n) at = _snapRig.cam.WorldToScreenPoint(n);
                    if (pose != null && Models.PreviewEyes(pv) is Vector3 e) eyes = _snapRig.cam.WorldToScreenPoint(e);
                    if (pose == "book") foreach (var v in RulerPose.Hand(pv)) hand.Add(_snapRig.cam.WorldToScreenPoint(v));
                }
                finally { Models.PreviewDestroy(pv); }
            }, pose == null ? null : rig =>
            {
                size = RulerPose.Head(pv);
                if (size <= 0f) size = 0.3f;
                perMetre = (close ? 1200f : 560f) / size;
                RulerPose.Set(pv, pose, size);
                var neck = Models.PreviewNeck(pv) ?? new Vector3(0f, 1.4f, 0f);
                var look = neck - new Vector3(0f, size * 0.75f, 0f);
                var piece = close ? (Models.PreviewEyes(pv) ?? neck + new Vector3(0f, size * 0.45f, 0f)) + new Vector3(pose == "back" ? size * 0.34f : 0f, 0f, 0f) : look;
                rig.AimAt(look, size * 10f, perMetre, piece - look);
            });
        }

        /// <summary>A photo of the model Sherlock or Moriarty has (Models.Wears) in one of the poses of their pictures
        /// (RulerPose), whole or, closer, its face; null while it can't be taken or if it couldn't be. The game's characters
        /// are photographed too. Its .txt says where the neck and the eyes are, and how big its head is.</summary>
        internal static string RulerPhoto(string wears, string pose, bool close)
        {
            bool custom = wears.StartsWith(Models.CustomPrefix);
            string id = custom ? wears.Substring(Models.CustomPrefix.Length) : wears;
            // your own models, outside a room, go by their file's name: another file, another photo
            string name = !custom || id.StartsWith("rm_") ? id : id + "_" + Models.FileMark(id);
            string path = Path.Combine(LiveMods.LiveDir, "cache", "ruler_" + pose + (close ? "_close_" : "_") + name + ".png");
            if (_autoFailed.Contains(path) || _autoTaking.Contains(path)) return null;
            if (File.Exists(path)) return path;
            string body = Array.IndexOf(Pawns, wears) >= 0 ? wears : Pawns[0];
            if (custom && !Models.Prefit(id, body)) return null;
            var pv = Models.PreviewChar(body, custom ? id : null, Rig.Layer, Models.IsRuler(wears) ? wears : null);
            if (pv == null || Models.IsRuler(wears) && pv.appliedId == 0) { Models.PreviewDestroy(pv); return null; }
            Models.PreviewTick(pv, 0f);
            Take(pv, path, close ? 3000 : 2576, close ? 840 : 2352, 1f, "Sherlock/Moriarty picture of " + id + " (" + pose + ")", pose, close);
            return null;
        }

        // The Character Selection's new characters get their portraits while you're in the room, so a match start
        // doesn't wait for them.
        static string _poolSig = "";

        static void AutoForPool()
        {
            string file = Path.Combine(LiveMods.LiveDir, "roster_pool.json");
            string sig;
            try { var fi = new FileInfo(file); sig = fi.Exists ? fi.Length + ":" + fi.LastWriteTimeUtc.Ticks : ""; } catch { return; }
            if (sig == _poolSig) return;
            if (sig == "") { _poolSig = ""; return; }
            bool pending = false;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file, Encoding.UTF8));
                if (!doc.RootElement.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return;
                foreach (var it in items.EnumerateArray())
                {
                    string model = Str(it, "model");
                    if (model == null || Str(it, "image") != null) continue;
                    string b = Str(it, "role") == "traitor" ? Traitor : PhotoBase(Str(it, "anim_from"));
                    foreach (bool full in new[] { false, true })
                        foreach (bool killer in new[] { false, true })
                        {
                            if (killer && b == Traitor) continue;                // it's never one of the suspects
                            ImagePath(null, model, b, out _, full, killer);
                            if (!File.Exists(AutoPath(model, full, killer)) && !_autoFailed.Contains(AutoPath(model, full, killer))) pending = true;
                        }
                }
            }
            catch (Exception e) { Warn("autopool", "[Characters] roster_pool.json: " + e.Message); }
            _poolSig = pending ? "" : sig;                   // again on the next pass until they're all taken
        }

        static void CacheOriginals()
        {
            AutoForPool();
            if (Time.unscaledTime < _nextCache) return;
            _nextCache = Time.unscaledTime + 10f;
            string dir = Path.Combine(LiveMods.LiveDir, "cache");
            Directory.CreateDirectory(dir);
            try
            {
                foreach (var old in Directory.GetFiles(dir, "orig*.png")) File.Delete(old);                  // the earlier ones
                foreach (var old in Directory.GetFiles(dir, "face_*.png")) File.Delete(old);
                foreach (var old in Directory.GetFiles(dir, "auto*")) File.Delete(old);
                foreach (var old in Directory.GetFiles(dir, "bg_*.png")) File.Delete(old);
            }
            catch { }

            bool needMono = false, needColor = false;
            foreach (var k in Pawns) { if (!File.Exists(MonoPath(k))) needMono = true; if (!File.Exists(ColorPath(k))) needColor = true; }
            if (needMono)
                foreach (var kv in FindPawnData())
                {
                    if (File.Exists(MonoPath(kv.Key))) continue;
                    _swapped.TryGetValue(kv.Value.Pointer, out var sw);
                    var sp = sw != null && sw.orig.TryGetValue("charaIntroFaceIcon", out var o) ? o : kv.Value.charaIntroFaceIcon;
                    if (sp != null) SaveSprite(sp, MonoPath(kv.Key));
                }
            if (needColor)
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>()))
                {
                    var sp = o.TryCast<Sprite>();
                    if (sp == null) continue;
                    var m = Regex.Match(sp.name, @"^talk_chara_pawn0([1-6])$");
                    if (!m.Success) continue;
                    string key = Pawns[m.Groups[1].Value[0] - '1'];
                    if (!File.Exists(ColorPath(key)) && SaveSprite(sp, ColorPath(key))) Plugin.L.LogInfo("[Characters] colour portrait of " + key + " for the Character Selection");
                }
            if (!File.Exists(FacePath(Traitor)) && !_traitorAsked) _traitorAsked = SnapTraitorFace(null);
            // the result photo background, already in the room (so it costs nothing when the match starts)
            foreach (var f in new[] { "resultKillerSprite", "resultTargetSprite" })
            {
                if (File.Exists(Path.Combine(dir, "back_" + f + ".png"))) continue;
                foreach (var kv in FindPawnData())
                {
                    var sp = GetSp(kv.Value, f);
                    if (sp == null || !(sp.name ?? "").StartsWith("Result_SS")) continue;
                    UnderFor(sp, (int)sp.textureRect.width, (int)sp.textureRect.height);
                    break;
                }
                break;                                                           // one at a time
            }
        }

        static bool SaveSprite(Sprite sp, string path)
        {
            try
            {
                var t = SpriteToTex(sp);
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(t));
                UnityEngine.Object.Destroy(t);
                return true;
            }
            catch (Exception e) { Warn("save" + path, "[Characters] " + Path.GetFileName(path) + ": " + e.Message); return false; }
        }

        /// <summary>The traitor's face, taken from its 3D model (saved for the next time): cut out and faded at
        /// the bottom like the game's portraits, so the card's hexagon shows behind it.</summary>
        internal static bool SnapTraitorFace(Action<Texture2D> then)
        {
            return SnapChar(Traitor, null, 400, 440, 0.2f, new Color(PortraitBg.r, PortraitBg.g, PortraitBg.b, 0f), shot =>
            {
                var tex = CutOut(shot);
                try { File.WriteAllBytes(FacePath(Traitor), ImageConversion.EncodeToPNG(tex)); Plugin.L.LogInfo("[Characters] traitor's face for the Character Selection"); }
                catch (Exception e) { Warn("cachet", "[Characters] traitor's face: " + e.Message); }
                then?.Invoke(tex);
            });
        }

        /// <summary>A photo as a portrait: only the character (by its transparency, or by the background colour if the
        /// shaders don't write it), cropped to it and fading out over its lower part.</summary>
        static Texture2D CutOut(Texture2D shot)
        {
            var px = CutOut(Px.Get(shot), shot.width, shot.height, PortraitBg, out int w, out int h, out _, out _);
            UnityEngine.Object.Destroy(shot);
            return Px.Make(w, h, px, "csr_traitor_face");
        }

        /// <summary>Its pixels (works on another thread). cutX, cutY: what was cropped off its left and its bottom.</summary>
        static Color32[] CutOut(Color32[] px, int W, int H, Color32 bg, out int w, out int h, out int cutX, out int cutY, bool fades = true)
        {
            cutX = cutY = 0; w = W; h = H;
            int solid = 0;
            foreach (var c in px) if (c.a > 200) solid++;
            bool byAlpha = solid > px.Length / 50 && solid < px.Length * 95 / 100;
            for (int i = 0; !byAlpha && i < px.Length; i++)
            {
                var c = px[i];
                int d = Math.Abs(c.r - bg.r) + Math.Abs(c.g - bg.g) + Math.Abs(c.b - bg.b);
                px[i].a = (byte)Math.Clamp((d - 6) * 16, 0, 255);
            }
            int x0 = W, x1 = -1, y0 = H, y1 = -1;                  // rows counted from the bottom
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (px[y * W + x].a > 24) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return px;
            x0 = Math.Max(0, x0 - 4); x1 = Math.Min(W - 1, x1 + 4); y1 = Math.Min(H - 1, y1 + 4);
            cutX = x0; cutY = y0;
            w = x1 - x0 + 1; h = y1 - y0 + 1;
            int fade = fades ? h * 3 / 10 : 0;
            var outPx = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float k = y < fade ? y / (float)fade : 1f;
                k *= k * (3f - 2f * k);                             // smooth, like the game's portraits
                for (int x = 0; x < w; x++)
                {
                    var c = px[(y + y0) * W + x + x0];
                    c.a = (byte)(c.a * k);
                    outPx[y * w + x] = c;
                }
            }
            return outPx;
        }

        internal static Texture2D SpriteToTex(Sprite sp)
        {
            var src = sp.texture;
            var r = sp.textureRect;
            int w = Math.Max(1, (int)r.width), h = Math.Max(1, (int)r.height);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt, new Vector2(r.width / src.width, r.height / src.height), new Vector2(r.x / src.width, r.y / src.height));
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        // ------------------------------------------------------------ photos of models and texts (separate camera)
        class Job
        {
            public GameObject content; public List<UnityEngine.Object> made; public int w, h, frames;
            public float frac; public Color bg; public Action<Texture2D> done; public Action cleanup; public Action<Rig> aim;
        }
        static readonly Queue<Job> _jobs = new();
        static Job _job;
        static Rig _snapRig;

        /// <summary>Takes a photo of content (which becomes ours and is destroyed afterwards). frac: top part of the
        /// model that fits in (1 = whole); -1 = orthographic camera that frames a text. aim: poses it and places the camera
        /// itself.</summary>
        internal static void Snap(GameObject content, List<UnityEngine.Object> made, int w, int h, float frac, Color bg, Action<Texture2D> done, Action cleanup = null, Action<Rig> aim = null)
        {
            content.SetActive(false);
            if (content.transform.parent == null) UnityEngine.Object.DontDestroyOnLoad(content);   // a scene change doesn't take it
            _jobs.Enqueue(new Job { content = content, made = made, w = w, h = h, frac = frac, bg = bg, done = done, cleanup = cleanup, aim = aim });
        }

        /// <summary>Photo of a character at idle (the game's, or with a custom model on top). false if it
        /// can't.</summary>
        internal static bool SnapChar(string baseKey, string model, int w, int h, float frac, Color bg, Action<Texture2D> done)
        {
            var pv = Models.PreviewChar(baseKey, model, Rig.Layer);
            if (pv != null)
            {
                Snap(pv.holder, null, w, h, frac, bg, done, () => Models.PreviewDestroy(pv));
                return true;
            }
            if (model == null) return false;
            var made = new List<UnityEngine.Object>();
            var go = Models.PreviewGlb(model, Rig.Layer, made);                // without the game: still, as it is
            if (go == null) return false;
            Snap(go, made, w, h, frac, bg, done);
            return true;
        }

        static void Snaps()
        {
            Saved();
            if (_job != null)
            {
                if (++_job.frames == 2) { if (_job.aim != null) _job.aim(_snapRig); else _snapRig.Aim(true); return; }       // painted once: framed again by the meshes as drawn
                if (_job.frames < 4) return;                                // painted (at the end of the previous frame)
                Texture2D tex = null;
                try
                {
                    var prev = RenderTexture.active;
                    RenderTexture.active = _snapRig.rt;
                    tex = new Texture2D(_job.w, _job.h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Clamp };
                    tex.ReadPixels(new Rect(0, 0, _job.w, _job.h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prev;
                }
                catch (Exception e) { Warn("snapread", "[Characters] picture: " + e.Message); }
                try { _job.cleanup?.Invoke(); } catch { }
                _snapRig.Clear();
                if (_job.made != null) foreach (var o in _job.made) if (o != null) UnityEngine.Object.Destroy(o);
                var j = _job; _job = null;
                _snapRig.cam.enabled = false;
                if (tex != null) try { j.done(tex); } catch (Exception e) { Warn("snapdone", "[Characters] " + e.Message); }
                return;
            }
            if (_jobs.Count == 0) return;
            _job = _jobs.Dequeue();
            if (_job.content == null)
            {
                Warn("snaplost", "[Characters] a picture was lost before it was taken");
                try { _job.cleanup?.Invoke(); } catch { }
                _job = null;
                return;
            }
            if (_snapRig == null || _snapRig.root == null) _snapRig = Rig.Make("CSR_Snapshots", new Vector3(0, -500, 0));
            _snapRig.Size(_job.w, _job.h, _job.bg);
            _job.content.SetActive(true);
            _snapRig.Show(_job.content, _job.frac);
            _snapRig.cam.enabled = true;
        }
    }

    /// <summary>A camera with its light, below the scene, that paints an object into a texture (its own layer). Out of
    /// the game's cameras' reach (300), but not thousands of units away: positions are only so precise there, and the edges
    /// of a model came out wavy.</summary>
    sealed class Rig
    {
        public const int Layer = 31;
        public GameObject root, content;
        public Camera cam;
        public RenderTexture rt;
        float _frac = 1f;

        public static Rig Make(string name, Vector3 at)
        {
            var r = new Rig { root = new GameObject(name) };
            UnityEngine.Object.DontDestroyOnLoad(r.root);
            r.root.transform.position = at;
            var cgo = new GameObject("CSR_SnapCamera");
            cgo.transform.SetParent(r.root.transform, false);
            r.cam = cgo.AddComponent<Camera>();
            r.cam.enabled = false;
            r.cam.cullingMask = 1 << Layer;
            r.cam.clearFlags = CameraClearFlags.SolidColor;
            r.cam.fieldOfView = 28f;
            r.cam.allowHDR = false;
            r.cam.allowMSAA = false;
            r.cam.depth = -50;
            var lgo = new GameObject("CSR_SnapLight");
            lgo.transform.SetParent(r.root.transform, false);
            lgo.transform.rotation = Quaternion.LookRotation(new Vector3(0.35f, -0.55f, -1f));
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.15f;
            l.cullingMask = 1 << Layer;
            var lgo2 = new GameObject("CSR_SnapFill");
            lgo2.transform.SetParent(r.root.transform, false);
            lgo2.transform.rotation = Quaternion.LookRotation(new Vector3(-0.6f, 0.1f, -1f));
            var l2 = lgo2.AddComponent<Light>();
            l2.type = LightType.Directional;
            l2.intensity = 0.45f;
            l2.cullingMask = 1 << Layer;
            return r;
        }

        public void Size(int w, int h, Color bg)
        {
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { cam.targetTexture = null; rt.Release(); UnityEngine.Object.Destroy(rt); }
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "csr_rig" };
                rt.Create();
            }
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.backgroundColor = bg;
        }

        public void Show(GameObject c, float frac)
        {
            Clear();
            content = c;
            _frac = frac;
            c.transform.SetParent(root.transform, false);
            c.transform.localPosition = Vector3.zero;
            c.transform.localRotation = Quaternion.identity;
            foreach (var t in c.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            Aim();
        }

        /// <summary>Frames the content (the top part frac asks for) looking at it from the front. turning: it turns and has
        /// been drawn, so only its height is taken as drawn (its width depends on where it was facing).</summary>
        public void Aim(bool painted = false, bool turning = false)
        {
            if (content == null) return;
            cam.ResetProjectionMatrix();                                   // (AimAt's)
            var b = Measure(content, painted);
            if (turning)
            {
                var d = Measure(content, true);
                b.SetMinMax(new Vector3(b.min.x, d.min.y, b.min.z), new Vector3(b.max.x, d.max.y, b.max.z));
            }
            float aspect = rt != null ? rt.width / (float)rt.height : 1f;
            if (_frac < 0)
            {
                var rect = content.GetComponent<RectTransform>();             // a text: its whole box is framed
                if (rect != null)
                {
                    // (GetWorldCorners doesn't work from the plugin: it returns zeros)
                    var rr = rect.rect;
                    Vector3 lo = rect.TransformPoint(new Vector3(rr.xMin, rr.yMin, 0f)), hi = rect.TransformPoint(new Vector3(rr.xMax, rr.yMax, 0f));
                    b = new Bounds((lo + hi) / 2f, new Vector3(Math.Abs(hi.x - lo.x), Math.Abs(hi.y - lo.y), 0.01f));
                }
                cam.orthographic = true;
                cam.orthographicSize = Math.Max(b.extents.y, b.extents.x / aspect);
                cam.transform.position = b.center + new Vector3(0, 0, -5f);
                cam.transform.rotation = Quaternion.identity;
                cam.nearClipPlane = 0.01f; cam.farClipPlane = 20f;
                return;
            }
            cam.orthographic = false;
            cam.fieldOfView = 28f;
            float top = b.max.y, bottom = b.max.y - b.size.y * FM.Clamp01(_frac);
            var center = new Vector3(b.center.x, (top + bottom) / 2f, b.center.z);
            float half = Math.Max((top - bottom) / 2f, b.extents.x / aspect) * 1.08f;
            float dist = half / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + b.extents.z;
            cam.transform.position = center + new Vector3(0, 0, dist);
            cam.transform.rotation = Quaternion.LookRotation(Vector3.back);
            cam.nearClipPlane = Math.Max(0.01f, dist * 0.05f);
            cam.farClipPlane = dist * 3f + b.size.magnitude * 2f;
        }

        /// <summary>Looks from the front at a point, with so many pixels per metre there. aside: only the piece of that view
        /// that is so far from the point, seen from the same place.</summary>
        public void AimAt(Vector3 at, float far, float perMetre, Vector3 aside)
        {
            cam.orthographic = false;
            cam.fieldOfView = 2f * Mathf.Atan(rt.height * 0.5f / perMetre / far) * Mathf.Rad2Deg;
            cam.transform.position = at + new Vector3(0, 0, far);
            cam.transform.rotation = Quaternion.LookRotation(Vector3.back);
            cam.nearClipPlane = far * 0.05f;
            cam.farClipPlane = far * 3f;
            float k = cam.nearClipPlane / far, x = -aside.x * k, y = aside.y * k, halfW = rt.width * 0.5f / perMetre * k, halfH = rt.height * 0.5f / perMetre * k;
            cam.projectionMatrix = Matrix4x4.Frustum(x - halfW, x + halfW, y - halfH, y + halfH, cam.nearClipPlane, cam.farClipPlane);
        }

        /// <summary>What it takes up: the bones of the skinned meshes (their "bounds" aren't valid until they are
        /// painted once) and the boxes of the rest. Only what is visible. painted: they have been, so the models' meshes
        /// (updated as drawn) count as they are, hair and hats beyond the bones included.</summary>
        public static Bounds Measure(GameObject content, bool painted = false)
        {
            var b = new Bounds();
            bool any = false, skinned = false;
            void Add(Vector3 p) { if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); }
            foreach (var r in content.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || r.forceRenderingOff) continue;                 // forceRenderingOff: a character's own, under its model
                var smr = r.TryCast<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    if (painted && smr.updateWhenOffscreen && smr.bounds.size.y >= 0.3f)
                    {
                        Add(smr.bounds.min); Add(smr.bounds.max);
                        skinned = true;
                        continue;
                    }
                    var bones = smr.bones;
                    if (bones != null && bones.Length > 0)
                    {
                        var bb = new Bounds();
                        bool bAny = false;
                        for (int i = 0; i < bones.Length; i++)
                        {
                            if (bones[i] == null) continue;
                            if (!bAny) { bb = new Bounds(bones[i].position, Vector3.zero); bAny = true; }
                            else bb.Encapsulate(bones[i].position);
                        }
                        if (bAny && bb.size.y >= 0.3f)
                        {
                            Add(bb.min); Add(bb.max);
                            skinned = true;
                            continue;
                        }
                        // The bones span almost nothing: a model without a skeleton (every vertex on its root bone).
                        // Its mesh's own box is right then (else the camera ended up inside the model)
                        var mesh = smr.sharedMesh;
                        if (mesh != null)
                        {
                            var mb = mesh.bounds;
                            for (int k = 0; k < 8; k++)
                                Add(smr.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents,
                                    new Vector3((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1))));
                            continue;
                        }
                    }
                }
                var rb = r.bounds;
                Add(rb.min); Add(rb.max);
            }
            if (!any) return new Bounds(content.transform.position, Vector3.one);
            if (skinned)
            {
                float h = Math.Max(0.1f, b.size.y);
                b.SetMinMax(b.min - new Vector3(0.08f * h, 0.02f * h, 0.08f * h), b.max + new Vector3(0.08f * h, 0.1f * h, 0.08f * h));
            }
            return b;
        }

        public void Clear()
        {
            if (content != null) UnityEngine.Object.Destroy(content);
            content = null;
        }

        public void Destroy()
        {
            Clear();
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
            if (root != null) UnityEngine.Object.Destroy(root);
            rt = null; root = null;
        }
    }
}
