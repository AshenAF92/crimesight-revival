// CRIMESIGHT Revival - what flies around Sherlock and Moriarty in their pictures. Where the original character stood there
// was nothing behind: the smoke and the city go on from the picture's own, and the bolts and the shards are drawn whole.
using System;
using System.Numerics;
using Color32 = UnityEngine.Color32;

namespace CrimeSightRevival.Mods
{
    static partial class RulerPaint
    {
        /// <summary>Points along a smooth line through the ones given (x, y, x, y, ...), in the picture.</summary>
        static Vector2[] Way(float[] p, At at, int each = 14)
        {
            int n = p.Length / 2;
            Vector2 P(int i) { i = Math.Clamp(i, 0, n - 1); return at.On(p[i * 2], p[i * 2 + 1]); }
            var way = new Vector2[(n - 1) * each + 1];
            for (int i = 0; i < way.Length; i++)
            {
                int k = Math.Min(i / each, n - 2);
                float t = i / (float)each - k;
                Vector2 a = P(k - 1), b = P(k), c = P(k + 1), d = P(k + 2);
                way[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
            }
            return way;
        }

        /// <summary>For each pixel near a way: how far along it (0 to 1), and how far from it (left or right of it).</summary>
        static void Near(Vector2[] way, int w, int h, float reach, Action<int, int, float, float> each)
        {
            float x0 = w, y0 = h, x1 = 0, y1 = 0;
            foreach (var p in way) { x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); }
            for (int y = Math.Max(0, (int)(y0 - reach)); y < Math.Min(h, y1 + reach); y++)
                for (int x = Math.Max(0, (int)(x0 - reach)); x < Math.Min(w, x1 + reach); x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float best = reach * reach, s = 0f, d = 0f;
                    for (int i = 0; i + 1 < way.Length; i++)
                    {
                        Vector2 a = way[i], ab = way[i + 1] - a, aq = q - a;
                        float t = FM.Clamp01(Vector2.Dot(aq, ab) / Math.Max(ab.LengthSquared(), 1e-4f)), far = (aq - ab * t).LengthSquared();
                        if (far >= best) continue;
                        best = far; s = (i + t) / (way.Length - 1);
                        d = FM.Sqrt(far) * (ab.X * aq.Y - ab.Y * aq.X < 0f ? -1f : 1f);
                    }
                    if (best < reach * reach) each(x, y, s, d);
                }
        }

        /// <summary>A bolt: a white line that shakes, with its glow and a thin one that crosses it.</summary>
        static void Bolt(Color32[] dst, int w, int h, At at, float[] line, float wide)
        {
            var glow = Px.C(40, 226, 232, 255);
            for (int thin = 0; thin < 2; thin++)
            {
                var way = Way(line, at, 18);
                float seed = line[0] * 0.13f + line[1] * 0.29f + thin * 40f, width = thin == 1 ? 1.3f : wide, jump = thin == 1 ? 26f : 7f;
                for (int i = 1; i < way.Length - 1; i++)
                {
                    var along = Vector2.Normalize(way[Math.Min(i + 1, way.Length - 1)] - way[i - 1]);
                    way[i] += new Vector2(-along.Y, along.X) * (Noise(i * (thin == 1 ? 0.8f : 0.45f) + seed, 1f) - 0.5f) * jump * at.k;
                }
                Near(way, w, h, 26f * at.k, (x, y, s, d) =>
                {
                    float far = Math.Abs(d) / at.k, half = width * (0.55f + 0.7f * Noise(s * way.Length / 3f + seed, 5f)) * FM.SmoothStep(0, 1, Math.Min(s, 1f - s) / 0.05f + 0.3f);
                    int i = (h - 1 - y) * w + x;
                    glow.a = B(255f * (thin == 1 ? 0.35f : 0.8f) * (float)Math.Exp(-Math.Max(0f, far - half) / (thin == 1 ? 3f : 6.5f)));
                    dst[i] = Over(glow, dst[i]);
                    var c = Px.C(240, 255, 255, B(255f * FM.Clamp01((half - far) * at.k + 0.5f)));
                    dst[i] = Over(c, dst[i]);
                });
            }
        }

