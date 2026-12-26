// CRIMESIGHT Revival - each replay is seen as its match was.
//
// The 3D models, animations and new characters (name, lines, portraits) of a match come from the launcher's files in
// csr_live: models.json, roster.json and the models/, anims/ and images/ files they point at. They change with the room
// (and pressing Replay on the Results screen takes the game out of it), so the Results screen keeps a copy of the two
// .json files, as it finds them, and the replay saved for that match gets them ("look"). The files they point at go
// inside the replay's own file (a zip: replay.json plus those files), so a replay can be shared as one file.
//
// While any replay plays (from the list or the Results screen), Models and Roster read its .json files from here
// (Held) and every file through LivePath, which gives the replay's copy, unpacked into replays/playing when it starts.
//
// A match on a custom stage keeps that stage's layout too ("stage.id" and "stage.json" in the look): the stage may be
// someone else's (gone from the game once out of their room) or yours, changed since. The replay plays on its copy
// (HeldStage, from StageLab.Ours).

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace CrimeSightRevival.Mods
{
    static partial class Replays
    {
        class Look
        {
            public int seed;
            public string path;                                         // the replay's file (null: not saved)
            public readonly Dictionary<string, string> json = new();   // "models.json" / "roster.json" -> their text
            public readonly HashSet<string> files = new(StringComparer.Ordinal);   // the files it carries ("models/rm_x.glb")
        }

        static readonly string[] LookFiles = { "models.json", "roster.json" };
        const string StageId = "stage.id", StageJson = "stage.json";        // the custom stage's, in a look
        const string Ext = ".replay";                   // a replay's file (a zip)
        const string JsonEntry = "replay.json";
        static string PlayingDir => Path.Combine(Dir, "playing");

        static Look _matchLook;     // the last match's, from its Results screen
        static Look _bootLook;      // the one of the replay being started from the list (null: it has none)
        static Look _look;          // the replay playing now (null: none, or one without a look)
        static bool _seenPlaying;       // the game has said the replay plays

        // The look is on from the game's BootReplay until the game leaves the replay, by what the game does (no timers;
        // the menus and the replay are the same scene, "Home"):
        //   - after the replay, the home screen loads (Home.Awake) or it opens a menu screen (OutGameManager.SetRootPhase);
        //   - the replay couldn't start (BootReplay failed);
        //   - a real match starts (GameStartRegister.OnStart): never in one;
        //   - the game is back from the replay (OutGameManager.ReplayResult).
        // Meanwhile it lasts while the replay starts, plays and fades out after Quit (the game ends the replay first).
        static Look Current
        {
            get
            {
                if (_look != null && !_seenPlaying && Playing())
                {
                    _seenPlaying = true;
                    Plugin.L.LogInfo("[Replays] the replay plays");
                }
                return _look;
            }
        }

        static bool Playing()
        {
            try { return ReplayManager.IsReplay(); } catch { return false; }
        }


        // ------------------------------------------------------------ for Models and Roster
        /// <summary>While a replay plays: that live .json file as its match had it. Null otherwise (the file itself
        /// is read).</summary>
        internal static string Held(string name) => Current is Look l && l.json.TryGetValue(name, out var s) ? s : null;

        /// <summary>A file in csr_live ("models/x.glb", "images/y.png"): while a replay plays, its own copy if it has one.</summary>
        internal static string LivePath(string rel)
        {
            if (Current is Look l && l.files.Contains(Rel(rel)))
            {
                string p = Path.Combine(PlayingDir, rel);
                if (File.Exists(p)) return p;
            }
            return Path.Combine(LiveMods.LiveDir, rel);
        }

        static string Rel(string rel) => rel.Replace('\\', '/');

        /// <summary>While a replay plays: the file with its copy of that custom stage's layout (null: it has none).</summary>
        internal static string HeldStage(string stage)
        {
            if (!(Current is Look l) || !l.json.TryGetValue(StageId, out var id) || id != stage
                || !l.json.TryGetValue(StageJson, out var layout)) return null;
            try
            {
                string p = Path.Combine(PlayingDir, StageJson);
                Directory.CreateDirectory(PlayingDir);
                File.WriteAllText(p, layout, Encoding.UTF8);
                Plugin.L.LogInfo("[Replays] the match's own copy of " + stage);
                return p;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] the match's stage: " + e.Message); return null; }
        }

        /// <summary>A replay's custom stage name, from its copy (for the list; null if it has none).</summary>
        static string StageName(JsonElement replay)
        {
            try
            {
                if (replay.TryGetProperty("look", out var l) && l.TryGetProperty("json", out var j)
                    && j.TryGetProperty(StageJson, out var s) && s.ValueKind == JsonValueKind.String)
                {
                    using var doc = JsonDocument.Parse(s.GetString());
                    if (doc.RootElement.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(n.GetString())) return n.GetString();
                }
            }
            catch { }
            return null;
        }

        // ------------------------------------------------------------ the Results screen: the match's
        /// <summary>Once per match (the Results screen can ask for the match again, maybe out of the room by then).</summary>
        static void Hold(int seed)
        {
            if (_matchLook != null && _matchLook.seed == seed) return;
            var look = new Look { seed = seed };
            foreach (var name in LookFiles)
                try
                {
                    var path = Path.Combine(LiveMods.LiveDir, name);
                    if (File.Exists(path)) look.json[name] = File.ReadAllText(path, Encoding.UTF8);
                }
                catch (Exception e) { Plugin.L.LogWarning("[Replays] could not keep " + name + ": " + e.Message); }
            var (stage, layout) = StageLab.Played;
            if (stage != null && layout != null) { look.json[StageId] = stage; look.json[StageJson] = layout; }
            _matchLook = look;
        }

        /// <summary>The match's look, with the files it will carry (those that exist in csr_live).</summary>
        static Look ToSave()
        {
            var look = _matchLook;
            if (look == null) return null;
            look.files.Clear();
            foreach (var rel in Pointed(look))
                if (Safe(rel) && File.Exists(Path.Combine(LiveMods.LiveDir, rel))) look.files.Add(rel);
            return look;
        }

        /// <summary>A relative path that stays inside the folder it's put in (a shared replay's list can say anything).</summary>
        static bool Safe(string rel)
        {
            if (string.IsNullOrEmpty(rel) || Path.IsPathRooted(rel)) return false;
            string root = Path.GetFullPath(PlayingDir) + Path.DirectorySeparatorChar;
            return Path.GetFullPath(Path.Combine(PlayingDir, rel)).StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Writes the replay's file: replay.json and the files its look carries.</summary>
        static void SaveFile(string path, byte[] json, Look look)
        {
            string part = path + ".part";
            using (var zip = ZipFile.Open(part, ZipArchiveMode.Create))
            {
                using (var s = zip.CreateEntry(JsonEntry, CompressionLevel.Optimal).Open()) s.Write(json, 0, json.Length);
                if (look != null)
                    foreach (var rel in look.files)
                        try { zip.CreateEntryFromFile(Path.Combine(LiveMods.LiveDir, rel), rel, CompressionLevel.Fastest); }
                        catch (Exception e) { Plugin.L.LogWarning("[Replays] could not keep " + rel + ": " + e.Message); }
            }
            File.Move(part, path, true);
            if (look != null) look.path = path;
        }

        /// <summary>A replay file's replay.json.</summary>
        static byte[] ReadJson(string path)
        {
            using var zip = ZipFile.OpenRead(path);
            var entry = zip.GetEntry(JsonEntry) ?? throw new InvalidDataException("no " + JsonEntry);
            using var s = entry.Open();
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        }

        /// <summary>Puts the playing replay's files in replays/playing (emptied first).</summary>
        static void Unpack(Look look)
        {
            ClearPlaying();
            if (look?.path == null || look.files.Count == 0) return;
            try
            {
                using var zip = ZipFile.OpenRead(look.path);
                foreach (var rel in look.files)
                {
                    var entry = zip.GetEntry(rel);
                    if (entry == null || !Safe(rel)) continue;
                    string to = Path.Combine(PlayingDir, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    entry.ExtractToFile(to, true);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] the replay's files: " + e.Message); }
        }

        static void ClearPlaying()
        {
            try { if (Directory.Exists(PlayingDir)) Directory.Delete(PlayingDir, true); }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] could not empty " + PlayingDir + ": " + e.Message); }
        }

        /// <summary>The files a look's .json files point at, as paths in csr_live.</summary>
        static HashSet<string> Pointed(Look look)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                if (look.json.TryGetValue("models.json", out var mj))
                {
                    using var doc = JsonDocument.Parse(mj);
                    var r = doc.RootElement;
                    if (r.TryGetProperty("swaps", out var swaps) && swaps.ValueKind == JsonValueKind.Object)
                        foreach (var p in swaps.EnumerateObject())
                        {
                            string v = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : null;
                            if (v != null && v.StartsWith(Models.CustomPrefix, StringComparison.Ordinal))
                                set.Add("models/" + v.Substring(Models.CustomPrefix.Length) + ".glb");
                        }
                    if (r.TryGetProperty("anims", out var anims) && anims.ValueKind == JsonValueKind.Object)
                        foreach (var p in anims.EnumerateObject())
                            if (p.Value.ValueKind == JsonValueKind.Object)
                                foreach (var a in p.Value.EnumerateObject())
                                    if (a.Value.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(a.Value.GetString()))
                                        set.Add("anims/" + a.Value.GetString() + ".glb");
                }
                if (look.json.TryGetValue("roster.json", out var rj))
                {
                    using var doc = JsonDocument.Parse(rj);
                    var r = doc.RootElement;
                    void Entry(JsonElement e)
                    {
                        if (e.ValueKind != JsonValueKind.Object) return;
                        if (e.TryGetProperty("image", out var img) && img.ValueKind == JsonValueKind.String) set.Add(Rel(img.GetString()));
                        if (e.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String) set.Add("models/" + m.GetString() + ".glb");
                        if (e.TryGetProperty("talk_images", out var ti) && ti.ValueKind == JsonValueKind.Object)
                            foreach (var p in ti.EnumerateObject())
                                if (p.Value.ValueKind == JsonValueKind.String) set.Add(Rel(p.Value.GetString()));
                    }
                    if (r.TryGetProperty("positions", out var pos) && pos.ValueKind == JsonValueKind.Object)
                        foreach (var p in pos.EnumerateObject()) Entry(p.Value);
                    if (r.TryGetProperty("traitor", out var tr)) Entry(tr);
                }
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] the match's mods: " + e.Message); }
            set.RemoveWhere(string.IsNullOrWhiteSpace);
            return set;
        }

        // ------------------------------------------------------------ in the replay's file
        static void WriteLook(Utf8JsonWriter w, Look look)
        {
            if (look == null || look.json.Count == 0) return;
            w.WriteStartObject("look");
            w.WriteStartObject("json");
            foreach (var kv in look.json) w.WriteString(kv.Key, kv.Value);
            w.WriteEndObject();
            w.WriteStartArray("files");
            foreach (var rel in look.files) w.WriteStringValue(rel);
            w.WriteEndArray();
            w.WriteEndObject();
        }

        static Look ReadLook(JsonElement replay, string path)
        {
            if (!replay.TryGetProperty("look", out var l) || l.ValueKind != JsonValueKind.Object) return null;
            var look = new Look { path = path };
            if (l.TryGetProperty("json", out var j) && j.ValueKind == JsonValueKind.Object)
                foreach (var p in j.EnumerateObject()) if (p.Value.ValueKind == JsonValueKind.String) look.json[p.Name] = p.Value.GetString();
            if (l.TryGetProperty("files", out var f) && f.ValueKind == JsonValueKind.Array)
                foreach (var p in f.EnumerateArray()) if (p.ValueKind == JsonValueKind.String) look.files.Add(p.GetString());
            return look;
        }

        // ------------------------------------------------------------ watching
        static void BeforeBootReplay()
        {
            _ours = _fromList;                  // this start only: the Results screen's never sets it
            _fromList = false;
            _look = _ours ? _bootLook : _matchLook;
            _bootLook = null;
            if (!_ours && _match != null) { using var doc = JsonDocument.Parse(_match); UseCountsOf(doc.RootElement); }   // (one from the list may have left its own)
            _seenPlaying = false;
            _scene = false;                     // (one cut short)
            Unpack(_look);
            // the game recorded the base stage it loaded (StageLab swaps a custom stage for its base): the custom one
            // is asked for, so it plays on its layout (replays saved before the fix too)
            try
            {
                var rm = ReplayManager.Instance;
                if (rm != null && _look != null && _look.json.TryGetValue(StageId, out var id) && _look.json.ContainsKey(StageJson)
                    && id.StartsWith(StageLab.CustomPrefix, StringComparison.Ordinal))  // a shared replay can say anything
                    rm.replayStageName = id;
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] the match's stage: " + e.Message); }
            Models.KeepRulers(true);
            Roster.Now();                       // the replay's characters and models, before they are seen
            Models.Now();
            Plugin.L.LogInfo("[Replays] " + (_ours ? "replay from the list" : "replay from the Results screen") + ": " +
                             (_look != null ? "the match's mods (" + _look.files.Count + " file(s))" : "no saved mods, the ones loaded now"));
        }

        static Exception BootReplayFailed(Exception __exception)
        {
            if (__exception != null) EndLook();
            return __exception;
        }

        static void AfterRootPhase()
        {
            if (_look == null) return;
            _ = Current;                                            // notes whether the replay has played
            if (_seenPlaying && !Playing()) EndLook();              // the home or a menu screen after the replay
        }

        /// <summary>The home screen loads (also after a replay).</summary>
        static void BeforeHome()
        {
            AfterRootPhase();
            if (_matchResult != null && !Playing()) MatchBack();
        }

        static void BeforeRealMatch()
        {
            EndLook();
            _wantItems = -1;                    // (a replay that didn't start leaves its counts waiting)
            _murderWeapon = -1;
            _hadScene = false;
            _match = null;
            _matchResult = null;
        }

        static void EndLook()
        {
            bool had = _look != null;
            _look = null;
            _seenPlaying = false;
            ClearPlaying();
            _scene = false;
            Models.KeepRulers(false);
            if (!had) return;
            Plugin.L.LogInfo("[Replays] out of the replay: the mods loaded now");
            Roster.Now();
            Models.Now();
        }

        // ------------------------------------------------------------ cleaning up
        /// <summary>At startup: a save cut short (.part) and the files of a replay that was playing when the game
        /// closed. Files of older versions (.json replays, replays/files) are left alone: they are never read.</summary>
        static void CleanUp()
        {
            try
            {
                if (!Directory.Exists(Dir)) return;
                foreach (var f in Directory.GetFiles(Dir, "*.part")) try { File.Delete(f); } catch { }
                ClearPlaying();
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] cleaning up: " + e.Message); }
        }
    }
}
