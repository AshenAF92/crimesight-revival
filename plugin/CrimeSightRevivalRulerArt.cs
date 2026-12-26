// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures when they have another model (Models.Wears).
//
// Made again from photos of the model posed as in each (Roster.RulerPhoto, RulerPose): their lines (HintTalkData), the two
// splash screens (Hud), the role's banner at the start (NoticeRoleToast), the waiting room's buttons
// (RoomRoleSelectButton), the Results (ResultHud) and the Profile (OutGameProfile). RulerPaint paints them.
// The emblems and the avatars stay.
// Each window gets them just before it uses its own (Dress), and once they can be made, the ones already there.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace CrimeSightRevival.Mods
{
    static class RulerArt
    {
        sealed class Role { public string wears; public readonly Dictionary<string, string> photos = new(); }        // photos: the pose -> its file
        static readonly Dictionary<string, Role> _roles = new() { ["sherlock"] = new Role(), ["moriarty"] = new Role() };

        // By the game's picture's name and the photos it is made from (KeyOf): the ones in use stay made during a replay
        // with other models.
        static readonly Dictionary<string, (Sprite sprite, string name)> _made = new();
        static readonly Dictionary<IntPtr, Sprite> _origOf = new();                 // ours -> the game's
        static readonly Dictionary<string, (Task<Color32[]> task, string name, int w, int h)> _painting = new();
        static readonly HashSet<string> _failed = new();                            // couldn't be painted: the game's stays
        static bool _left;                                                          // there may be some made for another model
        static readonly Dictionary<string, Sprite> _splash = new();                 // the game's two splash screens
        static readonly List<HintTalkData> _talks = new();
        static readonly HashSet<string> _warned = new();

        internal static void Init(Harmony h)
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            void On(Type type, string method, string mine)
            {
                try { h.Patch(AccessTools.DeclaredMethod(type, method), prefix: new HarmonyMethod(typeof(RulerArt).GetMethod(mine, F))); }
                catch (Exception e) { Plugin.L.LogWarning("[Models] pictures, " + type.Name + ": " + e.Message); }
            }
            On(typeof(CharaTalkDialogue), "OpenTalkDialogue", nameof(BeforeTalk));
            On(typeof(Hud), "OpenCutSceneSherlock", nameof(BeforeHud));
            On(typeof(Hud), "OpenCutSceneMoriarty", nameof(BeforeHud));
            On(typeof(NoticeRoleToast), "Awake", nameof(BeforeToast));
            On(typeof(RoomRoleSelectButton), "Start", nameof(BeforeButton));
            On(typeof(ResultHud), "Awake", nameof(BeforeResults));
            On(typeof(OutGameProfile), "Awake", nameof(BeforeProfile));
            On(typeof(ResultHud), "SetBGAIImage", nameof(BeforeResultsShow));
            On(typeof(OutGameProfile), "SetRoleImage", nameof(BeforeProfileShow));
        }

        static void BeforeTalk(ref HintTalkData __0) { var d = __0; Try("line", () => Dress(d)); }
        static void BeforeHud(Hud __instance) => Try("splash screen", () => Dress(__instance));
        static void BeforeToast(NoticeRoleToast __instance) => Try("banner", () => Dress(__instance));
        static void BeforeButton(RoomRoleSelectButton __instance) => Try("button", () => Dress(__instance));
        // (these two load with the home screen, long before they are seen: they don't wait for their pictures until then)
        static void BeforeResults(ResultHud __instance) => Try("results", () => Dress(__instance, false));
        static void BeforeProfile(OutGameProfile __instance) => Try("profile", () => Dress(__instance, false));
        static void BeforeResultsShow(ResultHud __instance) => Try("results", () => Dress(__instance));
        static void BeforeProfileShow(OutGameProfile __instance) => Try("profile", () => Dress(__instance));

        static void Try(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { if (_warned.Add(what)) Plugin.L.LogWarning("[Models] pictures, " + what + ": " + e.Message); }
        }

        /// <summary>Once a second: the models they have now, and their photos once they can be taken.</summary>
        internal static void Frame()
        {
            if (Models.Leaving()) return;
            bool changed = false;
            foreach (var kv in _roles) changed |= Now(kv.Key) != kv.Value.wears;
            if (changed) foreach (var kv in _roles) { kv.Value.wears = Now(kv.Key); kv.Value.photos.Clear(); }
            bool dress = changed && _made.Count > 0, all = true;
            foreach (var kv in _roles)
            {
                var r = kv.Value;
                if (r.wears == null) continue;
                foreach (var shot in RulerPaint.Shots(kv.Key))              // one after another
                {
                    if (r.photos.ContainsKey(shot)) continue;
                    string path = Roster.RulerPhoto(r.wears.Split('|')[0], shot.Replace("_close", ""), shot.EndsWith("_close"));
                    if (path == null) { all = false; break; }
                    r.photos[shot] = path;
                    changed = dress = true;
                    if (r.photos.Count == RulerPaint.Shots(kv.Key).Length) Plugin.L.LogInfo("[Models] " + kv.Key + ": pictures from " + r.wears.Split('|')[0]);
                }
            }
            if (changed)
            {
                _left = true;
                _failed.Clear();
                foreach (var kv in new List<KeyValuePair<string, (Task<Color32[]>, string name, int, int)>>(_painting)) if (KeyOf(kv.Value.name) != kv.Key) _painting.Remove(kv.Key);
            }
            var done = new List<string>();
            foreach (var kv in _painting) if (kv.Value.task.IsCompleted) done.Add(kv.Key);
            if (dress || done.Count > 0)
            {
                foreach (var d in _talks) Try("line", () => { if (d != null) d.CharaImage = For(d.CharaImage, false); });
                _talks.RemoveAll(d => d == null || d.CharaImage == null || !_origOf.ContainsKey(d.CharaImage.Pointer));
                DressAll();
                foreach (var key in done) _painting.Remove(key);            // (the window it was for is gone)
            }
            if (_left && all && Replays.Held("models.json") == null) Clean();
        }

        /// <summary>Out with the pictures no longer used.</summary>
        static void Clean()
        {
            _left = false;
            foreach (var kv in new List<KeyValuePair<string, (Sprite sprite, string name)>>(_made))
            {
                if (KeyOf(kv.Value.name) == kv.Key) continue;
                _made.Remove(kv.Key);
                var s = kv.Value.sprite;
                _origOf.Remove(s.Pointer);
                UnityEngine.Object.Destroy(s.texture);
                UnityEngine.Object.Destroy(s);
            }
        }

        /// <summary>The model it has now, and its file's mark (a changed file: new pictures).</summary>
        static string Now(string role)
        {
            string wears = Models.Wears(role);
            return wears != null && wears.StartsWith(Models.CustomPrefix) ? wears + "|" + Models.FileMark(wears.Substring(Models.CustomPrefix.Length)) : wears;
        }

        static readonly Dictionary<string, WeakReference<RulerPaint.Shot>> _shots = new();

        /// <summary>A photo's pixels and points (on the painting's thread). Kept while something uses it: they are big.</summary>
        static RulerPaint.Shot Read(string path)
        {
            lock (_shots)
            {
                if (_shots.TryGetValue(path, out var w) && w.TryGetTarget(out var have)) return have;
                var px = TexDec.Pixels(File.ReadAllBytes(path), out int sw, out int sh);
                var at = File.ReadAllText(Path.ChangeExtension(path, ".txt")).Split(' ');
                float N(int n) => int.Parse(at[n]);
                var s = new RulerPaint.Shot { px = px, w = sw, h = sh, eyes = new(N(2), N(3)), head = N(4), hand = new System.Numerics.Vector2[(at.Length - 6) / 2] };
                for (int k = 0; k < s.hand.Length; k++) s.hand[k] = new(N(6 + k * 2), N(7 + k * 2));
                _shots[path] = new WeakReference<RulerPaint.Shot>(s);
                return s;
            }
        }

        // ------------------------------------------------------------ where they are
        /// <summary>The windows there are now (also the ones not open yet, and the prefabs of the next).</summary>
        static void DressAll()
        {
            void All<T>(Action<T> dress) where T : Il2CppSystem.Object
            {
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<T>())) Try(typeof(T).Name, () => { var x = o.TryCast<T>(); if (x != null) dress(x); });
            }
            All<Hud>(x => Dress(x, false));
            All<NoticeRoleToast>(x => Dress(x, false));
            All<RoomRoleSelectButton>(x => Dress(x, false));
            All<ResultHud>(x => Dress(x, false));
            All<OutGameProfile>(x => Dress(x, false));
            All<CharaTalkDialogue>(x => { foreach (var i in x.GetComponentsInChildren<Image>(true)) Dress(i, false); });     // (the line open now)
        }

        static void Dress(HintTalkData d)
        {
            if (d == null) return;
            var had = d.CharaImage;
            var s = For(had);
            if (s == null || s.Pointer == had.Pointer) return;
            _talks.Add(d);
            d.CharaImage = s;
        }

        static void Dress(Hud x, bool now = true)
        {
            foreach (var all in new[] { x.CutSceneSherlockObj, x.CutSceneMoriartyObj })
                if (all != null)
                {
                    var images = all.GetComponentsInChildren<Image>(true);
                    foreach (var i in images)                                   // (the strip with the eyes is painted from the splash screen)
                        if (i.sprite != null && Game(i.sprite) is Sprite s && s.name.EndsWith("_End")) _splash[s.name] = s;
                    foreach (var i in images) Dress(i, now);
                }
        }

        static void Dress(NoticeRoleToast x, bool now = true)
        {
            x.SherlockSprite = For(x.SherlockSprite, now);
            x.MoriartySprite = For(x.MoriartySprite, now);
            Dress(x.ToastImage, now);
        }

        static void Dress(RoomRoleSelectButton x, bool now = true)
        {
            x.DefaultSprite = For(x.DefaultSprite, now);
            x.MouseOverSprite = For(x.MouseOverSprite, now);
            x.SelectedSprite = For(x.SelectedSprite, now);
            x.NonRoleSprite = For(x.NonRoleSprite, now);
            Dress(x.MainImage, now);
        }

        static void Dress(ResultHud x, bool now = true)
        {
            x.SherlockSpriteMain = For(x.SherlockSpriteMain, now);
            x.SherlockSpriteSub = For(x.SherlockSpriteSub, now);
            x.MoriartySpriteMain = For(x.MoriartySpriteMain, now);
            x.MoriartySpriteSub = For(x.MoriartySpriteSub, now);
            Dress(x.AiMainBG, now);
            Dress(x.AiSubBG, now);
        }

        static void Dress(OutGameProfile x, bool now = true)
        {
            x.SherlockAISprite = For(x.SherlockAISprite, now);
            x.MoriartyAISprite = For(x.MoriartyAISprite, now);
            Dress(x.AIImage, now);
        }

        static void Dress(Image i, bool now)
        {
            if (i == null) return;
            var had = i.sprite;
            var s = For(had, now);
            if (had != null && s.Pointer != had.Pointer) i.sprite = s;
        }

        // ------------------------------------------------------------ the pictures
        /// <summary>What our picture for one of the game's goes by (_made); null: the game's stays (it isn't one of theirs, its role
        /// has its own model, or its photo isn't taken yet).</summary>
        static string KeyOf(string name) => KeyOf(name, out _, out _);
        static string KeyOf(string name, out string sherlock, out string moriarty)
        {
            string s = null, m = null;
            if (name.StartsWith("BtnRole_") && name.EndsWith("_Random"))        // (it shows both: each one that has another model)
            {
                s = _roles["sherlock"].photos.GetValueOrDefault("reach");
                m = _roles["moriarty"].photos.GetValueOrDefault("back");
            }
            else if (RulerPaint.ShotOf(name) is string shot)
            {
                if (name.IndexOf("moriarty", StringComparison.OrdinalIgnoreCase) >= 0) m = _roles["moriarty"].photos.GetValueOrDefault(shot);
                else if (name.IndexOf("sherlock", StringComparison.OrdinalIgnoreCase) >= 0) s = _roles["sherlock"].photos.GetValueOrDefault(shot);
            }
            sherlock = s; moriarty = m;
            return s == null && m == null ? null : name + "|" + s + "|" + m;
        }

        /// <summary>The picture that goes where this one is: ours if its role has another model, else the game's. now: it is
        /// about to be seen, so it waits for it (some hundredths of a second); otherwise the next Frame puts it on.</summary>
        static Sprite For(Sprite s, bool now = true)
        {
            if (s == null) return s;
            s = Game(s);
            string name = s.name, key = KeyOf(name, out string sherlock, out string moriarty);
            if (key == null || _failed.Contains(key)) return s;
            if (_made.TryGetValue(key, out var have)) return have.sprite;
            if (!_painting.TryGetValue(key, out var p))
            {
                int w = (int)s.rect.width, h = (int)s.rect.height;
                Color32[] big = null;
                int bw = 0, bh = 0;
                if (name.EndsWith("_Horizontal"))
                {
                    if (!_splash.TryGetValue(name.Replace("_Horizontal", "_End"), out var b) || b == null) return s;
                    big = Whole(b, bw = (int)b.rect.width, bh = (int)b.rect.height);
                }
                var own = Whole(s, w, h);
                _painting[key] = p = (Task.Run(() => name.EndsWith("_Random") ? RulerPaint.Both(name, own, w, h, sherlock == null ? null : Read(sherlock), moriarty == null ? null : Read(moriarty))
                                                                              : RulerPaint.Make(name, own, w, h, Read(sherlock ?? moriarty), big, bw, bh)), name, w, h);
            }
            if (!now && !p.task.IsCompleted) return s;
            _painting.Remove(key);
            Sprite made;
            try { made = Made(s, name, p.task.GetAwaiter().GetResult(), p.w, p.h); }
            catch { _failed.Add(key); throw; }
            Roster.Keep(s);
            _origOf[made.Pointer] = s;
            _made[key] = (made, name);
            return made;
        }

        /// <summary>The game's picture, where it may be ours already.</summary>
        static Sprite Game(Sprite s) => _origOf.TryGetValue(s.Pointer, out var orig) ? orig : s;

        static Sprite Made(Sprite s, string name, Color32[] px, int w, int h)
        {
            int k = Math.Max(1, (int)Math.Round(Math.Sqrt(px.Length / (double)(w * h))));      // painted bigger than the game's
            var t = Px.Make(w * k, h * k, px, "csr_" + name);
            var made = Sprite.Create(t, new Rect(0, 0, w * k, h * k), new Vector2(s.pivot.x / w, s.pivot.y / h), s.pixelsPerUnit * k, 0, SpriteMeshType.FullRect);
            made.name = "csr_" + name;
            made.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return made;
        }

        /// <summary>A picture's pixels over its whole frame (the game keeps only the part with something in it).</summary>
        static Color32[] Whole(Sprite s, int w, int h)
        {
            var t = Roster.SpriteToTex(s);
            var px = Px.Get(t);
            int tw = t.width, th = t.height;
            UnityEngine.Object.Destroy(t);
            if (tw == w && th == h) return px;
            var all = new Color32[w * h];
            int ox = FM.Clamp((int)Math.Round(s.textureRectOffset.x), 0, Math.Max(0, w - tw)), oy = FM.Clamp((int)Math.Round(s.textureRectOffset.y), 0, Math.Max(0, h - th));
            for (int y = 0; y < Math.Min(th, h); y++) Array.Copy(px, y * tw, all, (y + oy) * w + ox, Math.Min(tw, w));
            return all;
        }
    }
}