        /// <summary>Goes on with the picture's own smoke where the original character covered it: pieces of what there is, each
        /// one its middle and half its size there, then its middle, its turn (degrees) and its size here. gone: where he
        /// was.</summary>
        static Color32[] Smokes(Color32[] own, int w, int h, float[] gone, At at, float dark, float[][] pieces)
        {
            var dst = new Color32[w * h];
            foreach (var p in pieces)
            {
                float turn = p[6] * (float)Math.PI / 180f, cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn), k = Math.Abs(p[7]), over = Math.Sign(p[7]), reach = Math.Max(p[2], p[3]) * k;
                Vector2 a = at.On(p[4] - reach, p[5] - reach), b = at.On(p[4] + reach, p[5] + reach);
                for (int y = Math.Max(0, (int)a.Y); y < Math.Min(h, b.Y); y++)
                    for (int x = Math.Max(0, (int)a.X); x < Math.Min(w, b.X); x++)
                    {
                        float u = (x + 0.5f - at.x) / at.k - p[4], v = (y + 0.5f - at.y) / at.k - p[5];
                        float s = (u * cos + v * sin) / k, t = (v * cos - u * sin) / k * over;
                        float far = FM.Sqrt(s * s / (p[2] * p[2]) + t * t / (p[3] * p[3]));
                        if (far >= 1f) continue;
                        var from = at.On(p[0] + s, p[1] + t);
                        int fx = (int)from.X, fy = h - 1 - (int)from.Y;
                        if (fx < 0 || fy < 0 || fx >= w || fy >= h) continue;
                        var c = Read(own, w, h, from.X - 0.5f, h - from.Y - 0.5f);
                        float lit = FM.Clamp01((c.r - Math.Max(c.g, c.b) * 0.85f - dark) / 70f) * (1f - FM.SmoothStep(0, 1, (far - 0.55f) / 0.45f)) * (1f - gone[fy * w + fx]);
                        int i = (h - 1 - y) * w + x;
                        if (lit <= 0f) continue;
                        c.a = B(lit * 255f);
                        dst[i] = lit * 255f > dst[i].a ? Over(c, dst[i]) : Over(dst[i], c);
                    }
            }
            return dst;
        }

        static readonly float[][] HisSmoke = {                                  // in his splash screen
            // the claw, on to behind his head and down to the ring at the right
            new[] { 720f, 190, 190, 110, 890, 285, 2, 0.95f }, new[] { 720f, 190, 170, 90, 1040, 365, 2, 0.75f }, new[] { 720f, 190, 160, 80, 1180, 430, -4, 0.6f },
            new[] { 1150f, 110, 130, 75, 1330, 500, -52, 0.9f }, new[] { 1150f, 110, 130, 75, 1130, 215, 8, 0.9f }, new[] { 1450f, 390, 60, 90, 1410, 470, 30, 1f },
            // the pink one
            new[] { 580f, 440, 110, 60, 720, 478, 0, 1f }, new[] { 430f, 400, 140, 75, 850, 515, -8, 0.9f }, new[] { 580f, 440, 110, 60, 960, 535, -10, -1.1f },
            new[] { 520f, 420, 150, 75, 1090, 530, -28, 0.9f }, new[] { 580f, 440, 110, 60, 1230, 510, -34, 1f }, new[] { 650f, 240, 80, 70, 780, 390, 0, 1f },
            // around his sleeve, and by his back
            new[] { 1590f, 680, 45, 90, 1490, 680, 60, 1f }, new[] { 1560f, 860, 60, 60, 1470, 905, 30, 1f }, new[] { 1590f, 680, 45, 90, 1400, 745, 75, 0.9f },
            new[] { 1560f, 860, 60, 60, 1225, 985, 20, 1.2f }, new[] { 1590f, 680, 45, 90, 1160, 965, 110, 1f } };
        static readonly float[][] PanelSmoke = {                                // in his Profile's panel
            new[] { 375f, 398, 85, 40, 300, 402, 6, 1.1f }, new[] { 380f, 900, 75, 65, 230, 385, 40, 1.1f }, new[] { 375f, 398, 85, 40, 175, 412, 14, 1.2f }, new[] { 380f, 900, 75, 65, 120, 395, 10, -1.2f },
            new[] { 375f, 398, 85, 40, 60, 392, 18, 1.1f }, new[] { 380f, 900, 75, 65, 340, 360, -30, 1.1f }, new[] { 380f, 900, 75, 65, 420, 330, 60, 1f }, new[] { 380f, 900, 75, 65, 300, 905, 15, 1f } };

