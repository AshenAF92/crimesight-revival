// CRIMESIGHT Revival - each replay is seen as its match was.
//
// The 3D models, animations and new characters (name, lines, portraits) of a match come from the launcher's files in
// csr_live: models.json, roster.json and the models/, anims/ and images/ files they point at. They change with the room
// (and pressing Replay on the Results screen takes the game out of it), so the Results screen keeps a copy of the two
// .json files, as it finds them, and the replay saved for that match gets them ("look") together with the files they
// point at. Those go in replays/files, named by their content, so replays of matches with the same mods share them.
//
// While any replay plays (from the list or the Results screen), Models and Roster read its .json files from here
// (Held) and every file through LivePath, which gives the replay's copy. A replay saved before this has no look: it
// is seen with the mods loaded now.
//
// Whenever replays are deleted (the Delete button, or the oldest beyond the newest 10) and when the list opens, the
// files no replay uses any more are deleted too (Sweep).

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CrimeSightRevival.Mods
{
    static partial class Replays
    {
        class Look
        {
            public int seed;
            public readonly Dictionary<string, string> json = new();   // "models.json" / "roster.json" -> their text
            public readonly Dictionary<string, string> files = new();  // a file they point at ("models/rm_x.glb") -> its copy
        }

        static readonly string[] LookFiles = { "models.json", "roster.json" };
        static string FilesDir => Path.Combine(Dir, "files");

        static Look _matchLook;     // the last match's, from its Results screen
        static Look _bootLook;      // the one of the replay being started from the list (null: it has none)
        static Look _look;          // the replay playing now (null: none, or one without a look)
        static bool _seenPlaying;       // the game has said the replay plays

        // The look is on from the game's BootReplay until the game leaves the replay, by what the game does (no timers;
        // the menus and the replay are the same scene, "Home"):
        //   - after the replay, it opens a menu screen (OutGameManager.SetRootPhase);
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

        /// <summary>A replay's look is on (the models are checked more often meanwhile).</summary>
        internal static bool LookOn => Current != null;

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
            if (Current is Look l && l.files.TryGetValue(Rel(rel), out var copy))
            {
                string p = Path.Combine(FilesDir, copy);
                if (File.Exists(p)) return p;
            }
            return Path.Combine(LiveMods.LiveDir, rel);
        }

        static string Rel(string rel) => rel.Replace('\\', '/');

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
            _matchLook = look;
        }

        /// <summary>The match's files, copied to replays/files (the ones already there are kept). Returns its look as saved.</summary>
        static Look Store()
        {
            var look = _matchLook;
            if (look == null) return null;
            Directory.CreateDirectory(FilesDir);
            foreach (var rel in Pointed(look))
                try
                {
                    string src = Path.Combine(LiveMods.LiveDir, rel);
                    if (!File.Exists(src)) continue;
                    string copy = ContentName(src);
                    string dst = Path.Combine(FilesDir, copy);
                    if (!File.Exists(dst))
                    {
                        File.Copy(src, dst + ".part", true);
                        File.Move(dst + ".part", dst);
                    }
                    look.files[rel] = copy;
                }
                catch (Exception e) { Plugin.L.LogWarning("[Replays] could not keep " + rel + ": " + e.Message); }
            return look;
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

        // a copy's name: its content's SHA-256 (first 32 hex digits) and the extension. Worked out once per file version.
        static readonly Dictionary<string, string> _names = new();

        static string ContentName(string path)
        {
            var fi = new FileInfo(path);
            string key = path + "|" + fi.Length + "|" + fi.LastWriteTimeUtc.Ticks;
            if (_names.TryGetValue(key, out var name)) return name;
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
                name = Convert.ToHexString(sha.ComputeHash(f)).Substring(0, 32).ToLowerInvariant() + Path.GetExtension(path).ToLowerInvariant();
            return _names[key] = name;
        }

        // ------------------------------------------------------------ in the replay's file
        static void WriteLook(Utf8JsonWriter w, Look look)
        {
            if (look == null || look.json.Count == 0) return;
            w.WriteStartObject("look");
            w.WriteStartObject("json");
            foreach (var kv in look.json) w.WriteString(kv.Key, kv.Value);
            w.WriteEndObject();
            w.WriteStartObject("files");
            foreach (var kv in look.files) w.WriteString(kv.Key, kv.Value);
            w.WriteEndObject();
            w.WriteEndObject();
        }

        static Look ReadLook(JsonElement replay)
        {
            if (!replay.TryGetProperty("look", out var l) || l.ValueKind != JsonValueKind.Object) return null;
            var look = new Look();
            if (l.TryGetProperty("json", out var j) && j.ValueKind == JsonValueKind.Object)
                foreach (var p in j.EnumerateObject()) if (p.Value.ValueKind == JsonValueKind.String) look.json[p.Name] = p.Value.GetString();
            if (l.TryGetProperty("files", out var f) && f.ValueKind == JsonValueKind.Object)
                foreach (var p in f.EnumerateObject()) if (p.Value.ValueKind == JsonValueKind.String) look.files[p.Name] = p.Value.GetString();
            return look;
        }

        // ------------------------------------------------------------ watching
        static void BeforeBootReplay()
        {
            _ours = _fromList;                  // this start only: the Results screen's never sets it
            _fromList = false;
            _look = _ours ? _bootLook : _matchLook;
            _bootLook = null;
            _seenPlaying = false;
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
            if (_seenPlaying && !Playing()) EndLook();              // a menu screen after the replay
        }

        static void BeforeRealMatch() => EndLook();

        static void EndLook()
        {
            if (_look != null) Plugin.L.LogInfo("[Replays] out of the replay: the mods loaded now");
            _look = null;
            _seenPlaying = false;
        }

        // ------------------------------------------------------------ cleaning up
        /// <summary>Deletes the copies no saved replay uses any more (none plays meanwhile: it runs from the menus). If a
        /// replay can't be read, nothing is deleted.</summary>
        static void Sweep()
        {
            try
            {
                if (!Directory.Exists(FilesDir)) return;
                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var f in Directory.GetFiles(Dir, "*.json"))
                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllBytes(f));
                        var look = ReadLook(doc.RootElement);
                        if (look != null) used.UnionWith(look.files.Values);
                    }
                    catch (Exception e) { Plugin.L.LogWarning("[Replays] cleaning up: " + Path.GetFileName(f) + ": " + e.Message); return; }
                int n = 0;
                foreach (var f in Directory.GetFiles(FilesDir))
                    if (!used.Contains(Path.GetFileName(f)))
                        try { File.Delete(f); n++; } catch { }
                if (n > 0) Plugin.L.LogInfo("[Replays] deleted " + n + " file(s) no replay uses");
            }
            catch (Exception e) { Plugin.L.LogWarning("[Replays] cleaning up: " + e.Message); }
        }
    }
}
