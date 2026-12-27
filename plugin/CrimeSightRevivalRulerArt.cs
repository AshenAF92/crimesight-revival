// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures when they have another model (Models.Wears).
//
// Made with the model (RulerStudio): the role's banner at the start (NoticeRoleToast; RulerPaint puts it in the game's), their lines
// (HintTalkData), the two splash screens (Hud) and the Results (ResultHud). Only during a match and in its results: the waiting room,
// the Profile, the emblems and the avatars stay.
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
        sealed class Role { public string wears; public readonly Dictionary<string, string> files = new(); }        // files: what is made of it (Of) -> where it is ("": it can't be)
        static readonly Dictionary<string, Role> _roles = new() { ["sherlock"] = new Role(), ["moriarty"] = new Role() };

        // By the game's picture's name and the file it is made from (KeyOf): the ones in use stay made during a replay
        // with other models.
        static readonly Dictionary<string, (Sprite sprite, string name)> _made = new();
        static readonly Dictionary<IntPtr, Sprite> _origOf = new();                 // ours -> the game's
        static readonly Dictionary<string, (Task<Color32[]> task, string name, int w, int h)> _painting = new();
        static readonly HashSet<string> _failed = new();                            // couldn't be painted: the game's stays
        static bool _left;                                                          // there may be some made for another model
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
            On(typeof(ResultHud), "Awake", nameof(BeforeResults));
            On(typeof(ResultHud), "SetBGAIImage", nameof(BeforeResultsShow));
        }

        static void BeforeTalk(ref HintTalkData __0) { var d = __0; Try("line", () => Dress(d)); }
        static void BeforeHud(Hud __instance) => Try("splash screen", () => Dress(__instance));
        static void BeforeToast(NoticeRoleToast __instance) => Try("banner", () => Dress(__instance));
        // (it loads with the home screen, long before it is seen: it doesn't wait for its pictures until then)
        static void BeforeResults(ResultHud __instance) => Try("results", () => Dress(__instance, false));
        static void BeforeResultsShow(ResultHud __instance) => Try("results", () => Dress(__instance));

        static void Try(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { if (_warned.Add(what)) Plugin.L.LogWarning("[Models] pictures, " + what + ": " + e.Message); }
        }

        /// <summary>Once a second: the models they have now, and what is made of them once it can be.</summary>
        internal static void Frame()
        {
            if (Models.Leaving()) return;
            bool changed = false;
            foreach (var kv in _roles) changed |= Now(kv.Key) != kv.Value.wears;
            if (changed)
            {
                foreach (var kv in _roles) { kv.Value.wears = Now(kv.Key); kv.Value.files.Clear(); }
                RulerStudio.Stop();
            }
            bool dress = changed && _made.Count > 0, all = true;
            foreach (var kv in _roles)
            {
                var r = kv.Value;
                if (r.wears == null) continue;
                foreach (var what in RulerStudio.Pictures)
                {
                    if (r.files.ContainsKey(what)) continue;
                    string path = RulerStudio.Path(kv.Key, r.wears, what);
                    if (path == null) { all = false; continue; }
                    r.files[what] = path;
                    changed = dress = true;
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
            All<ResultHud>(x => Dress(x, false));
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
                    foreach (var i in all.GetComponentsInChildren<Image>(true)) Dress(i, now);
                }
        }

        static void Dress(NoticeRoleToast x, bool now = true)
        {
            x.SherlockSprite = For(x.SherlockSprite, now);
            x.MoriartySprite = For(x.MoriartySprite, now);
            Dress(x.ToastImage, now);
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

        static void Dress(Image i, bool now)
        {
            if (i == null) return;
            var had = i.sprite;
            var s = For(had, now);
            if (had != null && s.Pointer != had.Pointer) i.sprite = s;
        }

        // ------------------------------------------------------------ the pictures
        /// <summary>Which of them goes in one of the game's pictures (by its name); null: it isn't one of these.</summary>
        static string Of(string name) => name switch
        {
            "talk_chara_sherlock" or "talk_chara_moriarty" => "talk_normal",
            "talk_chara_sherlock_impatient" or "talk_chara_moriarty_impatient" => "talk_impatient",
            "talk_chara_sherlock_smug" or "talk_chara_moriarty_smug" => "talk_smug",
            _ when name.StartsWith("BgImgChara_") => "win",
            _ when name.StartsWith("Result_ImgDirectingAi_") => "side",
            _ when name.StartsWith("InGameRoleAnnounce_") => "banner",
            _ when !name.StartsWith("Cutin_") => null,
            _ when name.EndsWith("_Horizontal") => "strip",
            _ when name.EndsWith("Blur") => "blur",
            _ when name.EndsWith("_End") || Glint(name) => "end",
            _ => null,
        };

        /// <summary>The light of the original's eyes and glasses in its splash screen: where those were, so out.</summary>
        static bool Glint(string name) => name.EndsWith("_EyeTrail") || name.EndsWith("_MeganeLight");

        /// <summary>What our picture for one of the game's goes by (_made); null: the game's stays (it isn't one of theirs, its role
        /// has its own model, or it isn't made yet).</summary>
        static string KeyOf(string name) => KeyOf(name, out _);
        static string KeyOf(string name, out string file)
        {
            file = null;
            if (Of(name) is not string what) return null;
            foreach (var kv in _roles) if (name.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0) file = kv.Value.files.GetValueOrDefault(what);
            return string.IsNullOrEmpty(file) ? null : name + "|" + file;
        }

        /// <summary>The picture that goes where this one is: ours if its role has another model, else the game's. now: it is
        /// about to be seen, so it waits for it (a tenth of a second); otherwise the next Frame puts it on.</summary>
        static Sprite For(Sprite s, bool now = true)
        {
            if (s == null) return s;
            s = Game(s);
            string name = s.name, key = KeyOf(name, out string file);
            if (key == null || _failed.Contains(key)) return s;
            if (_made.TryGetValue(key, out var have)) return have.sprite;
            if (!_painting.TryGetValue(key, out var p))
            {
                int w = (int)s.rect.width, h = (int)s.rect.height;
                var own = Of(name) == "banner" ? Whole(s, w, h) : null;
                _painting[key] = p = (Task.Run(() => {
                    if (Glint(name)) return new Color32[w * h];
                    var px = TexDec.Pixels(File.ReadAllBytes(file), out _, out _);
                    return own != null ? RulerPaint.Banner(own, w, h, px, name.Contains("Moriarty")) : px;
                }), name, w, h);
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
