// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures with another model (RulerBody, RulerCamera): how each one is
// posed and lit, and what is round it (no Unity: this runs on another thread).
//
// Made for any model: places are measured in its own heads, and what could be in the way (hair, clothes, short arms) is
// looked at on the model itself.
using System;
using System.Collections.Generic;
using System.Linq;
using static CrimeSightRevival.Mods.RulerFx;
using Color32 = UnityEngine.Color32;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;
using Quaternion = System.Numerics.Quaternion;
using Pose = CrimeSightRevival.Mods.RulerBody.Pose;
using Arm = CrimeSightRevival.Mods.RulerBody.Arm;

namespace CrimeSightRevival.Mods
{
    /// <summary>One role's pictures with one model. layer: a ready-made one (ruler\), the parts that are the same whoever is there.</summary>
    sealed class RulerPictures
    {
        readonly RulerBody _model;
        readonly bool _sherlock;
        readonly Func<string, RulerLayer> _layer;
        readonly RulerCamera _camera;
        internal RulerPictures(RulerBody model, bool sherlock, Func<string, RulerLayer> layer, RulerCamera camera) { _model = model; _sherlock = sherlock; _layer = layer; _camera = camera; }

        // ------------------------------------------------------------ the arms at its sides
        /// <summary>The right arm simply hangs, clear of the body, however long the arm or wide the body (as it is posed) is.</summary>
        static Arm Hanging(RulerBody b)
        {
            float s = b.size;
            var neck = b.At(RulerBody.Neck);
            Vector3 Rel(string n) => RulerBody.T(b.At(n) - neck) / s;
            Vector3 u = b.At("SKL_021_RUARM"), f = b.At("SKL_022_RFARM"), h = b.At("SKL_023_RHAND"), o = Rel("SKL_021_RUARM");
            float len = (Vector3.Distance(u, f) + Vector3.Distance(f, h)) / s;
            var limbs = b.Under("SKL_020_RSHLD", "SKL_010_LSHLD", RulerBody.Neck);
            // the edges of its body with the clothes (no arms, head or hair): across, in heads, and down, in arms
            var edges = new List<(Vector2 a, Vector2 b)>();
            foreach (var p in b.parts)
            {
                var v = b.Skin(p).at;
                var body = new bool[v.Length]; var at = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    float w = 0f;
                    for (int k = i * 4; k < i * 4 + 4; k++) if (limbs[p.bones[k]]) w += p.weights[k];
                    body[i] = w < 0.2f;
                    at[i] = new((v[i].X + neck.X) / s, (o.Y - (v[i].Y - neck.Y) / s) / len);
                }
                for (int i = 0; i < p.tris.Length; i += 3)
                {
                    int x = p.tris[i], y = p.tris[i + 1], z = p.tris[i + 2];
                    if (body[x] && body[y] && body[z]) { edges.Add((at[x], at[y])); edges.Add((at[y], at[z])); edges.Add((at[z], at[x])); }
                }
            }
            float Side(float from, float to)                                    // how far it reaches between two heights, along the edges too: a long skirt has few points
            {
                var all = new List<float>();
                foreach (var (p, q) in edges)
                {
                    var (a, c) = p.Y <= q.Y ? (p, q) : (q, p);
                    if (c.Y < from || a.Y > to) continue;
                    float X(float t) => c.Y > a.Y ? a.X + (c.X - a.X) * ((t - a.Y) / (c.Y - a.Y)) : Math.Min(a.X, c.X);
                    all.Add(Math.Min(X(Math.Max(from, a.Y)), X(Math.Min(to, c.Y))));
                }
                all.Sort();
                return all.Count > 0 ? all[all.Count / 200] : o.X + 0.2f;
            }
            float waist = Side(0.40f, 0.58f), hips = Side(0.80f, 1.02f);
            const float Straight = 0.965f;
            float away = Math.Max(MathF.Sin(MathF.PI / 30f) * len, Math.Min(len * 0.5f, o.X - (hips - 0.15f)));
            var down = Vector3.Normalize(V(-away, -MathF.Sqrt(len * len - away * away), 0.10f * len));
            var hand = o + down * (len * Straight);
            // the elbow beside the waist, the rest of its bend goes backwards
            float room = len / 2f * MathF.Sqrt(1f - Straight * Straight), c = Math.Max(-0.75f, Math.Min(0.5f, (waist - 0.17f - (o.X + hand.X) / 2f) / room));
            return new Arm { wrist = hand, elbow = (o + hand) / 2f + V(c * 3f, 0f, -MathF.Sqrt(1f - c * c) * 3f), fingers = Vector3.Normalize(down + V(0.10f, 0f, 0.08f)), palm = V(0.88f, 0f, -0.42f) };
        }

        /// <summary>Lowers the shoulders, or lifts them.</summary>
        static void Shoulders(RulerBody b, float right, float left)
        {
            b.Turn("SKL_020_RSHLD", RulerBody.Axis(0f, 0f, 1f, -right) * b.Rot("SKL_020_RSHLD"));
            b.Turn("SKL_010_LSHLD", RulerBody.Axis(0f, 0f, 1f, left) * b.Rot("SKL_010_LSHLD"));
        }

        // ------------------------------------------------------------ the lines
        static readonly Pose Offering = new()                                   // Moriarty: turned to the right, leaning, a hand held out to us
        {
            hips = V(0.30f, 0f, 1f), hipsUp = V(-0.10f, 1f, 0f), chest = V(0.42f, 0.08f, 1f), chestUp = V(-0.18f, 1f, 0f), head = V(0.02f, 0.10f, 1f), headUp = V(-0.08f, 1f, 0f),
            right = new Arm { wrist = V(-0.72f, 0.06f, 1.25f), elbow = V(-1.15f, -1.5f, -0.5f), fingers = V(-0.36f, 0.15f, 0.92f), palm = V(0.14f, 0.80f, 0.50f) },
            left = new Arm { wrist = V(0.95f, -1.75f, 0.1f), elbow = V(1.15f, -1f, -0.2f), fingers = V(0f, -1f, 0.1f), palm = V(-1f, 0f, 0f) },
            rightClosed = 0.13f, leftClosed = 0.30f,
        };
        static readonly Pose Explaining = new()                                 // Sherlock: turned to the left, looking back at us, a hand up beside his head
        {
            hips = V(-0.38f, 0f, 1f), chest = V(-0.55f, -0.06f, 1f), head = V(-0.48f, -0.14f, 1f),
            right = new Arm { wrist = V(-0.9f, -1.9f, 0.1f), elbow = V(-1.3f, -1f, -0.6f), fingers = V(0f, -1f, 0.1f), palm = V(0.88f, 0f, -0.42f) },
            left = new Arm { wrist = V(0.9f, -1.9f, 0.1f), elbow = V(1.3f, -1f, -0.6f), fingers = V(0f, -1f, 0.1f), palm = V(-0.88f, 0f, -0.42f) },
            rightClosed = 0.30f, leftClosed = 0.30f,
        };

        static RulerBody Speaking(RulerBody model, bool sherlock, string mood)
        {
            float calm = sherlock ? 0.10f : 0.35f, smug = sherlock ? 0.25f : 0.6f;
            var face = mood == "impatient" ? new[] { ("eyeblow_angry", 1.9f), ("mouth_angry", 0.45f), ("mouth_open", 0.5f), ("mouth_teeth", 0.65f) }
                     : mood == "smug" ? new[] { ("eyeblow_angry", smug), ("mouth_smile", sherlock ? 0.9f : 1f), ("mouth_open", 0.30f), ("eye_closeup", 0.10f) }
                     : new[] { ("eyeblow_angry", calm), ("mouth_smile", 0.5f), ("mouth_open", -0.08f) };
            if (!sherlock) { var m = model.With(face); m.Set(Offering); return m; }

            RulerBody Put(Pose p, bool up)
            {
                var c = model.With(face);
                c.LookAside(false, 0.5f, 22f);
                Shoulders(c, up ? -6f : 14f, 14f);
                c.Set(p);
                return c;
            }
            var b = Put(Explaining, false);
            var hang = Hanging(b);
            Vector3 neck = b.At(RulerBody.Neck), r = RulerBody.T(b.At("SKL_021_RUARM") - neck) / b.size, l = RulerBody.T(b.At("SKL_011_LUARM") - neck) / b.size;
            var pose = Explaining.But(p =>
            {
                p.right = hang;
                p.left = new Arm { wrist = l + RulerBody.T(hang.wrist - r), elbow = l + RulerBody.T(hang.elbow - r), fingers = RulerBody.T(hang.fingers), palm = RulerBody.T(hang.palm) };
            });
            float clear = b.Seen(b.Iris(true));
            b = Put(pose, true);
            return Raise(b, 0f, clear) ? b : Put(pose, false);                  // an arm too short for it: both simply hang
        }

