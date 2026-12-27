// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures with another model: gets them made (RulerPictures) and keeps them.
//
// The model is read here, on the game's thread, and everything but the photos (RulerCamera) on another, one picture after another: two or
// three seconds for each of the two. They are kept with the photos taken from models (csr_live/cache), so only the first time.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using Matrix = System.Numerics.Matrix4x4;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace CrimeSightRevival.Mods
{
    static class RulerStudio
    {
        /// <summary>What is made for each role, in the order they may be needed.</summary>
        internal static readonly string[] Pictures = { "banner", "talk_normal", "talk_impatient", "talk_smug", "end", "strip", "blur", "win", "side" };

        static Task _making;
        static string _what;                                                        // whose are being made
        static volatile bool _stop;
        static readonly HashSet<string> _failed = new();
        static readonly ConcurrentQueue<Action> _asked = new();

        /// <summary>The file with one of a role's pictures; null: not made yet (it will be); "": it can't be.
        /// wears: the model, and its file's mark.</summary>
        internal static string Path(string role, string wears, string picture)
        {
            string file = FileOf(role, wears, picture), who = role + " " + wears;
            if (File.Exists(file)) return file;
            if (_making != null)
            {
                if (!_making.IsCompleted) return null;
                if (_making.Exception != null && !_stop)                       // (stopped: its model may just be gone, it isn't a failure)
                {
                    _failed.Add(_what);
                    Plugin.L.LogWarning("[Models] pictures of " + _what + ": " + _making.Exception.InnerException);
                }
                _making = null;
            }
            if (_failed.Contains(who)) return "";
            var read = Models.ForPictures(wears.Split('|')[0], out bool wait);
            if (read == null) { if (wait) return null; _failed.Add(who); return ""; }
            _what = who;
            _stop = false;
            _making = Task.Run(() => MakeAll(role, wears, read));
            return null;
        }

        /// <summary>Someone has another model now: the ones being made may not be wanted.</summary>
        internal static void Stop() => _stop = true;

        static string FileOf(string role, string wears, string picture) =>
            System.IO.Path.Combine(LiveMods.LiveDir, "cache", "ruler_" + picture + "_" + role + "_" + Models.PictureName(wears) + ".png");

        static void MakeAll(string role, string wears, Func<RulerBody> read)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var made = new RulerPictures(read(), role == "sherlock", Layer, new RulerCamera(Models.HumanMaterial));
            foreach (var picture in Pictures)
            {
                string file = FileOf(role, wears, picture);
                if (_stop) return;
                if (File.Exists(file)) continue;
                var (px, w, h) = picture switch
                {
                    "banner" => (made.Announced(2048, 512), 2048, 512),     // (him alone: RulerPaint puts him in the game's)
                    "end" => (made.Splash(), 2048, 1024),
                    "strip" => (made.Strip(), 2048, 440),
                    "blur" => (made.Blurred(), 512, 256),
                    "win" => (made.Winner(), 2048, 1024),
                    "side" => (made.Aside(), 1024, 1024),
                    _ => (made.Talk(picture.Substring(5)), 1776, 1400),
                };
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
                File.WriteAllBytes(file + ".part", TexDec.ToPng(px, w, h));
                File.Move(file + ".part", file, true);
            }
            Plugin.L.LogInfo("[Models] " + role + ": pictures made from " + wears.Split('|')[0] + " in " + (clock.ElapsedMilliseconds / 1000f).ToString("0.0") + " s");
        }

        // ------------------------------------------------------------ what only the game can do
        /// <summary>Every frame: one of the things asked for from the other thread.</summary>
        internal static void Frame() { if (_asked.TryDequeue(out var one)) one(); }

        /// <summary>Has it done on the game's thread, and waits for it.</summary>
        internal static T InGame<T>(Func<T> what)
        {
            var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _asked.Enqueue(() => { try { done.SetResult(what()); } catch (Exception e) { done.SetException(e); } });
            return done.Task.GetAwaiter().GetResult();
        }

        /// <summary>One of the ready-made parts (ruler\).</summary>
        static RulerLayer Layer(string name)
        {
            foreach (var kind in new[] { ".png", ".jpg" })
            {
                using var from = typeof(RulerStudio).Assembly.GetManifestResourceStream("CrimeSightRevival.Ruler." + name + kind);
                if (from == null) continue;
                var file = new byte[from.Length];
                for (int at = 0; at < file.Length;) at += from.Read(file, at, file.Length - at);
                var (px, w, h) = kind == ".png" ? (TexDec.Pixels(file, out int pw, out int ph), pw, ph) : InGame(() =>
                {
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    ImageConversion.LoadImage(t, file, false);
                    var all = (Px.Get(t), t.width, t.height);
                    UnityEngine.Object.Destroy(t);
                    return all;
                });
                return new RulerLayer(px, w, h);
            }
            throw new FileNotFoundException(name);
        }
    }

    static partial class Models
    {
        /// <summary>What a model's pictures are kept by: a room's by its name, your own also by its file's mark.</summary>
        internal static string PictureName(string wears)
        {
            string name = wears.StartsWith(CustomPrefix) ? wears.Substring(CustomPrefix.Length) : wears;
            return name.StartsWith("rm_") ? name.Split('|')[0] : name.Replace('|', '_');
        }

        /// <summary>A model as plain data for the pictures: what is left to do on another thread. null: it isn't loaded yet
        /// (wait), or can't be.</summary>
        internal static Func<RulerBody> ForPictures(string wears, out bool wait)
        {
            wait = false;
            if (!wears.StartsWith(CustomPrefix)) return GameModel(wears, out wait);
            string id = wears.Substring(CustomPrefix.Length), key = "PawnTypeData_A";
            var tpl = Template(key);
            if (tpl == null || !Prefit(id, key)) { wait = true; return null; }
            if (!_custom.TryGetValue(id, out var c)) return null;
            var root = ModelRoot(tpl) ?? tpl;
            var names = new HashSet<string>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) names.Add(t.name);
            var rest = RestPose(key, root, out _);
            var model = c.fitted.GetValueOrDefault(key);
            if (model == null)
            {
                if (NeedsFit(c.model, rest, names.Contains, out bool byName) && !byName) return null;
                model = c.model;
            }
            float scale = MeshInputs(model, rest, names.Contains).s;
            var have = Array.ConvertAll<Texture2D, bool>(c.tex, t => t != null);
            return () =>
            {
                var tex = have.Select((there, i) => !there ? null : new RulerTex(() => c.tex[i], () =>
                {
                    try { return (TexDec.Pixels(model.images[i].data, out int w, out int h, TexDec.Max, model.images[i].tint), w, h); }
                    catch { return RulerStudio.InGame(() => (Px.Get(c.tex[i]), c.tex[i].width, c.tex[i].height)); }       // (a JPEG)
                })).ToArray();
                return RulerModel.Of(model, tex, scale, EyeParts(model));
            };
        }

        /// <summary>The same of one of the game's characters. The game doesn't let its meshes be read: only as they are posed, from
        /// where each point goes back to its place at rest.</summary>
        static Func<RulerBody> GameModel(string key, out bool wait)
        {
            var tpl = Template(key);
            wait = tpl == null && !(IsRuler(key) && RulersLoaded());
            if (tpl == null) return null;
            var holder = new GameObject("CSR_Pictures");
            holder.SetActive(false);                                            // that way the copy doesn't start its scripts
            var baked = new Mesh();
            try
            {
                var go = UnityEngine.Object.Instantiate(tpl, holder.transform, false);
                var root = (ModelRoot(go) ?? go).transform;
                var bones = new List<RulerBody.Bone>();
                var index = new Dictionary<IntPtr, int>();
                foreach (var t in root.GetComponentsInChildren<Transform>(true))        // (each after the one it hangs from)
                {
                    int parent = t.parent != null && index.TryGetValue(t.parent.Pointer, out int p) ? p : -1;
                    var at = parent < 0 ? V3.Zero : bones[parent].at + N(t.localPosition);
                    index[t.Pointer] = bones.Count;
                    bones.Add(new RulerBody.Bone { name = t.name, parent = parent, at = at, skin = at });
                }
                var parts = new List<GamePart>();
                var tex = new Dictionary<IntPtr, RulerTex>();
                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh = smr.sharedMesh;
                    if (mesh == null || !smr.enabled || !Slot.IsMatch(smr.name.Replace("(Clone)", "")) || !Shown(smr.transform)) continue;
                    var binds = mesh.bindposes;
                    var weights = Px.Out<Weight>(mesh.boneWeights, mesh.boneWeights.Length);
                    smr.BakeMesh(baked);
                    if (weights.Length != baked.vertexCount) continue;
                    var from = new Matrix[binds.Length]; var to = new int[binds.Length];
                    for (int i = 0; i < to.Length; i++)
                    {
                        if (smr.bones[i] is not Transform b || !index.TryGetValue(b.Pointer, out to[i])) { from[i] = Matrix.Identity; continue; }
                        from[i] = N(binds[i]) * N(b.localToWorldMatrix);
                        var bone = bones[to[i]];
                        Matrix.Invert(N(binds[i]), out var back);
                        bone.skin = back.Translation;
                        bones[to[i]] = bone;
                    }
                    int n = baked.vertexCount;
                    var one = new GamePart { name = smr.name, at = Px.Out<V3>(baked.vertices, n), normal = Px.Out<V3>(baked.normals, n), uv = Px.Out<V2>(baked.uv, n), weights = weights, from = from, to = to, self = N(Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one)) };
                    for (int s = 0; s < baked.subMeshCount && s < smr.sharedMaterials.Length; s++)
                    {
                        var mat = smr.sharedMaterials[s];
                        if (mat == null) continue;
                        var t = mat.HasProperty("_Tex2D_Color") ? mat.GetTexture("_Tex2D_Color") : null;
                        if (t == null && mat.HasProperty("_Tex2D_Eye_Base")) t = mat.GetTexture("_Tex2D_Eye_Base");
                        if (t != null && !tex.ContainsKey(t.Pointer))
                        {
                            int w = Math.Min(t.width, TexDec.Max), h = Math.Min(t.height, TexDec.Max);
                            tex[t.Pointer] = new RulerTex(() => t, () => (RulerStudio.InGame(() => Roster.TexPixels(t, w, h)), w, h));
                        }
                        var tris = baked.GetTriangles(s);
                        one.subs.Add((mat.name, t != null ? t.Pointer : IntPtr.Zero, Px.Out<int>(tris, tris.Length)));
                    }
                    parts.Add(one);
                }
                if (parts.Count == 0) return null;
                return () => FromGame(bones, parts, tex);
            }
            finally { UnityEngine.Object.Destroy(baked); UnityEngine.Object.Destroy(holder); }

            bool Shown(Transform t) { for (; t != null && t != holder.transform; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; }
        }

