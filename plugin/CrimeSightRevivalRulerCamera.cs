// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures with another model: the photos of it, taken by the game's own
// camera with the shading of its characters.
//
// The model comes already posed (RulerBody.Pieces), so it is only a few still meshes for a moment. Everything that can be
// done on the pictures' thread is; the game only makes the meshes, takes the photo and gives back its pixels.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;      // .NET's, not the game's: those call into the game, which closes it from another thread
using Vector3 = System.Numerics.Vector3;
using V4 = UnityEngine.Vector4;

namespace CrimeSightRevival.Mods
{
    /// <summary>A texture: the game's own, or some pixels (rows from the bottom). They are only read if someone asks for them.</summary>
    sealed class RulerTex
    {
        readonly Func<(Color32[] px, int w, int h)> _read;
        (Color32[] px, int w, int h) _is;
        internal readonly Func<Texture> game;                                   // null: made from the pixels
        internal readonly Vector2 from, size = Vector2.One;                     // the piece of the whole texture it is
        internal RulerTex(Func<Texture> game, Func<(Color32[], int, int)> read) { this.game = game; _read = read; }
        internal RulerTex(Color32[] px, int w, int h) => _is = (px, w, h);
        internal RulerTex(Color32[] px, int w, int h, Vector2 from, Vector2 size) : this(px, w, h) { this.from = from; this.size = size; }

        internal (Color32[] px, int w, int h) Pixels { get { if (_is.px == null && _read != null) _is = _read(); return _is; } }
        internal Color32 Pixel(Vector2 uv) { var (px, w, h) = Pixels; return px[FM.Clamp((int)(uv.Y * h), 0, h - 1) * w + FM.Clamp((int)(uv.X * w), 0, w - 1)]; }

        /// <summary>Its colour there (0 to 1), softly between its points.</summary>
        internal Vector3 At(Vector2 uv)
        {
            var (px, w, h) = Pixels;
            float x = uv.X * w - 0.5f, y = uv.Y * h - 0.5f;
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            float fx = x - x0, fy = y - y0;
            Vector3 C(int u, int v) { var c = px[FM.Clamp(v, 0, h - 1) * w + FM.Clamp(u, 0, w - 1)]; return new(c.r, c.g, c.b); }
            return Vector3.Lerp(Vector3.Lerp(C(x0, y0), C(x0 + 1, y0), fx), Vector3.Lerp(C(x0, y0 + 1), C(x0 + 1, y0 + 1), fx), fy) / 255f;
        }
    }

    /// <summary>A piece of the model: as seen in the picture, x to the right, y up, z towards us (metres).</summary>
    sealed class RulerPiece
    {
        public Vector3[] at, normal; public Vector2[] uv; public int[] tris;
        public RulerTex tex;                                                    // null: only its tint
        public Vector3 tint = Vector3.One;                                      // (linear)
        internal RulerPiece But(Action<RulerPiece> change) { var p = (RulerPiece)MemberwiseClone(); change(p); return p; }
    }

    /// <summary>The light of a photo: where it comes from (as seen in the picture), its colour (white: the model's own), how light
    /// its shadows are and from how far round it is in them (0 to 1).</summary>
    sealed class RulerLight { public Vector3 from = new(-0.30f, 0.40f, 0.87f), colour = Vector3.One; public float shade = 0.8f, shadow = 0.30f; }

    /// <summary>paint: a material of the game's characters.</summary>
    sealed class RulerCamera
    {
        readonly Func<Material> _paint;
        internal RulerCamera(Func<Material> paint) => _paint = paint;

        /// <summary>The model alone, on nothing (w x h, rows from the bottom). at: the point in the middle of the picture; scale:
        /// pixels in a metre there; far: how far the camera is; middle: where it points, from the top left (a piece of a bigger picture).</summary>
        internal Color32[] Photo(List<RulerPiece> pieces, int w, int h, Vector3 at, float scale, float far, RulerLight light, Vector2? middle = null)
        {
            float mx = middle?.X ?? w / 2f, my = h - (middle?.Y ?? h / 2f);
            // only the part of the picture it is in
            var eye = at + new Vector3(0f, 0f, far);
            float left = w, right = 0f, low = h, high = 0f, near = float.MaxValue, deep = 0f, zoom = far * scale;
            foreach (var p in pieces)
                foreach (int i in p.tris)
                {
                    var d = p.at[i] - eye;
                    float z = -d.Z;
                    if (z < 0.1f) continue;
                    float x = mx + d.X * zoom / z, y = my + d.Y * zoom / z;
                    left = Math.Min(left, x); right = Math.Max(right, x); low = Math.Min(low, y); high = Math.Max(high, y); near = Math.Min(near, z); deep = Math.Max(deep, z);
                }
            int X = FM.Clamp((int)left - 2, 0, w), Y = FM.Clamp((int)low - 2, 0, h), W = FM.Clamp((int)right + 3, 0, w) - X, H = FM.Clamp((int)high + 3, 0, h) - Y;
            var all = new Color32[w * h];
            if (W <= 0 || H <= 0) return all;

            near *= 0.95f;
            float k = near / zoom;
            var view = Matrix4x4.Frustum((X - mx) * k, (X + W - mx) * k, (Y - my) * k, (Y + H - my) * k, near, deep * 1.05f);
            // (seen from the front, the game's right is on the left)
            static T[] To<F, T>(F[] a) where F : struct where T : struct => System.Runtime.InteropServices.MemoryMarshal.Cast<F, T>(a).ToArray();
            static UnityEngine.Vector3[] Front(Vector3[] a) => To<Vector3, UnityEngine.Vector3>(Array.ConvertAll(a, RulerBody.T));
            var ready = pieces.Where(p => p.tris.Length > 0).Select(p =>
            {
                var t = (int[])p.tris.Clone();
                for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                var uv = p.tex != null && p.tex.size != Vector2.One ? Array.ConvertAll(p.uv, u => (u - p.tex.from) / p.tex.size) : p.uv;
                return (p, at: Front(p.at), normal: Front(p.normal), uv: To<Vector2, UnityEngine.Vector2>(uv), t);
            }).ToList();
            var px = RulerStudio.InGame(() => Take(ready, W, H, RulerBody.T(eye), view, light));

            // the game's shading makes bright colours brighter and dark ones darker, and all a little stronger: back to the model's own
            // (Lit: how bright white comes out); and at its edges, its own colour and only partly there (not darker)
            const float Lit = 0.835f;
            RulerFx.Rows(H, y =>
            {
                for (int x = 0; x < W; x++)
                {
                    var c = px[y * W + x];
                    if (c.a < 3) continue;
                    var o = new Vector3(c.r, c.g, c.b) * ((c.a < 255 ? MathF.Pow(255f / c.a, 1f / 2.2f) : 1f) / 255f / Lit);
                    float l = RulerFx.Lum(o);
                    o = Vector3.Clamp(Vector3.Lerp(new(l), o, 0.9f) * MathF.Pow(Math.Max(l, 0.01f), -0.26f) * light.colour, Vector3.Zero, Vector3.One) * 255f;
                    all[(Y + y) * w + X + x] = Px.C((byte)(o.X + 0.5f), (byte)(o.Y + 0.5f), (byte)(o.Z + 0.5f), c.a);
                }
            });
            return all;
        }

