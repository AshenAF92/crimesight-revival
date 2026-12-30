// CRIMESIGHT Revival - swap a character's 3D model for another game character's.
//
// The launcher writes in csr_live/models.json which character is seen with which model:
//   { "swaps": { "PawnTypeData_A": "sherlock", "PawnTypeData_C": "PawnTypeData_E" } }
// Keys (what is swapped): PawnTypeData_A..F (Agatha, Berkeley, Catherine, Dorothy, Ellery, Freeman),
//   ThreatTypeData_Traitor (the traitor).
// Values (the model put on): the same keys, ThreatTypeData_Survivor (the Survivor, which the game never uses: its
//   skeleton is the traitor's), or "sherlock" / "moriarty" (the models of the murder
//   scene, KillCutPrefab, which the game loads with Addressables), or "custom:<name>" (a custom model in
//   csr_live/models/<name>.glb: see CrimeSightRevivalModelsGlb.cs).
//
// How it is done: the character stays as it is (its skeleton, its animations, its AI); only the
// meshes and materials of its SkinnedMeshRenderers are swapped for the other model's. They go on a copy of the other
// model's own skeleton, which copies the character's pose every frame by bone name (every human in the game has the
// same bones, ROOT_c_hum/SKL_000_WAIST/..., but not all as long: each model keeps its build), like the custom models.
// The bones only the other model has (capes, coat tails, collars) stay at rest.
// The meshes go on the same objects as the originals when they match (the body, _00); the ones the character doesn't
// have (Sherlock's and Moriarty's separate eyes, eyebrows and mouth) are created next to them. The character's own
// extra meshes are switched off. If the skeleton doesn't fit (e.g. an animal), it isn't touched. Only whoever has it
// set sees it. The 2D portraits (cards, results) don't change.
// "sherlock" and "moriarty" can have another model too: they are only in the game's scenes (c_hum_10 and c_hum_11 in
// KillCutPrefab, p0155, p0220 and the menu's 221B); their pictures are RulerArt's.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace CrimeSightRevival.Mods
{
    static partial class Models
    {
        class Config
        {
            public Dictionary<string, string> swaps { get; set; }
            public Dictionary<string, Dictionary<string, string>> anims { get; set; }
        }

        class Saved
        {
            public SkinnedMeshRenderer smr; public Mesh mesh; public Material[] mats; public Transform[] bones;
            public Transform rootBone; public bool enabled; public bool offscreen;
        }

        class Applied
        {
            public GameObject root; public string target, key;
            public List<Link> links;                                     // own skeleton (adapted model) or null
            public Dictionary<IntPtr, Transform> ownOf;                  // with links: the game bone -> its copy
            public List<(Transform game, Transform own)> pairs;          // with links: each point with its copy
            public readonly Dictionary<IntPtr, (Ctg.Animation.TransformConstraint tc, GameObject src, GameObject own)> held = new();   // items pointed at the copy
            public readonly List<(Transform t, Transform back)> moved = new();   // held things moved onto the copy
            public (Transform game, Transform own) gripR, gripL;                   // the right item point; the left hand
            public bool gripNone;                                                  // its skeleton has no such points
            public readonly HashSet<IntPtr> seen = new();                          // children of its points looked at
            public List<Shoulder> shoulders;                             // its shoulders, which follow the arms
            public readonly List<Saved> saved = new();
            public readonly List<(Renderer r, bool enabled)> hidden = new();
            public readonly List<GameObject> created = new();
            public readonly Dictionary<IntPtr, Material> mats = new();             // the other model's material -> its copy (OwnMats)
            public readonly List<(SkinnedMeshRenderer r, Eye part, Red red)> eyes = new(); // a .glb's eyes: they follow the game's (LateEyes)
            public (Color white, Color iris, Color shine, Vector3 look) eyesRest; // the game's eyes, as they start
            // how the game lights the character: the values and what they are of, changed now, its colours fading
            public float[] light; public List<(int id, bool colour)> lightIds; public bool relit, faded;
            public bool eyesFollow, eyesOn, eyesMoved;                             // the game's were found / tinted, moved now
            public bool killer;                                                    // for a picture of the killer: its eyes stay red
            public readonly List<(Transform fx, Vector3 rest, Transform bone, Vector3 at)> glow = new(); // the glow of the game's eyes, put on the .glb's
            public readonly List<(SkinnedMeshRenderer from, int i, SkinnedMeshRenderer to, int j)> faces = new();   // Sherlock and Moriarty: the original's expressions (LateFaces)
            public readonly List<Renderer> shown = new();                          // a .glb's meshes: seen when the game shows its own
        }

        static string File_ => Path.Combine(LiveMods.LiveDir, "models.json");
        static Dictionary<string, string> _swaps = new();
        static string _sig = "";
        static float _next;
        static readonly Dictionary<int, Applied> _applied = new();          // by the character object's id
        static readonly Dictionary<int, string> _customTried = new();       // custom models that couldn't be applied
        static readonly HashSet<string> _warned = new();
        static GameObject _killCut;                                          // Sherlock and Moriarty template
        static bool _killCutAsked;
        static UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<GameObject> _killCutHandle;

        /// <summary>Custom models of the swaps (id, character) still being read and fitted.</summary>
        static readonly List<(string id, string key)> _prep = new();

        /// <summary>Characters the game just created, waiting for their model: the game gives a character its visible
        /// model some seconds later (while the stage loads), or the custom one is still being fitted.</summary>
        static readonly List<(GameObject owner, string key)> _born = new();

        // A character is dressed as soon as it has its model, so the game's own is never seen (the once-a-second check
        // left it on screen up to a second): from when the game creates it (Start), it is tried every frame.
        internal static void Init(Harmony h)
        {
            var on = new Hook(h, "Models", typeof(Models));
            on.On(typeof(Pawn), "Start", postfix: nameof(PawnStart));
            on.On(typeof(Threat), "Start", postfix: nameof(ThreatStart));
            on.On(typeof(UTJ.SpringManager), "Awake", postfix: nameof(ClothAwake));
        }

        static void PawnStart(Pawn __instance) { var d = __instance?.pawnTypeData; if (d != null) Born(__instance.gameObject, d.name); }
        static void ThreatStart(Threat __instance) { var d = __instance?.threatTypeData; if (d != null) Born(__instance.gameObject, d.name); }

        /// <summary>Sherlock and Moriarty have no script of their own in the scenes, only their clothes' (on the model
        /// itself): with it, they are dressed as the scene is created.</summary>
        static void ClothAwake(UTJ.SpringManager __instance)
        {
            string key = RulerOf(__instance);
            if (key != null) Born(__instance.gameObject, key);
        }

        internal static bool IsRuler(string key) => key == "sherlock" || key == "moriarty";

        static string RulerOf(UTJ.SpringManager cloth)
        {
            string n = cloth != null ? cloth.name : "";
            return n.StartsWith("c_hum_10") ? "sherlock" : n.StartsWith("c_hum_11") ? "moriarty" : null;
        }

        /// <summary>The model a character has instead of its own ("custom:..." or the game's), or null.</summary>
        internal static string Wears(string key) => _swaps.TryGetValue(key, out var v) ? v : null;

        static void Born(GameObject owner, string key)
        {
            try
            {
                ReadConfig();
                if (Handle(owner, key)) HandleAnim(owner, key);
                else _born.Add((owner, key));
            }
            catch (Exception e) { Warn("born", "[Models] " + e.Message); }
        }

        /// <summary>The characters waiting for their model: tried each frame, in Update and again just before it is drawn
        /// (the game adds a character's model a little after creating it).</summary>
        static void Waiting()
        {
            for (int i = _born.Count - 1; i >= 0; i--)
            {
                var (owner, key) = _born[i];
                bool done;
                try { done = owner == null || Handle(owner, key); } catch (Exception e) { done = true; Warn("born", "[Models] " + e.Message); }
                if (!done) continue;
                _born.RemoveAt(i);                                              // dressed, or gone (end of the match)
                if (owner != null) HandleAnim(owner, key);
            }
        }

        public static void Frame()
        {
            for (int i = _prep.Count - 1; i >= 0; i--)                          // one model's meshes per frame
            {
                bool ready, built = false;
                if (IsRuler(_prep[i].key) && !RulersLoaded()) continue;
                try { ready = Prefit(_prep[i].id, _prep[i].key); if (ready) built = Premesh(_prep[i].id, _prep[i].key); }
                catch (Exception e) { ready = true; Warn("prep", "[Models] " + e.Message); }
                if (ready) _prep.RemoveAt(i);
                if (built) break;
            }
            Waiting();
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            try
            {
                ReadConfig();
                ExportSkeletons();
                Scan();
            }
            catch (Exception e) { Warn("frame", "[Models] " + e.Message); }
        }

        // The menu's Sherlock while a replay starts: he keeps his look until the menu is gone, not the replay's.
        static readonly Dictionary<int, GameObject> _leaving = new();

        /// <summary>A replay is starting (true) or it is over: Sherlock and Moriarty as they are now stay so meanwhile.</summary>
        internal static void KeepRulers(bool on)
        {
            _leaving.Clear();
            if (!on) return;
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<UTJ.SpringManager>()))
                {
                    var c = o.TryCast<UTJ.SpringManager>();
                    var root = RulerOf(c) != null ? ModelRoot(c.gameObject) : null;
                    if (root != null) _leaving[root.GetInstanceID()] = root;
                }
            }
            catch (Exception e) { Warn("leaving", "[Models] " + e.Message); }
        }

        /// <summary>The menu a replay was started from is still there.</summary>
        internal static bool Leaving()
        {
            foreach (var root in _leaving.Values) if (root != null && root.activeInHierarchy) return true;
            return false;
        }

        /// <summary>A replay is starting: its models are read and prepared now, and put on its characters as soon as
        /// they appear (not up to a second later, with the game's ones already seen).</summary>
        internal static void Now()
        {
            try
            {
                ReadConfig();                                                       // its models start getting ready
            }
            catch (Exception e) { Warn("now", "[Models] " + e.Message); }
            _next = 0f;
        }

        // ------------------------------------------------------------ config
        static void ReadConfig()
        {
            string held = Replays.Held("models.json");     // a replay: its match's
            string sig = held != null ? "held:" + held.Length + ":" + held.GetHashCode() : LiveMods.FileSig(File_) ?? "";
            string json = sig;
            sig += CustomSigs(_swaps) + AnimSigs(_anims);  // a .glb changed with the game open is reloaded too
            if (sig == _sig) return;
            var swaps = new Dictionary<string, string>();
            var anims = new Dictionary<string, Dictionary<string, string>>();
            if (json != "")
                try
                {
                    var c = JsonSerializer.Deserialize<Config>(held ?? File.ReadAllText(File_));
                    if (c?.swaps != null)
                        foreach (var kv in c.swaps)
                            if (!string.IsNullOrEmpty(kv.Value) && kv.Value != kv.Key) swaps[kv.Key] = kv.Value;
                    if (c?.anims != null)
                        foreach (var kv in c.anims)
                        {
                            var set = new Dictionary<string, string>();
                            if (kv.Value != null) foreach (var a in kv.Value) if (!string.IsNullOrEmpty(a.Value)) set[a.Key] = a.Value;
                            if (set.Count > 0) anims[kv.Key] = set;
                        }
                }
                catch (Exception e) { Plugin.L.LogWarning("[Models] models.json: " + e.Message); }
            _swaps = swaps;
            _anims = anims;
            _prep.Clear();                                 // its models made ready now, before their characters appear
            foreach (var kv in swaps) if (kv.Value.StartsWith(CustomPrefix)) _prep.Add((kv.Value.Substring(CustomPrefix.Length), kv.Key));
            _animMaps.Clear();
            foreach (var d in _drivers.Values) { d.map = null; d.fading = null; }
            _sig = json + CustomSigs(swaps) + AnimSigs(anims);
            _customTried.Clear();
            RevertAll();                                   // with the new config everything is applied again
            Plugin.L.LogInfo("[Models] " + (swaps.Count == 0 ? "no model swaps"
                : swaps.Count + " swap(s): " + string.Join(", ", Pairs(swaps))));
            foreach (var kv in anims) Plugin.L.LogInfo("[Anims] " + kv.Key + ": " + string.Join(", ", Pairs(kv.Value)));
        }

        static string CustomSigs(Dictionary<string, string> swaps)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var v in swaps.Values) if (v.StartsWith(CustomPrefix)) sb.Append('|').Append(v).Append('=').Append(CustomSig(v));
            return sb.ToString();
        }

        static IEnumerable<string> Pairs(Dictionary<string, string> d) { foreach (var kv in d) yield return kv.Key + " -> " + kv.Value; }

        // ------------------------------------------------------------ match characters
        static void Scan()
        {
            // the ones that no longer exist (end of the match)
            var gone = new List<int>();
            foreach (var kv in _applied) if (kv.Value.root == null) gone.Add(kv.Key);
            foreach (var id in gone) { Forget(_applied[id]); _applied.Remove(id); }
            if (_borrowMap.Count > 0)
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Pawn>()))
                {
                    var p = o.TryCast<Pawn>();
                    if (p?.pawnTypeData != null) HandleBorrow(p.gameObject, p.pawnTypeData.name);
                }
            if (_swaps.Count == 0 && _anims.Count == 0) return;
            if (_swaps.ContainsValue("sherlock") || _swaps.ContainsValue("moriarty")) AskKillCut();
            if (_swaps.ContainsKey("sherlock") || _swaps.ContainsKey("moriarty"))
                foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<UTJ.SpringManager>()))
                {
                    var c = o.TryCast<UTJ.SpringManager>();
                    string key = RulerOf(c);
                    if (key != null) Handle(c.gameObject, key);
                }

            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Pawn>()))
            {
                var p = o.TryCast<Pawn>();
                var data = p?.pawnTypeData;
                if (data == null) continue;
                Handle(p.gameObject, data.name);
                HandleAnim(p.gameObject, data.name);
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Threat>()))
            {
                var t = o.TryCast<Threat>();
                var data = t?.threatTypeData;
                if (data == null) continue;
                Handle(t.gameObject, data.name);
                HandleAnim(t.gameObject, data.name);
            }
        }

        static bool InPreview(GameObject owner)
        {
            for (var t = owner.transform; t != null; t = t.parent) if (t.name.StartsWith("CSR_Preview_")) return true;
            return false;
        }

        /// <summary>Puts its model on the character; false while the model isn't ready yet (to try again).</summary>
        static bool Handle(GameObject owner, string key)
        {
            if (!_swaps.TryGetValue(key, out var target)) return true;
            if (IsRuler(key) && !RulersLoaded()) return false;              // its rest pose is in there
            if (InPreview(owner)) return true;                              // a preview (the traitor has its script in the prefab): PreviewChar decides
            var root = ModelRoot(owner);
            if (root == null) return false;
            int id = root.GetInstanceID();
            if (_leaving.ContainsKey(id)) return true;
            if (_applied.TryGetValue(id, out var a) && a.target == target) return true;
            if (target.StartsWith(CustomPrefix))
            {
                if (_customTried.TryGetValue(id, out var tried) && tried == target + "|" + CustomSig(target)) return true;   // already failed
                if (!Prefit(target.Substring(CustomPrefix.Length), key)) return false;     // the heavy part, on another thread: assembled when ready
                if (a != null) { Revert(a); _applied.Remove(id); }
                var ac = ApplyCustom(root, target, key);
                if (ac != null) { _applied[id] = ac; _customTried.Remove(id); if (IsRuler(key)) FollowFace(ac); }
                else _customTried[id] = target + "|" + CustomSig(target);
                return true;
            }
            var tpl = Template(target);
            if (tpl == null) return target != "sherlock" && target != "moriarty";   // Sherlock/Moriarty still loading: again; doesn't exist: no
            if (a != null) { Revert(a); _applied.Remove(id); }
            var applied = Apply(root, tpl, target, key);
            if (applied != null) _applied[id] = applied;
            return true;
        }

        /// <summary>The model object inside the character (c_hum_XX); if it isn't found, the character
        /// itself.</summary>
        static GameObject ModelRoot(GameObject owner)
        {
            foreach (var t in owner.GetComponentsInChildren<Transform>(true))
                if (Regex.IsMatch(t.name, @"^c_(hum|anm)_\d\d(\(Clone\))?$")) return t.gameObject;
            return owner.GetComponentInChildren<SkinnedMeshRenderer>(true) != null ? owner : null;
        }

        // ------------------------------------------------------------ models that can be applied
        static GameObject Template(string target)
        {
            if (target == "sherlock" || target == "moriarty")
            {
                if (_killCut == null) return null;
                var t = _killCut.transform.Find(target == "sherlock" ? "Timeline/Ruler01/c_hum_10" : "Timeline/Ruler02/c_hum_11");
                if (t == null) Warn("tpl" + target, "[Models] cannot find " + target + " in KillCutPrefab");
                return t != null ? t.gameObject : null;
            }
            var prefab = TypePrefab(target);
            if (prefab == null) Warn("tpl" + target, "[Models] cannot find model " + target);
            return prefab;
        }

        /// <summary>The model of a character or a threat, if the game has it loaded.</summary>
        static GameObject TypePrefab(string target)
        {
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<PawnTypeData>()))
            {
                var d = o.TryCast<PawnTypeData>();
                if (d != null && d.name == target && d.modelPrefab != null) return d.modelPrefab;
            }
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ThreatTypeData>()))
            {
                var d = o.TryCast<ThreatTypeData>();
                if (d != null && d.name == target && d.modelPrefab != null) return d.modelPrefab;
            }
            return null;
        }

        /// <summary>What there is in a model, by its name (the first with each one).</summary>
        static Dictionary<string, Transform> ByName(GameObject root)
        {
            var all = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) all.TryAdd(t.name, t);
            return all;
        }

        /// <summary>Whether the murder scene has been loaded, asking for it (true as well if it can't be).</summary>
        static bool RulersLoaded()
        {
            AskKillCut();
            try { return _killCut != null || _killCutHandle.IsDone; } catch { return true; }
        }

        /// <summary>The game's murder scene (it has Sherlock and Moriarty): requested once from
        /// Addressables.</summary>
        static void AskKillCut()
        {
            if (_killCut != null) return;
            try
            {
                if (!_killCutAsked)
                {
                    _killCutAsked = true;
                    var key = new Il2CppSystem.Object(IL2CPP.ManagedStringToIl2Cpp("KillCutPrefab"));
                    _killCutHandle = Addressables.LoadAssetAsync<GameObject>(key);
                    Plugin.L.LogInfo("[Models] loading the Sherlock and Moriarty models");
                    return;
                }
                if (!_killCutHandle.IsDone) return;
                _killCut = _killCutHandle.Result;
                if (_killCut != null) Plugin.L.LogInfo("[Models] Sherlock and Moriarty ready");
                else Warn("killcut", "[Models] could not load KillCutPrefab");
            }
            catch (Exception e) { Warn("killcut", "[Models] KillCutPrefab: " + e.Message); }
        }

        // ------------------------------------------------------------ mesh swap
        // "mesh_c_hum_10_00" (Sherlock, Moriarty: body, eyes, eyebrows and mouth separately) or "c_hum_04_00" (the
        // board characters: everything in one mesh)
        static readonly Regex Slot = new(@"^(?:mesh_)?c_[a-z]+_\d+_(.+)$");

        static string SlotOf(string name)
        {
            var m = Slot.Match(name.Replace("(Clone)", ""));
            return m.Success ? m.Groups[1].Value : name;
        }

        /// <summary>Copies of the other model's materials: the game lights a character (the room, the scenes) in the materials
        /// it has on, and the character whose model it is would stay lit like that.</summary>
        static Il2CppReferenceArray<Material> OwnMats(SkinnedMeshRenderer ts, Applied a)
        {
            var mats = ToArr(ts.sharedMaterials);
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (!a.mats.TryGetValue(mats[i].Pointer, out var own))           // the same one for all its meshes: they are lit together
                    a.mats[mats[i].Pointer] = own = new Material(mats[i]) { name = mats[i].name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                mats[i] = own;
            }
            return new Il2CppReferenceArray<Material>(mats);
        }

        static Applied Apply(GameObject root, GameObject tpl, string target, string key)
        {
            var bones = ByName(root);
            var tplBones = ByName(tpl);

            var tSmrs = tpl.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (tSmrs.Length == 0) { Warn("nosmr" + target, "[Models] " + target + " has no meshes"); return null; }

            // does the skeleton fit? (how many bones used by the other model exist here)
            int used = 0, found = 0;
            foreach (var s in tSmrs)
                foreach (var b in s.bones)
                    if (b != null) { used++; if (bones.ContainsKey(b.name)) found++; }
            if (used == 0 || found < used * 0.6f)
            {
                Warn("fit" + key + target, $"[Models] {target} does not fit {key} ({found} of {used} bones): not swapped");
                return null;
            }

            var a = new Applied { root = root, target = target, key = key };
            // the meshes on a copy of the model's own skeleton, which follows the character's bones: every model keeps
            // its build (the characters' bones aren't all as long; the Survivor's arms are shorter than the traitor's)
            var mine = OwnSkeleton(tSmrs, bones, key, a);
            var own = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!Slot.IsMatch(s.name.Replace("(Clone)", ""))) continue;     // shadows and the like: not touched
                a.saved.Add(new Saved { smr = s, mesh = s.sharedMesh, mats = ToArr(s.sharedMaterials), bones = ToArr(s.bones),
                                        rootBone = s.rootBone, enabled = s.enabled, offscreen = s.updateWhenOffscreen });
                own[SlotOf(s.name)] = s;
            }
            var usedOwn = new HashSet<int>();
            Transform meshParent = a.saved.Count > 0 ? a.saved[0].smr.transform.parent : root.transform;

            foreach (var ts in tSmrs)
            {
                if (!own.TryGetValue(SlotOf(ts.name), out var dst) || usedOwn.Contains(dst.GetInstanceID()))
                {
                    var go = new GameObject(ts.name);                     // the other model has an extra mesh
                    go.transform.SetParent(meshParent, false);
                    go.transform.localPosition = ts.transform.localPosition;
                    go.transform.localRotation = ts.transform.localRotation;
                    go.transform.localScale = ts.transform.localScale;
                    go.layer = meshParent.gameObject.layer;
                    dst = go.AddComponent<SkinnedMeshRenderer>();
                    a.created.Add(go);
                }
                usedOwn.Add(dst.GetInstanceID());
                var tb = ts.bones;
                var nb = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Transform>(tb.Length);
                for (int i = 0; i < tb.Length; i++)
                    nb[i] = tb[i] == null ? null : mine != null && mine.TryGetValue(tb[i].name, out var m) ? m : Bone(tb[i], bones, tplBones, root.transform, a);
                dst.sharedMesh = ts.sharedMesh;
                dst.sharedMaterials = OwnMats(ts, a);
                dst.bones = nb;
                dst.rootBone = ts.rootBone == null ? dst.rootBone
                    : mine != null && mine.TryGetValue(ts.rootBone.name, out var mr) ? mr : Bone(ts.rootBone, bones, tplBones, root.transform, a);
                dst.updateWhenOffscreen = true;                           // the original mesh's bounds are no longer valid
                dst.enabled = true;
            }
            // the character's own meshes the other model doesn't have, out
            foreach (var s in a.saved)
                if (!usedOwn.Contains(s.smr.GetInstanceID())) s.smr.enabled = false;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("mesh_") && r.enabled) { a.hidden.Add((r, r.enabled)); r.enabled = false; }

            Plugin.L.LogInfo($"[Models] {key} with the model of {target} ({found} of {used} bones, {a.created.Count} new parts)");
            return a;
        }

        /// <summary>A copy of the other model's skeleton by the character's own one, which copies its pose every frame
        /// (Link: the rotations, the hips' height at the scale of its legs), like the custom models; null if it can't
        /// (then the meshes go on the character's bones).</summary>
        static Dictionary<string, Transform> OwnSkeleton(SkinnedMeshRenderer[] tSmrs, Dictionary<string, Transform> bones,
                                                         string key, Applied a)
        {
            // the character's rest pose (its prefab), not the one it has now, mid-animation
            GameObject mineTpl = null;
            try { mineTpl = Template(key); } catch { }
            if (mineTpl == null) return null;
            var rest = ByName(mineTpl);

            Transform top = null;
            foreach (var s in tSmrs)
                foreach (var b in s.bones)
                {
                    if (top != null || b == null || !rest.ContainsKey(b.name)) continue;
                    var t = b;                                            // the top of its skeleton: the last one both have
                    while (t.parent != null && bones.ContainsKey(t.parent.name) && rest.ContainsKey(t.parent.name)) t = t.parent;
                    top = t;
                }
            if (top == null || !bones.TryGetValue(top.name, out var gameTop) || gameTop.parent == null) return null;

            var mine = new Dictionary<string, Transform>();
            var links = new List<Link>();
            void Copy(Transform src, Transform parent, int depth)
            {
                var go = new GameObject(CopyName(src.name));
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = src.localPosition;
                go.transform.localRotation = src.localRotation;
                go.transform.localScale = src.localScale;
                if (!mine.ContainsKey(src.name)) mine[src.name] = go.transform;
                if (bones.TryGetValue(src.name, out var g) && rest.TryGetValue(src.name, out var r))
                {
                    var fix = Quaternion.Inverse(r.localRotation) * src.localRotation;
                    var l = new Link { own = go.transform, game = g, ownRest = src.localPosition, gameRest = r.localPosition, fix = fix };
                    if (depth == 0) { l.mode = 2; l.offRot = fix; }                  // the top: where the character is
                    else if (depth == 1)                                             // the hips: up and down, its scale
                    {
                        l.mode = 1;
                        float gm = r.localPosition.magnitude;
                        l.k = gm > 0.001f ? src.localPosition.magnitude / gm : 1f;
                    }
                    links.Add(l);
                }
                for (int i = 0; i < src.childCount; i++) Copy(src.GetChild(i), go.transform, depth + 1);
            }
            Copy(top, gameTop.parent, 0);
            a.created.Add(mine[top.name].gameObject);
            a.links = links;
            Plugin.L.LogInfo($"[Models] {key}: the model on its own skeleton ({mine.Count} bones, {links.Count} following the character)");
            return mine;
        }

        /// <summary>The name of our copy of a bone. The item points' lose their "_Item_": the game lists everything with it
        /// under a character as it starts, and stopped at the second one with the same name (the character then
        /// always counted as idle: nothing waited for its animations).</summary>
        static string CopyName(string bone) => "CSR_" + bone.Replace("_Item_", "_Point_");

        /// <summary>The bone with that name in the character; if it doesn't have it (cape, coat tail...), it is
        /// created hanging from the same parent as in the other model and in the same rest pose.</summary>
        static Transform Bone(Transform tb, Dictionary<string, Transform> bones, Dictionary<string, Transform> tplBones,
                              Transform root, Applied a)
        {
            if (bones.TryGetValue(tb.name, out var b)) return b;
            Transform parent = tb.parent != null && tplBones.ContainsKey(tb.parent.name)
                ? Bone(tb.parent, bones, tplBones, root, a) : root;
            var go = new GameObject(tb.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = tb.localPosition;
            go.transform.localRotation = tb.localRotation;
            go.transform.localScale = tb.localScale;
            a.created.Add(go);
            bones[tb.name] = go.transform;
            return go.transform;
        }

        static void Revert(Applied a)
        {
            try
            {
                foreach (var s in a.saved)
                {
                    if (s.smr == null) continue;
                    s.smr.sharedMesh = s.mesh;
                    s.smr.sharedMaterials = s.mats;
                    s.smr.bones = s.bones;
                    s.smr.rootBone = s.rootBone;
                    s.smr.updateWhenOffscreen = s.offscreen;
                    s.smr.enabled = s.enabled;
                    s.smr.forceRenderingOff = false;
                }
                foreach (var (r, en) in a.hidden) if (r != null) r.enabled = en;
                foreach (var g in a.glow) if (g.fx != null) g.fx.localPosition = g.rest;
                foreach (var (t, back) in a.moved) if (t != null && back != null) t.SetParent(back, false);   // before the copy goes
                a.moved.Clear();
                HeldBack(a);                                                                            // back on the character
                a.held.Clear();
                Forget(a);
                for (int i = a.created.Count - 1; i >= 0; i--) if (a.created[i] != null) UnityEngine.Object.Destroy(a.created[i]);
            }
            catch (Exception e) { Plugin.L.LogWarning("[Models] undo: " + e.Message); }
        }

        static void RevertAll()
        {
            foreach (var kv in new List<KeyValuePair<int, Applied>>(_applied))
            {
                if (_leaving.ContainsKey(kv.Key)) continue;
                if (kv.Value.root != null && InPreview(kv.Value.root)) continue;   // nothing would put its model back (PreviewDestroy ends it)
                Revert(kv.Value);
                _applied.Remove(kv.Key);
            }
        }

        static T[] ToArr<T>(IEnumerable<T> e) => new List<T>(e).ToArray();

        static void Warn(string key, string msg)
        {
            if (_warned.Add(key)) Plugin.L.LogWarning(msg);
        }
    }
}
