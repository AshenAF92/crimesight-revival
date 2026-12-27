// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures with another model: what they are put together with (no Unity:
// this runs on another thread). Layers and masks, blurs, noise, the aura round Moriarty and the light round Sherlock.
//
// Everything here goes from the top row down, x and y in the picture's points.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Color32 = UnityEngine.Color32;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace CrimeSightRevival.Mods
{
    /// <summary>One value per point.</summary>
    sealed class RulerMask
    {
        internal readonly int w, h;
        internal readonly float[] v;
        internal RulerMask(int w, int h, float[] v = null) { this.w = w; this.h = h; if (v == null) RulerFx.Took(w * h * 4); this.v = v ?? new float[w * h]; }
        internal RulerMask(int w, int h, Func<int, int, float> at) : this(w, h) => RulerFx.Rows(h, y => { for (int x = 0; x < w; x++) v[y * w + x] = at(x, y); });

        internal RulerMask To(Func<float, float> f) => new(w, h, (x, y) => f(v[y * w + x]));
        internal RulerMask With(RulerMask b, Func<float, float, float> f) => new(w, h, (x, y) => f(v[y * w + x], b.v[y * w + x]));
        internal RulerMask Times(RulerMask b) => With(b, (p, q) => p * q);
        internal RulerMask Times(Func<int, int, float> f) => new(w, h, (x, y) => v[y * w + x] * f(x, y));

        /// <summary>A soft blur (three passes of an average as wide as it takes).</summary>
        internal RulerMask Blur(float r)
        {
            float s = r * r / 3f;
            int l = (int)((MathF.Sqrt(12f * s + 1f) - 1f) / 2f);
            float part = (2 * l + 1) * (l * (l + 1) - 3f * s) / (6f * (s - (l + 1) * (l + 1))), all = 1f / (2 * l + 1 + 2f * part);
            var a = v; var o = new float[v.Length];
            void Line(float[] from, float[] to, int at, int step, int n, float[] t)
            {
                for (int pass = 0; pass < 3; pass++)
                {
                    float P(int i) => t[i < 0 ? 0 : i >= n ? n - 1 : i];
                    for (int i = 0; i < n; i++) t[i] = pass == 0 ? from[at + i * step] : to[at + i * step];
                    float sum = 0f;
                    for (int i = -l; i <= l; i++) sum += P(i);
                    for (int i = 0; i < n; i++) { to[at + i * step] = (sum + part * (P(i - l - 1) + P(i + l + 1))) * all; sum += P(i + l + 1) - P(i - l); }
                }
            }
            RulerFx.Rows(h, y => Line(a, o, y * w, 1, w, new float[w]));
            RulerFx.Rows(w, x => Line(o, o, x, w, h, new float[h]));
            return new(w, h, o);
        }

        /// <summary>The most there is within a square of that side.</summary>
        internal RulerMask Most(int side)
        {
            int r = side / 2;
            var a = new RulerMask(w, h, (x, y) => { float m = 0f; for (int i = Math.Max(0, x - r); i <= Math.Min(w - 1, x + r); i++) m = Math.Max(m, v[y * w + i]); return m; });
            return new(w, h, (x, y) => { float m = 0f; for (int i = Math.Max(0, y - r); i <= Math.Min(h - 1, y + r); i++) m = Math.Max(m, a.v[i * w + x]); return m; });
        }

        /// <summary>At another size: smaller, the average of what goes in each point; bigger, softly between them.</summary>
        internal RulerMask Sized(int w2, int h2) => new(w2, h2, RulerFx.Sized(new RulerLayer(w, h, (x, y) => new(v[y * w + x])), w2, h2).px.Select(c => c.X).ToArray());
    }

    /// <summary>A picture: red, green, blue (not darkened by how solid it is) and how solid, 0 to 1.</summary>
    sealed class RulerLayer
    {
        internal readonly int w, h;
        internal readonly Vector4[] px;
        internal RulerLayer(int w, int h) { this.w = w; this.h = h; RulerFx.Took(w * h * 16); px = new Vector4[w * h]; }
        internal RulerLayer(int w, int h, Func<int, int, Vector4> at) : this(w, h) => RulerFx.Rows(h, y => { for (int x = 0; x < w; x++) px[y * w + x] = at(x, y); });
        /// <summary>From pixels that go from the bottom row up; or a piece of them: from its left, and from its top down.</summary>
        internal RulerLayer(Color32[] c, int w, int h) : this(c, w, h, 0, 0, w, h) { }
        internal RulerLayer(Color32[] c, int cw, int ch, int left, int top, int w, int h) : this(w, h, (x, y) => RulerFx.Of(c[(ch - 1 - top - y) * cw + left + x])) { }

        internal RulerLayer To(Func<Vector4, Vector4> f) => new(w, h, (x, y) => f(px[y * w + x]));
        internal RulerLayer To(Func<int, int, Vector4, Vector4> f) => new(w, h, (x, y) => f(x, y, px[y * w + x]));
        internal RulerMask Solid() => new(w, h, (x, y) => px[y * w + x].W);
        /// <summary>Only as solid as the mask lets it be.</summary>
        internal RulerLayer Through(RulerMask m) => To((x, y, c) => new(c.X, c.Y, c.Z, c.W * m.v[y * w + x]));
        internal RulerLayer Through(Func<int, int, float> f) => To((x, y, c) => new(c.X, c.Y, c.Z, c.W * f(x, y)));

        /// <summary>Puts another on top.</summary>
        internal RulerLayer Add(RulerLayer s) { RulerFx.Rows(h, y => { for (int i = y * w; i < (y + 1) * w; i++) px[i] = RulerFx.Over(s.px[i], px[i]); }); return this; }
        internal RulerLayer Add(Vector3 c, RulerMask m) { c /= 255f; RulerFx.Rows(h, y => { for (int i = y * w; i < (y + 1) * w; i++) px[i] = RulerFx.Over(new(c, m.v[i]), px[i]); }); return this; }

        internal Color32[] Out()
        {
            var o = new Color32[w * h];
            RulerFx.Rows(h, y => { for (int x = 0; x < w; x++) o[(h - 1 - y) * w + x] = RulerFx.Of(px[y * w + x]); });
            return o;
        }
    }

    static class RulerFx
    {
        internal static void Rows(int n, Action<int> row) => Parallel.For(0, n, Threads, row);
        static ParallelOptions Threads => new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };       // (the game goes on meanwhile)
        static long _took;
        /// <summary>Before taking that much memory: the pictures' layers are big and soon done with, so they go every so often.</summary>
        internal static void Took(long bytes)
        {
            if ((_took += bytes) < 256 << 20) return;
            _took = bytes;
            GC.Collect();
        }

        static readonly float[] Bytes = Enumerable.Range(0, 256).Select(i => i / 255f).ToArray();
        internal static Vector4 Of(Color32 c) => new(Bytes[c.r], Bytes[c.g], Bytes[c.b], Bytes[c.a]);
        internal static Color32 Of(Vector4 c)
        {
            c = Vector4.Clamp(c, Vector4.Zero, Vector4.One) * 255f + new Vector4(0.5f);
            return Px.C((byte)c.X, (byte)c.Y, (byte)c.Z, (byte)c.W);
        }
        internal static Vector3 V(float x, float y, float z) => new(x, y, z);
        internal static Vector3 Rgb(Vector4 c) => new(c.X, c.Y, c.Z);
        internal static Vector4 Over(Vector4 a, Vector4 b)
        {
            if (a.W <= 0f) return b;
            float k = a.W + b.W * (1f - a.W);
            return new((Rgb(a) * a.W + Rgb(b) * (b.W * (1f - a.W))) / k, k);
        }
        internal static float Lum(Vector3 c) => c.X * 0.3f + c.Y * 0.59f + c.Z * 0.11f;
        internal static float Top(Vector3 c) => Math.Max(c.X, Math.Max(c.Y, c.Z));
        internal static float Step(float a, float b, float x) { x = FM.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        internal static float Mix(float a, float b, float k) => a + (b - a) * k;
        internal static Vector3 Mix(Vector3 a, Vector3 b, float k) => a + (b - a) * k;
        internal static Vector3 Screen(Vector3 a, Vector3 b) => Vector3.One - (Vector3.One - a) * (Vector3.One - b);

        /// <summary>Paint on black as paint on nothing: as solid as it is bright (all of it from full on).</summary>
        internal static Vector4 Lift(Vector4 c, float full, float least)
        {
            var p = Rgb(c);
            float v = Top(p), a = v < least / 255f ? 0f : Math.Min(1f, v * 255f / full);
            return a == 0f ? default : new(Vector3.Min(Vector3.One, p / a), a);
        }

        // ------------------------------------------------------------ moved and resized
        /// <summary>A piece of some pixels (from the bottom row up) at another size, sharp: its left, its top and how many times bigger.</summary>
        internal static RulerLayer Piece(Color32[] px, int pw, int ph, float left, float top, float k, int w, int h) =>
            Piece((x, y) => { var c = Of(px[(ph - 1 - y) * pw + x]); return new(Rgb(c) * c.W, c.W); }, pw, ph, left, top, k, w, h);
        internal static RulerLayer Piece(RulerLayer s, float left, float top, float k, int w, int h) => Piece((x, y) => { var c = s.px[y * s.w + x]; return new(Rgb(c) * c.W, c.W); }, s.w, s.h, left, top, k, w, h);
        static RulerLayer Piece(Func<int, int, Vector4> at, int pw, int ph, float left, float top, float k, int w, int h)
        {
            float wide = 3f / Math.Min(k, 1f);
            (int from, float[] part)[] Parts(int n, float start) => Enumerable.Range(0, n).Select(i =>
            {
                float mid = start + (i + 0.5f) / k;
                int from = (int)MathF.Floor(mid - wide);
                var p = new float[(int)MathF.Ceiling(mid + wide) - from];
                for (int j = 0; j < p.Length; j++) p[j] = Lanczos((from + j + 0.5f - mid) / wide * 3f);
                float all = p.Sum();
                for (int j = 0; j < p.Length; j++) p[j] /= all;
                return (from, p);
            }).ToArray();
            static float Lanczos(float x) { if (MathF.Abs(x) >= 3f) return 0f; x *= MathF.PI; return MathF.Abs(x) < 1e-4f ? 1f : 3f * MathF.Sin(x) * MathF.Sin(x / 3f) / (x * x); }
            var across = Parts(w, left); var down = Parts(h, top);
            int y0 = down[0].from, rows = down[h - 1].from + down[h - 1].part.Length - y0;
            var t = new Vector4[w * rows];
            Rows(rows, y =>
            {
                int sy = Math.Clamp(y + y0, 0, ph - 1);
                for (int x = 0; x < w; x++)
                {
                    var (from, p) = across[x];
                    Vector4 sum = default;
                    for (int j = 0; j < p.Length; j++) sum += at(Math.Clamp(from + j, 0, pw - 1), sy) * p[j];
                    t[y * w + x] = sum;
                }
            });
            return new(w, h, (x, y) =>
            {
                var (from, p) = down[y];
                Vector4 sum = default;
                for (int j = 0; j < p.Length; j++) sum += t[(from - y0 + j) * w + x] * p[j];
                float a = Math.Clamp(sum.W, 0f, 1f);
                return a <= 0f ? default : new(Vector3.Clamp(Rgb(sum) / a, Vector3.Zero, Vector3.One), a);
            });
        }

        /// <summary>At another size (the four values on their own): smaller, the average of what goes in each point; bigger, softly between them.</summary>
        internal static RulerLayer Sized(RulerLayer s, int w, int h)
        {
            float kx = s.w / (float)w, ky = s.h / (float)h;
            if (kx <= 1f) return new(w, h, (x, y) => At(s, (x + 0.5f) * kx, (y + 0.5f) * ky));
            return new(w, h, (x, y) =>
            {
                Vector4 sum = default; int n = 0;
                for (int j = (int)(y * ky); j < (int)((y + 1) * ky); j++) for (int i = (int)(x * kx); i < (int)((x + 1) * kx); i++, n++) sum += s.px[j * s.w + i];
                return sum / n;
            });
        }

        /// <summary>Between its points (the edges go on outside).</summary>
        internal static Vector4 At(RulerLayer s, float x, float y)
        {
            x = Math.Clamp(x - 0.5f, 0f, s.w - 1f); y = Math.Clamp(y - 0.5f, 0f, s.h - 1f);
            int x0 = (int)x, y0 = (int)y, x1 = Math.Min(s.w - 1, x0 + 1), y1 = Math.Min(s.h - 1, y0 + 1);
            x -= x0; y -= y0;
            return Vector4.Lerp(Vector4.Lerp(s.px[y0 * s.w + x0], s.px[y0 * s.w + x1], x), Vector4.Lerp(s.px[y1 * s.w + x0], s.px[y1 * s.w + x1], x), y);
        }

        // ------------------------------------------------------------ noise
        static float Fract(float x) => x - MathF.Floor(x);
        internal static float Hash(float x, float y)
        {
            x = Fract(x * 123.34f); y = Fract(y * 456.21f);
            float d = x * (x + 45.32f) + y * (y + 45.32f);
            return Fract((x + d) * (y + d));
        }
        internal static float Noise(float x, float y)
        {
            float ix = MathF.Floor(x), iy = MathF.Floor(y), fx = x - ix, fy = y - iy;
            fx *= fx * (3f - 2f * fx); fy *= fy * (3f - 2f * fy);
            return Mix(Mix(Hash(ix, iy), Hash(ix + 1f, iy), fx), Mix(Hash(ix, iy + 1f), Hash(ix + 1f, iy + 1f), fx), fy);
        }
        /// <summary>Clouds: six noises, each finer.</summary>
        internal static float Cloud(float x, float y)
        {
            float a = 0f, k = 0.5f;
            for (int i = 0; i < 6; i++) { a += k * Noise(x, y); (x, y) = (1.6f * x - 1.2f * y, 1.2f * x + 1.6f * y); k *= 0.5f; }
            return a;
        }

        // ------------------------------------------------------------ an outline
        /// <summary>How solid something is, at any size: blurred to twice as wide with each level.</summary>
        internal sealed class Shape
        {
            readonly List<(float[] v, int w, int h)> _level = new();
            readonly int _w, _h;
            internal Shape(RulerMask m)
            {
                _w = m.w; _h = m.h;
                _level.Add((m.v, m.w, m.h));
                while (_level.Count < 10)
                {
                    var (v, w, h) = _level[^1];
                    if (w == 1 && h == 1) break;
                    int w2 = Math.Max(1, w / 2), h2 = Math.Max(1, h / 2);
                    var o = new float[w2 * h2];
                    Rows(h2, y =>
                    {
                        int y0 = y * 2, y1 = Math.Min(h - 1, y0 + 1);
                        for (int x = 0; x < w2; x++) { int x0 = x * 2, x1 = Math.Min(w - 1, x0 + 1); o[y * w2 + x] = (v[y0 * w + x0] + v[y0 * w + x1] + v[y1 * w + x0] + v[y1 * w + x1]) / 4f; }
                    });
                    _level.Add((o, w2, h2));
                }
            }
            float Get(int l, float u, float t)
            {
                var (v, w, h) = _level[l];
                float x = Math.Clamp(u * w - 0.5f, 0f, w - 1f), y = Math.Clamp(t * h - 0.5f, 0f, h - 1f);
                int x0 = (int)x, y0 = (int)y, x1 = x0 + 1 < w ? x0 + 1 : x0, y1 = y0 + 1 < h ? y0 + 1 : y0;
                x -= x0; y -= y0;
                float a = v[y0 * w + x0], b = v[y0 * w + x1], c = v[y1 * w + x0], d = v[y1 * w + x1];
                a += (b - a) * x; c += (d - c) * x;
                return a + (c - a) * y;
            }
            internal float At(float x, float y, float level)
            {
                x = Math.Clamp(x / _w, 0.002f, 0.998f); y = Math.Clamp(y / _h, 0.002f, 0.998f);
                level = Math.Clamp(level, 0f, _level.Count - 1f);
                int l = (int)level;
                float a = Get(l, x, y), k = level - l;
                return k <= 0f ? a : a + (Get(l + 1, x, y) - a) * k;
            }

            /// <summary>For each square of 16 points: whether all within reach of it is empty (0), all solid (1) or neither (2).</summary>
            internal byte[] Squares(float reach, out int across)
            {
                int n = across = (_w + 15) / 16, down = (_h + 15) / 16, r = (int)MathF.Ceiling(reach / 16f);
                var one = new byte[n * down]; var o = new byte[one.Length];
                var v = _level[0].v;
                Rows(down, y =>
                {
                    for (int x = 0; x < n; x++)
                    {
                        float lo = 1f, hi = 0f;
                        for (int j = y * 16; j < Math.Min(_h, y * 16 + 16); j++) for (int i = x * 16; i < Math.Min(_w, x * 16 + 16); i++) { float a = v[j * _w + i]; lo = Math.Min(lo, a); hi = Math.Max(hi, a); }
                        one[y * n + x] = (byte)(hi <= 0f ? 0 : lo >= 1f ? 1 : 2);
                    }
                });
                Rows(down, y =>
                {
                    for (int x = 0; x < n; x++)
                    {
                        byte k = one[y * n + x];
                        for (int j = Math.Max(0, y - r); j <= Math.Min(down - 1, y + r) && k != 2; j++) for (int i = Math.Max(0, x - r); i <= Math.Min(n - 1, x + r); i++) if (one[j * n + i] != k) { k = 2; break; }
                        o[y * n + x] = k;
                    }
                });
                return o;
            }
        }

        // ------------------------------------------------------------ Moriarty's aura
        const float Seed = 4f;

        /// <summary>His aura on nothing, and its glow (its colour, how soft, how strong; behind: under him too). him: his outline;
        /// eye, head: where his eyes are and how big his head. Worked out at a quarter of the size: it is all soft.</summary>
        internal static RulerLayer Aura(RulerMask him, Vector2 eye, float head, Vector3 deep, Vector3 light, Vector3 glow, float soft, float strong, bool behind = false)
        {
            const int K = 4;
            int w = him.w, h = him.h;
            var small = him.Sized(w / K, h / K);
            var a = Aura(new Shape(small), w / K, h / K, eye / K, head / K, deep, light).To(c => c.W > 0f ? c : new(deep / 255f, 0f));
            var round = behind ? a.Solid().With(small, Math.Max) : a.Solid();
            return new RulerLayer(w, h).Add(glow, round.Blur(soft / K).To(v => v * strong).Sized(w, h)).Add(Sized(a, w, h));
        }

        /// <summary>Torn clouds that hang round an outline and rise off it.</summary>
        static RulerLayer Aura(Shape s, int w, int h, Vector2 eye, float head, Vector3 deep, Vector3 light)
        {
            float near = MathF.Log2(head * 0.14f), wide = MathF.Log2(head * 0.34f), reach = head * 0.175f;
            Vector2 Out(Vector2 p, float l)
            {
                float e = head * 0.06f;
                var g = new Vector2(s.At(p.X - e, p.Y, l) - s.At(p.X + e, p.Y, l), s.At(p.X, p.Y - e, l) - s.At(p.X, p.Y + e, l));
                return g / (g.Length() + 0.02f);
            }
            Vector2 Flow(Vector2 p)                                             // away from the outline and up, in slow bends
            {
                var g = Out(p, near) * 0.5f + Out(p, wide) * 0.6f;
                var e = ((p - eye) / head + new Vector2(0.81798f, 0.51685f)) * 2.2f + new Vector2(Seed);
                return Vector2.Normalize(g * 0.62f + new Vector2(0.10f, -0.80f) + (new Vector2(Cloud(e.X, e.Y), Cloud(e.X + 40f, e.Y + 40f)) - new Vector2(0.5f)) * 1.9f);
            }
            var ways = Enumerable.Range(0, 40).Select(i => { var u = new Vector2(MathF.Cos(i * 0.15708f), MathF.Sin(i * 0.15708f)); return u * (reach * Mix(0.50f, 1f, Step(-0.5f, 0.8f, u.Y))); }).ToArray();
            float Far(Vector2 p)                                                // how far the outline is, looking back down the flame: 0 on it, 1 out of reach
            {
                float m = 1f;
                foreach (var u in ways)
                    for (int j = 0; j < 16; j++)
                    {
                        float f = (j + 0.5f) / 16f;
                        if (f >= m + 1f / 16f) break;
                        if (s.At(p.X + u.X * f, p.Y + u.Y * f, 1f) <= 0.4f) continue;
                        float a = Math.Max(f - 1f / 16f, 0f), b = f;
                        for (int t = 0; t < 5; t++) { float c = (a + b) / 2f; if (s.At(p.X + u.X * c, p.Y + u.Y * c, 1f) > 0.4f) b = c; else a = c; }
                        m = Math.Min(m, (a + b) / 2f);
                        break;
                    }
                return m;
            }
            float Veil(Vector2 p)                                               // flames, drawn out along the flow
            {
                float a = 0f, all = 0f;
                for (int i = 0; i < 18; i++)
                {
                    float k = 0.5f + 0.5f * MathF.Cos((i + 0.5f) / 18f * 3.14159f);
                    var q = (p - eye) / head * 445f;
                    a += k * (Noise(q.X / 17f + Seed, q.Y / 17f + Seed) * 0.60f + Noise(q.X / 7.5f + Seed * 3f, q.Y / 7.5f + Seed * 3f) * 0.40f);
                    all += k;
                    p -= Flow(p) * (head * 0.0085f);
                }
                return a / all;
            }
            // nothing to do far from the outline; nor well inside it, where it is never seen
            var squares = s.Squares(Math.Max(reach, 40f), out int across);
            deep /= 255f; light /= 255f;
            return new(w, h, (x, y) =>
            {
                if (squares[y / 16 * across + x / 16] != 2) return default;
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float f = Far(p);
                if (f >= 1f) return default;
                var q = (p - eye) / head * 445f;
                float vv = Veil(p) - 0.5f, top = 0.40f + (Cloud(q.X / 38f + Seed, q.Y / 38f + Seed) - 0.5f) * 1.70f + vv * 2.10f, heat = Math.Clamp((top - f) / Math.Max(top, 0.05f), 0f, 1f);
                float a = Step(0f, 0.62f, heat) * Step(1f, 0.80f, f) * Mix(1f, 0.22f, Step(0.03f, 0.62f, f)) * Mix(1f, 0.74f, Step(0.6f, 1.9f, (p - eye).Length() / head));
                a *= 0.92f + 1.10f * (Cloud(q.X / 26f + Seed * 3f, q.Y / 26f + Seed * 3f) - 0.5f) + 0.95f * vv;
                return new(Mix(deep, light, Step(0f, 0.50f, heat)), Math.Clamp(a, 0f, 1f) * 0.92f);
            });
        }

        /// <summary>The aura's light on his own edges.</summary>
        internal static RulerLayer AuraLight(Shape s, int w, int h, Vector2 eye, float head, Vector3 light)
        {
            float edge = MathF.Log2(head * 0.07f), wide = MathF.Log2(head * 0.42f);
            light /= 255f;
            return new(w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                if (s.At(px, py, 0f) < 0.5f) return default;
                float r = 1f - Step(0.55f, 0.97f, s.At(px, py, edge));
                if (r <= 0f) return default;
                return new(light, r * 0.30f * Step(0.45f, 0.66f, s.At(px, py, wide)) * Step(0.80f, 1.05f, new Vector2((px - eye.X) / head, (py - eye.Y) / head * 0.92f).Length()));
            });
        }

        // ------------------------------------------------------------ Sherlock's trails of light
        /// <summary>Lines through these points, each as wide as it says there (x, y, width), and thin crackling ones.</summary>
        internal static RulerMask Lines(int w, int h, IEnumerable<Vector3[]> trails, IEnumerable<Vector2[]> bolts)
        {
            var m = new RulerMask(w, h);
            void Stroke(Vector2 a, Vector2 b, float ra, float rb)
            {
                float r = Math.Max(ra, rb) + 1f;
                var d = b - a;
                float l = d.LengthSquared();
                for (int y = Math.Max(0, (int)(Math.Min(a.Y, b.Y) - r)); y <= Math.Min(h - 1, (int)(Math.Max(a.Y, b.Y) + r)); y++)
                    for (int x = Math.Max(0, (int)(Math.Min(a.X, b.X) - r)); x <= Math.Min(w - 1, (int)(Math.Max(a.X, b.X) + r)); x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float t = l > 0f ? Math.Clamp(Vector2.Dot(p - a, d) / l, 0f, 1f) : 0f;
                        ref float v = ref m.v[y * w + x];
                        v = Math.Max(v, Math.Clamp(ra + (rb - ra) * t - Vector2.Distance(p, a + d * t) + 0.5f, 0f, 1f));
                    }
            }
            foreach (var trail in trails)
            {
                Vector3 P(int i) => trail[Math.Clamp(i, 0, trail.Length - 1)];
                var last = P(0);
                for (int i = 0; i < trail.Length - 1; i++)
                    for (int j = 1; j <= 12; j++)                               // a curve through all of them
                    {
                        float t = j / 12f;
                        Vector3 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2), q = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
                        Stroke(new(last.X, last.Y), new(q.X, q.Y), Math.Max(0.6f, last.Z / 2f), Math.Max(0.6f, q.Z / 2f));
                        last = q;
                    }
            }
            var random = new Random(2);
            foreach (var bolt in bolts)
            {
                var last = bolt[0];
                for (int i = 0; i < bolt.Length - 1; i++)
                    for (int j = 1; j <= 3; j++)
                    {
                        var q = Vector2.Lerp(bolt[i], bolt[i + 1], j / 3f);
                        if (j < 3) q += new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 4.4f;
                        Stroke(last, q, 1.5f, 1.5f);
                        last = q;
                    }
            }
            return m;
        }

        internal enum Kind { Winner, Teal, Splash }

        /// <summary>Lines as light: worn edges, gaps as of a dry brush along the way, and a glow round them.</summary>
        internal static RulerLayer Light(RulerMask lines, Kind kind)
        {
            var s = new Shape(lines);
            return new(lines.w, lines.h, (ix, iy) =>
            {
                float x = ix + 0.5f, y = iy + 0.5f, g = s.At(x, y, 3f) * 0.7f + s.At(x, y, 4.2f) * 1.05f + s.At(x, y, 5.2f);
                if (g <= 0f) return default;
                float a = Step(0.34f, 0.66f, s.At(x + (Cloud(x / 9f, y / 9f) - 0.5f) * 3.2f + (Noise(x / 2.6f, y / 2.6f) - 0.5f) * 1.1f, y + (Cloud(x / 9f + 40f, y / 9f + 40f) - 0.5f) * 3.2f + (Noise(x / 2.6f + 9f, y / 2.6f + 9f) - 0.5f) * 1.1f, 0.6f));
                if (a > 0f)
                {
                    float inside = s.At(x, y, 2.6f), dry = Step(0.60f, 0.74f, Noise((0.9f * x + 0.42f * y) / 2.2f, (0.9f * y - 0.42f * x) / 9f) * 0.55f + Cloud(x / 21f + 3f, y / 21f + 3f) * 0.62f);
                    float Near(float cx, float cy, float r) => MathF.Exp(-((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (r * r));
                    float worn = Math.Max(Math.Max(Near(862f, 212f, 52f) * Step(836f, 846f, x), Near(760f, 78f, 58f) * Step(800f, 788f, x)), Near(742f, 355f, 26f));
                    a *= 1f - worn * 0.9f * Step(0.50f, 0.60f, Noise((0.8f * x + 0.6f * y) / 1.7f, (0.8f * y - 0.6f * x) / 3.6f));
                    a *= 1f - dry * (kind == Kind.Splash ? 0.22f : 0.55f) * Step(1f, 0.45f, inside) * Step(0.12f, 0.5f, inside);
                }
                float left = Step(560f, 420f, x), dim = kind == Kind.Winner ? Mix(0.40f + 0.60f * Step(-20f, 520f, y), 1f, left) : 1f, ga = Math.Clamp(g * Mix(0.62f, 0.80f, left), 0f, 0.85f);
                Vector3 core = kind == Kind.Winner ? V(0.74f + 0.16f * left, 0.80f + 0.20f * left, 0.80f + 0.20f * left) : V(0.97f, 1f, 1f),
                        halo = kind == Kind.Winner ? V(0.13f + 0.07f * left, 0.55f + 0.23f * left, 0.56f + 0.30f * left) : kind == Kind.Teal ? V(0.42f, 0.74f, 0.77f) : V(0.16f, 0.80f, 0.84f);
                return new(Mix(halo, core, a), (a + ga * (1f - a)) * dim);
            });
        }

        // ------------------------------------------------------------ the small blurred splash
        // Colours already darkened by how solid they are.
        /// <summary>The average of a picture at every size from one to another about a point.</summary>
        static RulerLayer Rush(RulerLayer p, float cx, float cy, float from, float to)
        {
            RulerLayer Bigger(RulerLayer s, float k) => new(s.w, s.h, (x, y) => At(s, cx + (x + 0.5f - cx) / k, cy + (y + 0.5f - cy) / k));
            p = Bigger(p, from);
            float step = MathF.Pow(to / from, 1f / 128f);
            for (int n = 0; n < 7; n++) { var q = p; var b = Bigger(p, MathF.Pow(step, 1 << n)); p = new(p.w, p.h, (x, y) => (q.px[y * q.w + x] + b.px[y * q.w + x]) / 2f); }
            return p;
        }

        /// <summary>A splash screen (2048x1024) rushed out from a point, at the size of the small one (512x256).</summary>
        internal static RulerLayer Burst(RulerLayer splash, Vector2 from, float lo, float hi)
        {
            const int W = 1024, H = 512, M = 130;
            float sheet = splash.px[splash.h / 2 * splash.w + splash.w - 3].W;  // the dark sheet it lays over the game: not that
            var half = Sized(splash.To(c => new(Rgb(c) * c.W, sheet >= 1f ? 0f : Math.Max(0f, (c.W - sheet) / (1f - sheet)))), W, H);
            var wide = new RulerLayer(W + 2 * M, H + 2 * M, (x, y) => half.px[Math.Clamp(y - M, 0, H - 1) * W + Math.Clamp(x - M, 0, W - 1)]);        // (the edges go on, or it would fade out along the bottom)
            var r = Rush(wide, from.X * 2f + M, from.Y * 2f + M, lo, hi);
            return Sized(new(W, H, (x, y) => r.px[(y + M) * r.w + x + M]), W / 2, H / 2).To(c =>
            {
                if (c.W <= 0f) return default;
                float a = 1f - MathF.Pow(1f - Math.Min(1f, c.W), 1.07f);        // solid where the figure is, thin at the ends
                return new(Vector3.Min(Vector3.One, Rgb(c) / c.W * 1.066f) * a, a);
            });
        }

        /// <summary>Torn along the burst: fine lines, light and dark, and the light that tears across. white: how much of that one there is, by its colour;
        /// within: where it can be; only: where the lines darken (null: everywhere).</summary>
        internal static RulerLayer Torn(RulerLayer p, RulerLayer lines, Func<Vector3, Vector3> light, Func<Vector3, Vector3> bright, Func<Vector3, float> white, RulerLayer tear, RulerMask within, RulerMask only)
        {
            var up = new RulerMask(p.w, p.h, (x, y) => Math.Clamp(lines.px[y * p.w + x].X - 135f / 255f, 0f, 1f / 3f) * 3f).Blur(0.9f);
            return p.To((x, y, c) =>
            {
                int i = y * p.w + x;
                float dark = 0.70f + 0.30f * Math.Min(1f, lines.px[i].X * 255f / 150f);
                if (only != null) dark = Math.Max(dark, 1f - only.v[i]);
                var t = Rgb(tear.px[i]) * within.v[i];
                t = Vector3.Max(light(t), bright(t) * up.v[i]);
                var o = Rgb(c) * dark;
                return new(Vector3.Min(Mix(o, Vector3.Max(o, t), white(t)), new(c.W)), c.W);
            });
        }

        internal static RulerLayer Lit(RulerLayer p) => p.To(c => c.W <= 0f ? default : new(Vector3.Min(Vector3.One, Rgb(c) / c.W), c.W));
    }
}
