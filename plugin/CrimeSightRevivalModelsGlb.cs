// CRIMESIGHT Revival - custom 3D models (.glb) instead of the game's characters, and each character's
// skeleton to make them.
//
// In models.json, a custom model goes as "custom:<name>" and its file is in csr_live/models/<name>.glb (the
// launcher copies it from the player's models folder). It is read with Glb.Read and put on the character:
//   - The meshes are hooked to the character's bones by name (the skeleton exported below has
//     the game's names). A bone the game doesn't have is swapped for its closest parent that it does have.
//   - The meshes are re-placed over the game's skeleton at rest, bone by bone: it doesn't matter if in Blender the
//     armature was moved, it was exported in centimetres or the model was made for another character (it adjusts to
//     its proportions). Only where each bone is counts, not where it points, because Blender changes the bones'
//     axes when importing them.
//   - The materials are copies of the character's own material (the game's shading) with the .glb's colour
//     texture (or its colour, if it has no texture).
// The skeleton (csr_live/skeletons/<character>.glb) is written by itself, once, from the game model the
// player has: only the bones and a tiny mesh so Blender opens it as an armature. It carries no game meshes or
// textures.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace CrimeSightRevival.Mods
{
    static partial class Models
    {
        internal const string CustomPrefix = "custom:";

        class Custom
        {
            public string sig; public Glb.Model model; public Texture2D[] tex;
            public readonly Dictionary<string, Mesh[]> meshes = new();      // per character (its proportions)
            public readonly Dictionary<string, Glb.Model> fitted = new();   // adapted to each character (another skeleton) or null
            public readonly Dictionary<string, Red[]> reds = new();         // per character, of each part: the iris turning red
        }

        static readonly Dictionary<string, Custom> _custom = new();
        static readonly HashSet<string> _customFailed = new();               // "id|signature" that couldn't be read

        static string CustomPath(string id) => Replays.LivePath("models/" + id + ".glb");     // a replay: its own copy

        /// <summary>Signature of a custom model's file, so as not to retry one that failed.</summary>
        static string CustomSig(string target) => FileSigOf(CustomPath(target.Substring(CustomPrefix.Length))) ?? "-";

        static Custom LoadCustom(string id)
        {
            string path = CustomPath(id), sig = FileSigOf(path);
            if (sig == null) { Warn("nofile" + id, "[Models] missing " + path); return null; }
            if (_custom.TryGetValue(id, out var have) && have.sig == sig) return have;
            if (have != null)                                                   // the .glb changed: out with the old
            {
                foreach (var ms in have.meshes.Values) foreach (var m in ms) if (m != null) UnityEngine.Object.Destroy(m);
                foreach (var t in have.tex) if (t != null) UnityEngine.Object.Destroy(t);
                foreach (var reds in have.reds.Values) foreach (var red in reds)
                {
                    if (red == null) continue;
                    foreach (var t in red.steps) if (t != null) UnityEngine.Object.Destroy(t);
                    UnityEngine.Object.Destroy(red.mesh);
                }
                _custom.Remove(id);
            }
            if (_customFailed.Contains(id + "|" + sig)) return null;
            try
            {
                var model = (_parsed.TryRemove(id, out var pre) && pre.sig == sig ? pre.model : null) ?? Glb.Read(File.ReadAllBytes(path));
                foreach (var n in model.notes) Plugin.L.LogWarning("[Models] " + id + ": " + n);
                if (model.parts.Count == 0) { _customFailed.Add(id + "|" + sig); return null; }
                var c = new Custom { sig = sig, model = model, tex = new Texture2D[model.images.Count] };
                for (int i = 0; i < model.images.Count; i++)
                {
                    var im = model.images[i];
                    if (im.raw != null)                                         // already decoded on another thread
                    {
                        Texture2D rt = null;
                        try
                        {
                            rt = new Texture2D(im.rw, im.rh, TextureFormat.RGBA32, true) { name = "csr_" + id + "_" + i, hideFlags = HideFlags.DontUnloadUnusedAsset };
                            if (rt.mipmapCount != im.rmips) throw new Exception("mipmaps " + rt.mipmapCount + " != " + im.rmips);
                            var hnd = System.Runtime.InteropServices.GCHandle.Alloc(im.raw, System.Runtime.InteropServices.GCHandleType.Pinned);
                            try { rt.LoadRawTextureData(hnd.AddrOfPinnedObject(), im.raw.Length); }
                            finally { hnd.Free(); }
                            rt.Apply(false, false);
                            rt.wrapMode = TextureWrapMode.Repeat;
                            c.tex[i] = rt;
                            im.raw = null;
                            continue;
                        }
                        catch (Exception e)
                        {
                            if (rt != null) UnityEngine.Object.Destroy(rt);
                            im.raw = null;
                            Plugin.L.LogWarning($"[Models] {id}: prepared texture {i} not valid ({e.Message}), reading it as before");
                        }
                    }
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "csr_" + id + "_" + i, hideFlags = HideFlags.DontUnloadUnusedAsset };
                    if (ImageConversion.LoadImage(t, im.data, false))
                    {
                        t.wrapMode = TextureWrapMode.Repeat;
                        if (im.tint != null)
                        {
                            var px = Px.Get(t);
                            TexDec.Tint(System.Runtime.InteropServices.MemoryMarshal.AsBytes(px.AsSpan()), im.tint);
                            t.SetPixels32(Px.Il2(px));
                            t.Apply();
                        }
                        c.tex[i] = t;
                    }
                    else Plugin.L.LogWarning($"[Models] {id}: could not read texture {i} ({model.images[i].mime})");
                }
                int verts = 0; foreach (var p in model.parts) verts += p.pos.Length / 3;
                Plugin.L.LogInfo($"[Models] {id}.glb: {model.parts.Count} mesh(es), {verts} vertices, {model.joints.Count} bones, {model.images.Count} texture(s)");
                _custom[id] = c;
                return c;
            }
            catch (Exception e)
            {
                _customFailed.Add(id + "|" + sig);
                Plugin.L.LogWarning("[Models] could not read " + id + ".glb: " + e.Message);
                return null;
            }
        }

        /// <summary>Where each bone of the character is at rest, relative to its model (from the game's prefab; if it
        /// isn't found, the current pose, which is worse).</summary>
        static Dictionary<string, Matrix4x4> RestPose(string key, GameObject root, out Dictionary<string, string> parents)
        {
            var rest = new Dictionary<string, Matrix4x4>();
            parents = new Dictionary<string, string>();
            GameObject prefab = null;
            try { prefab = key.StartsWith("PawnTypeData_") || key.StartsWith("ThreatTypeData_") || IsRuler(key) ? Template(key) : null; } catch { }
            var src = prefab != null ? (ModelRoot(prefab) ?? prefab) : root;      // the same level as the character's (c_hum_XX)
            if (prefab == null) Warn("rest" + key, "[Models] cannot find the original model of " + key + ": using its current pose");
            var toRoot = src.transform.worldToLocalMatrix;
            foreach (var t in src.GetComponentsInChildren<Transform>(true))
                if (!rest.ContainsKey(t.name))
                {
                    rest[t.name] = toRoot * t.localToWorldMatrix;
                    parents[t.name] = t == src.transform || t.parent == null ? null : t.parent.name;
                }
            return rest;
        }

        /// <summary>What a model's meshes need for one character: each bone's game bone (by name; null: the model's top),
        /// its bind matrix and how much it moves, and the scale. Only names and the rest pose, so it also works on the
        /// character's template, before the match.</summary>
        class Inputs { public string[] names; public Matrix4x4[] bind; public Vector3[] delta; public float s = 1f; public int exact, real; }

        static Inputs MeshInputs(Glb.Model model, Dictionary<string, Matrix4x4> rest, Func<string, bool> has)
        {
            int nj = model.joints.Count;
            var r = new Inputs { names = new string[nj], bind = new Matrix4x4[nj], delta = new Vector3[nj] };
            var pGame = new Vector3[nj];
            var pFile = new Vector3[nj];
            var pairs = new List<(Vector3 f, Vector3 g)>();
            for (int j = 0; j < nj; j++)
            {
                var jt = model.joints[j];
                if (model.proxy && jt.name != "<root>")
                {
                    // its own skeleton (BuildProxy): each bone where the model has it, turned like the game's at rest
                    r.real++; r.exact++;
                    var P = V(jt.pos);
                    var R = rest.TryGetValue(jt.name, out var rm) ? rm.rotation : Quaternion.identity;
                    r.bind[j] = Matrix4x4.TRS(P, R, Vector3.one).inverse; pGame[j] = pFile[j] = P;
                    continue;
                }
                string name = null;
                if (jt.name != "<root>")
                {
                    r.real++;
                    if (has(jt.name) && rest.ContainsKey(jt.name)) { name = jt.name; r.exact++; }
                    else foreach (var an in jt.ancestors) if (has(an) && rest.ContainsKey(an)) { name = an; break; }
                }
                r.names[j] = name;
                if (name == null) { r.bind[j] = Matrix4x4.identity; pGame[j] = Vector3.zero; pFile[j] = V(jt.pos); continue; }
                var g = rest[name];
                r.bind[j] = g.inverse;
                pGame[j] = new Vector3(g.m03, g.m13, g.m23);
                pFile[j] = name == jt.name ? V(jt.pos) : (model.nodePos.TryGetValue(name, out var np) ? V(np) : V(jt.pos));
                if (name == jt.name) pairs.Add((pFile[j], pGame[j]));
            }
            // scale: the .glb's relative to the game (in case it was exported in centimetres)
            if (pairs.Count >= 3)
            {
                Vector3 cf = Vector3.zero, cg = Vector3.zero;
                foreach (var (f, g) in pairs) { cf += f; cg += g; }
                cf /= pairs.Count; cg /= pairs.Count;
                double sf = 0, sg = 0;
                foreach (var (f, g) in pairs) { sf += (f - cf).sqrMagnitude; sg += (g - cg).sqrMagnitude; }
                if (sf > 1e-12) r.s = (float)Math.Sqrt(sg / sf);
            }
            for (int j = 0; j < nj; j++) r.delta[j] = pGame[j] - r.s * pFile[j];
            return r;
        }

        /// <summary>Whether a model has to be adapted to the character: it has another skeleton (Mixamo, VRChat, any FBX...),
        /// or it was built on the skeleton of a character with another body (Agatha's on Berkeley), whose bones would pull it
        /// apart.</summary>
        static bool NeedsFit(Glb.Model model, Dictionary<string, Matrix4x4> rest, Func<string, bool> has) => NeedsFit(model, rest, has, out _);
        static bool NeedsFit(Glb.Model model, Dictionary<string, Matrix4x4> rest, Func<string, bool> has, out bool byName)
        {
            var m = MeshInputs(model, rest, has);
            byName = m.exact >= m.real * 0.5f;                 // the game's bone names: it can also go on by them
            if (!byName) return true;
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;       // how far apart the body's bones move
            for (int j = 0; j < m.names.Length; j++)
                if (m.names[j] == model.joints[j].name && m.names[j].StartsWith("SKL_0")) { lo = Vector3.Min(lo, m.delta[j]); hi = Vector3.Max(hi, m.delta[j]); }
            return hi.x - lo.x > SameBody || hi.y - lo.y > SameBody || hi.z - lo.z > SameBody;
        }
        const float SameBody = 0.04f;                          // metres (Ellery and Freeman are 7-10 cm off the smaller ones)

        /// <summary>The model's meshes for this character, built once (also before the match: Premesh).</summary>
        static Mesh[] MeshesFor(Custom c, string id, string key, Glb.Model model, Inputs m)
        {
            if (c.meshes.TryGetValue(key, out var meshes)) return meshes;
            meshes = new Mesh[model.parts.Count];
            var verts = new Vector3[meshes.Length][];
            for (int i = 0; i < model.parts.Count; i++) meshes[i] = BuildMesh(model.parts[i], m.s, m.delta, m.bind, id + "_" + key, out verts[i]);
            EyeShapes(model, meshes, verts);
            if (IsRuler(key)) for (int i = 0; i < meshes.Length; i++) FaceShapes(model.parts[i], meshes[i], m.s);
            return c.meshes[key] = meshes;
        }

        /// <summary>Builds a model's meshes for a character from its template, before the match, so putting it on when
        /// the character appears only attaches them (all the characters appear in the same frame). True if it built
        /// them now.</summary>
        internal static bool Premesh(string id, string key)
        {
            if (!_custom.TryGetValue(id, out var c) || c.meshes.ContainsKey(key)) return false;
            var tpl = Template(key);
            if (tpl == null) return false;
            var root = ModelRoot(tpl) ?? tpl;
            var names = new HashSet<string>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) names.Add(t.name);
            var rest = RestPose(key, root, out _);
            var model = c.model;
            if (c.fitted.TryGetValue(key, out var fit)) { if (fit == null) return false; model = fit; }
            MeshesFor(c, id, key, model, MeshInputs(model, rest, names.Contains));
            return true;
        }

        /// <summary>Height of the character's soles relative to its model: the bottom of its own meshes' boxes (the
        /// game doesn't let its meshes be read, but their boxes it does). Null without meshes.</summary>
        static double? Floor(GameObject root)
        {
            double? low = null;
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!Slot.IsMatch(smr.name.Replace("(Clone)", "")) || smr.sharedMesh == null) continue;
                var b = smr.sharedMesh.bounds;
                var m = toRoot * smr.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) != 0 ? b.max.x : b.min.x, (i & 2) != 0 ? b.max.y : b.min.y, (i & 4) != 0 ? b.max.z : b.min.z);
                    double y = m.MultiplyPoint3x4(c).y;
                    if (low == null || y < low) low = y;
                }
            }
            return low;
        }

        static Applied ApplyCustom(GameObject root, string target, string key)
        {
            string id = target.Substring(CustomPrefix.Length);
            var c = LoadCustom(id);
            if (c == null) return null;
            var model = c.model;

            var live = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (!live.ContainsKey(t.name)) live[t.name] = t;
            var rest = RestPose(key, root, out var parents);

            if (NeedsFit(model, rest, live.ContainsKey, out bool byName))
            {
                if (!c.fitted.TryGetValue(key, out var fit))
                {
                    var game = new Dictionary<string, Humanoid.GameBone>();
                    foreach (var kv in rest)
                        if (live.ContainsKey(kv.Key))
                            game[kv.Key] = new Humanoid.GameBone { name = kv.Key, parent = parents.GetValueOrDefault(kv.Key), pos = new double[] { kv.Value.m03, kv.Value.m13, kv.Value.m23 } };
                    try { fit = Humanoid.Retarget(model, game, out var report, Floor(root)); Plugin.L.LogInfo($"[Models] {id} on {key}: {report}"); }
                    catch (Exception e) { fit = null; Plugin.L.LogWarning($"[Models] {id} on {key}: could not fit it: {e}"); }
                    if (fit == null && !byName) Warn("fitc" + key + id, $"[Models] {id} does not use the game skeleton and is not recognised as a humanoid " +
                                          "(see the line above); build it on one of the skeletons in the models folder");
                    c.fitted[key] = fit;
                }
                if (fit == null && !byName) return null;
                model = fit ?? model;
            }

            // adapted: its own skeleton, with its measurements, which copies the game's rotations every frame (Late)
            Dictionary<string, (Transform t, Matrix4x4 bind)> proxy = null;
            List<Link> links = null;
            var proxyTops = new List<GameObject>();
            List<Shoulder> shoulders = null;
            if (model.proxy) proxy = BuildProxy(root, model, rest, parents, live, proxyTops, out links, out shoulders);

            // .glb bones -> character bones (by name, or the closest existing parent), and its meshes for this character
            var m = MeshInputs(model, rest, live.ContainsKey);
            int nj = model.joints.Count;
            var bones = new Transform[nj];
            for (int j = 0; j < nj; j++)
            {
                var nm = m.names[j];
                bones[j] = proxy != null && proxy.TryGetValue(model.joints[j].name, out var px) ? px.t : nm != null ? live[nm] : root.transform;
            }
            var meshes = MeshesFor(c, id, key, model, m);

            var a = new Applied { root = root, target = target, key = key, links = links, shoulders = shoulders };
            a.created.AddRange(proxyTops);
            Material baseMat = null;
            int layer = root.layer;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!Slot.IsMatch(smr.name.Replace("(Clone)", ""))) continue;          // shadows and the like: not touched
                a.saved.Add(new Saved { smr = smr, mesh = smr.sharedMesh, mats = ToArr(smr.sharedMaterials), bones = ToArr(smr.bones),
                                        rootBone = smr.rootBone, enabled = smr.enabled, offscreen = smr.updateWhenOffscreen });
                if (baseMat == null && smr.sharedMaterial != null) { baseMat = MainMaterial(smr, key); layer = smr.gameObject.layer; }
            }
            var il2Bones = new Il2CppReferenceArray<Transform>(nj);
            for (int j = 0; j < nj; j++) il2Bones[j] = bones[j];
            Transform rootBone = null;
            for (int j = 0; j < nj && rootBone == null; j++) if (bones[j] != root.transform) rootBone = bones[j];

            var eyeParts = EyeParts(model);
            a.eyesFollow = Array.Exists(eyeParts, e => e != Eye.None) && GameEyes(a, out a.eyesRest.white, out a.eyesRest.iris, out a.eyesRest.shine, out a.eyesRest.look);
            if (a.eyesFollow && !c.reds.ContainsKey(key)) c.reds[key] = TurnRed(a, c, model, meshes, eyeParts);
            if (a.eyesFollow) FindGlow(a, model, meshes, eyeParts, rest, live, bones, m.bind);
            for (int i = 0; i < model.parts.Count; i++)
            {
                if (meshes[i] == null) continue;
                var part = model.parts[i];
                var go = new GameObject("CSR_Model_" + part.name);
                go.transform.SetParent(root.transform, false);
                go.layer = layer;
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = meshes[i];
                smr.bones = il2Bones;
                smr.rootBone = rootBone ?? root.transform;
                var tex = part.image >= 0 && part.image < c.tex.Length ? c.tex[part.image] : null;
                smr.sharedMaterials = new Il2CppReferenceArray<Material>(new[] { MaterialFor(baseMat, tex, part.color, id) });
                smr.updateWhenOffscreen = true;
                LitAs(smr, a.saved);
                a.created.Add(go);
                a.shown.Add(smr);
                if (a.eyesFollow && eyeParts[i] != Eye.None) a.eyes.Add((smr, eyeParts[i], c.reds[key][i]));
            }
            if (IsRuler(key))
            {
                // (their Animators stop when nothing of theirs is drawn, and the scenes' shader fades them in from the hips)
                foreach (var an in root.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var r in a.shown) if (a.saved.Count > 0 && a.saved[0].rootBone != null) r.TryCast<SkinnedMeshRenderer>().rootBone = a.saved[0].rootBone;
            }
            // the character's meshes stay on but aren't drawn: the game still turns them on and off (the traitor stays
            // hidden until it comes in), and the model's follow them in LateShown
            foreach (var sv in a.saved) sv.smr.forceRenderingOff = true;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("mesh_") && r.enabled) { a.hidden.Add((r, r.enabled)); r.enabled = false; }

            Plugin.L.LogInfo($"[Models] {key} with {id}.glb ({m.exact} of {m.real} bones, scale {m.s:0.###})");
            return a;
        }

        static Vector3 V(float[] p) => new Vector3(p[0], p[1], p[2]);

        /// <summary>The hip point at the model's side: out from its waist the way the character's is, at the waist's
        /// height, 2 cm inside its outline (as the game's characters have it). Its side as it was made (arms out),
        /// from what is on its hips, spine and legs only (not the hair hanging there). False: nothing there.</summary>
        static bool HipSide(Glb.Model model, Vector3 waist, ref Vector3 at)
        {
            var dm = new Vector3(at.x - waist.x, 0f, at.z - waist.z);
            if (dm.sqrMagnitude < 1e-6f) return false;
            dm.Normalize();
            var body = new bool[model.joints.Count];
            bool Upper(string n) => n == "SKL_003_NECK" || n == "SKL_010_LSHLD" || n == "SKL_020_RSHLD" || n.Contains("_Item_");
            for (int j = 0; j < body.Length; j++)
            {
                var jt = model.joints[j];
                body[j] = jt.name != "<root>" && !Upper(jt.name);
                foreach (var an in jt.ancestors) if (Upper(an)) body[j] = false;
            }
            float side = 0f;
            foreach (var p in model.parts)
                for (int v = 0, vc = p.pos.Length / 3; v < vc; v++)
                {
                    if (Math.Abs(p.pos[v * 3 + 1] - waist.y) > 0.06f) continue;
                    int bi = p.boneIdx[v * 4]; float bw = p.boneW[v * 4];
                    for (int i = 1; i < 4; i++) if (p.boneW[v * 4 + i] > bw) { bw = p.boneW[v * 4 + i]; bi = p.boneIdx[v * 4 + i]; }
                    if (bi < 0 || bi >= body.Length || !body[bi]) continue;
                    side = Math.Max(side, (p.pos[v * 3] - waist.x) * dm.x + (p.pos[v * 3 + 2] - waist.z) * dm.z);
                }
            if (side < 0.05f) return false;
            at = waist + dm * (side - 0.02f);
            return true;
        }

        /// <summary>A bone of the custom skeleton and the game one it copies from: always the rotation; the position,
        /// the root (in world space) and the hips (at the scale of its legs), so it walks, crouches and jumps the
        /// same; the item points (mode 3), as their place was scaled (k; 0: it stays).</summary>
        internal class Link { public Transform own, game; public Vector3 ownRest, gameRest, offPos; public Quaternion offRot = Quaternion.identity, fix = Quaternion.identity; public int mode; public float k; }

        /// <summary>Custom skeleton shoulder: the clavicle follows the arm's rotation a bit (like in a person and in
        /// Mixamo animations). Otherwise, when lowering the arms the shoulders stay straight, as in the T.</summary>
        internal class Shoulder { public Transform sh, ua; public Quaternion uaRest; public Vector3 dir; }
        const float ShoulderFollow = 0.3f;

        static Dictionary<string, (Transform, Matrix4x4)> BuildProxy(GameObject root, Glb.Model model, Dictionary<string, Matrix4x4> rest,
                                                                     Dictionary<string, string> parents, Dictionary<string, Transform> live,
                                                                     List<GameObject> tops, out List<Link> links,
                                                                     out List<Shoulder> shoulders)
        {
            links = new List<Link>();
            shoulders = new List<Shoulder>();
            var outp = new Dictionary<string, (Transform, Matrix4x4)>();
            var world = new Dictionary<string, (Vector3 p, Quaternion r)>();          // rest, relative to the model
            var order = new List<Glb.Joint>(model.joints);
            order.Sort((x, y) => x.ancestors.Count.CompareTo(y.ancestors.Count));
            // the hips, and the bones between them and the top (the traitor's body hangs from spine1_loResSpine1): they also
            // follow the game's moves, not only its turns
            string hips = model.hips ?? "SKL_000_WAIST";
            var moves = new HashSet<string> { hips };
            foreach (var jt in model.joints) if (jt.name == hips) moves.UnionWith(jt.ancestors);
            foreach (var jt in order)
            {
                if (jt.name == "<root>" || outp.ContainsKey(jt.name)) continue;
                var go = new GameObject("CSR_" + jt.name);
                string par = jt.ancestors.Count > 0 && outp.ContainsKey(jt.ancestors[0]) ? jt.ancestors[0] : null;
                go.transform.SetParent(par != null ? outp[par].Item1 : root.transform, false);
                if (par == null) tops.Add(go);
                var P = V(jt.pos);
                var R = rest.TryGetValue(jt.name, out var rm) ? rm.rotation : Quaternion.identity;
                var (pp, pr) = par != null ? world[par] : (Vector3.zero, Quaternion.identity);
                var inv = Quaternion.Inverse(pr);
                go.transform.localPosition = inv * (P - pp);
                go.transform.localRotation = inv * R;
                world[jt.name] = (P, R);
                outp[jt.name] = (go.transform, Matrix4x4.TRS(P, R, Vector3.one).inverse);
                if (live.TryGetValue(jt.name, out var g))
                {
                    // where the game's one is at rest, relative to its parent (from the prefab)
                    Vector3 gameRest = g.localPosition;
                    if (rm != default && jt.ancestors.Count > 0 && rest.TryGetValue(jt.ancestors[0], out var prm))
                        gameRest = Quaternion.Inverse(prm.rotation) * (new Vector3(rm.m03, rm.m13, rm.m23) - new Vector3(prm.m03, prm.m13, prm.m23));
                    else if (rm != default) gameRest = new Vector3(rm.m03, rm.m13, rm.m23);
                    // top bones follow the game's in world space: offset from the game bone at rest (model space)
                    var gq = rm != default ? rm.rotation : Quaternion.identity;
                    var gp = rm != default ? new Vector3(rm.m03, rm.m13, rm.m23) : Vector3.zero;
                    links.Add(new Link { own = go.transform, game = g, ownRest = go.transform.localPosition, gameRest = gameRest,
                                         offPos = Quaternion.Inverse(gq) * (P - gp), offRot = Quaternion.Inverse(gq) * R,
                                         mode = par == null ? 2 : moves.Contains(jt.name) ? 1 : 0,
                                         k = rm != default && Math.Abs(rm.m13) > 1e-4f ? P.y / rm.m13 : 1f });   // its height against the game's
                }
            }
            // the character's item points under the copy's bones, placed for the model (below): Pair/LateHeld then put the
            // items on the model, not on the character (other proportions). The game's item points:
            // SKL_700_Item_R, SKL_701_Item_L (what it finds, the traitor's axe), SKL_702_Item_W (the weapon at the hip); its
            // skin lists them among its bones, so they go by their name.
            foreach (var kv in rest)
            {
                if (!kv.Key.Contains("_Item_") || outp.ContainsKey(kv.Key)) continue;
                if (!live.TryGetValue(kv.Key, out var lt) || lt.GetComponent<Renderer>() != null) continue;
                var chain = new List<string> { kv.Key };
                string b = parents.GetValueOrDefault(kv.Key);
                while (b != null && !outp.ContainsKey(b)) { chain.Add(b); b = parents.GetValueOrDefault(b); }
                if (b == null || !rest.TryGetValue(b, out var br)) continue;
                // its place: the hand's at the copy's hand size (from the wrist to the middle finger's base: with the
                // thumb and the rest, a hand the game's size came out 1.4 times bigger, the can past the fingers); the
                // hip's, at the model's side (HipSide); else, or with neither, where the character has it, as is
                Vector3 wg = br.GetColumn(3), wo = world[b].p;
                float k = 1f;
                foreach (var jt in model.joints)
                {
                    if (jt.ancestors.Count == 0 || jt.ancestors[0] != b || !jt.name.EndsWith("F31") || !rest.TryGetValue(jt.name, out var mr)) continue;
                    float g31 = Vector3.Distance(mr.GetColumn(3), wg);
                    if (g31 > 1e-4f) k = Vector3.Distance(V(jt.pos), wo) / g31;
                }
                Transform at = outp[b].Item1;
                Vector3 pp = wo; Quaternion pq = world[b].r; Matrix4x4 gp = br;
                for (int i = chain.Count - 1; i >= 0; i--)
                {
                    string nm = chain[i];
                    if (!rest.TryGetValue(nm, out var nr)) break;
                    Vector3 np = wo + ((Vector3)nr.GetColumn(3) - wg) * k; Quaternion nq = nr.rotation;
                    float kk = k;
                    // the weapon at the hip: at the side of the model's own hips, where the character has it (left or
                    // right), and there; it only turns with the game's. Where the character has it is for its body:
                    // Berkeley's sits on his belly (42 cm out, and up and forward in his pose), off any other model
                    if (i == 0 && nm.EndsWith("_Item_W") && HipSide(model, wo, ref np)) kk = 0f;
                    var t = at.Find("CSR_" + nm);
                    if (t == null)
                    {
                        t = new GameObject("CSR_" + nm).transform;
                        t.SetParent(at, false);
                        var inv = Quaternion.Inverse(pq);
                        t.localPosition = inv * (np - pp);
                        t.localRotation = inv * nq;
                        // the game's animations also turn and move its points: the copy turns with them, and moves by
                        // as much as its place was scaled (the hip at the model's side: it stays there)
                        if (live.TryGetValue(nm, out var gt))
                            links.Add(new Link { own = t, game = gt, ownRest = t.localPosition, mode = 3, k = kk,
                                                 gameRest = Quaternion.Inverse(gp.rotation) * ((Vector3)nr.GetColumn(3) - (Vector3)gp.GetColumn(3)) });
                    }
                    at = t; pp = np; pq = nq; gp = nr;
                }
            }
            foreach (var (sh, ua, fa) in new[] { ("SKL_010_LSHLD", "SKL_011_LUARM", "SKL_012_LFARM"), ("SKL_020_RSHLD", "SKL_021_RUARM", "SKL_022_RFARM") })
                if (outp.TryGetValue(sh, out var s) && outp.TryGetValue(ua, out var u) && outp.TryGetValue(fa, out var f)
                    && f.Item1.parent == u.Item1 && u.Item1.parent == s.Item1 && f.Item1.localPosition.sqrMagnitude > 1e-6f)
                    shoulders.Add(new Shoulder { sh = s.Item1, ua = u.Item1, uaRest = u.Item1.localRotation, dir = f.Item1.localPosition });
            return outp;
        }

        /// <summary>After the animations: the custom skeletons copy the pose of the game's.</summary>
        public static void Late()
        {
            Waiting();
            LateBorrow();
            LateShown();
            LateLight();
            LateEyes();
            LateFaces();
            LateLinks();
            LateGlow();
            LateHeld();
            LateAnims();
            LateShoulders();
            LateGrip();
        }

        static void LateGrip()
        {
            foreach (var a in _applied.Values)
            {
                if (a.pairs == null || a.root == null) continue;
                try { Grip(a); }
                catch (Exception e) { if (_heldErr++ < 3) Plugin.L.LogWarning("[Models] held items: " + e); }
            }
        }

        static void LateShoulders()
        {
            foreach (var a in _applied.Values)
            {
                if (a.shoulders == null) continue;
                foreach (var s in a.shoulders)
                {
                    if (s.sh == null || s.ua == null) continue;
                    var uaWorld = s.ua.rotation;
                    var now = uaWorld * s.dir;                               // where the arm points
                    var rest = s.sh.rotation * (s.uaRest * s.dir);           // where it would point at rest
                    var swing = Quaternion.FromToRotation(rest, now);
                    s.sh.rotation = Quaternion.Slerp(Quaternion.identity, swing, ShoulderFollow) * s.sh.rotation;
                    s.ua.rotation = uaWorld;                                 // the arm, just as the game sets it
                }
            }
        }

        /// <summary>What the character holds goes in the model's hands, not in its own (a model on its own skeleton has
        /// other proportions: the Survivor's hands are closer than the traitor's). The copy's points are matched to the
        /// character's by name: its bones, and the points under them the skin doesn't use (Item_R, where the traitor's
        /// axe hangs and the characters hold what they find). Things hanging from those points that show something are
        /// moved onto the copy's; items the game holds with its constraint (the traitor's axe, what the characters find)
        /// follow the copy's point (BeforeConstraint). One log line per item.</summary>
        static void LateHeld()
        {
            foreach (var a in _applied.Values)
            {
                if (a.links == null || a.root == null) continue;
                try
                {
                    if (a.pairs == null) Pair(a);
                    foreach (var (game, own) in a.pairs)
                    {
                        if (game == null || own == null) continue;
                        for (int i = game.childCount - 1; i >= 0; i--)
                        {
                            var c = game.GetChild(i);
                            if (!a.seen.Add(c.Pointer)) continue;                       // looked at already
                            if (a.ownOf.ContainsKey(c.Pointer) || c.name.StartsWith("CSR_") || c.GetComponentInChildren<Renderer>(true) == null) continue;
                            if (a.glow.Exists(g => g.fx != null && g.fx.IsChildOf(c))) continue;         // the eyes: the scene looks for them where they are
                            c.SetParent(own, false);
                            a.moved.Add((c, game));
                            Plugin.L.LogInfo($"[Models] {a.key}: {c.name} moved from {game.name} to the model's");
                        }
                    }
                }
                catch (Exception e) { if (_heldErr++ < 3) Plugin.L.LogWarning("[Models] held items: " + e); }
            }
        }

        /// <summary>The character's points with their copy: the linked bones and, under them, the points of the same name
        /// in both that the skin doesn't use.</summary>
        static void Pair(Applied a)
        {
            a.ownOf = new Dictionary<IntPtr, Transform>();
            a.pairs = new List<(Transform, Transform)>();
            foreach (var l in a.links)
                if (l.own != null && l.game != null && l.mode != 2) { a.ownOf[l.game.Pointer] = l.own; a.pairs.Add((l.game, l.own)); }
            for (int k = 0; k < a.pairs.Count; k++)
            {
                var (game, own) = a.pairs[k];
                for (int i = 0; i < game.childCount; i++)
                {
                    var c = game.GetChild(i);
                    if (a.ownOf.ContainsKey(c.Pointer)) continue;
                    var oc = own.Find("CSR_" + c.name);
                    if (oc == null || oc.GetComponentInChildren<Renderer>(true) != null) continue;
                    a.ownOf[c.Pointer] = oc;
                    a.pairs.Add((c, oc));
                }
            }
            foreach (var (g, o) in a.pairs) _copyOf[g.Pointer] = (o, a);
        }

        /// <summary>The character's points (by pointer) -> the copy's, for the game's constraint (TransformConstraint:
        /// the traitor's axe, what the characters find), which places each item on its point every frame.</summary>
        static readonly Dictionary<IntPtr, (Transform own, Applied a)> _copyOf = new();

        /// <summary>A model gone with its character (end of the match, a preview closed): its material copies go and its points
        /// are forgotten.</summary>
        static void Forget(Applied a)
        {
            if (a == null) return;
            foreach (var m in a.mats.Values) if (m != null) UnityEngine.Object.Destroy(m);
            a.mats.Clear();
            if (a.pairs == null || _copyOf.Count == 0) return;
            var gone = new List<IntPtr>();
            foreach (var kv in _copyOf) if (kv.Value.a == a) gone.Add(kv.Key);
            foreach (var k in gone) _copyOf.Remove(k);
        }

        /// <summary>Right before one of the game's constraints places its item: a point of a character wearing
        /// another model is swapped for the model's (put back when the model is taken off).</summary>
        internal static void BeforeConstraint(Ctg.Animation.TransformConstraint tc)
        {
            if (_copyOf.Count == 0) return;
            var src = tc.pairParts;
            if (src == null || !_copyOf.TryGetValue(src.transform.Pointer, out var c) || c.own == null) return;
            c.a.held[tc.Pointer] = (tc, src);
            tc.pairParts = c.own.gameObject;
            if (_heldSaid.Add(c.a.key + "|" + tc.name + "|" + src.name))
                Plugin.L.LogInfo($"[Models] {c.a.key}: {tc.name} now follows the model's {src.name}");
        }

        /// <summary>Both hands on what it holds: when the character's left hand holds the item in its right (the traitor
        /// takes his axe in both hands), the model's left arm is bent (two bones) so its hand takes the item at the same
        /// spot, as the model's hands are elsewhere. Fades in and out with how close the character's hands are.</summary>
        static void Grip(Applied a)
        {
            if (a.held.Count == 0) return;
            if (a.gripNone) return;
            if (a.gripR.game == null)
            {
                foreach (var (g, o) in a.pairs)
                {
                    if (g == null || o == null) continue;
                    if (g.name.EndsWith("Item_R")) a.gripR = (g, o);
                    else if (g.name.EndsWith("Item_L")) a.gripL = (g.parent, o.parent);
                }
                if (a.gripR.game == null || a.gripL.game == null) { a.gripNone = true; return; }   // not this skeleton
            }
            bool holding = false;
            foreach (var h in a.held.Values)
                if (h.tc != null && h.tc.gameObject.activeInHierarchy && h.src != null && h.src.transform == a.gripR.game) holding = true;
            if (!holding) return;
            Transform gR = a.gripR.game, oR = a.gripR.own, gH = a.gripL.game, oH = a.gripL.own;
            Transform oLow = oH.parent, oUp = oLow?.parent, gLow = gH.parent;
            if (oUp == null || gLow == null) return;
            // how close the character's hands are, in forearms: holding it below 0.9, apart above 1.3
            float fore = (gH.position - gLow.position).magnitude;
            float d = fore > 1e-4f ? (gH.position - gR.position).magnitude / fore : 99f;
            float w = Mathf.Clamp01((1.3f - d) / 0.4f);
            w = w * w * (3f - 2f * w);
            if (_gripSaid.Add(a.key + "|" + (w > 0.5f))) Plugin.L.LogInfo($"[Models] {a.key}: left hand {(w > 0.5f ? "on" : "off")} the held item ({d:0.00} forearms)");
            if (w <= 0f) return;
            // where the character's left hand is on the item, put on the model's
            var want = oR.TransformPoint(gR.InverseTransformPoint(gH.position));
            var wantRot = oR.rotation * (Quaternion.Inverse(gR.rotation) * gH.rotation);
            Reach(oUp, oLow, oH, Vector3.Lerp(oH.position, want, w));
            oH.rotation = Quaternion.Slerp(oH.rotation, wantRot, w);
        }

        /// <summary>Two-bone reach: bends the elbow to the distance, then turns the arm to the target.</summary>
        static void Reach(Transform up, Transform low, Transform hand, Vector3 target)
        {
            Vector3 a = up.position, b = low.position, c = hand.position;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            float dist = Mathf.Clamp((target - a).magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            Vector3 u = a - b, v = c - b;
            var n = Vector3.Cross(u, v);
            if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(u, up.forward);
            float now = Vector3.Angle(u, v);
            float want = Mathf.Acos(Mathf.Clamp((l1 * l1 + l2 * l2 - dist * dist) / (2f * l1 * l2), -1f, 1f)) * Mathf.Rad2Deg;
            low.rotation = Quaternion.AngleAxis(want - now, n.normalized) * low.rotation;
            up.rotation = Quaternion.FromToRotation(hand.position - a, target - a) * up.rotation;
        }

        static readonly HashSet<string> _gripSaid = new();
        static int _heldErr;
        static readonly HashSet<string> _heldSaid = new();

        /// <summary>A mesh's material: Sherlock's and Moriarty's bodies have several (the hair's and the skin's have other
        /// shading), so the clothes'.</summary>
        static Material MainMaterial(SkinnedMeshRenderer smr, string key)
        {
            if (IsRuler(key)) foreach (var m in smr.sharedMaterials) if (m != null && m.name.Contains("_clot")) return m;
            return smr.sharedMaterial;
        }

        /// <summary>A .glb model is seen only while the game shows its character's own meshes.</summary>
        static void LateShown()
        {
            foreach (var a in _applied.Values)
            {
                // the whole character off (a preview waiting for its photo): nothing to follow, and turning the
                // model off then would leave it off when the photo is framed
                if (a.shown.Count == 0 || a.saved.Count == 0 || a.root == null || !a.root.activeInHierarchy) continue;
                bool on = false;
                foreach (var sv in a.saved) if (sv.smr != null && sv.smr.enabled && sv.smr.gameObject.activeInHierarchy) { on = true; break; }
                foreach (var r in a.shown) if (r != null && r.enabled != on) r.enabled = on;
            }
        }

        static readonly int FadeId = Shader.PropertyToID("_Saturation");
        static readonly Dictionary<int, List<(int id, bool colour)>> _lightIds = new();   // by shader
        static MaterialPropertyBlock _light, _over;
        static readonly List<float> _values = new();

        /// <summary>The game lights each character through its material, every frame: the room's colours, the murder scene's
        /// (with a direction of its own), how it dissolves. A .glb's materials are copies: they take it from the
        /// character's.</summary>
        static void LateLight()
        {
            foreach (var a in _applied.Values)
            {
                a.relit = false;
                if (a.shown.Count == 0 || a.root == null || !a.root.activeInHierarchy || !ReadLight(a)) continue;
                a.relit = true;
                _light ??= new MaterialPropertyBlock();
                _light.Clear();
                SetLight(a, _light);
                foreach (var r in a.shown) if (r != null) r.SetPropertyBlock(_light);     // (the eyes: TintEyes, after this)
            }
        }

        /// <summary>The room's lights and shadows reach it as they do the character.</summary>
        static void LitAs(SkinnedMeshRenderer smr, List<Saved> saved)
        {
            if (saved.Count == 0) return;
            var g = saved[0].smr;
            smr.shadowCastingMode = g.shadowCastingMode;
            smr.receiveShadows = g.receiveShadows;
            smr.lightProbeUsage = g.lightProbeUsage;
            smr.reflectionProbeUsage = g.reflectionProbeUsage;
            smr.probeAnchor = g.probeAnchor;
            smr.renderingLayerMask = g.renderingLayerMask;
        }

        /// <summary>What of a shader's isn't a picture nor the model's own colours. (The eyes have their own way, and what
        /// takes the colour out of the characters on the board the game sets on the .glb's too.)</summary>
        static List<(int id, bool colour)> LightIds(Shader sh)
        {
            if (_lightIds.TryGetValue(sh.GetInstanceID(), out var ids)) return ids;
            _lightIds[sh.GetInstanceID()] = ids = new();
            for (int i = 0; i < sh.GetPropertyCount(); i++)
            {
                var type = sh.GetPropertyType(i);
                string n = sh.GetPropertyName(i);
                if (type == UnityEngine.Rendering.ShaderPropertyType.Texture || n.Contains("_Eye") || n is "_Saturation" or "_Saturation_RGB" or "_BaseColor" or "_Color") continue;
                ids.Add((Shader.PropertyToID(n), type is UnityEngine.Rendering.ShaderPropertyType.Color or UnityEngine.Rendering.ShaderPropertyType.Vector));
            }
            return ids;
        }

        /// <summary>Takes the values from the character. True if any changed.</summary>
        static bool ReadLight(Applied a)
        {
            SkinnedMeshRenderer on = null; Material m = null;
            foreach (var sv in a.saved) if (sv.smr != null && (m = MainMaterial(sv.smr, a.key)) != null) { on = sv.smr; break; }
            if (m == null) return false;
            _values.Clear();
            foreach (var (id, colour) in LightIds(m.shader))
                if (colour) { var v = m.GetVector(id); _values.Add(v.x); _values.Add(v.y); _values.Add(v.z); _values.Add(v.w); }
                else _values.Add(m.GetFloat(id));
            // the murder scene also takes the colour out of the character for a moment, over its material (0: not set, or all)
            float fade = 0f;
            if (on.HasPropertyBlock()) { on.GetPropertyBlock(_over ??= new MaterialPropertyBlock()); fade = _over.GetFloat(FadeId); }
            else a.faded = false;
            if (fade > 0f) a.faded = true;
            _values.Add(a.faded ? fade : -1f);

            bool same = a.light != null && a.light.Length == _values.Count;
            for (int i = 0; same && i < a.light.Length; i++) same = a.light[i] == _values[i];
            if (same) return false;
            a.light = _values.ToArray();
            a.lightIds = LightIds(m.shader);
            return true;
        }

        static void SetLight(Applied a, MaterialPropertyBlock to)
        {
            if (a.light == null) return;
            int k = 0;
            foreach (var (id, colour) in a.lightIds)
                if (colour) { to.SetVector(id, new Vector4(a.light[k], a.light[k + 1], a.light[k + 2], a.light[k + 3])); k += 4; }
                else to.SetFloat(id, a.light[k++]);
            if (a.faded) to.SetFloat(FadeId, a.light[k]);
        }

        /// <summary>Whole: the iris and the white in one piece, told apart by their colour.</summary>
        internal enum Eye { None, White, Iris, Pupil, Shine, Whole }

        // Names of the parts of the eyes: VRoid's (EyeWhite, EyeIris, EyeHighlight), DAZ's (Sclera, Irises, Pupils), MMD's
        // in Japanese and Chinese, and the plain ones (Eye_L, Eyeball...). What goes around the eye isn't part of it.
        static readonly string[] AroundEye = { "brow", "lash", "lid", "line", "shadow", "socket", "moist", "occlu", "cornea", "tear", "wear", "glass",
                                               "patch", "lacrimal", "extra", "\u7709", "\u776b", "\u5f71", "\u7dda", "\u7ebf", "\u6d99", "\u307e\u3064", "\u307e\u3076" },
                                 EyeWords = { "eye", "iris", "pupil", "sclera", "\u76ee", "\u773c", "\u77b3", "\u8679" },
                                 ShineWords = { "highlight", "hilight", "catchlight", "eyelight", "shine", "spec", "reflect", "\u30cf\u30a4\u30e9\u30a4\u30c8", "\u9ad8\u5149" },
                                 WhiteWords = { "white", "sclera", "\u767d" },
                                 PupilWords = { "pupil", "\u77b3\u5b54" },
                                 IrisWords = { "iris", "\u77b3", "\u8679", "\u9ed2\u76ee", "\u9ed1\u773c" };

        static Eye EyePart(string name)
        {
            string n = name.ToLowerInvariant();
            bool Has(string[] words) { foreach (var w in words) if (n.Contains(w)) return true; return false; }
            if (!Has(EyeWords) || Has(AroundEye)) return Eye.None;
            return Has(ShineWords) ? Eye.Shine : Has(WhiteWords) ? Eye.White : Has(PupilWords) ? Eye.Pupil : Has(IrisWords) ? Eye.Iris : Eye.Whole;
        }

        /// <summary>Which part of the eyes each of a .glb's parts is, by its material's name (or, if none of them says, by its
        /// mesh's).</summary>
        internal static Eye[] EyeParts(Glb.Model model)
        {
            var eyes = new Eye[model.parts.Count];
            bool any = false;
            foreach (bool byMesh in new[] { false, true })
            {
                for (int i = 0; i < eyes.Length && (!byMesh || !any); i++) eyes[i] = EyePart((byMesh ? model.parts[i].name : model.parts[i].material) ?? "");
                foreach (var e in eyes) any |= e != Eye.None;
            }
            if (!any) return eyes;

            // only what is as small as an eye and up in the head (a character can be called Iris)
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var part in model.parts) for (int v = 1; v < part.pos.Length; v += 3) { lo = Math.Min(lo, part.pos[v]); hi = Math.Max(hi, part.pos[v]); }
            for (int i = 0; i < eyes.Length; i++)
            {
                if (eyes[i] == Eye.None) continue;
                float a = float.MaxValue, b = float.MinValue;
                foreach (int v in model.parts[i].tris) { float y = model.parts[i].pos[v * 3 + 1]; a = Math.Min(a, y); b = Math.Max(b, y); }
                if (b - a > (hi - lo) * 0.15f || a + b < lo + hi) eyes[i] = Eye.None;
            }

            // the plain "eye" is what the others leave: the iris, if only the white has its own name, or the other way round
            bool Any(Eye e) => Array.IndexOf(eyes, e) >= 0;
            void Turn(Eye from, Eye to) { for (int i = 0; i < eyes.Length; i++) if (eyes[i] == from) eyes[i] = to; }
            if (Any(Eye.Iris)) Turn(Eye.Whole, Any(Eye.White) ? Eye.None : Eye.White);
            else if (Any(Eye.White)) Turn(Any(Eye.Whole) ? Eye.Whole : Eye.Pupil, Eye.Iris);
            return eyes;
        }

        static readonly int EyeWhiteId = Shader.PropertyToID("_Color_Eye_Base"), EyeIrisId = Shader.PropertyToID("_Color_Eye"),
                            EyeShineId = Shader.PropertyToID("_Color_Eye_Hilight"), TintId = Shader.PropertyToID("_Saturation_RGB"), ColorTexId = Shader.PropertyToID("_Tex2D_Color"),
                            EyeXId = Shader.PropertyToID("_X_Position"), EyeYId = Shader.PropertyToID("_Y_Position"), EyeSizeId = Shader.PropertyToID("_EyeSize");
        static MaterialPropertyBlock _block;

        /// <summary>How the character's own eyes are now: their colours and how the iris is (x and y: where it looks; z:
        /// its size), in its material or, while a scene animates them, in its renderer's block (which gives plain
        /// zeros for what it doesn't have). False: it has no eyes.</summary>
        static bool GameEyes(Applied a, out Color white, out Color iris, out Color shine, out Vector3 look)
        {
            white = iris = shine = default; look = default;
            _block ??= new MaterialPropertyBlock();
            foreach (var sv in a.saved)
            {
                if (sv.smr == null) continue;
                foreach (var m in sv.smr.sharedMaterials)
                {
                    if (m == null || !m.HasProperty(EyeWhiteId)) continue;
                    sv.smr.GetPropertyBlock(_block);
                    white = _block.GetColor(EyeWhiteId);
                    if (white.maxColorComponent > 0f)
                    {
                        iris = _block.GetColor(EyeIrisId); shine = _block.GetColor(EyeShineId);
                        look = new Vector3(_block.GetFloat(EyeXId), _block.GetFloat(EyeYId), _block.GetFloat(EyeSizeId));
                    }
                    else
                    {
                        white = m.GetColor(EyeWhiteId); iris = m.GetColor(EyeIrisId); shine = m.GetColor(EyeShineId);
                        look = new Vector3(m.GetFloat(EyeXId), m.GetFloat(EyeYId), m.GetFloat(EyeSizeId));
                    }
                    return true;
                }
            }
            return false;
        }

        /// <summary>In the murder scene Moriarty snaps his fingers and the killer's eyes change: the iris flares up red,
        /// shrinks and pops, the white turns black and the shine goes out. A .glb's eyes do the same, following the
        /// character's own.</summary>
        static void LateEyes()
        {
            foreach (var a in _applied.Values)
            {
                if (a.killer) { if (a.relit) KillerEyes(a); continue; }
                if (!a.eyesFollow || a.root == null || !GameEyes(a, out var white, out var iris, out var shine, out var look)) continue;
                look -= a.eyesRest.look;
                float w = Left(white, a.eyesRest.white), s = Left(shine, a.eyesRest.shine);
                // the scene takes the iris's red from a few units to 256: each time it doubles counts the same
                float red = Mathf.InverseLerp(Mathf.Log(a.eyesRest.iris.r + 1f), Mathf.Log(250f), Mathf.Log(Mathf.Max(iris.r, 0.01f)));
                bool on = red > 0f || w < 0.9f;
                if (on || a.eyesOn || a.relit) TintEyes(a, on, red, w, s);
                a.eyesOn = on;

                bool moved = look.sqrMagnitude > 1e-8f;
                if (!moved && !a.eyesMoved) continue;
                a.eyesMoved = moved;
                foreach (var (r, _, _) in a.eyes) if (r != null) Look(r, look);
            }
        }

        static void TintEyes(Applied a, bool on, float red, float w, float s)
        {
            _block ??= new MaterialPropertyBlock();
            foreach (var (r, part, turn) in a.eyes)
            {
                if (r == null) continue;
                _block.Clear();
                SetLight(a, _block);
                if (turn != null)
                {
                    r.sharedMesh = red > 0f ? turn.mesh : turn.own;
                    if (red > 0f)
                    {
                        _block.SetTexture(ColorTexId, turn.steps[Mathf.CeilToInt(red * RedSteps) - 1]);
                        // only the red flares up (or a blue iris would go pink), while the white is still bright; it settles as that
                        // goes dark. An eye in one piece doesn't: its white would flare up too (what's left, TurnRed takes off it)
                        _block.SetColor(TintId, new Color(Mathf.Lerp(1f, RedGlow + (part == Eye.Whole ? 0f : 11f) * w, Mathf.Pow(red, 1.5f)), 1f, 1f, 1f));
                    }
                }
                else if (part == Eye.White) { if (on) _block.SetColor(TintId, Color.white * w); }
                else r.forceRenderingOff = on && s < 0.5f;                      // (the game's fades to nothing, not to black)
                r.SetPropertyBlock(_block);
            }
        }

        const float GlowAhead = 0.01f;                                          // how far in front of the iris the glow goes

        /// <summary>At the snap the game lights up the character's eyes with an effect on each one. On a .glb they would be
        /// inside its head: finds where its own eyes are, for LateGlow to put them there (they stay under the character's
        /// bones, where the scene looks for them).</summary>
        static void FindGlow(Applied a, Glb.Model model, Mesh[] meshes, Eye[] eyes, Dictionary<string, Matrix4x4> rest,
                             Dictionary<string, Transform> live, Transform[] bones, Matrix4x4[] bind)
        {
            var by = IrisBy(eyes);
            float mid = Middle(model, eyes, by);
            Vector3[] lo = { Vector3.positiveInfinity, Vector3.positiveInfinity }, hi = { Vector3.negativeInfinity, Vector3.negativeInfinity };
            var bone = new[] { -1, -1 };
            for (int i = 0; i < eyes.Length; i++)
            {
                if (eyes[i] != by || meshes[i] == null) continue;
                var p = model.parts[i];
                Vector3[] verts = meshes[i].vertices;
                foreach (int v in p.tris)
                {
                    int e = p.pos[v * 3] < mid ? 0 : 1;
                    lo[e] = Vector3.Min(lo[e], verts[v]); hi[e] = Vector3.Max(hi[e], verts[v]);
                    if (bone[e] >= 0) continue;
                    int most = 0;
                    for (int k = 1; k < 4; k++) if (p.boneW[v * 4 + k] > p.boneW[v * 4 + most]) most = k;
                    bone[e] = p.boneIdx[v * 4 + most];
                }
            }
            for (int e = 0; e < 2; e++)
            {
                if (bone[e] < 0) continue;
                var at = new Vector3((lo[e].x + hi[e].x) * 0.5f, (lo[e].y + hi[e].y) * 0.5f, hi[e].z + GlowAhead);
                Transform fx = null; float near = float.MaxValue;
                foreach (var (side, name) in new[] { ("Left", "SKL_506_Left_EYE"), ("Right", "SKL_507_Right_EYE") })
                {
                    if (!live.TryGetValue("Eff_Ctg_chr_killereye01_" + side, out var t) || !rest.TryGetValue(name, out var eye)) continue;
                    float far = Mathf.Abs(eye.m03 - at.x);
                    if (far < near) { near = far; fx = t; }
                }
                if (fx != null) a.glow.Add((fx, fx.localPosition, bones[bone[e]], bind[bone[e]].MultiplyPoint3x4(at)));
            }
        }

        static void LateGlow()
        {
            foreach (var a in _applied.Values)
                foreach (var g in a.glow)
                    if (g.fx != null && g.bone != null) g.fx.position = g.bone.TransformPoint(g.at);
        }

        /// <summary>A preview's eyes as the murder scene leaves them (for the pictures of the killer).</summary>
        internal static void PreviewKiller(Preview pv)
        {
            if (pv == null || !_applied.TryGetValue(pv.appliedId, out var a)) return;
            a.killer = true;
            KillerEyes(a);
        }

        static void KillerEyes(Applied a) => TintEyes(a, true, 1f, 0.1f, 0f);

        // The iris moves with shapes in the eyes' meshes, a pair for each way it goes (a shape's weight can't be negative)
        static readonly string[] Shapes = { "x+", "x-", "y+", "y-", "size+", "size-" };
        const float ShapeAt = 0.2f;                                             // the game's value a whole shape stands for

        static void Look(SkinnedMeshRenderer r, Vector3 look)
        {
            if (r.sharedMesh == null || r.sharedMesh.GetBlendShapeIndex(Shapes[0]) != 0) return;
            for (int i = 0; i < Shapes.Length; i++)
                r.SetBlendShapeWeight(i, Mathf.Clamp01((i % 2 == 0 ? look[i / 2] : -look[i / 2]) / ShapeAt) * 100f);
        }

        /// <summary>Gives the iris (and its pupil) the shapes it moves with. Only one in front of a whole white: cut out of
        /// the same surface as the white, it would leave a hole.</summary>
        static void EyeShapes(Glb.Model model, Mesh[] meshes, Vector3[][] verts)
        {
            static (int, int, int) At(Vector3 p) => ((int)Math.Round(p.x * 1e5), (int)Math.Round(p.y * 1e5), (int)Math.Round(p.z * 1e5));
            var eyes = new List<(int i, Eye part, HashSet<int> used)>();
            var parts = EyeParts(model);
            for (int i = 0; i < parts.Length; i++) if (parts[i] != Eye.None) eyes.Add((i, parts[i], new HashSet<int>(model.parts[i].tris)));
            if (Array.IndexOf(parts, Eye.Iris) < 0) return;
            float mid = Middle(model, parts, Eye.Iris);
            int EyeOf(int i, int v) => model.parts[i].pos[v * 3] < mid ? 0 : 1;
            var iris = new List<(Vector3 p, int e)>();
            var whites = new HashSet<(int, int, int)>();
            foreach (var (i, part, used) in eyes)
                foreach (int v in used)
                    if (part == Eye.Iris) iris.Add((verts[i][v], EyeOf(i, v)));
                    else if (part == Eye.White) whites.Add(At(verts[i][v]));

            // each eye's iris: its centre and its width
            var lo = new[] { Vector3.positiveInfinity, Vector3.positiveInfinity };
            var hi = new[] { Vector3.negativeInfinity, Vector3.negativeInfinity };
            int shared = 0;
            foreach (var (p, e) in iris)
            {
                lo[e] = Vector3.Min(lo[e], p); hi[e] = Vector3.Max(hi[e], p);
                if (whites.Contains(At(p))) shared++;
            }
            if (shared > 2) return;

            // and which way it faces: on a face that curves back it is at an angle, and it has to move along itself
            // (straight sideways, it would sink into the white)
            var facing = new Vector3[2];
            foreach (var (i, part, _) in eyes)
            {
                if (part != Eye.Iris) continue;
                var t = model.parts[i].tris;
                for (int k = 0; k + 2 < t.Length; k += 3)
                {
                    Vector3 a = verts[i][t[k]], n = Vector3.Cross(verts[i][t[k + 1]] - a, verts[i][t[k + 2]] - a);
                    facing[EyeOf(i, t[k])] += n.z < 0f ? -n : n;
                }
            }

            // the white behind each one, which the iris follows as it moves (a flat path would sink into a round one)
            var behind = new Relief[2];
            for (int e = 0; e < 2; e++)
            {
                if (hi[e].x <= lo[e].x) continue;
                var round = new Vector3(hi[e].x - lo[e].x, hi[e].x - lo[e].x, 0f);
                behind[e] = new Relief(lo[e] - round, hi[e] + round);
                foreach (var (i, part, _) in eyes) if (part == Eye.White) { var vs = verts[i]; behind[e].Add(model.parts[i].tris, v => vs[v]); }
            }

            // up and down it moves as much as the eye is open: with narrow eyes it would go behind the eyelid
            var (low, high) = Open(model, parts, Eye.Iris, new Vector2[] { lo[0], lo[1] }, new Vector2[] { hi[0], hi[1] }, (i, v) => verts[i][v]);
            float open = (high - low) * 0.5f;

            foreach (var (i, part, used) in eyes)
            {
                if (meshes[i] == null || part != Eye.Iris && part != Eye.Pupil) continue;
                Vector3[][] d = new Vector3[Shapes.Length][], halfway = new Vector3[Shapes.Length][];
                for (int k = 0; k < d.Length; k++) { d[k] = new Vector3[verts[i].Length]; halfway[k] = new Vector3[verts[i].Length]; }
                foreach (int v in used)
                {
                    var p = verts[i][v];
                    int e = EyeOf(i, v);
                    if (behind[e] == null) continue;
                    float width = hi[e].x - lo[e].x;
                    var n = facing[e].normalized;
                    // the game's looking values: 1 is 2.5 irises, x to its right, y down
                    float far = 2.5f * width * ShapeAt, z = Mathf.Max(n.z, 0.3f);
                    var x = new Vector3(far, 0f, -far * n.x / z);
                    var y = new Vector3(0f, -far, far * n.y / z) * open;
                    var size = (p - (lo[e] + hi[e]) * 0.5f) * ShapeAt;
                    float from = behind[e].At(p.x, p.y);
                    Vector3 Along(Vector3 move)
                    {
                        float to = behind[e].At(p.x + move.x, p.y + move.y);
                        if (from > float.NegativeInfinity && to > float.NegativeInfinity) move.z = to - from;
                        return move;
                    }
                    var moves = new[] { x, -x, y, -y, size, -size };
                    for (int k = 0; k < moves.Length; k++) { d[k][v] = Along(moves[k]); halfway[k][v] = Along(moves[k] * 0.5f); }
                }
                for (int k = 0; k < d.Length; k++)
                {
                    meshes[i].AddBlendShapeFrame(Shapes[k], 50f, Px.Il2(halfway[k]), null, null);
                    meshes[i].AddBlendShapeFrame(Shapes[k], 100f, Px.Il2(d[k]), null, null);
                }
            }
        }

        const int RedSteps = 8, EyeSide = 256;
        const float RedGlow = 5f;                                               // how much TintEyes brightens the red of an iris all red

        /// <summary>An iris (or its pupil) turning red: a picture of it in a few steps, from almost its own colours to all
        /// red, and a copy of the mesh with the coordinates for it.</summary>
        internal class Red
        {
            public Texture2D[] steps; public Mesh own, mesh;
        }

        /// <summary>An eye's part seen from the front: a square for each eye (lo to hi: what it takes in of the model) with
        /// the colours the part has there. Not every model has its iris drawn in its texture: some only take plain colours
        /// from it, a point for each piece.</summary>
        class EyeFront
        {
            public Color32[] px; public Vector2[] uv;
            public readonly Vector2[] lo = { Vector2.positiveInfinity, Vector2.positiveInfinity }, hi = { Vector2.negativeInfinity, Vector2.negativeInfinity };
        }

        /// <summary>The pixels of a side x side square that a triangle takes in: which, and how much of each corner.</summary>
        static void Fill(float[] x, float[] y, int side, Action<int, float, float, float> pixel)
        {
            float area = (x[1] - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (y[1] - y[0]);
            if (Math.Abs(area) < 1e-6f) return;
            int xa = Math.Max(0, (int)Math.Min(x[0], Math.Min(x[1], x[2]))), xb = Math.Min(side - 1, (int)Math.Ceiling(Math.Max(x[0], Math.Max(x[1], x[2]))));
            int ya = Math.Max(0, (int)Math.Min(y[0], Math.Min(y[1], y[2]))), yb = Math.Min(side - 1, (int)Math.Ceiling(Math.Max(y[0], Math.Max(y[1], y[2]))));
            for (int py = ya; py <= yb; py++)
                for (int px = xa; px <= xb; px++)
                {
                    float a = ((x[1] - px) * (y[2] - py) - (x[2] - px) * (y[1] - py)) / area;
                    float b = ((x[2] - px) * (y[0] - py) - (x[0] - px) * (y[2] - py)) / area, c = 1f - a - b;
                    if (a >= -1e-4f && b >= -1e-4f && c >= -1e-4f) pixel(py * side + px, a, b, c);
                }
        }

        /// <summary>How far to the front a surface comes, seen from there, in a square between two points of the model.
        /// front: nothing further than this counts.</summary>
        class Relief
        {
            readonly Vector2 lo, hi;
            public readonly float[] z = new float[EyeSide * EyeSide];
            public Relief(Vector2 lo, Vector2 hi) { this.lo = lo; this.hi = hi; for (int i = 0; i < z.Length; i++) z[i] = float.NegativeInfinity; }

            public void Add(int[] tris, Func<int, Vector3> at, float front = float.PositiveInfinity)
            {
                float[] x = new float[3], y = new float[3];
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    Vector3 p = at(tris[t]), q = at(tris[t + 1]), r = at(tris[t + 2]);
                    if (Math.Max(p.x, Math.Max(q.x, r.x)) < lo.x || Math.Min(p.x, Math.Min(q.x, r.x)) > hi.x ||
                        Math.Max(p.y, Math.Max(q.y, r.y)) < lo.y || Math.Min(p.y, Math.Min(q.y, r.y)) > hi.y) continue;
                    x[0] = X(p.x); x[1] = X(q.x); x[2] = X(r.x); y[0] = Y(p.y); y[1] = Y(q.y); y[2] = Y(r.y);
                    Fill(x, y, EyeSide, (i, a, b, c) =>
                    {
                        float d = a * p.z + b * q.z + c * r.z;
                        if (d <= front && d > z[i]) z[i] = d;
                    });
                }
            }
            float X(float x) => (x - lo.x) / (hi.x - lo.x) * (EyeSide - 1);
            float Y(float y) => (y - lo.y) / (hi.y - lo.y) * (EyeSide - 1);

            /// <summary>At a point (minus infinity: there is nothing).</summary>
            public float At(float x, float y)
            {
                x = X(x); y = Y(y);
                int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
                if (ix < 0 || iy < 0 || ix > EyeSide - 2 || iy > EyeSide - 2) return float.NegativeInfinity;
                int i = iy * EyeSide + ix;
                float fx = x - ix, fy = y - iy;
                return (z[i] * (1f - fx) + z[i + 1] * fx) * (1f - fy) + (z[i + EyeSide] * (1f - fx) + z[i + EyeSide + 1] * fx) * fy;
            }
        }

        static Vector3 PosOf(Glb.Part part, int v) => new Vector3 { x = part.pos[v * 3], y = part.pos[v * 3 + 1], z = part.pos[v * 3 + 2] };

        static EyeFront FrontOf(Glb.Part part, Texture2D tex, float mid)
        {
            var f = new EyeFront { px = new Color32[EyeSide * 2 * EyeSide], uv = new Vector2[part.pos.Length / 3] };
            int EyeOf(int t) => part.pos[part.tris[t] * 3] + part.pos[part.tris[t + 1] * 3] + part.pos[part.tris[t + 2] * 3] < mid * 3f ? 0 : 1;
            for (int t = 0; t + 2 < part.tris.Length; t += 3)
                for (int k = 0, e = EyeOf(t); k < 3; k++)
                {
                    int v = part.tris[t + k] * 3;
                    f.lo[e] = new Vector2 { x = Math.Min(f.lo[e].x, part.pos[v]), y = Math.Min(f.lo[e].y, part.pos[v + 1]) };
                    f.hi[e] = new Vector2 { x = Math.Max(f.hi[e].x, part.pos[v]), y = Math.Max(f.hi[e].y, part.pos[v + 1]) };
                }
            var src = tex != null && part.uv != null ? Px.Get(tex) : null;
            int tw = src != null ? tex.width : 1, th = src != null ? tex.height : 1;
            var own = Glb.Shown(part.color);
            var flat = (Color32)new Color(own[0], own[1], own[2], own[3]);
            var near = new float[f.px.Length];
            for (int i = 0; i < near.Length; i++) near[i] = float.NegativeInfinity;
            float[] x = new float[3], y = new float[3], z = new float[3], tu = new float[3], tv = new float[3];
            for (int t = 0; t + 2 < part.tris.Length; t += 3)
            {
                int e = EyeOf(t);
                for (int k = 0; k < 3; k++)
                {
                    int v = part.tris[t + k];
                    // (a margin of 2 pixels: the two squares must not mix)
                    x[k] = 2f + (part.pos[v * 3] - f.lo[e].x) / Math.Max(f.hi[e].x - f.lo[e].x, 1e-6f) * (EyeSide - 5);
                    y[k] = 2f + (part.pos[v * 3 + 1] - f.lo[e].y) / Math.Max(f.hi[e].y - f.lo[e].y, 1e-6f) * (EyeSide - 5);
                    z[k] = part.pos[v * 3 + 2];
                    if (src != null) { tu[k] = part.uv[v * 2]; tv[k] = part.uv[v * 2 + 1]; }
                    f.uv[v] = new Vector2 { x = (e * EyeSide + x[k] + 0.5f) / (EyeSide * 2), y = (y[k] + 0.5f) / EyeSide };
                }
                Fill(x, y, EyeSide, (at, a, b, c) =>
                {
                    float d = a * z[0] + b * z[1] + c * z[2];
                    int i = at / EyeSide * EyeSide * 2 + e * EyeSide + at % EyeSide;
                    if (d <= near[i]) return;
                    var color = flat;
                    if (src != null)
                    {
                        int u = (int)Math.Floor((a * tu[0] + b * tu[1] + c * tu[2]) * tw), v = (int)Math.Floor((a * tv[0] + b * tv[1] + c * tv[2]) * th);
                        color = src[((v % th + th) % th) * tw + (u % tw + tw) % tw];
                    }
                    if (color.a < 128 && near[i] > float.NegativeInfinity) return;       // (what it lets through is seen)
                    near[i] = d; f.px[i] = color;
                });
            }
            // its edges carry on a little outside, for when the picture is seen smaller
            for (int pass = 0; pass < 2; pass++)
            {
                var had = (float[])near.Clone();
                for (int i = EyeSide * 2; i < near.Length - EyeSide * 2; i++)
                {
                    if (had[i] > float.NegativeInfinity) continue;
                    foreach (int n in new[] { i - 1, i + 1, i - EyeSide * 2, i + EyeSide * 2 })
                        if (had[n] > float.NegativeInfinity && (Math.Abs(n - i) > 1 || n / EyeSide == i / EyeSide)) { near[i] = had[n]; f.px[i] = f.px[n]; break; }
                }
            }
            return f;
        }

        /// <summary>The white of an eye in one piece (0 to 1): light and with little colour.</summary>
        static float WhiteOf(Color32 c)
        {
            float max = Math.Max(c.r, Math.Max(c.g, c.b)) / 255f, min = Math.Min(c.r, Math.Min(c.g, c.b)) / 255f;
            return FM.SmoothStep(0f, 1f, (max - 0.55f) / 0.15f) * FM.SmoothStep(1f, 0f, ((max - min) / Math.Max(max, 0.01f) - 0.2f) / 0.15f);
        }

        // The game's own iris: how bright each point of it is (dark from the top to the middle, its pupil, its edge and a light
        // below). Its picture has the iris in green, in the middle of it.
        static readonly int GameIrisId = Shader.PropertyToID("_Tex2D_Eye_Hilight");
        static Func<float, float, float> GameIris(Applied a, float[] lin)
        {
            Texture tex = null;
            foreach (var sv in a.saved)
                if (sv.smr != null) foreach (var m in sv.smr.sharedMaterials) if (m != null && m.HasProperty(GameIrisId)) tex ??= m.GetTexture(GameIrisId);
            var px = tex != null ? Roster.TexPixels(tex, EyeSide, EyeSide) : null;
            int xa = EyeSide, xb = 0, ya = EyeSide, yb = 0;
            for (int i = 0; px != null && i < px.Length; i++)
                if (px[i].g > 128) { int x = i % EyeSide, y = i / EyeSide; xa = Math.Min(xa, x); xb = Math.Max(xb, x); ya = Math.Min(ya, y); yb = Math.Max(yb, y); }
            if (xb <= xa || yb <= ya) return null;
            return (x, y) =>
            {
                float r = (float)Math.Sqrt(x * x + y * y);
                if (r > 0.97f) { x *= 0.97f / r; y *= 0.97f / r; }
                x = (xa + xb + x * (xb - xa)) * 0.5f; y = (ya + yb + y * (yb - ya)) * 0.5f;
                int ix = (int)x, iy = (int)y;
                float fx = x - ix, fy = y - iy;
                float At(int dx, int dy) => lin[px[Math.Min(iy + dy, EyeSide - 1) * EyeSide + Math.Min(ix + dx, EyeSide - 1)].r];
                return (At(0, 0) * (1f - fx) + At(1, 0) * fx) * (1f - fy) + (At(0, 1) * (1f - fx) + At(1, 1) * fx) * fy;
            };
        }

        /// <summary>How much of the irises shows between the eyelids: from where to where of their height (-1 to 1). The most of
        /// both eyes, as hair can be over one.</summary>
        static (float low, float high) Open(Glb.Model model, Eye[] eyes, Eye by, Vector2[] lo, Vector2[] hi, Func<int, int, Vector3> at)
        {
            float[] lows = { 1f, 1f }, highs = { -1f, -1f };
            System.Threading.Tasks.Parallel.For(0, 2, e =>
            {
                if (!(hi[e].x > lo[e].x && hi[e].y > lo[e].y)) return;
                Relief own = new(lo[e], hi[e]), lids = new(lo[e], hi[e]);
                float front = float.NegativeInfinity;
                for (int i = 0; i < eyes.Length; i++) { int k = i; if (eyes[i] == by) own.Add(model.parts[i].tris, v => at(k, v)); }
                foreach (float z in own.z) front = Math.Max(front, z);
                front += (hi[e].x - lo[e].x) * 0.5f;                            // (further out it's hair)
                for (int i = 0; i < eyes.Length; i++) { int k = i; if (eyes[i] == Eye.None) lids.Add(model.parts[i].tris, v => at(k, v), front); }
                for (int y = 0; y < EyeSide; y++)
                {
                    int there = 0, seen = 0;
                    for (int i = y * EyeSide; i < (y + 1) * EyeSide; i++)
                        if (own.z[i] > float.NegativeInfinity) { there++; if (lids.z[i] <= own.z[i]) seen++; }
                    if (there == 0 || seen * 3 < there) continue;
                    float v = y * 2f / (EyeSide - 1) - 1f;
                    lows[e] = Math.Min(lows[e], v); highs[e] = Math.Max(highs[e], v);
                }
            });
            float low = Math.Min(lows[0], lows[1]), high = Math.Max(highs[0], highs[1]);
            return high - low < 0.4f ? (-1f, 1f) : (low, high);                 // (closed eyes, or covered)
        }

        /// <summary>Which of the eyes' parts say where the iris is.</summary>
        static Eye IrisBy(Eye[] eyes) => Array.IndexOf(eyes, Eye.Iris) >= 0 ? Eye.Iris : Array.IndexOf(eyes, Eye.Whole) >= 0 ? Eye.Whole : Eye.Pupil;

        /// <summary>Where one eye ends and the other starts, across the model (with only one eye: past it). NaN without any.</summary>
        static float Middle(Glb.Model model, Eye[] eyes, Eye by)
        {
            float xa = float.MaxValue, xb = float.MinValue;
            for (int i = 0; i < eyes.Length; i++)
                if (eyes[i] == by) foreach (int v in model.parts[i].tris) { float x = model.parts[i].pos[v * 3]; xa = Math.Min(xa, x); xb = Math.Max(xb, x); }
            if (xb <= xa) return float.NaN;
            float mid = (xa + xb) * 0.5f;
            for (int i = 0; i < eyes.Length; i++)
            {
                var p = model.parts[i];
                for (int t = 0; eyes[i] == by && t + 2 < p.tris.Length; t += 3)
                {
                    float x0 = p.pos[p.tris[t] * 3], x1 = p.pos[p.tris[t + 1] * 3], x2 = p.pos[p.tris[t + 2] * 3];
                    if (Math.Min(x0, Math.Min(x1, x2)) < mid && Math.Max(x0, Math.Max(x1, x2)) > mid) return xb + 1f;   // the middle is inside it
                }
            }
            return mid;
        }

        /// <summary>Makes a model's irises turn red as the game's: the light in them grows, so what is bright in the game's own
        /// iris turns red first and from there it spreads to what is dark. All red, they look as the game's. (For each part,
        /// null: not an iris.)</summary>
        static Red[] TurnRed(Applied a, Custom c, Glb.Model model, Mesh[] meshes, Eye[] eyes)
        {
            var reds = new Red[eyes.Length];
            var lin = new float[256];
            for (int i = 0; i < 256; i++) lin[i] = Mathf.GammaToLinearSpace(i / 255f);
            var iris = GameIris(a, lin);
            var by = IrisBy(eyes);
            float mid = Middle(model, eyes, by);
            if (iris == null || float.IsNaN(mid)) return reds;

            var fronts = new EyeFront[eyes.Length];
            for (int i = 0; i < eyes.Length; i++)
                if (meshes[i] != null && eyes[i] is Eye.Iris or Eye.Pupil or Eye.Whole)
                    fronts[i] = FrontOf(model.parts[i], model.parts[i].image >= 0 && model.parts[i].image < c.tex.Length ? c.tex[model.parts[i].image] : null, mid);

            // each eye's iris: its middle and its radius (across and up), from how it spreads (a disc's is half its radius)
            var at = new Vector2[2]; var half = new Vector2[2];
            for (int e = 0; e < 2; e++)
            {
                double n = 0, sx = 0, sy = 0, sxx = 0, syy = 0;
                for (int i = 0; i < eyes.Length; i++)
                {
                    var f = fronts[i];
                    if (f == null || eyes[i] != by || f.hi[e].x < f.lo[e].x) continue;
                    double ux = (f.hi[e].x - f.lo[e].x) / (EyeSide - 5), uy = (f.hi[e].y - f.lo[e].y) / (EyeSide - 5);
                    for (int py = 0; py < EyeSide; py++)
                        for (int px = 0; px < EyeSide; px++)
                        {
                            var col = f.px[py * EyeSide * 2 + e * EyeSide + px];
                            if (col.a < 128) continue;
                            double k = ux * uy * (by == Eye.Whole ? 1f - WhiteOf(col) : 1f), x = f.lo[e].x + (px - 2) * ux, y = f.lo[e].y + (py - 2) * uy;
                            n += k; sx += k * x; sy += k * y; sxx += k * x * x; syy += k * y * y;
                        }
                }
                if (n <= 0) continue;
                at[e] = new Vector2((float)(sx / n), (float)(sy / n));
                half[e] = new Vector2(2f * (float)Math.Sqrt(Math.Max(sxx / n - sx / n * sx / n, 0)), 2f * (float)Math.Sqrt(Math.Max(syy / n - sy / n * sy / n, 0)));
            }

            var (low, high) = Open(model, eyes, by, new[] { at[0] - half[0], at[1] - half[1] }, new[] { at[0] + half[0], at[1] + half[1] }, (i, v) => PosOf(model.parts[i], v));

            var gamma = new byte[8193];                                         // from linear, as the texture holds it
            for (int i = 0; i < gamma.Length; i++) { float f = i / 8192f; gamma[i] = (byte)Math.Round(255 * (f <= 0.0031308f ? f * 12.92f : 1.055f * Math.Pow(f, 1 / 2.4) - 0.055f)); }
            float[] grown = new float[RedSteps], less = new float[RedSteps];
            for (int k = 0; k < RedSteps; k++)
            {
                grown[k] = 0.6f * (float)Math.Pow(2000, (k + 1.0) / RedSteps);
                less[k] = 1f / (1f + (RedGlow - 1f) * (float)Math.Pow((k + 1f) / RedSteps, 1.5));   // TintEyes brightens the red by this
            }
            byte Out(float f) => gamma[(int)(Math.Min(f, 1f) * 8192f + 0.5f)];
            for (int i = 0; i < eyes.Length; i++)
            {
                var f = fronts[i];
                if (f == null) continue;
                var to = new Color32[RedSteps][];
                for (int k = 0; k < RedSteps; k++) to[k] = new Color32[f.px.Length];
                var part = eyes[i];
                System.Threading.Tasks.Parallel.For(0, f.px.Length, j =>
                {
                    int e = j / EyeSide % 2, px = j % EyeSide, py = j / (EyeSide * 2);
                    var own = f.px[j];
                    if (own.a == 0 || half[e].x <= 0f || half[e].y <= 0f) { for (int k = 0; k < RedSteps; k++) to[k][j] = own; return; }
                    float x = (f.lo[e].x + (px - 2) * (f.hi[e].x - f.lo[e].x) / (EyeSide - 5) - at[e].x) / half[e].x;
                    float y = (f.lo[e].y + (py - 2) * (f.hi[e].y - f.lo[e].y) / (EyeSide - 5) - at[e].y) / half[e].y;
                    // the game's iris goes whole in what shows of this one, or its dark top would stay behind the eyelid
                    float up = FM.Clamp((y - low) / (high - low) * 2f - 1f, -1f, 1f), wide = (float)Math.Sqrt(Math.Max(1f - y * y, 0.01f));
                    float light = iris(FM.Clamp(x / wide, -1f, 1f) * (float)Math.Sqrt(1f - up * up), up), white = part == Eye.Whole ? WhiteOf(own) : 0f;
                    // around the iris of an eye in one piece there can be more (its lashes)
                    float inside = part == Eye.Whole ? FM.SmoothStep(1f, 0f, ((float)Math.Sqrt(x * x + y * y) - 1.1f) / 0.2f) : 1f;
                    // the red the game's shows: at its strongest almost from the start of the light, and paler where there is most
                    float r = FM.Clamp((light - 0.0075f) * 35f, 0.01f, 1f) * 0.5f, g = light * 0.28f, b = light * 0.23f;
                    for (int k = 0; k < RedSteps; k++)
                    {
                        float now = Math.Min(1f, light * grown[k]) * inside, left = 1f - now;
                        float dark = 1f - 0.985f * (k + 1) / RedSteps;                 // (the white, which turns black)
                        float Mix(float red, byte was, float much = 1f) => (lin[was] * left + red * now) * (1f - white) + lin[was] * dark * much * white;
                        to[k][j] = Px.C(Out(Mix(r, own.r, less[k])), Out(Mix(g, own.g)), Out(Mix(b, own.b)), own.a);
                    }
                });
                var turn = reds[i] = new Red { steps = new Texture2D[RedSteps], own = meshes[i], mesh = UnityEngine.Object.Instantiate(meshes[i]) };
                turn.mesh.hideFlags = turn.own.hideFlags;
                turn.mesh.uv = f.uv;
                for (int k = 0; k < RedSteps; k++) turn.steps[k] = Px.Make(EyeSide * 2, EyeSide, to[k], "csr_red_" + k);
            }
            return reds;
        }

        /// <summary>How much is left of a colour's brightness (0 to 1).</summary>
        static float Left(Color now, Color rest) => rest.maxColorComponent > 0f ? Mathf.Clamp01(now.maxColorComponent / rest.maxColorComponent) : 1f;

        static void LateLinks()
        {
            foreach (var a in _applied.Values)
            {
                if (a.links == null) continue;
                foreach (var l in a.links)
                {
                    if (l.own == null || l.game == null) continue;
                    if (l.mode == 2)
                    {
                        // the root, in world space: in the scenes the game can move the skeleton's root to another
                        // spot (the target is taken next to the killer) without it showing in its local position
                        var gr = l.game.rotation;
                        l.own.SetPositionAndRotation(l.game.position + gr * Vector3.Scale(l.offPos, l.game.lossyScale), gr * l.offRot);
                        continue;
                    }
                    l.own.localRotation = l.game.localRotation * l.fix;             // fix: their rest poses' difference
                    if (l.mode == 1)
                    {
                        // the hips: going down/up, at the scale of its legs (crouching, jumping); moving forward, as
                        // is. In the scenes (attacking someone...) the game takes the character to its spot by moving
                        // the hips: scaled, a model with shorter legs stopped before getting there.
                        var d = l.game.localPosition - l.gameRest;
                        var par = l.own.parent;
                        var up = par != null ? Quaternion.Inverse(par.rotation) * Vector3.up : Vector3.up;
                        float v = Vector3.Dot(d, up);
                        l.own.localPosition = l.ownRest + d + up * (v * (l.k - 1f));
                    }
                    else if (l.mode == 3) l.own.localPosition = l.ownRest + (l.game.localPosition - l.gameRest) * l.k;   // an item point
                }
            }
        }

        // (the numbers in plain C#: a call to a Unity method for each vertex stopped the game for half a second)
        static Mesh BuildMesh(Glb.Part p, float s, Vector3[] delta, Matrix4x4[] bind, string name, out Vector3[] verts)
        {
            verts = Points(p.pos);
            var weights = new BoneWeight[verts.Length];
            for (int v = 0; v < verts.Length; v++)
            {
                float x = verts[v].x * s, y = verts[v].y * s, z = verts[v].z * s;
                for (int k = v * 4; k < v * 4 + 4; k++)                          // to its place in the game
                {
                    var d = delta[p.boneIdx[k]];
                    float w = p.boneW[k];
                    x += d.x * w; y += d.y * w; z += d.z * w;
                }
                verts[v] = new Vector3 { x = x, y = y, z = z };
                weights[v] = new BoneWeight { m_BoneIndex0 = p.boneIdx[v * 4], m_BoneIndex1 = p.boneIdx[v * 4 + 1], m_BoneIndex2 = p.boneIdx[v * 4 + 2], m_BoneIndex3 = p.boneIdx[v * 4 + 3],
                                              m_Weight0 = p.boneW[v * 4], m_Weight1 = p.boneW[v * 4 + 1], m_Weight2 = p.boneW[v * 4 + 2], m_Weight3 = p.boneW[v * 4 + 3] };
            }
            var mesh = MeshOf(p, verts, "csr_" + name + "_" + p.name);
            mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mesh.boneWeights = Px.Il2(weights);
            mesh.bindposes = bind;
            return mesh;
        }

        static Vector3[] Points(float[] a)
        {
            var to = new Vector3[a.Length / 3];
            for (int v = 0; v < to.Length; v++) to[v] = new Vector3 { x = a[v * 3], y = a[v * 3 + 1], z = a[v * 3 + 2] };
            return to;
        }

        /// <summary>A part's mesh with its vertices there.</summary>
        static Mesh MeshOf(Glb.Part p, Vector3[] verts, string name)
        {
            var mesh = new Mesh { name = name };
            if (verts.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = Px.Il2(verts);
            if (p.nrm != null) mesh.normals = Px.Il2(Points(p.nrm));
            if (p.uv != null)
            {
                var uv = new Vector2[verts.Length];
                for (int v = 0; v < uv.Length; v++) uv[v] = new Vector2 { x = p.uv[v * 2], y = p.uv[v * 2 + 1] };
                mesh.uv = Px.Il2(uv);
            }
            mesh.SetTriangles(Px.Il2(p.tris), 0);
            if (p.nrm == null) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static readonly Dictionary<string, Material> _customMats = new();
        static Texture2D _flatNormal;

        /// <summary>A copy of the character's material (the game's shading) with the .glb's texture or
        /// colour.</summary>
        static Material MaterialFor(Material baseMat, Texture2D tex, float[] color, string id)
        {
            string key = (baseMat != null ? baseMat.GetInstanceID().ToString() : "-") + "|" + (tex != null ? tex.GetInstanceID().ToString() : string.Join(",", color));
            if (_customMats.TryGetValue(key, out var have) && have != null) return have;
            Material m;
            if (baseMat != null) m = new Material(baseMat);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                m = sh != null ? new Material(sh) : new Material(Shader.Find("Sprites/Default"));
            }
            m.name = "csr_" + id;
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Paint(m, tex != null ? tex : Solid(Glb.Shown(color)));
            _customMats[key] = m;
            return m;
        }

        /// <summary>Puts a texture on a copy of a character's material, instead of what the character has there.</summary>
        internal static void Paint(Material m, Texture t)
        {
            foreach (var prop in new[] { "_Tex2D_Color", "_BaseMap", "_MainTex" })
                if (m.HasProperty(prop)) m.SetTexture(prop, t);
            if (m.HasProperty("_Tex2D_Normal")) m.SetTexture("_Tex2D_Normal", FlatNormal());
            foreach (var prop in new[] { "_Tex2D_SpeRoughRim", "_Specluar_Color_Map" })
                if (m.HasProperty(prop)) m.SetTexture(prop, Texture2D.blackTexture);
        }

        static Texture2D Solid(float[] c)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "csr_color", hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = new Color32[4];
            for (int i = 0; i < 4; i++) px[i] = new Color(c[0], c[1], c[2], c[3]);
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static Texture2D FlatNormal()
        {
            if (_flatNormal != null) return _flatNormal;
            _flatNormal = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { name = "csr_normal", hideFlags = HideFlags.DontUnloadUnusedAsset };
            var px = new Color32[4];
            for (int i = 0; i < 4; i++) px[i] = new Color32(128, 128, 255, 255);
            _flatNormal.SetPixels32(px);
            _flatNormal.Apply();
            return _flatNormal;
        }

        // ------------------------------------------------------------ skeletons for Blender
        const string SkeletonVersion = "3";
        static readonly (string key, string name)[] SkeletonOf =
        {
            ("PawnTypeData_A", "Agatha"), ("PawnTypeData_B", "Berkeley"), ("PawnTypeData_C", "Catherine"),
            ("PawnTypeData_D", "Dorothy"), ("PawnTypeData_E", "Ellery"), ("PawnTypeData_F", "Freeman"),
            ("ThreatTypeData_Traitor", "Traitor"),
        };
        static bool _skeletonsDone;
        static float _skeletonsNext;

        /// <summary>Writes each character's skeleton once in csr_live/skeletons (the missing ones).</summary>
        static void ExportSkeletons()
        {
            if (_skeletonsDone || Time.unscaledTime < _skeletonsNext) return;
            _skeletonsNext = Time.unscaledTime + 10f;
            string dir = Path.Combine(LiveMods.LiveDir, "skeletons");
            string stamp = Path.Combine(dir, "version.txt");
            try
            {
                bool fresh = File.Exists(stamp) && File.ReadAllText(stamp).Trim() == SkeletonVersion;
                int missing = 0, written = 0;
                foreach (var (key, name) in SkeletonOf)
                {
                    string path = Path.Combine(dir, name + ".glb");
                    if (fresh && File.Exists(path)) continue;
                    GameObject prefab = null;
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<PawnTypeData>()))
                    { var d = o.TryCast<PawnTypeData>(); if (d != null && d.name == key && d.modelPrefab != null) { prefab = d.modelPrefab; break; } }
                    if (prefab == null)
                        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ThreatTypeData>()))
                        { var d = o.TryCast<ThreatTypeData>(); if (d != null && d.name == key && d.modelPrefab != null) { prefab = d.modelPrefab; break; } }
                    if (prefab == null) { missing++; continue; }
                    var model = ModelRoot(prefab) ?? prefab;
                    var bones = SkeletonBones(model);
                    if (bones.Count == 0) continue;
                    Directory.CreateDirectory(dir);
                    File.WriteAllBytes(path, Glb.WriteSkeleton(model.name.Replace("(Clone)", ""), bones));
                    written++;
                }
                if (missing == 0)
                {
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(stamp, SkeletonVersion);
                    _skeletonsDone = true;
                }
                if (written > 0) Plugin.L.LogInfo($"[Models] skeletons for Blender: {written} in {dir}" + (missing > 0 ? $" ({missing} missing, once the game loads them)" : ""));
            }
            catch (Exception e) { Warn("skel", "[Models] skeletons: " + e.Message); _skeletonsDone = true; }
        }

        /// <summary>The bones the model's meshes use (and their parents), in parent-to-child order.</summary>
        static List<Glb.Bone> SkeletonBones(GameObject prefab)
        {
            var used = new HashSet<int>();
            var rootT = prefab.transform;
            foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var b in smr.bones)
                    for (var t = b; t != null && t != rootT; t = t.parent) used.Add(t.GetInstanceID());
            var list = new List<Glb.Bone>();
            var index = new Dictionary<int, int>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (!used.Contains(t.GetInstanceID())) continue;
                int parent = t.parent != null && index.TryGetValue(t.parent.GetInstanceID(), out var pi) ? pi : -1;
                // if it hangs from something that isn't a bone (between the model and the bone), its pose is taken
                // relative to the model
                var lp = t.localPosition; var lr = t.localRotation; var ls = t.localScale;
                if (parent < 0 && t.parent != rootT)
                {
                    var m = rootT.worldToLocalMatrix * t.localToWorldMatrix;
                    lp = new Vector3(m.m03, m.m13, m.m23);
                    lr = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));
                    ls = new Vector3(((Vector3)m.GetColumn(0)).magnitude, ((Vector3)m.GetColumn(1)).magnitude, ((Vector3)m.GetColumn(2)).magnitude);
                }
                index[t.GetInstanceID()] = list.Count;
                list.Add(new Glb.Bone { name = t.name, parent = parent, pos = new[] { lp.x, lp.y, lp.z }, rot = new[] { lr.x, lr.y, lr.z, lr.w }, scale = new[] { ls.x, ls.y, ls.z } });
            }
            return list;
        }
    }
}