        // ------------------------------------------------------------ on the game's thread
        static readonly UnityEngine.Vector3 At = new() { y = -700f };           // below the scene, away from the other photos

        Color32[] Take(List<(RulerPiece p, UnityEngine.Vector3[] at, UnityEngine.Vector3[] normal, UnityEngine.Vector2[] uv, int[] t)> pieces, int w, int h, Vector3 eye, Matrix4x4 view, RulerLight light)
        {
            var made = new List<UnityEngine.Object>();
            T Mine<T>(T o) where T : UnityEngine.Object { made.Add(o); return o; }
            var root = Mine(new GameObject("CSR_Pictures"));
            var before = RenderTexture.active;
            RenderTexture big = null, small = null;
            try
            {
                var paint = _paint();
                var from = light.from / light.from.Length();
                foreach (var (p, at, normal, uv, t) in pieces)
                {
                    var mesh = Mine(new Mesh());
                    if (at.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = Px.Il2(at); mesh.normals = Px.Il2(normal); mesh.uv = Px.Il2(uv);
                    mesh.SetTriangles(Px.Il2(t), 0);
                    mesh.RecalculateBounds();
                    var m = Mine(new Material(paint));
                    float R = MathF.Pow(p.tint.X, 1f / 2.2f), G = MathF.Pow(p.tint.Y, 1f / 2.2f), B = MathF.Pow(p.tint.Z, 1f / 2.2f);
                    var (px, tw, th) = p.tex == null ? (new[] { Px.C((byte)(R * 255f + 0.5f), (byte)(G * 255f + 0.5f), (byte)(B * 255f + 0.5f), 255) }, 1, 1) : p.tex.game == null ? p.tex.Pixels : default;
                    var tex = px == null ? p.tex.game() : Mine(Px.Make(tw, th, px, "csr_picture"));
                    if (tex == null) throw new Exception("the model is gone");
                    Models.Paint(m, tex);
                    m.SetFloat("_Toon_Rot_X", -from.X); m.SetFloat("_Toon_Rot_Y", from.Y); m.SetFloat("_Toon_Rot_Z", from.Z);
                    m.SetFloat("_Toon_Gra_Min", light.shadow - 0.06f); m.SetFloat("_Toon_Gra_Max", light.shadow);
                    m.SetVector("_Toon_RGB", new V4(0.6f, 0.6f, 0.6f, 1f)); m.SetVector("_Toon_Ambient_Color", new V4(light.shade, light.shade, light.shade, 1f));
                    m.SetFloat("_Toon_Ambient", 0.9f); m.SetFloat("_Rim_Switch", 0f);
                    var go = new GameObject("piece") { layer = Rig.Layer };
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = At;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = m;
                }

                var cam = new GameObject("camera").AddComponent<Camera>();
                cam.transform.SetParent(root.transform, false);
                cam.enabled = false;
                cam.cullingMask = 1 << Rig.Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.allowHDR = cam.allowMSAA = false;
                // twice the size, then half: smooth edges, inside too
                int k = Math.Max(w, h) * 2 <= SystemInfo.maxTextureSize ? 2 : 1;
                big = RenderTexture.GetTemporary(w * k, h * k, 24, RenderTextureFormat.ARGB32);
                small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                cam.targetTexture = big;
                cam.transform.position = At + new UnityEngine.Vector3(eye.X, eye.Y, eye.Z);
                cam.transform.rotation = Quaternion.LookRotation(UnityEngine.Vector3.back);
                cam.projectionMatrix = view;
                cam.Render();
                cam.targetTexture = null;
                Graphics.Blit(big, small);
                RenderTexture.active = small;
                var shot = Mine(new Texture2D(w, h, TextureFormat.RGBA32, false));
                shot.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                return Px.Get(shot);
            }
            finally
            {
                RenderTexture.active = before;
                if (big != null) RenderTexture.ReleaseTemporary(big);
                if (small != null) RenderTexture.ReleaseTemporary(small);
                foreach (var o in made) if (o != null) UnityEngine.Object.Destroy(o);
            }
        }
    }
}