        static readonly float[][] Loose = { new[] { 6f, 12f, 8f }, new[] { 9f, 16f, 10f }, new[] { 14f, 22f, 14f }, new[] { 18f, 26f, 16f } };

        /// <summary>His right hand up beside his head, open and loose, the wrist bent back: never in front of the eye, no finger in
        /// the head or its hair, and closer in with a short arm. False if it doesn't get there. more: how much further aside.</summary>
        static bool Raise(RulerBody b, float more, float clear)
        {
            float s = b.size;
            var e = b.Eye0;
            // the head as it is, with its hair or hat
            var head = new List<Vector3>();
            var on = b.Under(RulerBody.Head);
            foreach (var p in b.parts)
            {
                var v = b.Skin(p).at;
                bool Own(int i) { float w = 0f; for (int k = i * 4; k < i * 4 + 4; k++) if (on[p.bones[k]]) w += p.weights[k]; return w > 0.5f; }
                for (int i = 0; i < p.tris.Length; i += 3)
                {
                    int x = p.tris[i], y = p.tris[i + 1], z = p.tris[i + 2];
                    if (Own(x) && Own(y) && Own(z)) head.AddRange(new[] { v[x], v[y], v[z], (v[x] + v[y]) / 2f, (v[y] + v[z]) / 2f, (v[z] + v[x]) / 2f });
                }
            }
            float high = e.Y - 0.18f * s;
            var side = head.Where(v => Math.Abs(v.Y - high) < 0.06f * s && v.X - e.X > -0.75f * s && v.X < e.X && v.Z > e.Z - 0.45f * s).Select(v => v.X).OrderBy(x => x).ToList();
            float edge = side.Count > 0 ? side[side.Count / 50] : e.X - 0.35f * s;
            float? Front(float x, float y)
            {
                float? z = null;
                foreach (var v in head) if (Math.Abs(v.X - x) < 0.07f * s && Math.Abs(v.Y - y) < 0.09f * s && !(v.Z <= z)) z = v.Z;
                return z;
            }

            while (true)
            {
                float x = edge - (0.54f + more) * s;
                var goal = V(x, high, (Front(x + 0.10f * s, high) ?? e.Z) + 0.12f * s);
                var neck = RulerBody.T(b.At(RulerBody.Neck));
                Vector3 fingers = V(0.40f, 0.90f, 0.05f), want = (goal - Vector3.Normalize(fingers) * (0.75f * s) - neck) / s, best = want;
                Vector3 Tip(string from, string to) { Vector3 a = RulerBody.T(b.At(from)), c = RulerBody.T(b.At(to)); return c + (c - a) * 0.9f; }
                Vector3 Go(Vector3 wrist, Vector3 point)
                {
                    b.Reach(true, new Arm { wrist = wrist, elbow = V(-2f, -1.6f, 0.1f), fingers = point, palm = V(0.88f, -0.36f, -0.10f) });
                    b.Close(true, 0.2f);
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) b.Curl(true, RulerBody.Fingers[i][j], Loose[i][j]);
                    return goal - Tip("SKL_205_RF22", "SKL_206_RF23");
                }
                float off = float.MaxValue;
                for (int k = 0; k < 6; k++)
                {
                    var miss = Go(want, fingers);
                    float l = miss.Length() / s;
                    if (l < off) { off = l; best = want; }
                    if (l < 0.015f) break;
                    want += miss / s;
                }
                Go(best, V(-0.25f, 0.96f, 0.05f));                              // the wrist stays there, bent back: the hand lifted, the palm still towards the face
                float seen = b.Seen(b.Iris(true)), sunk = -1f;
                foreach (var (from, to) in new[] { ("SKL_202_RF11", "SKL_203_RF12"), ("SKL_205_RF22", "SKL_206_RF23"), ("SKL_208_RF32", "SKL_209_RF33"), ("SKL_212_RF42", "SKL_213_RF43"), ("SKL_215_RF52", "SKL_216_RF53") })
                    foreach (var p in new[] { RulerBody.T(b.At(to)), Tip(from, to) }) if (Front(p.X, p.Y) is float z) sunk = Math.Max(sunk, (z - p.Z) / s);
                bool hidden = seen < clear - 0.02f;
                if (off >= 0.05f && more is > -0.45f and <= 0f) more -= 0.08f;  // a short arm: the hand closer in
                else if (sunk > -0.02f && more is >= 0f and < 0.6f) more += 0.04f;
                else if (more < 0f && (sunk > -0.02f || hidden)) return false;
                else if (hidden && more < 0.3f) more += 0.05f;
                else return off < 0.08f;
            }
        }

        // how solid the game's own are, along them and down them
        static readonly (float at, float a)[] Across = { (0, 0), (14, 17), (28, 41), (42, 68), (56, 96), (70, 125), (84, 152), (98, 177), (112, 199), (126, 217), (140, 231), (154, 242), (168, 249), (196, 255), (364, 255), (378, 252), (392, 231), (406, 182), (420, 110), (434, 34), (442, 0) },
                                              Down = { (0, 255), (230, 255), (238, 234), (246, 141), (254, 78), (262, 44), (270, 24), (278, 18), (318, 18), (326, 11), (334, 8), (342, 4), (350, 0) };
        static float Curve((float at, float a)[] t, float x)
        {
            for (int i = 1; i < t.Length; i++) if (x < t[i].at) return (t[i - 1].a + (t[i].a - t[i - 1].a) * (x - t[i - 1].at) / (t[i].at - t[i - 1].at)) / 255f;
            return 0f;
        }

        static readonly RulerLight Plain = new() { from = V(-0.30f, 0.50f, 1f) };       // the same for both

        /// <summary>One of their lines: mood is normal, impatient or smug. Four times the game's size (444x350).</summary>
        internal Color32[] Talk(string mood)
        {
            const int W = 1776, H = 1400;
            var b = Speaking(_model, _sherlock, mood);
            var (at, head) = _sherlock ? (new Vector2(930f, 425f), 700f) : (new Vector2(972f, 320f), 672f);
            var pieces = b.Pieces(V(70f, 120f, 150f));
            var eye = b.Eye0;
            float top = pieces.SelectMany(p => p.at).Where(v => Math.Abs(v.X - eye.X) < 0.75f * b.size).Select(v => v.Y).DefaultIfEmpty(eye.Y).Max();
            head = Math.Max(0.78f * head, Math.Min(head, at.Y / ((top - eye.Y) / b.size)));                  // tall hair or a hat: a little smaller, so it fits
            var px = Shot(pieces, W, H, eye, at, head, b.size, 4f, Plain);                              // (the camera close, so what is held out to us grows)
            for (int y = 0; y < H; y++)
            {
                float down = Curve(Down, (H - y - 0.5f) / 4f);
                for (int x = 0; x < W; x++) { ref var c = ref px[y * W + x]; c.a = (byte)(c.a * down * Curve(Across, (x + 0.5f) / 4f) + 0.5f); }
            }
            return px;
        }

        /// <summary>The model alone. eye: what goes at that place of the picture (from its top left); head: how big one head is in
        /// it; far: the camera, in heads.</summary>
        Color32[] Shot(List<RulerPiece> pieces, int w, int h, Vector3 eye, Vector2 at, float head, float size, float far, RulerLight light)
        {
            float scale = head / size;
            return _camera.Photo(pieces, w, h, V(eye.X - (at.X - w / 2f) / scale, eye.Y + (at.Y - h / 2f) / scale, eye.Z), scale, size * far, light);
        }

        const int W = 2048, H = 1024;

        // ------------------------------------------------------------ Moriarty: the winner, and the red one beside the newspaper
        static readonly (string, float)[] Glaring = { ("eyeblow_angry", 1.3f), ("eye_closeup", 0.15f), ("mouth_smile", 0.5f) };
        static readonly RulerLight Night = new() { from = V(0.75f, 0.60f, 0.35f), colour = V(1.06f, 1f, 1.11f) };
        static readonly Vector3 Red = V(214f, 34f, 26f);                        // the game's own eyes, his and hers alike
        const float Tall = 300;                                                 // more above and below the picture, for the small one

        // both arms raised, not quite alike, chin up, straight at us
        static readonly Vector2 WinAt = new(364f, 230f);
        const float WinHead = 445f;
        static Pose Winning()
        {
            float x = (W / 2f - WinAt.X) / (WinHead * 10f), y = -(H / 2f - WinAt.Y) / (WinHead * 10f);
            return new()
            {
                hips = V(x, 0f, 1f), chest = V(x, 0.02f, 1f), head = V(x, y + 0.03f, 1f),
                right = new Arm { wrist = V(-1.08f, -0.40f, 0.60f), elbow = V(-1.35f, -2.6f, -0.5f), fingers = V(-0.50f, 0.80f, 0.28f), palm = V(0.52f, 0.80f, -0.22f) },
                left = new Arm { wrist = V(1.06f, -0.72f, 0.72f), elbow = V(0.95f, -2.6f, -0.5f), fingers = V(0.35f, 0.75f, 0.4f), palm = V(-0.7f, 0.6f, -0.35f) },
                rightClosed = 0.20f, leftClosed = 0.12f,
            };
        }

        Color32[] _winning;
        Vector2? _winEye;                                                       // the eye that glows, in heads from between both (none: hidden)
        void Win()
        {
            if (_winning != null) return;
            var b = _model.With(Glaring);
            b.Set(Winning());
            var iris = b.Iris(false);
            Vector3 e = b.Eye0, i = iris[0];
            if (b.found != RulerBody.Found.No && b.Seen(iris) >= 0.12f)
            {
                float far = b.size * 10f, f = far / (far - (i.Z - e.Z));
                Vector2 mid = new(W / 2f, H / 2f), at = WinAt + new Vector2(i.X - e.X, e.Y - i.Y) / b.size * WinHead;
                _winEye = (mid + (at - mid) * f - WinAt) / WinHead;
            }
            _winning = Shot(b.Pieces(Red), W, H + 2 * (int)Tall, e, WinAt + new Vector2(0f, Tall), WinHead, b.size, 10f, new());
        }

        /// <summary>The shadow of the brow over his eyes.</summary>
        static Vector3 Dusk(Vector3 k, Vector2 q)
        {
            float face = Step(0.40f, 0.30f, Math.Abs(q.X)) * Step(-0.60f, -0.45f, q.Y), e = q.Y - 0.070f + 0.16f * q.X + (Cloud(q.X * 6f + 3f, q.Y * 4f + 3f) - 0.5f) * 0.09f;
            return Mix(k, k * V(0.42f, 0.33f, 0.33f), (1f - Step(-0.075f, 0.055f, e)) * face * 0.80f);
        }

        internal Color32[] Winner() => (_sherlock ? SherlockWinner() : MoriartyWinner()).Out();
        internal Color32[] Aside() => (_sherlock ? SherlockAside() : MoriartyAside()).Out();
        internal Color32[] Splash() => (_sherlock ? SherlockSplash(false) : MoriartySplash(out _)).Out();

        RulerLayer MoriartyWinner()
        {
            Win();
            var raw = new RulerLayer(_winning, W, H + 2 * (int)Tall, 0, (int)Tall, W, H);
            var s = new Shape(raw.Solid());
            var him = raw.To((x, y, c) =>
            {
                if (c.W <= 0f) return default;
                Vector2 p = new(x + 0.5f, y + 0.5f), q = (p - WinAt) / WinHead;
                Vector3 own = Rgb(c), k = Dusk(own * Mix(Vector3.One, V(1.05f, 0.84f, 0.78f), 0.7f), q);
                if (_winEye is Vector2 eye)
                {
                    var d = (q - eye) * new Vector2(1f, 1.5f);
                    float r = d.LengthSquared();
                    k = Mix(k, own * V(1.6f, 0.50f, 0.22f) + V(0.45f, 0.09f, 0f), MathF.Exp(-r * 900f)) + V(1f, 0.22f, 0.04f) * (MathF.Exp(-r * 170f) * 0.42f);
                }
                // more and more of the glow from below
                float low = Step(0.45f, 1.02f, p.Y / H + 0.26f * (Cloud(q.X * 1.6f, q.Y * 1.6f) - 0.5f));
                float l = Lum(k);
                k = Mix(k, l < 0.4f ? Mix(V(0.24f, 0.09f, 0.06f), V(0.72f, 0.33f, 0.22f), l / 0.4f) : Mix(V(0.72f, 0.33f, 0.22f), V(1f, 0.91f, 0.84f), (l - 0.4f) / 0.6f), low * 0.85f);
                return new(Vector3.Clamp(k, Vector3.Zero, Vector3.One), c.W);
            });
            him.Add(AuraLight(s, W, H, WinAt, WinHead, V(228f, 98f, 52f)));
            var all = Aura(raw.Solid(), WinAt, WinHead, V(140f, 48f, 27f), V(216f, 92f, 47f), V(150f, 58f, 34f), 13f, 0.40f);
            all.Add(new RulerLayer(W, H, (x, y) =>                              // the haze: dark red high up, dull orange at the foot, gone at the right edge
            {
                float X = x + 0.5f, Y = y + 0.5f;
                float up = Y < 274f ? 9f * Step(60f, 274f, Y) : Y < 488f ? Mix(9f, 35f, (Y - 274f) / 214f) : Y < 702f ? Mix(35f, 72f, (Y - 488f) / 214f) : Y < 916f ? Mix(72f, 136f, (Y - 702f) / 214f) : Mix(136f, 150f, (Y - 916f) / 108f);
                float across = X < 1275f ? Mix(1.32f, 1f, Step(850f, 1275f, X)) : X < 1650f ? Mix(1f, 0.44f, (X - 1275f) / 375f) : Mix(0.44f, 0.05f, (X - 1650f) / 398f);
                var c = Mix(Mix(V(153f, 62f, 62f), V(166f, 70f, 63f), Step(600f, 809f, Y)), V(206f, 108f, 67f), Step(800f, 1010f, Y)) / 255f;
                return new(c, Math.Clamp((up * across + Hash(X, Y) - 0.5f) / 255f, 0f, 1f) * Step(0f, 0.05f, X / W));
            }));
            all.Add(him).Add(_layer("m_chips").To(c => Lift(c, 235f, 9f)));
            return all.Through((x, y) => Math.Min(1f, x / 102f));
        }

        // the tints of the red one, from dark to light
        static readonly Vector3[] Reds = { V(42f, 8f, 1f), V(79f, 24f, 14f), V(106f, 48f, 37f), V(133f, 72f, 61f), V(157f, 97f, 85f), V(185f, 124f, 111f), V(204f, 153f, 142f), V(227f, 178f, 167f), V(247f, 203f, 192f), V(255f, 247f, 243f) };

        RulerLayer MoriartyAside()
        {
            Win();
            const int S = 1024;
            const float K = 0.7717f, X0 = 31.84f, Y0 = -24.11f;                 // it is the winner, smaller: as the game's two are
            var at = (WinAt - new Vector2(X0, Y0)) * K;
            const float Head = WinHead * K;
            var raw = Piece(_winning, W, H + 2 * (int)Tall, X0, Y0 + Tall, K, S, S);
            var s = new Shape(raw.Solid());
            var him = raw.To((x, y, c) =>
            {
                if (c.W <= 0f) return default;
                var q = (new Vector2(x + 0.5f, y + 0.5f) - at) / Head;
                float l = MathF.Pow(Math.Clamp((Lum(Dusk(Rgb(c), q)) - 0.05f) * 1.10f, 0f, 1f), 0.88f);
                float t = Math.Clamp(l * 10f - 0.5f, 0f, 9f);
                int i = Math.Min((int)t, 8);
                var k = Mix(Reds[i], Reds[i + 1], t - i) / 255f;
                if (_winEye is Vector2 eye)                                     // an ember, not a lamp
                {
                    var d = (q - eye) * new Vector2(1f, 1.5f);
                    float e = d.LengthSquared();
                    k = Mix(k, k * V(1.25f, 0.55f, 0.40f) + V(0.24f, 0.05f, 0.02f), MathF.Exp(-e * 900f)) + V(0.50f, 0.17f, 0.09f) * (MathF.Exp(-e * 260f) * 0.30f);
                }
                return new(Vector3.Clamp(k, Vector3.Zero, Vector3.One), c.W);
            });
            him.Add(AuraLight(s, S, S, at, Head, V(204f, 126f, 108f)));
            var all = Aura(raw.Solid(), at, Head, V(150f, 76f, 62f), V(200f, 118f, 100f), V(176f, 96f, 82f), 15f, 0.26f, true);
            return all.Through(new RulerMask(S, S, (x, y) => x >= 22 && x <= S - 23 && y >= 22 ? 1f : 0f).Blur(9f)).Add(him);
        }

        // ------------------------------------------------------------ Moriarty: the splash screen, the strip with his eyes, and the blurred one
        static readonly Pose Leaving = new()                                    // from behind, looking aside, a hand up
        {
            hips = V(0.67f, 0f, -0.82f), chest = V(0.62f, 0.05f, -0.84f), head = V(1f, 0.02f, 0.12f),
            right = new Arm { wrist = V(1.06f, -0.45f, -0.3f), elbow = V(1.35f, -1.8f, -0.15f), fingers = V(0.65f, 0.6f, -0.1f), palm = V(-0.5f, 0.8f, -0.25f) },
            left = new Arm { wrist = RulerBody.OnHip, elbow = V(-2f, -1.1f, 0.4f), fingers = V(0.45f, -0.5f, -0.75f), palm = V(0.85f, 0f, 0.3f) },
            rightClosed = 0.3f, leftClosed = 0.42f,
        };

        /// <summary>Him by night, with a thin red light along his right side. eye: the one that glows, in heads (none: hidden).</summary>
        static Vector3 ByNight(Vector3 k, Shape s, Vector2 p, Vector2 q, float head, Vector2? eye)
        {
            float low = Step(0.6f, 2.8f, q.Y);
            k = Mix(k, V(0.74f, 0.40f, 0.82f) * Lum(k), 0.35f + 0.4f * low) * Mix(1.12f, 0.80f, low);
            float face = Step(0.30f, 0.18f, new Vector2(q.X + 0.01f, (q.Y + 0.02f) * 1.25f).Length()), dark = Step(-0.06f, 0.09f, -(q.Y - 0.10f + 0.25f * q.X) + (Cloud(q.X * 6f, q.Y * 6f) - 0.5f) * 0.07f);
            k *= 1f - 0.50f * face * dark;
            if (eye is Vector2 e) k += V(1f, 0.10f, 0.05f) * (MathF.Exp(-(q - e).LengthSquared() * 5200f) * 0.62f);
            return k + V(0.80f, 0.20f, 0.20f) * (Step(0.25f, 0.75f, 1f - s.At(p.X + 0.022f * head, p.Y + 0.006f * head, 2.2f)) * 0.55f * Step(0.3f, 0.8f, q.Y));
        }

        static readonly Vector2 SplashAt = new(1196f, 335f), SplashEye = new(1201.1f, 335f);       // where he is, and the eye we see
        const float SplashHead = 312f;
        // how solid the original's paint is, by how bright it is
        static readonly int[] Paint = { 179, 183, 187, 190, 193, 196, 199, 202, 205, 208, 211, 213, 216, 219, 221, 223, 225, 227, 230, 232, 234, 236, 237, 239, 241, 242, 245, 247, 249, 251, 253, 254 };

        RulerBody _leaving;
        Vector3 _leavingEye;                                                    // its iris; and whether it shows
        bool _leavingSeen;
        void Leave()
        {
            if (_leaving != null) return;
            // something in front of the eye (a collar, a scarf, hair): the chin comes up bit by bit until it shows; if that isn't
            // enough the head turns to us, and the body follows it round
            var tries = new List<(float turn, float chin)>();
            for (int n = 0; n < 4; n++) tries.Add((72f, -0.05f + n * 0.05f));
            for (float t = 66f; t > 23f; t -= 6f) tries.Add((t, 0.1f));
            float seen = -1f;
            foreach (var (turn, chin) in tries)
            {
                float a = turn * MathF.PI / 180f, d = (72f - turn) * MathF.PI / 90f, l = new Vector2(1f, 0.12f).Length();
                Vector3 Round(Vector3 v) => V(v.X * MathF.Cos(d) - v.Z * MathF.Sin(d), v.Y, v.X * MathF.Sin(d) + v.Z * MathF.Cos(d));
                var c = _model.With(Glaring);
                c.LookAside(true, c.found == RulerBody.Found.Game ? 0.55f : 0.40f, 30f);
                c.Set(Leaving.But(p => { p.head = V(l * MathF.Sin(a), chin, l * MathF.Cos(a)); p.hips = Round(p.hips); p.chest = Round(p.chest); }));
                var i = c.Iris(true);
                float see = c.found == RulerBody.Found.No ? 0f : c.Seen(i);
                if (see > seen + 0.02f) (_leaving, _leavingEye, seen) = (c, i[0], see);
                if (see >= 0.35f || c.found == RulerBody.Found.No) break;
            }
            _leavingSeen = seen >= 0.12f;
        }

        /// <summary>Him in the splash screen, as big as wanted: the strip is the same from closer. to: where his eye goes; head: how
        /// big his head is.</summary>
        RulerLayer Leaves(int w, int h, Vector2 to, float head)
        {
            Leave();
            var b = _leaving;
            Vector3 e = b.Eye0, i = _leavingEye;
            float scale = head / b.size, far = b.size * 10f, f = far / (far - (i.Z - e.Z)), k = head / SplashHead;
            Vector2 off = SplashEye - new Vector2(W / 2f, H / 2f), middle = to - off * k, at = to - (SplashEye - SplashAt) * k;
            Vector2? glow = _leavingSeen ? (middle + off * (k * f) - at) / head : null;
            var raw = new RulerLayer(_camera.Photo(b.Pieces(Red), w, h, V(i.X - off.X * k / scale, i.Y + off.Y * k / scale, e.Z), scale, far, Night, middle), w, h);
            var s = new Shape(raw.Solid());
            return raw.To((x, y, c) =>
            {
                if (c.W <= 0f) return default;
                var p = new Vector2(x + 0.5f, y + 0.5f);
                return new(Vector3.Clamp(ByNight(Rgb(c), s, p, (p - at) / head, head, glow), Vector3.Zero, Vector3.One), c.W);
            });
        }

        RulerLayer MoriartySplash(out RulerLayer him) => Left(him = Leaves(W, H, SplashEye, SplashHead), _layer("m_behind"), _layer("m_front"));
        static RulerLayer Left(RulerLayer him, RulerLayer behind, RulerLayer front) => new(him.w, him.h, (x, y) =>
        {
            int n = y * him.w + x;
            var k = Rgb(Over(him.px[n], new(Rgb(behind.px[n]), 1f)));
            var c = Rgb(front.px[n]);
            float v = Top(c), a = v < 8f / 255f ? 0f : Math.Min(1f, v * 1.15f);
            k = Mix(k, v > 0.03f ? c / v * Math.Min(1f, v * 1.15f) : c, a);
            v = Top(k) * 255f / 8f;
            int j = Math.Min(31, (int)v);
            return new(k, Math.Max(him.px[n].W, Math.Min(1f, (Paint[j] + (Paint[Math.Min(31, j + 1)] - Paint[j]) * (v - j)) / 255f)));
        });

        internal Color32[] Strip() => (_sherlock ? SherlockStrip() : MoriartyStrip()).Out();

        const int StripH = 440;

        RulerLayer MoriartyStrip()
        {
            // a piece of the splash screen from closer, all of it
            const float Head = 1193f, K = Head / SplashHead;
            var to = new Vector2(1307f, 277.5f);
            var corner = SplashEye - to / K;
            RulerLayer Closer(string name) => Piece(_layer(name), corner.X, corner.Y, K, W, StripH);
            var fade = _layer("m_fade");
            return Left(Leaves(W, StripH, to, Head), Closer("m_behind"), Closer("m_front")).Through((x, y) => fade.px[y].X);
        }

        const int Small = 512;
        internal Color32[] Blurred() => (_sherlock ? SherlockBlurred() : MoriartyBlurred()).Out();

        RulerLayer MoriartyBlurred()
        {
            var middle = new Vector2(305.4f, 87f);
            var all = Burst(MoriartySplash(out var him), middle, 0.893f, 1.157f);
            var solid = Burst(him, middle, 0.893f, 1.157f).Solid();
            var fire = _layer("m_fire");
            all = all.To((x, y, c) => Vector4.Max(c, fire.px[y * Small + x] * (1f - solid.v[y * Small + x])));
            // torn only where he is
            var torn = Torn(all, _layer("m_lines"), t => t * 0.80f, t => Vector3.Min(Vector3.One, t * 2.6f), t => Math.Min(215f / 255f, t.X), _layer("m_tear"), solid, solid);
            return Lit(torn);
        }

        // ------------------------------------------------------------ Sherlock: the old book open on his hand, light rising from it
        static readonly RulerLight Reading = new() { from = V(0.28f, 0.50f, 1f) }, Flat = new() { shade = 1f, shadow = 0f };
        static readonly (string, float)[] Sure = { ("eyeblow_angry", 1f), ("eye_open", 0.25f), ("mouth_smile", 0.5f), ("mouth_open", -0.08f) };
        const float Lying = 172f, Standing = 56f, BookSize = 0.4457f / 0.138f;  // the angles of its two halves; its size, in heads

        /// <summary>A direction of one half of the book, along it, and the one out of its pages.</summary>
        static (Vector3 x, Vector3 y) Half(float deg, Vector3 back, float side)
        {
            var v = V(MathF.Cos(deg * MathF.PI / 180f), MathF.Sin(deg * MathF.PI / 180f), 0f);
            var x = Vector3.Normalize(v - back * Vector3.Dot(v, back));
            return (x, Vector3.Cross(x, back) * side);
        }

        sealed class Reader { public RulerBody b; public List<RulerPiece> pieces; public int book; public Vector3 foot, page; public float k; }    // book: its first piece; foot: of its back; page: the side of the pages; k: metres in one of its own

        /// <summary>Him with the book, for a picture with his eyes there and his head so big: he is turned to its camera.</summary>
        Reader WithBook()
        {
            float cx = (W / 2f - ReadAt.X) / (ReadHead * 10f), cy = -(H / 2f - ReadAt.Y) / (ReadHead * 10f) + 0.106f;       // (seen from a little below)
            Vector3 Aim(float x, float y, float z) => V(x + cx * z, y + cy * z, z);
            var back = Vector3.Normalize(Aim(-0.12f, 0.34f, 0.93f));
            var (x, y) = Half(Lying, back, 1f);
            Vector3 foot = Aim(0.483f, -0.724f, 0.858f), under = (x * -0.047f + back * -0.030f - y * (0.008f + 0.020f)) * BookSize;
            var pose = new Pose
            {
                hips = Aim(0f, 0f, 1f), chest = Aim(-0.124f, -0.046f, 0.991f), chestUp = V(0.052f, 0.997f, 0.052f), head = Aim(0.013f, -0.202f, 0.979f), headUp = V(-0.021f, 0.979f, 0.203f),
                right = new Arm { wrist = Aim(-0.474f, -0.376f, 0.563f), elbow = V(-1.248f, -0.556f, 0.072f), fingers = Aim(0.84f, 0.54f, 0.05f), palm = Aim(0.13f, -0.28f, -0.95f) },
                left = new Arm { wrist = foot + under, elbow = V(1.014f, -0.850f, -0.024f), fingers = Vector3.Normalize(x + back * 0.6f), palm = y },
            };
            RulerBody Put(Pose p)
            {
                var c = _model.With(Sure);
                Shoulders(c, 14f, 14f);
                c.Set(p);
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        c.Curl(true, RulerBody.Fingers[i][j], Hang[i][j]);
                        var q = RulerBody.Axis(0f, 0f, 1f, Under[i][j]);
                        c.Bend(RulerBody.Finger(false, RulerBody.Fingers[i][j]), j == 0 ? RulerBody.Axis(0f, 1f, 0f, 3f - 3f * i) * q : q);
                    }
                c.Bend(RulerBody.Finger(false, "0110"), RulerBody.Axis(0f, 1f, 0f, 24f));
                c.Bend(RulerBody.Finger(false, "0211"), RulerBody.Axis(0f, 1f, 0f, 4f));
                return c;
            }
            var b = Put(pose);
            var hang = Hanging(b);
            b = Put(pose.But(p => p.right = hang));
            // the book goes where the hand got to
            var o = RulerBody.T(b.At("SKL_013_LHAND")) - under * b.size;
            var r = new Reader { b = b, pieces = b.Pieces(V(70f, 120f, 150f)), foot = o, k = b.size * BookSize };
            r.book = r.pieces.Count;
            r.page = o + (x * 0.136f + y * 0.014f + back * 0.095f) * r.k;
            r.pieces.AddRange(Book(o, back, r.k));
            return r;
        }
        static readonly float[][] Hang = { new[] { 12f, 18f, 12f }, new[] { 14f, 20f, 12f }, new[] { 17f, 22f, 14f }, new[] { 20f, 24f, 16f } },
                                  Under = { new[] { 4f, 8f, 5f }, new[] { 4f, 8f, 5f }, new[] { 5f, 9f, 6f }, new[] { 7f, 11f, 7f } };

        RulerTex Tex(string name) { var l = _layer(name); return new(l.Out(), l.w, l.h); }

        /// <summary>The book, open: its cover, the paper, the pages' edges, the inside of the cover, its back and the lining.</summary>
        List<RulerPiece> Book(Vector3 o, Vector3 back, float k)
        {
            static Vector3 Col(int r, int g, int b) => V(Linear(r), Linear(g), Linear(b));
            static float Linear(int c) => c <= 10 ? c / 255f / 12.92f : MathF.Pow((c / 255f + 0.055f) / 1.055f, 2.4f);
            var m = new[]
            {
                new RulerPiece { tex = Tex("s_cover") }, new RulerPiece { tint = Col(0xf6, 0xf0, 0xdc) }, new RulerPiece { tex = Tex("s_pages") },
                new RulerPiece { tint = Col(0x6d, 0x86, 0x8a) }, new RulerPiece { tex = Tex("s_spine") }, new RulerPiece { tint = Col(0x4d, 0x5f, 0x62) },
            };
            var at = m.Select(_ => new List<Vector3>()).ToArray(); var normal = m.Select(_ => new List<Vector3>()).ToArray(); var uv = m.Select(_ => new List<Vector2>()).ToArray(); var tris = m.Select(_ => new List<int>()).ToArray();
            void Quad(int i, Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d, params Vector2[] u)
            {
                var v = new[] { a, b, c, d };
                if (u.Length == 0) u = new Vector2[4];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) { Array.Reverse(v); u = Enumerable.Reverse(u).ToArray(); }
                int t = at[i].Count;
                at[i].AddRange(v); uv[i].AddRange(u); n = Vector3.Normalize(n);
                normal[i].AddRange(new[] { n, n, n, n }); tris[i].AddRange(new[] { t, t + 1, t + 2, t, t + 2, t + 3 });
            }
            float half = 0.095f * k, wide = 0.138f * k, start = 0.015f * k, l = half + 0.006f * k;
            (Vector3 x, Vector3 y) Side(float deg, float side)
            {
                var (x, y) = Half(deg, back, side);
                Vector3 C(float a, float b, float c) => o + x * a + y * b + back * c;
                float w = wide + 0.008f * k, t = 0.008f * k;
                Quad(0, -y, C(start, -t, -l), C(w, -t, -l), C(w, -t, l), C(start, -t, l), new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f));
                Quad(3, y, C(start, 0f, -l), C(w, 0f, -l), C(w, 0f, l), C(start, 0f, l));
                Quad(3, back, C(start, -t, l), C(w, -t, l), C(w, 0f, l), C(start, 0f, l));
                Quad(3, -back, C(start, -t, -l), C(w, -t, -l), C(w, 0f, -l), C(start, 0f, -l));
                Quad(3, x, C(w, -t, -l), C(w, -t, l), C(w, 0f, l), C(w, 0f, -l));
                float High(float a) => 0.010f * k + 0.033f * k * MathF.Sin(Math.Min(1f, a / (0.045f * k)) * MathF.PI / 2f) * (1f - 0.42f * MathF.Pow(a / wide, 1.6f));
                const int N = 18;
                for (int i = 0; i < N; i++)
                {
                    float a = wide * i / N, b = wide * (i + 1) / N, ha = High(a), hb = High(b);
                    Quad(1, y - x * ((hb - ha) / (b - a)), C(a, ha, -half), C(b, hb, -half), C(b, hb, half), C(a, ha, half));
                    foreach (float z in new[] { half, -half }) Quad(2, back * z, C(a, 0f, z), C(b, 0f, z), C(b, hb, z), C(a, ha, z), new(0f, (float)i / N), new(0f, (i + 1f) / N), new(1f, (i + 1f) / N), new(1f, (float)i / N));
                }
                Quad(2, x, C(wide, 0f, -half), C(wide, 0f, half), C(wide, High(wide), half), C(wide, High(wide), -half), new(0f, 0f), new(0f, 1f), new(1f, 1f), new(1f, 0f));
                return (x, y);
            }
            var (xa, ya) = Side(Lying, 1f);
            var (xb, yb) = Side(Standing, -1f);
            // its rounded back
            Vector3 pa = o + xa * start - ya * (0.008f * k), pb = o + xb * start - yb * (0.008f * k), ca = pa - xa * (0.021f * k), cb = pb - xb * (0.021f * k);
            Vector3 Arc(float t) => (1f - t) * (1f - t) * (1f - t) * pa + 3f * (1f - t) * (1f - t) * t * ca + 3f * (1f - t) * t * t * cb + t * t * t * pb;
            for (int i = 0; i < 14; i++)
            {
                float t = i / 14f, u = (i + 1) / 14f;
                Vector3 p = Arc(t), q = Arc(u), n = Vector3.Normalize((p + q) / 2f - o - (xa + xb) * 0.02f);
                Quad(4, n, p - back * l, q - back * l, q + back * l, p + back * l, new(t, 0f), new(u, 0f), new(u, 1f), new(t, 1f));
                foreach (float z in new[] { l, -l })
                {
                    Quad(3, back * z, p + back * z, q + back * z, q - n * (0.004f * k) + back * z, p - n * (0.004f * k) + back * z);
                    Quad(5, back * z, p + back * (z * 0.97f), q + back * (z * 0.97f), o + back * (z * 0.96f), o + back * (z * 0.96f));
                }
            }
            // one page turning over
            var (xp, yp) = Half((Lying + Standing) / 2f + 6f, back, 1f);
            Vector3 Page(float t, float z) => o + back * z + xp * (0.02f * k + (wide - 0.03f * k) * t) + yp * (0.022f * k * MathF.Sin(t * 2.6f));
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = Page(i / 10f, -half), b = Page(i / 10f + 0.1f, -half), c = Page(i / 10f + 0.1f, half), d = Page(i / 10f, half), under = yp * (0.001f * k);
                Quad(1, yp, a, b, c, d);
                Quad(1, -yp, a - under, b - under, c - under, d - under);
            }
            for (int i = 0; i < m.Length; i++) { m[i].at = at[i].ToArray(); m[i].normal = normal[i].ToArray(); m[i].uv = uv[i].ToArray(); m[i].tris = tris[i].ToArray(); }
            return m.ToList();
        }

        // The splash screen is the winner's photo, a little smaller: one, with room for both and for the small teal one.
        static readonly Vector2 ReadAt = new(457f, 230f);
        const float ReadHead = 440f;
        const int Wider = 820, Higher = 264, ReadW = W + 2 * Wider, ReadH = H + 2 * Higher;
        Color32[] _reading, _front, _pages;                                     // him; what stands before the light that rises from the pages; where the pages show
        Vector2 _foot, _page;                                                   // the foot of the book's back and the side of its pages, in the winner

        List<RulerPiece> _posed; Vector3 _seenFrom; float _seenScale, _seenFar;   // the same view again, for the strip
        Vector2 _eyes;                                                          // between his eyes, in the winner

        void Read()
        {
            if (_reading != null) return;
            var r = WithBook();
            Vector3 e = r.b.Eye0;
            float scale = ReadHead / r.b.size, far = r.b.size * 10f;
            var at = V(e.X - (ReadAt.X - W / 2f) / scale, e.Y + (ReadAt.Y - H / 2f) / scale, e.Z);
            Color32[] Draw(List<RulerPiece> p, RulerLight l) => _camera.Photo(p, ReadW, ReadH, at, scale, far, l);
            Vector2 See(Vector3 v) { float f = scale * far / (far - (v.Z - at.Z)); return new(W / 2f + (v.X - at.X) * f, H / 2f - (v.Y - at.Y) * f); }
            _foot = See(r.foot); _page = See(r.page);
            _eyes = (See(r.b.Iris(true)[0]) + See(r.b.Iris(false)[0])) / 2f;
            (_posed, _seenFrom, _seenScale, _seenFar) = (r.pieces, at, scale, far);
            // the near side of the book, and the hand that holds it (not the paper itself: the light comes out of it)
            float near = r.foot.Z - 0.02f / 0.138f * r.b.size;
            var front = new List<RulerPiece>();
            for (int i = 0; i < r.pieces.Count; i++)
            {
                var p = r.pieces[i];
                if (i >= r.book) { if (i != r.book + 1) front.Add(p); continue; }
                var t = new List<int>();
                for (int j = 0; j < p.tris.Length; j += 3) if (p.at[p.tris[j]].Z > near && p.at[p.tris[j + 1]].Z > near && p.at[p.tris[j + 2]].Z > near) { t.Add(p.tris[j]); t.Add(p.tris[j + 1]); t.Add(p.tris[j + 2]); }
                if (t.Count > 0) front.Add(p.But(q => q.tris = t.ToArray()));
            }
            _front = Draw(front, Reading);
            _pages = Draw(r.pieces.Select((p, i) => p.But(q => { q.tex = null; q.tint = i == r.book + 1 || i == r.book + 2 ? Vector3.One : Vector3.Zero; })).ToList(), Flat);
            _reading = Draw(r.pieces, Reading);
        }

        // The trails of light: x, y and how wide. Up from the book, and across his chest.
        static Vector3[] Trail(params float[] p) => Enumerable.Range(0, p.Length / 3).Select(i => V(p[i * 3], p[i * 3 + 1], p[i * 3 + 2])).ToArray();
        static Vector2[] Bolt(params float[] p) => Enumerable.Range(0, p.Length / 2).Select(i => new Vector2(p[i * 2], p[i * 2 + 1])).ToArray();
        static readonly Vector3[][] Rising = {
            Trail(822, -20, 46, 820, 60, 42, 818, 130, 36, 816, 180, 32, 806, 225, 36, 792, 265, 34, 772, 300, 28, 755, 330, 22, 744, 360, 18, 734, 395, 13, 727, 428, 2),
            Trail(746, 350, 16, 742, 330, 22, 735, 290, 22, 722, 255, 20, 708, 232, 16, 692, 223, 12, 672, 228, 11, 658, 250, 11, 653, 290, 10, 655, 330, 10, 663, 365, 10, 678, 410, 10, 696, 455, 9, 714, 500, 9, 736, 545, 8, 757, 583, 4),
            Trail(690, -15, 10, 722, 25, 12, 748, 60, 15, 775, 95, 13, 800, 130, 10, 814, 152, 7),
            Trail(824, 165, 12, 848, 192, 14, 868, 220, 16, 880, 255, 18, 879, 285, 13, 879, 318, 2),
            Trail(876, 256, 9, 862, 275, 11, 852, 310, 11, 847, 345, 10, 843, 378, 2),
            Trail(849, 347, 6, 830, 352, 8, 812, 380, 8, 803, 420, 7, 799, 465, 7, 794, 510, 8, 797, 545, 7, 800, 575, 3) };
        static readonly Vector3[][] Crossing = {
            Trail(-10, 470, 3, 50, 482, 5, 95, 500, 7, 130, 525, 10, 160, 550, 9, 180, 580, 9, 198, 606, 9, 225, 616, 13, 255, 618, 12, 268, 596, 12, 286, 573, 14, 308, 566, 13, 326, 577, 12, 343, 605, 11, 362, 621, 8, 396, 626, 1),
            Trail(392, 626, 2, 350, 632, 9, 312, 650, 10, 291, 672, 10, 286, 690, 11, 312, 699, 8, 370, 696, 7, 430, 690, 7, 452, 674, 7, 465, 654, 8, 500, 643, 11, 526, 640, 5, 538, 641, 2) };
        static readonly Vector2[][] RisingBolts = {
            Bolt(600, 275, 602, 293, 620, 308, 636, 330, 632, 350, 655, 354, 668, 370, 679, 368, 678, 386),
            Bolt(750, 235, 753, 255, 743, 268, 747, 290, 742, 305),
            Bolt(828, 205, 842, 235, 840, 265, 818, 285, 812, 300, 795, 310, 775, 315, 758, 330),
            Bolt(748, 75, 752, 95, 765, 108, 790, 128, 806, 145),
            Bolt(592, 403, 598, 425, 594, 455, 597, 485, 613, 502, 630, 485, 660, 480, 678, 478, 660, 500, 668, 515, 690, 515, 705, 535, 722, 540, 742, 553, 752, 572),
            Bolt(592, 403, 632, 408, 645, 425, 660, 450, 690, 470, 715, 485, 735, 497, 745, 510, 748, 525, 762, 540, 766, 560, 764, 578),
            Bolt(795, 470, 783, 480, 785, 495, 772, 507, 775, 523, 788, 535, 790, 555) };
        static readonly Vector2[][] CrossingBolts = {
            Bolt(95, 500, 105, 520, 118, 528, 130, 515, 160, 520, 170, 535, 182, 545, 185, 565, 196, 580, 196, 600),
            Bolt(198, 608, 230, 604, 246, 600),
            Bolt(286, 690, 272, 672, 278, 655) };
        static readonly Vector2 Foot0 = new(822f, 640f), Page0 = new(522f, 640f);      // where the book is in the game's

        /// <summary>The trails, as they come out of his book wherever it is (high up they stay where they are).</summary>
        (IEnumerable<Vector3[]> up, IEnumerable<Vector2[]> upBolts, IEnumerable<Vector3[]> across, IEnumerable<Vector2[]> acrossBolts) Trails(bool lean)
        {
            Vector2 Up(Vector2 p) => lean ? p + (_foot - Foot0) * Step(230f, 600f, p.Y) : p;
            Vector2 Across(Vector2 p) => p + (_page - Page0) * Step(370f, 515f, p.X);
            Vector3[] Each(Vector3[] t, Func<Vector2, Vector2> f) => t.Select(p => new Vector3(f(new(p.X, p.Y)), p.Z)).ToArray();
            return (Rising.Select(t => Each(t, Up)), RisingBolts.Select(t => t.Select(p => Up(t[0].X == 592f ? new(Foot0.X + (p.X - Foot0.X) * 0.58f, p.Y) : p)).ToArray()),
                    Crossing.Select(t => Each(t, Across)), CrossingBolts.Select(t => t.Select(Across).ToArray()));
        }

        /// <summary>The light in the winner and in the teal one, rising from behind the near side of the book.</summary>
        RulerLayer BookLight(RulerFx.Kind kind)
        {
            var (up, upBolts, across, acrossBolts) = Trails(true);
            return Light(Lines(W, H, up.Concat(across), upBolts.Concat(acrossBolts)), kind).Through((x, y) => 1f - Fronts(_front, x, y) * Step(545f, 570f, x));
        }
        static float Fronts(Color32[] c, int x, int y) => c[(ReadH - 1 - Higher - y) * ReadW + Wider + x].a / 255f;

        RulerLayer SherlockWinner()
        {
            Read();
            var raw = new RulerLayer(_reading, ReadW, ReadH, Wider, Higher, W, H);
            var solid = raw.Solid();
            var light = BookLight(RulerFx.Kind.Winner);
            var haze = Sized(_layer("s_haze"), W, H);
            var all = haze.To(c => Lift(c, 235f, 1f)).Add(_layer("s_specks").To(c => Lift(c, 215f, 8f)));
            all.Add(V(24f, 108f, 116f), solid.Blur(20f).To(a => a * 0.62f)).Add(V(64f, 190f, 196f), solid.Most(7).Blur(3.2f).To(a => a * 0.85f));      // the thin light round him
            var lit = light.Solid().Blur(26f);
            all.Add(raw.To((x, y, c) =>
            {
                if (c.W <= 0f) return default;
                float d = 0.74f + 0.26f * Step(0f, 330f, y);
                var k = Screen(Rgb(c) * V(d * 0.90f, d * 0.97f, d), V(0.05f, 0.34f, 0.38f) * lit.v[y * W + x]);       // what the trails throw on him
                return new(k, c.W);
            }));
            all.Add(haze.To((x, y, c) => new(Vector3.Min(Vector3.One, Rgb(c) * 1.12f), solid.v[y * W + x] * 0.80f * Step(500f, 1010f, y))));             // and the glow from below, over him
            var right = _layer("s_right");
            all.Add(light).Add(_layer("s_flakes").To(c => Lift(c, 225f, 9f))).Add(new RulerLayer(W, H, (x, y) => x < W - right.w ? default : right.px[y * right.w + x - (W - right.w)]));
            return all.Through((x, y) => Math.Min(1f, 0.012f + x / 215f));
        }

        // the game's own teal, by how bright the winner is there; and how solid it is at each height
        static readonly (float at, Vector3 c)[] Teals = { (0, V(0, 14, 17)), (8, V(7, 25, 27)), (24, V(7, 38, 42)), (40, V(7, 49, 55)), (56, V(14, 66, 74)), (72, V(24, 76, 86)), (88, V(38, 94, 104)), (104, V(57, 113, 123)), (120, V(73, 131, 139)), (136, V(90, 148, 154)), (152, V(108, 166, 170)),
                                                          (168, V(126, 183, 187)), (184, V(141, 198, 202)), (200, V(160, 217, 222)), (216, V(187, 236, 240)), (232, V(231, 250, 251)), (248, V(246, 253, 253)), (256, V(250, 255, 255)) };
        static readonly (float at, float a)[] TealSolid = { (0, 75), (10, 81), (20, 91), (40, 110), (60, 131), (80, 157), (120, 205), (160, 237), (200, 252), (240, 255), (760, 255), (800, 250), (840, 245), (880, 235), (920, 221), (960, 204), (1000, 183), (1024, 169) };
        static Vector3 Teal(float l)
        {
            l = Math.Clamp(l * 255f, 0f, 255f);
            int i = 1;
            while (Teals[i].at <= l) i++;
            return Mix(Teals[i - 1].c, Teals[i].c, (l - Teals[i - 1].at) / (Teals[i].at - Teals[i - 1].at)) / 255f;
        }

        /// <summary>Where the pages show on him.</summary>
        static RulerMask Glowing(RulerLayer pages, RulerMask him) => new(him.w, him.h, (x, y) => { var c = pages.px[y * him.w + x]; return Math.Clamp((Lum(Rgb(c)) * him.v[y * him.w + x] * 255f - 70f) * 2f / 255f, 0f, 1f); });

        RulerLayer SherlockAside()
        {
            Read();
            const int S = 1024;
            const float K = 0.7988f, X0 = 74.70f, Y0 = -2f;                     // it is the winner, smaller: as the game's two are
            var him = Piece(_reading, ReadW, ReadH, Wider + X0, Higher + Y0, K, S, S);
            var solid = him.Solid();
            var pages = Glowing(Piece(_pages, ReadW, ReadH, Wider + X0, Higher + Y0, K, S, S), solid);
            var light = Piece(BookLight(RulerFx.Kind.Teal), X0, Y0, K, S, S);
            var bright = new RulerMask(S, S, (x, y) => Lum(Rgb(him.px[y * S + x])));
            RulerMask lit = light.Solid().Blur(20f), near = pages.Blur(34f), wide = pages.Blur(80f), soft = bright.Blur(6f);
            var all = new RulerLayer(S, S);
            all.Add(V(123f, 206f, 211f), solid.Blur(26f).To(a => a * 0.50f)).Add(V(150f, 226f, 230f), solid.Blur(5f).To(a => a * 0.42f));
            var specks = Piece(_layer("s_specks").To(c => Lift(c, 215f, 8f)), X0, Y0, K, S, S);
            all.Add(V(122f, 176f, 190f), specks.Solid().Times((x, y) => 2.6f * Step(250f, 330f, x)).To(a => Math.Min(1f, a)));
            all.Add(him.To((x, y, c) =>
            {
                if (c.W <= 0f) return default;
                int n = y * S + x;
                float l = bright.v[n], body = MathF.Pow(l, 1.12f) * 0.80f + (62f / 255f + l * 2f / 3f) * Math.Min(1f, lit.v[n] * 0.55f + Math.Min(1f, near.v[n] + wide.v[n]) * 0.60f);       // with what the light and the pages throw on him
                float drawn = 252f / 255f - Math.Min(120f / 255f, Math.Max(0f, soft.v[n] - l) * 5f);     // the lines on the glowing pages
                return new(Teal(Mix(Math.Min(1f, body), drawn, pages.v[n])), c.W);
            }));
            all.Add(V(190f, 244f, 247f), pages.Blur(7f).To(a => a * 0.42f)).Add(light);
            return all.Through((x, y) => { int i = 1; while (TealSolid[i].at < y) i++; var (a, b) = (TealSolid[i - 1], TealSolid[i]); return Mix(a.a, b.a, (y - a.at) / (b.at - a.at)) / 255f; });
        }

        const float EndK = 0.843f, EndX = 682f, EndY = 64f;                     // splash screen = winner * EndK + these

        /// <summary>His splash screen. alone: only him and the light, on nothing.</summary>
        RulerLayer SherlockSplash(bool alone)
        {
            var all = alone ? new RulerLayer(W, H) : _layer("s_bits").To(c => new(Rgb(c), 1f));
            Around(all, out var raw, out var lights, out var pages, out var above);
            return above(all.Add(InLight(raw, lights, pages, 5f)));
        }

        /// <summary>What is round him in the splash screen: puts what is behind him on a layer, and gives him as he is, the light on him, where the pages
        /// show, and what puts the rest over him.</summary>
        void Around(RulerLayer all, out RulerLayer raw, out RulerMask lights, out RulerMask pages, out Func<RulerLayer, RulerLayer> above)
        {
            Read();
            RulerLayer Smaller(Color32[] c) => Piece(c, ReadW, ReadH, Wider - EndX / EndK, Higher - EndY / EndK, EndK, W, H);
            raw = Smaller(_reading);
            var solid = raw.Solid();
            var shown = pages = Glowing(Smaller(_pages), solid);
            var before = Smaller(_front).Solid();
            var off = (_foot - Foot0) * EndK;
            RulerLayer Lean(RulerLayer s) => new(W, H, (x, y) =>                // the foot of the trails goes where the book is
            {
                float f = Step(230f, 600f, (y - EndY) / EndK);
                var c = At(s, x + 0.5f - off.X * f, y + 0.5f - off.Y * f);
                return c.W <= 0f ? default : new(Rgb(c) / c.W, c.W);
            });
            static RulerLayer Dark(RulerLayer s) => s.To(c => new(Rgb(c) * c.W, c.W));
            RulerLayer Before(RulerLayer s) => s.Through((x, y) => 1f - before.v[y * W + x] * Step(1141f, 1162f, x));
            var right = Before(Lean(Dark(_layer("s_trails").To(c => Lift(c, 238f, 10f)))));
            var left = _layer("s_left").To(c => Lift(c, 238f, 10f));
            // what crosses him, along the original's own path
            var (up, upBolts, across, acrossBolts) = Trails(false);
            Vector2 To(Vector2 p) => p * EndK + new Vector2(EndX, EndY);
            Vector3[] Trail2(Vector3[] t, Func<Vector3, float> wide) => t.Select(p => new Vector3(To(new(p.X, p.Y)), p.Z * EndK * wide(p))).ToArray();
            Vector2[] Bolt2(Vector2[] t) => t.Select(To).ToArray();
            var rise = Lines(W, H, up.Select(t => Trail2(t, p => 1f - 0.35f * Step(350f, 560f, p.Y * EndK + EndY))), upBolts.Select(Bolt2)).Times((x, y) => Math.Min(1f, 2f * Step(-16f, 16f, y - Mix(350f, 425f, Step(1279f, 1285f, x)))));
            var join = new[] { Trail(640, 444, 6, 665, 451, 7, 690, 460, 7, 724, 470, 7, 762, 485, 7), Trail(672, 488, 7, 700, 486, 7, 728, 481, 7, 760, 485, 6) };       // where the two trails of the loop meet
            var cross = Lines(W, H, across.Select(t => Trail2(t, _ => 0.95f)).Concat(join), acrossBolts.Select(Bolt2)).Times((x, y) => Step(650f, 690f, x));
            var leaned = Lean(new RulerLayer(W, H, (x, y) => new(rise.v[y * W + x]))).Solid();
            var light = Before(Light(leaned.With(cross, (a, b) => a + b * (1f - a)), RulerFx.Kind.Splash));

            all.Add(V(20f, 118f, 126f), solid.Blur(13f).To(a => a * 0.62f)).Add(V(64f, 205f, 212f), solid.Most(7).Blur(2.6f).To(a => a * 0.85f)).Add(_layer("s_tail"));
            RulerMask lit = left.Solid().With(right.Solid(), (a, b) => a + b * (1f - a)).With(light.Solid(), (a, b) => a + b * (1f - a)).Blur(22f), near = pages.Blur(30f), wide = pages.Blur(75f);
            lights = new(W, H, (x, y) => { int n = y * W + x; return Math.Min(1f, lit.v[n] + Math.Min(1f, near.v[n] + wide.v[n])); });
            above = s => s.Add(V(120f, 236f, 242f), shown.Blur(8f).To(a => a * 0.10f)).Add(left).Add(light).Add(right);
        }

        /// <summary>Him in that light, his pages glowing. fine: how wide the fine lines on them are.</summary>
        static RulerLayer InLight(RulerLayer raw, RulerMask lights, RulerMask pages, float fine)
        {
            var bright = new RulerMask(raw.w, raw.h, (x, y) => Lum(Rgb(raw.px[y * raw.w + x])));
            var soft = bright.Blur(fine);
            return raw.To((x, y, c) =>
            {
                if (c.W <= 0f) return default;
                int n = y * raw.w + x;
                var k = Screen(Rgb(c) * 0.95f, V(0.03f, 0.24f, 0.27f) * lights.v[n]);
                float line = Math.Min(150f / 255f, Math.Max(0f, soft.v[n] - bright.v[n]) * 5f);
                return new(Mix(k, V(248f, 254f, 254f) / 255f - V(1f, 0.45f, 0.38f) * line, pages.v[n]), c.W);
            });
        }

        static Vector2 End(Vector2 p) => p * EndK + new Vector2(EndX, EndY);

        /// <summary>Him in the splash screen, k times closer. to: where the middle of his eyes goes.</summary>
        RulerLayer Reads(int w, int h, Vector2 to, float k)
        {
            Read();
            return new(_camera.Photo(_posed, w, h, _seenFrom, _seenScale * EndK * k, _seenFar, Reading, (End(new(W / 2f, H / 2f)) - End(_eyes)) * k + to), w, h);
        }

        /// <summary>The character of the splash screen and the strip, alone, for the banner at the start (RulerPaint.Banner).</summary>
        internal Color32[] Announced(int w, int h)
        {
            var (to, head) = RulerPaint.Place(!_sherlock);
            return (_sherlock ? Reads(w, h, to, head / (ReadHead * EndK)) : Leaves(w, h, to, head)).Out();
        }

        RulerLayer SherlockStrip()
        {
            // a piece of the splash screen from closer, all of it; the dark behind him lets the game through
            const float K = 3.088f;
            var all = _layer("s_bits").To(c => Lift(c, 238f, 10f));
            Around(all, out _, out var lights, out var pages, out var above);
            var to = new Vector2(995f, 241f);
            var corner = End(_eyes) - to / K;
            RulerLayer Closer(RulerLayer s) => Piece(s, corner.X, corner.Y, K, W, StripH);
            RulerMask Mask(RulerMask m) => Closer(new(W, H, (x, y) => new(0f, 0f, 0f, m.v[y * W + x]))).Solid();
            var raw = Reads(W, StripH, to, K);
            var fade = _layer("s_fade");
            return Closer(all).Add(InLight(raw, Mask(lights), Mask(pages), 5f * K)).Add(Closer(above(new(W, H)))).Through((x, y) => fade.px[y].X);
        }

        RulerLayer SherlockBlurred()
        {
            var middle = new Vector2(258f, 67f);
            var all = Burst(SherlockSplash(true), middle, 0.887f, 1.157f);
            var him = Burst(Piece(_reading, ReadW, ReadH, Wider - EndX / EndK, Higher - EndY / EndK, EndK, W, H), middle, 0.887f, 1.157f).Solid();
            var torn = Torn(all, _layer("s_lines"), t => t, t => Vector3.Min(Vector3.One, t * V(1f, 1.25f, 1.25f)), t => t.Z * 0.58f, _layer("s_tear"), all.Solid(), null);
            RulerLayer free = _layer("s_free"), streaks = _layer("s_streaks");  // the original's streaks, where neither its own figure nor ours is
            return Lit(torn.To((x, y, c) => Vector4.Lerp(c, streaks.px[y * Small + x], free.px[y * Small + x].X * (1f - him.v[y * Small + x]))));
        }
    }
}