        /// <summary>The data that goes on behind Sherlock: the end of its ring, and the wave that rises at his sides.</summary>
        static void Data(Color32[] dst, int w, int h, At at, float a = 1f)
        {
            Color32 sea = Px.C(20, 110, 190, 255), teal = Px.C(60, 224, 218, 255);
            Flight(dst, w, h, at, new[] { 880f, 425, 1010, 375, 1170, 290, 1255, 190, 1230, 100, 1170, 60 }, 46f, 1300, Px.C(52, 66, 190, 255), Px.C(96, 112, 232, 255), a);
            Flight(dst, w, h, at, new[] { 20f, 380, 130, 560, 300, 680, 520, 740, 760, 750, 1000, 730, 1230, 650, 1400, 500, 1470, 300, 1460, 80 }, 50f, 2600, sea, teal, a);
        }

        // the bolts of his splash screen: the one that comes in, the loop below it (with how it goes on behind his arm), and
        // the two from the book
        static readonly float[] LoopEnd = { 470, 690, 530, 662, 600, 610, 690, 575, 780, 560, 860, 585 };
        static readonly float[][] AllBolts = {
            new[] { 0f, 270, 160, 330, 340, 425, 560, 425, 760, 490, 860, 590 }, new[] { 760f, 520, 560, 455, 400, 475, 290, 570, 360, 670, 470, 690, 600, 610, 780, 560 },
            new[] { 1370f, 590, 1410, 330, 1380, 200, 1370, 0 }, new[] { 1300f, 430, 1330, 340, 1290, 260, 1240, 280, 1250, 420, 1350, 590 } };

        /// <summary>What is missing of a picture with Sherlock's book: softer among the shards on the ground.</summary>
        static float[] Low(float[] gone, int w, int h, At at)
        {
            var wide = Grown(w, h, at, BookMan, 170f * at.k);
            for (int i = 0; i < gone.Length; i++) wide[i] = Math.Max(gone[i], wide[i] * FM.SmoothStep(0, 1, ((h - i / w - at.y) / at.k - 700f) / 120f));
            return wide;
        }