#pragma warning disable CS0649                                                  // (they come from the game)
        struct Weight { public float a, b, c, d; public int i, j, k, l; }
#pragma warning restore CS0649

        sealed class GamePart
        {
            public string name; public V3[] at, normal; public V2[] uv; public Weight[] weights;
            public Matrix[] from; public int[] to; public Matrix self;          // each of its bones: from its place in the mesh to the world, and which one it is
            public readonly List<(string material, IntPtr tex, int[] tris)> subs = new();
        }

        static RulerBody FromGame(List<RulerBody.Bone> bones, List<GamePart> parts, Dictionary<IntPtr, RulerTex> tex)
        {
            var all = new List<RulerBody.Part>();
            var named = new Glb.Model();                                        // (only for EyeParts)
            foreach (var p in parts)
            {
                int n = p.at.Length;
                var of = new int[n * 4]; var much = new float[n * 4];
                for (int v = 0; v < n; v++)
                {
                    var w = p.weights[v];
                    (much[v * 4], much[v * 4 + 1], much[v * 4 + 2], much[v * 4 + 3]) = (w.a, w.b, w.c, w.d);
                    (of[v * 4], of[v * 4 + 1], of[v * 4 + 2], of[v * 4 + 3]) = (p.to[w.i], p.to[w.j], p.to[w.k], p.to[w.l]);
                    Matrix.Invert(p.from[w.i] * w.a + p.from[w.j] * w.b + p.from[w.k] * w.c + p.from[w.l] * w.d, out var back);
                    p.at[v] = V3.Transform(V3.Transform(p.at[v], p.self), back);
                    p.normal[v] = V3.Normalize(V3.TransformNormal(V3.TransformNormal(p.normal[v], p.self), back));
                }
                var flat = System.Runtime.InteropServices.MemoryMarshal.Cast<V3, float>(p.at).ToArray();
                foreach (var (material, image, tris) in p.subs)
                {
                    all.Add(new RulerBody.Part { tex = tex.GetValueOrDefault(image), at = p.at, normal = p.normal, uv = p.uv, bones = of, weights = much, tris = tris });
                    named.parts.Add(new Glb.Part { name = p.name, material = material, pos = flat, tris = tris });
                }
            }
            var eyes = EyeParts(named);
            for (int i = 0; i < eyes.Length; i++) all[i].eye = eyes[i];
            return RulerBody.Of(bones, all, true);
        }

        static V3 N(Vector3 v) => new(v.x, v.y, v.z);
        static Matrix N(Matrix4x4 m) => new(m.m00, m.m10, m.m20, m.m30, m.m01, m.m11, m.m21, m.m31, m.m02, m.m12, m.m22, m.m32, m.m03, m.m13, m.m23, m.m33);
    }
}
