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
        }

        static readonly Dictionary<string, Custom> _custom = new();
        static readonly HashSet<string> _customFailed = new();               // "id|signature" that couldn't be read

        static string CustomPath(string id) => Replays.LivePath("models/" + id + ".glb");     // a replay: its own copy

        /// <summary>Signature of a custom model's file (size and date), so as not to retry one that failed.</summary>
        static string CustomSig(string target)
        {
            try { var fi = new FileInfo(CustomPath(target.Substring(CustomPrefix.Length))); return fi.Exists ? fi.Length + ":" + fi.LastWriteTimeUtc.Ticks : "-"; }
            catch { return "-"; }
        }

        static void Unload(string id)
        {
            if (!_custom.Remove(id, out var c)) return;
            foreach (var ms in c.meshes.Values) foreach (var m in ms) if (m != null) UnityEngine.Object.Destroy(m);
            foreach (var t in c.tex) if (t != null) UnityEngine.Object.Destroy(t);
        }

        static Custom LoadCustom(string id)
        {
            if (AiLook.IsModel(id)) return _custom.TryGetValue(id, out var own) ? own : AddCustom(id, "", AiLook.ReadModel(id));
            string path = CustomPath(id), sig;
            try { var fi = new FileInfo(path); if (!fi.Exists) { Warn("nofile" + id, "[Models] missing " + path); return null; } sig = fi.Length + ":" + fi.LastWriteTimeUtc.Ticks; }
            catch (Exception e) { Warn("nofile" + id, "[Models] " + id + ": " + e.Message); return null; }
            if (_custom.TryGetValue(id, out var have) && have.sig == sig) return have;
            Unload(id);                                                         // the .glb changed: out with the old
            if (_customFailed.Contains(id + "|" + sig)) return null;
            try
            {
                var model = (_parsed.TryRemove(id, out var pre) && pre.sig == sig ? pre.model : null) ?? Glb.Read(File.ReadAllBytes(path));
                foreach (var n in model.notes) Plugin.L.LogWarning("[Models] " + id + ": " + n);
                if (model.parts.Count == 0) { _customFailed.Add(id + "|" + sig); return null; }
                return AddCustom(id, sig, model);
            }
            catch (Exception e)
            {
                _customFailed.Add(id + "|" + sig);
                Plugin.L.LogWarning("[Models] could not read " + id + ".glb: " + e.Message);
                return null;
            }
        }

        /// <summary>A model already read: its textures, on the game's thread.</summary>
        static Custom AddCustom(string id, string sig, Glb.Model model)
        {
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
                if (ImageConversion.LoadImage(t, model.images[i].data, false)) { t.wrapMode = TextureWrapMode.Repeat; c.tex[i] = t; }
                else Plugin.L.LogWarning($"[Models] {id}: could not read texture {i} ({model.images[i].mime})");
            }
            int verts = 0; foreach (var p in model.parts) verts += p.pos.Length / 3;
            Plugin.L.LogInfo($"[Models] {id}.glb: {model.parts.Count} mesh(es), {verts} vertices, {model.joints.Count} bones, {model.images.Count} texture(s)");
            _custom[id] = c;
            return c;
        }

        /// <summary>Where each bone of the character is at rest, relative to its model (from the game's prefab; if it
        /// isn't found, the current pose, which is worse).</summary>
        static Dictionary<string, Matrix4x4> RestPose(string key, GameObject root, out Dictionary<string, string> parents)
        {
            var rest = new Dictionary<string, Matrix4x4>();
            parents = new Dictionary<string, string>();
            GameObject prefab = null;
            try { prefab = key.StartsWith("PawnTypeData_") || key.StartsWith("ThreatTypeData_") ? Template(key) : null; } catch { }
            var src = prefab != null ? (ModelRoot(prefab) ?? prefab) : root;      // the same level as the character's (c_hum_XX)
            if (prefab == null && key != AiLook.SceneKey) Warn("rest" + key, "[Models] cannot find the original model of " + key + ": using its current pose");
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
            for (int i = 0; i < model.parts.Count; i++) meshes[i] = BuildMesh(model.parts[i], m.s, m.delta, m.bind, id + "_" + key);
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
                if (baseMat == null && smr.sharedMaterial != null) { baseMat = key == AiLook.SceneKey ? Clothes(smr) : smr.sharedMaterial; layer = smr.gameObject.layer; }
            }
            var il2Bones = new Il2CppReferenceArray<Transform>(nj);
            for (int j = 0; j < nj; j++) il2Bones[j] = bones[j];
            Transform rootBone = null;
            for (int j = 0; j < nj && rootBone == null; j++) if (bones[j] != root.transform) rootBone = bones[j];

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
                a.created.Add(go);
                a.shown.Add(smr);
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
            LateLinks();
            LateHeld();
            LateAnims();
            LateShoulders();
            LateGrip();
            LateFaces();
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

        /// <summary>A model gone with its character (end of the match, a preview closed): its points are forgotten.</summary>
        static void Forget(Applied a)
        {
            if (a?.pairs == null || _copyOf.Count == 0) return;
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

        static Mesh BuildMesh(Glb.Part p, float s, Vector3[] delta, Matrix4x4[] bind, string name)
        {
            int vc = p.pos.Length / 3;
            var verts = new Vector3[vc];
            var weights = new BoneWeight[vc];
            for (int v = 0; v < vc; v++)
            {
                var pos = new Vector3(p.pos[v * 3], p.pos[v * 3 + 1], p.pos[v * 3 + 2]) * s;
                int b0 = p.boneIdx[v * 4], b1 = p.boneIdx[v * 4 + 1], b2 = p.boneIdx[v * 4 + 2], b3 = p.boneIdx[v * 4 + 3];
                float w0 = p.boneW[v * 4], w1 = p.boneW[v * 4 + 1], w2 = p.boneW[v * 4 + 2], w3 = p.boneW[v * 4 + 3];
                pos += delta[b0] * w0 + delta[b1] * w1 + delta[b2] * w2 + delta[b3] * w3;       // to its place in the game
                verts[v] = pos;
                weights[v] = new BoneWeight { boneIndex0 = b0, boneIndex1 = b1, boneIndex2 = b2, boneIndex3 = b3, weight0 = w0, weight1 = w1, weight2 = w2, weight3 = w3 };
            }
            var mesh = new Mesh { name = "csr_" + name + "_" + p.name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (vc > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            if (p.nrm != null)
            {
                var n = new Vector3[vc];
                for (int v = 0; v < vc; v++) n[v] = new Vector3(p.nrm[v * 3], p.nrm[v * 3 + 1], p.nrm[v * 3 + 2]);
                mesh.normals = n;
            }
            if (p.uv != null)
            {
                var uv = new Vector2[vc];
                for (int v = 0; v < vc; v++) uv[v] = new Vector2(p.uv[v * 2], p.uv[v * 2 + 1]);
                mesh.uv = uv;
            }
            mesh.SetTriangles(p.tris, 0);
            mesh.boneWeights = weights;
            mesh.bindposes = bind;
            if (p.nrm == null) mesh.RecalculateNormals();
            if (p.shapes != null)
                foreach (var (shape, mv) in p.shapes)
                {
                    var d = new Vector3[vc];
                    for (int v = 0; v < vc; v++) d[v] = new Vector3(mv[v * 3], mv[v * 3 + 1], mv[v * 3 + 2]) * s;
                    mesh.AddBlendShapeFrame(shape, 100f, d, new Vector3[vc], new Vector3[vc]);
                }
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
            Texture t = tex != null ? tex : Solid(color);
            Textures(m, t);
            if (tex != null && (color[0] < 0.999f || color[1] < 0.999f || color[2] < 0.999f))
                foreach (var prop in new[] { "_BaseColor", "_Color" })
                    if (m.HasProperty(prop)) m.SetColor(prop, new Color(color[0], color[1], color[2], color[3]));
            _customMats[key] = m;
            return m;
        }

        static void Textures(Material m, Texture t)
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