        /// <summary>Lower than from..to (from the top), the plain colours turn into those around what is missing, so that
        /// nothing shows where one ends.</summary>
        static void Meet(Color32[] plain, Color32[] own, float[] gone, int w, int h, float from, float to)
        {
            const int Q = 8;
            int qw = w / Q, qh = h / Q;
            var c = new float[5][];
            for (int k = 0; k < 5; k++) c[k] = new float[qw * qh];
            for (int y = 0; y < qh * Q; y++)
                for (int x = 0; x < qw * Q; x++)
                {
                    int i = y * w + x, q = y / Q * qw + x / Q;
                    float a = (1f - gone[i]) * (1f - FM.Clamp01((Lum(own[i]) - 110f) / 60f)), b = a * own[i].a;     // (without the shards)
                    c[0][q] += own[i].r * b; c[1][q] += own[i].g * b; c[2][q] += own[i].b * b; c[3][q] += b; c[4][q] += a;
                }
            foreach (float wide in new[] { 9f, 26f })                           // (from near, and from afar where nothing is near)
            {
                var o = new float[5][];
                for (int k = 0; k < 5; k++) o[k] = Roster.Blur(c[k], qw, qh, wide);
                float little = wide < 10f ? 0.002f * Q * Q : 0f;
                for (int q = 0; q < qw * qh; q++)
                    if (wide < 10f) { float t = FM.Clamp01(o[4][q] / (0.25f * Q * Q)); for (int k = 0; k < 5; k++) c[k][q] = c[k][q] * 0.3f + o[k][q] * (0.7f * t + little); }
                    else for (int k = 0; k < 5; k++) c[k][q] = o[k][q];
            }
            for (int y = 0; y < h; y++)
            {
                float low = FM.SmoothStep(0, 1, (h - y - from * h / 1024f) / ((to - from) * h / 1024f));
                if (low <= 0f) continue;
                for (int x = 0; x < w; x++)
                {
                    float fx = Math.Clamp((x + 0.5f) / Q - 0.5f, 0f, qw - 1.001f), fy = Math.Clamp((y + 0.5f) / Q - 0.5f, 0f, qh - 1.001f);
                    int x0 = (int)fx, y0 = (int)fy, q = y0 * qw + x0; fx -= x0; fy -= y0;
                    float At0(int k) => (c[k][q] * (1 - fx) + c[k][q + 1] * fx) * (1 - fy) + (c[k][q + qw] * (1 - fx) + c[k][q + qw + 1] * fx) * fy;
                    float a = At0(3), n = At0(4);
                    if (a <= 0f || n <= 0f) continue;
                    int i = y * w + x;
                    plain[i] = Blend(plain[i], Px.C(B(At0(0) / a), B(At0(1) / a), B(At0(2) / a), B(a / n)), low);
                }
            }
        }

        /// <summary>The plain colours behind it all, from the top to the bottom: those of a clear part of the game's (from..to,
        /// across).</summary>
        static Color32[] Rows(Color32[] own, int w, int h, int from, int to)
        {
            var rows = new Color32[h];
            var row = new Color32[to - from]; var keys = new float[to - from];
            for (int y = 0; y < h; y++)
            {
                for (int x = from; x < to; x++) { row[x - from] = own[y * w + x]; keys[x - from] = Lum(row[x - from]) * row[x - from].a; }
                Array.Sort(keys, row);
                rows[y] = row[row.Length * 2 / 5];
            }
            var dst = new Color32[w * h];
            int soft = h / 14;
            for (int y = 0; y < h; y++)
            {
                float r = 0, g = 0, b = 0, a = 0; int n = 0;
                for (int k = Math.Max(0, y - soft); k <= Math.Min(h - 1, y + soft); k++, n++) { var c = rows[k]; r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a; }
                Array.Fill(dst, a <= 0f ? default : Px.C(B(r / a), B(g / a), B(b / a), B(a / n)), y * w, w);
            }
            return dst;
        }

        /// <summary>One shard: a small slanted piece, long along where it flies.</summary>
        static void Shard(Color32[] dst, int w, int h, Vector2 p, Vector2 along, float len, float thick, Color32 c, float a)
        {
            float r = (len + thick) * 0.5f + 1f;
            for (int y = Math.Max(0, (int)(p.Y - r)); y < Math.Min(h, p.Y + r); y++)
                for (int x = Math.Max(0, (int)(p.X - r)); x < Math.Min(w, p.X + r); x++)
                {
                    float dx = x + 0.5f - p.X, dy = y + 0.5f - p.Y, u = dx * along.X + dy * along.Y, v = -dx * along.Y + dy * along.X;
                    float k = FM.Clamp01(len * 0.5f - Math.Abs(u + v * 0.6f) + 0.5f) * FM.Clamp01(thick * 0.5f - Math.Abs(v) + 0.5f) * Math.Min(1f, thick);
                    if (k <= 0f) continue;
                    int i = (h - 1 - y) * w + x;
                    var q = c; q.a = B(255f * k * a);
                    dst[i] = Over(q, dst[i]);
                }
        }

        /// <summary>Shards flying along a way, close together in its middle.</summary>
        static void Flight(Color32[] dst, int w, int h, At at, float[] line, float wide, int many, Color32 one, Color32 other, float a = 1f)
        {
            var way = Way(line, at);
            var rnd = new Random((int)(line[0] + line[1] * 7f));
            float R() => (float)rnd.NextDouble();
            for (int k = 0; k < many; k++)
            {
                float s = R(), t = R() + R() - 1f;
                int i = Math.Clamp((int)(s * (way.Length - 1)), 0, way.Length - 2);
                var along = Vector2.Normalize(way[i + 1] - way[i]);
                var p = Vector2.Lerp(way[i], way[i + 1], R()) + new Vector2(-along.Y, along.X) * t * wide * at.k;
                float thin = FM.SmoothStep(0, 1, Math.Min(s, 1f - s) / 0.15f);
                if (Noise(p.X / at.k / 42f, p.Y / at.k / 26f) * (0.1f + 0.9f * thin) < R() * 0.55f) continue;
                Shard(dst, w, h, p, along, (3f + 15f * R() * R()) * at.k, (1.4f + 2.6f * R()) * at.k, Mix(one, other, R()), a * (0.45f + 0.55f * R()));
            }
        }

        /// <summary>The ground of shards under Sherlock, turning around him: more and paler the lower. from, to: from where to
        /// where it is whole (it fades into the game's own beyond).</summary>
        static void Ground(Color32[] dst, int w, int h, At at, float from, float to, float soft, Color32 pale, Color32 deep, float a = 1f)
        {
            var rnd = new Random(77);
            float R() => (float)rnd.NextDouble();
            for (int k = 0; k < 24000; k++)
            {
                float x = from - soft + R() * (to - from + 2f * soft), low = FM.Sqrt(R()), y = 640f + 400f * low, c = (x - 1000f) / 1000f;
                y -= c * c * 210f * (1.25f - low);                             // (it rises to the sides, like a bowl)
                if (R() > FM.SmoothStep(0, 1, (x - from + soft) / soft) * FM.SmoothStep(0, 1, (to + soft - x) / soft)) continue;
                float there = Noise(x / 75f + 3f, y / 22f) * 0.6f + Noise(x / 210f, y / 60f + 8f) * 0.4f;
                if (there < 0.36f + 0.32f * R() + 0.16f * (1f - low)) continue;
                var along = Vector2.Normalize(new Vector2(1f, -c * 0.62f * (1.25f - low) + 0.1f * (R() - 0.5f)));
                bool square = R() < 0.14f;
                var col = Mix(deep, pale, FM.Clamp01(low * 1.2f - 0.35f + 0.5f * (R() - 0.5f)));
                Shard(dst, w, h, at.On(x, y), square ? Vector2.UnitX : along, (square ? 5f : 4f + 24f * R() * R()) * at.k, (square ? 5f : 1.2f + 2.6f * R() * R()) * at.k, col, a * (0.4f + 0.6f * R()));
            }
        }

        /// <summary>The Random button without either character, as the painting it comes from (the ? of Quick Match has more of
        /// it): Sherlock's blue on one side and Moriarty's red on the other, mixing in strokes of paint, with a few lights over
        /// them. Its colours meet the ones beside it.</summary>
        static Color32[] Behind(string name, Color32[] own, int w, int h, Layout l, float[] his, float[] her)
        {
            int top = (int)l.top, strip = (int)l.strip, bottom = (int)l.bottom - 1, right = l.right - 1;
            int At(int x, int y) => (h - 1 - y) * w + x;
            // the lights: small bunches of level pieces, fewer and fainter towards the red
            var lit = new float[w * h];
            var rnd = new Random(12);
            float R() => (float)rnd.NextDouble();
            for (int k = 0; k < 26; k++)
            {
                float s = Math.Min(R(), R()), cx = 158f + 150f * s, cy = top + (strip - top) * R(), wide = 5f + 9f * R(), tall = 2f + 4f * R(), a = (0.45f + 0.55f * R()) * (1f - 0.5f * s);
                for (int n = 8 + (int)(12f * R()); n > 0; n--)
                {
                    int x0 = (int)(cx + (R() + R() - 1f) * wide), y0 = (int)(cy + (R() + R() - 1f) * tall), far = x0 + 1 + (int)(4f * R());
                    float b = a * (0.35f + 0.65f * R());
                    for (int v = y0; v < y0 + (R() < 0.3f ? 2 : 1); v++)
                        for (int u = x0; u < far; u++)
                            if (v >= top && v < strip - 2) lit[At(u, v)] = Math.Max(lit[At(u, v)], b);
                }
            }
            var glow = Roster.Blur(lit, w, h, 1.2f);
            Vector3 Paint(int x, int y)
            {
                float t = FM.Clamp01((x - 165f) / 200f), bend = (Noise(x / 47f, y / 31f) - 0.5f) * 14f;
                float u = x * 0.92f + y * 0.39f, v = y * 0.92f - x * 0.39f + bend;
                float Strokes(float at) => Noise(u / 40f + at, v / 13f) * 0.5f + Noise(u / 15f + at, v / 4.2f) * 0.27f + Noise(u / 5f + at, v / 1.6f) * 0.23f;
                var c = Vector3.Lerp(new(104, 116, 182), new(104, 58, 96), FM.SmoothStep(0, 1, t * 1.8f));
                c = Vector3.Lerp(c, new(118, 36, 50), FM.SmoothStep(0, 1, t * 2f - 0.8f));
                float dark = Strokes(40f), red = Strokes(7f), pale = Strokes(23f);
                c = Vector3.Lerp(c, Vector3.Lerp(new(52, 38, 84), new(58, 18, 28), t), 0.7f * FM.SmoothStep(0, 1, (dark - 0.5f) / 0.2f));
                float on = FM.SmoothStep(0, 1, (red - 0.6f + 0.24f * t) / 0.2f) * (1f - 0.6f * FM.SmoothStep(0, 1, (dark - 0.56f) / 0.14f));
                c = Vector3.Lerp(c, Vector3.Lerp(new(206, 84, 142), new(222, 42, 56), FM.SmoothStep(0, 1, t * 1.7f)) * (0.6f + 0.8f * pale), 0.9f * on);
                c = Vector3.Lerp(c, new(250, 116, 118), 0.55f * on * FM.SmoothStep(0, 1, (pale - 0.56f) / 0.22f));
                c *= 0.7f + 0.36f * Strokes(90f) + 0.24f * Noise(u / 2.6f, v / 1.1f);          // (the brush's hairs)
                int i = At(x, y);
                return Vector3.Lerp(c, new(176, 230, 246), FM.Clamp01(glow[i] * 1.1f + lit[i] * 0.4f));
            }
            // the buttons that aren't chosen have its colours paler
            Vector3 Shade(Vector3 c) => name.StartsWith("BtnRole_Select") ? c
                : name.StartsWith("BtnRole_MouseOver") ? new(c.X * 0.473f + c.Y * 0.230f + c.Z * 0.058f + 62f, c.X * 0.199f + c.Y * 0.370f + c.Z * 0.059f + 95f, c.X * 0.199f + c.Y * 0.228f + c.Z * 0.274f + 73f)
                : new(c.X * 0.271f + c.Y * 0.416f + c.Z * 0.079f + 10f, c.X * 0.210f + c.Y * 0.478f + c.Z * 0.078f + 20f, c.X * 0.210f + c.Y * 0.417f + c.Z * 0.139f + 14f);

            // how far the painted colours are from the game's, where those are seen; and across what isn't, less and less
            var paint = new Vector3[w * h]; var off = new Vector3[w * h]; var known = new float[w * h];
            for (int y = top; y < bottom; y++)
                for (int x = Math.Max(l.left, (int)(l.slash - y) + 3); x < right; x++)
                {
                    int i = At(x, y);
                    if (y < strip - 2) paint[i] = Shade(Paint(x, y));
                    if (Math.Max(his[i], her[i]) < 0.02f) known[i] = 1f;
                }
            foreach (var (y0, y1) in new[] { (top, strip - 2), (strip - 2, strip + 3), (strip + 3, bottom) })
            {
                const int R0 = 6;
                bool line = y1 - y0 < 8;                                        // (the line between the two: each row on its own)
                for (int y = y0; y < y1; y++)
                {
                    int last = -1;
                    for (int x = l.left; x < right; x++)
                    {
                        if (known[At(x, y)] == 0f) continue;
                        Vector3 all = default; float n = 0f;
                        for (int v = line ? y : Math.Max(y0, y - R0); v <= (line ? y : Math.Min(y1 - 1, y + R0)); v++)
                            for (int u = Math.Max(l.left, x - R0); u <= Math.Min(right - 1, x + R0); u++)
                            {
                                int j = At(u, v);
                                float k = known[j] * (float)Math.Exp(-((u - x) * (u - x) + (v - y) * (v - y)) / 14f);
                                all += (new Vector3(own[j].r, own[j].g, own[j].b) - paint[j]) * k; n += k;
                            }
                        var here = off[At(x, y)] = all / n;
                        for (int u = last + 1; last >= 0 && u < x; u++) off[At(u, y)] = Vector3.Lerp(off[At(last, y)], here, (u - last) / (float)(x - last));
                        last = x;
                    }
                }
                float keep = y0 == top ? 0.985f : 1f;
                for (int turn = 0; turn < (line ? 0 : 400); turn++)
                    for (int y = y0; y < y1; y++)
                        for (int x = l.left + 1; x < right - 1; x++)
                        {
                            int i = At(x, y);
                            if (known[i] > 0f || x < l.slash - y + 3) continue;
                            var mean = (off[i - 1] + off[i + 1] + off[At(x, Math.Max(y0, y - 1))] + off[At(x, Math.Min(y1 - 1, y + 1))]) * (0.25f * keep);
                            off[i] += (mean - off[i]) * 1.6f;
                        }
            }
            var dst = (Color32[])own.Clone();
            for (int y = top; y < bottom; y++)
                for (int x = Math.Max(l.left, (int)(l.slash - y) + 3); x < right; x++)
                {
                    int i = At(x, y);
                    var o = paint[i] + off[i];
                    dst[i] = Px.C(B(o.X), B(o.Y), B(o.Z), own[i].a);
                }
            return dst;
        }

        /// <summary>A stream of light broken in small pieces, level.</summary>
        static void Stream(Color32[] dst, int w, int h, At at, float x0, float x1, float y, float wide, int many, float a = 1f)
        {
            var rnd = new Random((int)(x0 * 3f + y));
            float R() => (float)rnd.NextDouble();
            for (int k = 0; k < many; k++)
            {
                float s = R(), x = x0 + (x1 - x0) * s, t = (R() + R() - 1f) * wide * (0.35f + 0.65f * FM.SmoothStep(0, 1, Math.Min(s, 1f - s) / 0.3f));
                if (Noise(x / 24f, y) * FM.SmoothStep(0, 1, Math.Min(s, 1f - s) / 0.12f) < 0.55f * R()) continue;
                Shard(dst, w, h, at.On(x, y + t), Vector2.UnitX, (2f + 9f * R() * R()) * at.k, (1.2f + 1.8f * R()) * at.k, Mix(Px.C(96, 226, 236, 255), Px.C(236, 255, 255, 255), R()), a * (0.35f + 0.65f * R()));
            }
        }
    }
}
