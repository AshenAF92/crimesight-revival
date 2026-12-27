// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures with another model: the model as plain data, bent by its bones
// (no Unity: this runs on another thread).
//
// Everything is in the game's own directions, its right at +X and facing +Z, with every bone unturned at rest (arms out,
// palms down). What goes in a picture (Skin, Eye, Iris) is as seen in it: x to the right, y up, z towards us.
using System;
using System.Collections.Generic;
using System.Linq;
using Eye = CrimeSightRevival.Mods.Models.Eye;
using Quaternion = System.Numerics.Quaternion;
using Vector2 = System.Numerics.Vector2;      // .NET's, not the game's: those call into the game, which closes it from another thread
using Vector3 = System.Numerics.Vector3;

namespace CrimeSightRevival.Mods
{
    sealed class RulerBody
    {
        /// <summary>How its eyes were found: the game's own (their iris is drawn by a shader), by name, by shape, by the colours
        /// painted on them, or not at all.</summary>
        internal enum Found { Game, Name, Shape, Colour, No }

        /// <summary>parent: before it, or -1; at: where it is; skin: where its skin takes it to be (a game character's can be a little off).</summary>
        internal struct Bone { public string name; public int parent; public Vector3 at, skin; }

        internal sealed class Part
        {
            public Eye eye;
            public RulerTex tex; public Vector3 tint = Vector3.One;
            public Vector3[] at, normal; public Vector2[] uv;
            public int[] bones; public float[] weights;                         // four of each per vertex
            public int[] tris;
            public List<(string name, int[] at, Vector3[] move)> faces;         // its expressions

            /// <summary>Only some of its triangles, with what they use.</summary>
            internal Part Only(int[] some, Eye eye)
            {
                var to = new Dictionary<int, int>(); var from = new List<int>(); var t = new int[some.Length];
                for (int i = 0; i < t.Length; i++)
                {
                    if (!to.TryGetValue(some[i], out int n)) { to[some[i]] = n = from.Count; from.Add(some[i]); }
                    t[i] = n;
                }
                T[] Pick<T>(T[] a, int k) { var b = new T[from.Count * k]; for (int i = 0; i < from.Count; i++) Array.Copy(a, from[i] * k, b, i * k, k); return b; }
                var p = new Part { eye = eye, tex = tex, tint = tint, at = Pick(at, 1), normal = Pick(normal, 1), uv = Pick(uv, 1), bones = Pick(bones, 4), weights = Pick(weights, 4), tris = t };
                if (faces != null)
                {
                    p.faces = new();
                    foreach (var (name, vs, move) in faces)
                    {
                        var a = new List<int>(); var m = new List<Vector3>();
                        for (int i = 0; i < vs.Length; i++) if (to.TryGetValue(vs[i], out int n)) { a.Add(n); m.Add(move[i]); }
                        if (a.Count > 0) p.faces.Add((name, a.ToArray(), m.ToArray()));
                    }
                }
                return p;
            }

            internal Part Copy() { var p = (Part)MemberwiseClone(); p.at = (Vector3[])at.Clone(); return p; }
        }

        // ------------------------------------------------------------ the model (the same for all its poses)
        readonly Bone[] _bones;
        readonly Dictionary<string, int> _index = new();
        internal readonly Found found;
        readonly Vector3 _guess;                                                // no eyes found: about where they should be
        readonly Vector3[] _irisRest;                                           // eyes of one piece: where each iris is (right, left)
        readonly float _tooth;                                                  // its teeth: how tall the upper row is (0: not found, or not pieces of their own)

        // ------------------------------------------------------------ this one's pose
        internal readonly List<Part> parts;                                     // (the teeth, if found, are the last two: the upper row first)
        readonly Quaternion[] _turn;
        (Quaternion r, Vector3 at)[] _world;
        internal readonly float size;                                           // one head: from the neck to the top, by its eyes (hair and hats aside)
        readonly Vector3 _eyes, _headRest;                                      // between its eyes, at rest
        Vector3[] _iris;
        float _gaze;                                                            // the game's own eyes: how far aside they look

        /// <summary>A model just read. All of them with a head of the same size, so the lines, the shadows and the eyes come out the
        /// same. gameEyes: they are the game's own.</summary>
        internal static RulerBody Of(List<Bone> bones, List<Part> all, bool gameEyes)
        {
            float k = 0.31f / new RulerBody(bones, all, gameEyes).size;
            for (int i = 0; i < bones.Count; i++) { var b = bones[i]; b.at *= k; b.skin *= k; bones[i] = b; }
            foreach (var at in all.Select(p => p.at).Concat(all.SelectMany(p => p.faces ?? new()).Select(f => f.move)).Distinct()) for (int i = 0; i < at.Length; i++) at[i] *= k;
            return new RulerBody(bones, all, gameEyes);
        }

        /// <summary>Finds its eyes and teeth.</summary>
        RulerBody(List<Bone> bones, List<Part> all, bool gameEyes)
        {
            _bones = bones.ToArray();
            for (int i = 0; i < _bones.Length; i++) _index.TryAdd(_bones[i].name, i);
            _turn = new Quaternion[_bones.Length];
            Array.Fill(_turn, Quaternion.Identity);
            parts = all.ConvertAll(p => p.Only(p.tris, p.eye));
            _headRest = At(Head);
            if (parts.Exists(p => p.eye != Eye.None)) found = gameEyes ? Found.Game : Found.Name;
            else found = Shaped(out _guess);
            _eyes = Eyes();
            size = OneHead();
            if (found != Found.Game && !parts.Exists(p => p.eye == Eye.Iris) && parts.Exists(p => p.eye == Eye.Whole))
                _irisRest = new[] { true, false }.Select(right => Coloured(right) ?? Middle(right)).ToArray();
            _iris = _irisRest;
            if (found != Found.Game) _tooth = Teeth();
        }

        /// <summary>Another of the same model, at rest, with an expression (its name, and how much).</summary>
        internal RulerBody With(params (string face, float k)[] mood) => new(this, mood);

        RulerBody(RulerBody b, (string face, float k)[] mood)
        {
            _bones = b._bones; _index = b._index; found = b.found; _guess = b._guess; _irisRest = b._irisRest; _iris = b._irisRest; _tooth = b._tooth; _headRest = b._headRest;
            _turn = new Quaternion[_bones.Length];
            Array.Fill(_turn, Quaternion.Identity);
            float K(string face) { foreach (var m in mood) if (m.face == face) return m.k; return 0f; }
            // (some models only have expressions of all the face, and a joy closes the eyes: of those, only the part asked for)
            float Up(Vector3 v) => (v.Y - b._eyes.Y) / b.size;
            var whole = b.parts.SelectMany(p => p.faces ?? new(), (p, f) => (p, f)).Where(x => K(x.f.name) != 0f).GroupBy(x => x.f.name).Where(g =>
            {
                float Most(Func<float, bool> there) => g.SelectMany(x => x.f.at.Select((n, i) => there(Up(x.p.at[n])) ? x.f.move[i].Length() : 0f)).DefaultIfEmpty().Max();
                float least = 0.1f * Most(y => true);
                return Most(y => y > 0f) > least && Most(y => y < -0.13f) > least;
            }).Select(g => g.Key).ToHashSet();
            float Of(string name, float y) => !whole.Contains(name) ? 1f : name.StartsWith("mouth") ? RulerFx.Step(-0.08f, -0.13f, y) : name.StartsWith("eyeblow") ? RulerFx.Step(0.03f, 0.07f, y) : 1f;
            parts = b.parts.ConvertAll(p =>
            {
                var q = p.Copy();
                foreach (var (name, at, move) in p.faces ?? new())
                    if (K(name) is not 0f and float k) for (int i = 0; i < at.Length; i++) q.at[at[i]] += move[i] * (k * Of(name, Up(p.at[at[i]])));
                return q;
            });
            _eyes = Eyes();
            size = OneHead();
            // a smile shows only the upper teeth, a little lower
            if (_tooth > 0f && K("mouth_smile") > 0.6f && K("mouth_open") > 0.1f)
            {
                parts.RemoveAt(parts.Count - 1);
                var up = parts[^1].at;
                for (int i = 0; i < up.Length; i++) up[i].Y -= _tooth * 0.12f;
            }
        }

        float OneHead() { float neck = At(Neck).Y; return Math.Max(_eyes.Y - neck, (At(Head).Y - neck) * 1.2f) / 0.45f; }

        /// <summary>In the middle of its eyes, at rest.</summary>
        Vector3 Eyes()
        {
            var (lo, hi) = Box(parts.Where(p => p.eye != Eye.None).SelectMany(p => p.at));
            return lo.X > hi.X ? _guess : (lo + hi) / 2f;
        }

        /// <summary>About where one of them should be, at rest, if it isn't found.</summary>
        Vector3 About(bool right) => new(_headRest.X + 0.11f * size * (right ? 1f : -1f), _eyes.Y, _eyes.Z);

        static (Vector3 lo, Vector3 hi) Box(IEnumerable<Vector3> all)
        {
            Vector3 lo = new(float.MaxValue), hi = new(float.MinValue);
            foreach (var v in all) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
            return (lo, hi);
        }

        // ------------------------------------------------------------ bones
        internal const string Hips = "SKL_000_WAIST", Spine = "SKL_001_SPINE", Chest = "SKL_002_CHEST", Neck = "SKL_003_NECK", Head = "SKL_004_HEAD";

        (Quaternion r, Vector3 at)[] World()
        {
            if (_world != null) return _world;
            var w = new (Quaternion r, Vector3 at)[_bones.Length];
            for (int i = 0; i < w.Length; i++)
            {
                int p = _bones[i].parent;
                w[i] = p < 0 ? (_turn[i], _bones[i].at) : (w[p].r * _turn[i], w[p].at + Vector3.Transform(_bones[i].at - _bones[p].at, w[p].r));
            }
            return _world = w;
        }
        internal bool Has(string bone) => _index.ContainsKey(bone);
        internal Vector3 At(string bone) => _index.TryGetValue(bone, out int i) ? World()[i].at : default;
        internal Quaternion Rot(string bone) => _index.TryGetValue(bone, out int i) ? World()[i].r : Quaternion.Identity;
        /// <summary>Turns a bone, as seen from outside.</summary>
        internal void Turn(string bone, Quaternion q)
        {
            if (!_index.TryGetValue(bone, out int i)) return;
            int p = _bones[i].parent;
            _turn[i] = p < 0 ? q : Quaternion.Normalize(Quaternion.Inverse(World()[p].r) * q);
            _world = null;
        }
        /// <summary>Turns a bone on the one it hangs from.</summary>
        internal void Bend(string bone, Quaternion q) { if (_index.TryGetValue(bone, out int i)) { _turn[i] = q; _world = null; } }

        /// <summary>Which bones are these or hang from them.</summary>
        internal bool[] Under(params string[] top)
        {
            var on = new bool[_bones.Length];
            for (int i = 0; i < on.Length; i++) on[i] = Array.IndexOf(top, _bones[i].name) >= 0 || _bones[i].parent >= 0 && on[_bones[i].parent];
            return on;
        }

        /// <summary>From the picture's directions to the model's, or back.</summary>
        internal static Vector3 T(Vector3 v) => new(-v.X, v.Y, v.Z);

        /// <summary>Between its eyes, as it is posed.</summary>
        internal Vector3 Eye0 => T(OnHead(_eyes));
        Vector3 OnHead(Vector3 rest) => At(Head) + Vector3.Transform(rest - _headRest, Rot(Head));

        // ------------------------------------------------------------ turns
        internal static Quaternion Axis(float x, float y, float z, float deg) => Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(x, y, z)), deg * MathF.PI / 180f);
        /// <summary>The turn whose X, Y and Z are these.</summary>
        static Quaternion Of(Vector3 x, Vector3 y, Vector3 z) => Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0f, y.X, y.Y, y.Z, 0f, z.X, z.Y, z.Z, 0f, 0f, 0f, 0f, 1f)));
        static Quaternion Look(Vector3 to, Vector3 up)
        {
            var z = Vector3.Normalize(to);
            var x = Vector3.Normalize(Vector3.Cross(up, z));
            return Of(x, Vector3.Cross(z, x), z);
        }
        /// <summary>The turn that takes X to x and Y as near to y as it can be.</summary>
        static Quaternion Along(Vector3 x, Vector3 y)
        {
            x = Vector3.Normalize(x);
            y = Vector3.Normalize(y - x * Vector3.Dot(x, y));
            return Of(x, y, Vector3.Cross(x, y));
        }
        static Quaternion Between(Vector3 a, Vector3 b)
        {
            a = Vector3.Normalize(a); b = Vector3.Normalize(b);
            var c = Vector3.Cross(a, b);
            float l = c.Length();
            return l < 1e-6f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(c / l, MathF.Atan2(l, Vector3.Dot(a, b)));
        }

        // ------------------------------------------------------------ poses
        // As seen in the picture; places from the neck, in heads.
        internal struct Arm { public Vector3 wrist, elbow, fingers, palm; }     // where the wrist and the elbow are, where the fingers point and the palm faces
        internal sealed class Pose
        {
            public Vector3 hips, hipsUp = Vector3.UnitY, chest, chestUp = Vector3.UnitY, head, headUp = Vector3.UnitY;     // where each one faces, and its up
            public Arm right, left;                                             // its own: the right one is on the left of the picture
            public float rightClosed, leftClosed;                               // the hands, 0 to 1
            public Pose But(Action<Pose> change) { var p = (Pose)MemberwiseClone(); change(p); return p; }
        }
        /// <summary>A wrist's place: on its own hip, that arm bent outwards.</summary>
        internal static readonly Vector3 OnHip = new(99f, 0f, 0f);

        internal void Set(Pose p)
        {
            Quaternion hips = Look(T(p.hips), T(p.hipsUp)), chest = Look(T(p.chest), T(p.chestUp)), head = Look(T(p.head), T(p.headUp));
            Turn(Hips, hips);
            Turn(Spine, Quaternion.Slerp(hips, chest, 0.5f));
            Turn(Chest, chest);
            Turn(Neck, Quaternion.Slerp(chest, head, 0.45f));
            Turn(Head, head);
            Reach(true, p.right);
            Close(true, p.rightClosed);
            Reach(false, p.left);
            Close(false, p.leftClosed);
        }

        internal static readonly string[][] Fingers = { new[] { "0421", "0522", "0623" }, new[] { "0731", "0832", "0933" }, new[] { "1141", "1242", "1343" }, new[] { "1451", "1552", "1653" } };
        internal static string Finger(bool right, string n) => (right ? "SKL_2" : "SKL_1") + n.Substring(0, 2) + (right ? "_RF" : "_LF") + n.Substring(2);
        /// <summary>Bends a finger's joint inwards.</summary>
        internal void Curl(bool right, string n, float deg) => Bend(Finger(right, n), Axis(0f, 0f, 1f, right ? -deg : deg));

        internal void Close(bool right, float closed)
        {
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 3; j++) Curl(right, Fingers[i][j], (j == 0 ? 70f : j == 1 ? 95f : 60f) * closed * (0.85f + 0.1f * i));
            Curl(right, "0211", 25f * closed);
            Curl(right, "0312", 35f * closed);
        }

        /// <summary>Bends an arm so its hand gets there, whatever its proportions.</summary>
        internal void Reach(bool right, Arm to)
        {
            string ua = right ? "SKL_021_RUARM" : "SKL_011_LUARM", fa = right ? "SKL_022_RFARM" : "SKL_012_LFARM", ha = right ? "SKL_023_RHAND" : "SKL_013_LHAND";
            if (!Has(ua) || !Has(fa) || !Has(ha)) return;
            float side = right ? 1f : -1f;                                      // where the arm goes at rest: +X the right one
            Vector3 neck = At(Neck), fingers = Vector3.Normalize(T(to.fingers)), palm = T(to.palm), hint = neck + T(to.elbow) * size, want = neck + T(to.wrist) * size;
            palm = Vector3.Normalize(palm - fingers * Vector3.Dot(palm, fingers));
            var hand = Along(fingers * side, -palm);
            if (to.wrist == OnHip)
            {
                Vector3 hip = At(Hips), leg = At(right ? "SKL_040_RTHIGH" : "SKL_030_LTHIGH"), over = Vector3.Transform(Vector3.UnitY, Rot(Hips)), aside = Vector3.Transform(Vector3.UnitX, Rot(Hips)) * side;
                want = leg + aside * Math.Max(0.35f * size, Vector3.Dot(At(ua) - hip, aside) - Vector3.Dot(leg - hip, aside)) + over * (0.45f * size);
            }
            float upper = Vector3.Distance(At(ua), At(fa)), lower = Vector3.Distance(At(fa), At(ha)), nearest = 9f;
            // the joints give as the arm turns: again from where the hand ended up, and the nearest of them stays
            Vector3 aim = want, best = want;
            for (int k = 0; k < 8; k++)
            {
                Go();
                var off = want - At(ha);
                float l = off.Length();
                if (l < nearest) { nearest = l; best = aim; }
                if (l < 0.01f * size) break;
                var o = aim + off * 0.6f - want;
                aim = want + o * Math.Min(1f, 0.6f * size / Math.Max(o.Length(), 1e-6f));
            }
            aim = best;
            Go();

            void Go()
            {
                var from = At(ua);
                var d = aim - from;
                float far = Math.Max(Math.Abs(upper - lower) + 0.01f * size, Math.Min((upper + lower) * 0.995f, d.Length()));
                d = Vector3.Normalize(d);
                var e = hint - from;
                e = Vector3.Normalize(e - d * Vector3.Dot(e, d));
                float x = (upper * upper - lower * lower + far * far) / (2f * far), y = MathF.Sqrt(Math.Max(0f, upper * upper - x * x));
                Vector3 elbow = d * x + e * y, down = Vector3.Normalize(d * far - elbow), hinge = Vector3.Normalize(Vector3.Cross(elbow, down)) * -side, along = Vector3.Normalize(elbow) * side;
                // (the upper arm only partly turns to the elbow's bend: turned whole, a sleeve that is a piece of its own comes off its shoulder)
                var body = Rot(Chest);
                Quaternion uq = Quaternion.Slerp(Between(Vector3.Transform(Vector3.UnitX, body), along) * body, Along(along, hinge), 0.4f), fq = Along(down * side, hinge);
                // the forearm turns half as far as the hand
                var level = -palm - down * Vector3.Dot(-palm, down);
                if (level.LengthSquared() > 0.05f)
                {
                    var a = Vector3.Transform(Vector3.UnitY, fq);
                    var c = Vector3.Cross(a, level);
                    fq = Quaternion.CreateFromAxisAngle(down, MathF.Atan2(MathF.CopySign(c.Length(), Vector3.Dot(c, down)), Vector3.Dot(a, level)) * 0.5f) * fq;
                }
                Turn(ua, uq); Turn(fa, fq); Turn(ha, hand);
                // the game's helper bones, between the two they join
                Turn(right ? "SKL_509_RightSLD_HLP" : "SKL_514_LeftSLD_HLP", Quaternion.Slerp(Rot(right ? "SKL_020_RSHLD" : "SKL_010_LSHLD"), uq, 0.5f));
                Turn(right ? "SKL_510_RUARM_HLP" : "SKL_515_LUARM_HLP", uq);
                Turn(right ? "SKL_511_RightElbow_HLP" : "SKL_516_LeftElbow_HLP", Quaternion.Slerp(uq, fq, 0.5f));
                Turn(right ? "SKL_513_RFARM_HLP" : "SKL_518_LFARM_HLP", Quaternion.Slerp(fq, Between(fingers, down) * hand, 0.5f));
            }
        }

        // ------------------------------------------------------------ its skin
        /// <summary>A part's vertices as it is posed, as seen in the picture.</summary>
        internal (Vector3[] at, Vector3[] normal) Skin(Part p)
        {
            var w = World();
            var at = new Vector3[p.at.Length]; var n = new Vector3[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                Vector3 a = default, m = default;
                for (int k = i * 4; k < i * 4 + 4; k++)
                {
                    float g = p.weights[k];
                    if (g == 0f) continue;
                    var (r, o) = w[p.bones[k]];
                    a += (o + Vector3.Transform(p.at[i] - _bones[p.bones[k]].skin, r)) * g;
                    m += Vector3.Transform(p.normal[i], r) * g;
                }
                at[i] = T(a);
                n[i] = T(Vector3.Normalize(m));
            }
            return (at, n);
        }

        /// <summary>What to draw. iris: the colour of the game's own eyes.</summary>
        internal List<RulerPiece> Pieces(Vector3 iris)
        {
            var all = new List<RulerPiece>();
            foreach (var p in parts)
            {
                if (p.tris.Length == 0) continue;
                var (at, n) = Skin(p);
                var t = new int[p.tris.Length];
                for (int i = 0; i < t.Length; i += 3) { t[i] = p.tris[i]; t[i + 1] = p.tris[i + 2]; t[i + 2] = p.tris[i + 1]; }       // (seen from the other side)
                bool own = found == Found.Game && p.eye != Eye.None;
                all.Add(new RulerPiece { at = at, normal = n, uv = p.uv, tris = t, tex = own ? EyeTex(p, iris) : p.tex, tint = p.tint });
            }
            return all;
        }

        static float Mid(float[] a) => (a.Min() + a.Max()) / 2f;

        /// <summary>The game's own eyes with their iris, which the game draws with a shader of its own.</summary>
        RulerTex EyeTex(Part p, Vector3 iris)
        {
            const int S = 1024;
            var px = new UnityEngine.Color32[S * S];
            var xs = p.uv.Select(u => u.X).ToArray(); var ys = p.uv.Select(u => u.Y).ToArray();
            float mid = Mid(xs);
            var spots = new[] { false, true }.Select(g =>
            {
                var u = p.uv.Where(v => v.X > mid == g).ToArray();
                float lo = u.Min(v => v.Y), hi = u.Max(v => v.Y);
                return (x: Mid(u.Select(v => v.X).ToArray()) + (g ? -0.006f : 0.006f) + _gaze, y: (lo + hi) / 2f + 0.001f, r: (hi - lo) * 0.47f);
            }).ToArray();
            // the eyes' own piece of the texture, bigger
            float u0 = xs.Min() - 0.01f, u1 = xs.Max() + 0.01f, v0 = ys.Min() - 0.01f, v1 = ys.Max() + 0.01f, soft = 2.4f;
            float ru = S / (u1 - u0), rv = S / (v1 - v0);
            iris /= 255f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = u0 + (x + 0.5f) / ru, v = v0 + (y + 0.5f) / rv;
                    var c = p.tex.At(new(u, v));
                    foreach (var s in spots)
                    {
                        float a = u - s.x, b = v - s.y, edge = soft / Math.Min(ru, rv);
                        void Dot(float k, Vector3 col, float dx = 0f, float dy = 0f)
                        {
                            float r = s.r * k, d = new Vector2(a - dx * s.r, (b + dy * s.r) / 0.95f).Length();
                            c = Vector3.Lerp(c, col, FM.Clamp01((r - d) / edge + 0.5f));
                        }
                        if (Math.Abs(a) > s.r * 3.3f) continue;
                        Dot(1f, iris / 4f); Dot(0.88f, iris); Dot(0.62f, Vector3.Min(iris + new Vector3(50f / 255f), Vector3.One), 0f, 0.18f);
                        Dot(0.40f, new Vector3(24f, 4f, 6f) / 255f); Dot(0.17f, new Vector3(255f, 245f, 235f) / 255f, -0.34f, -0.38f);
                        if (Math.Abs(a) < s.r * 3.2f) c = Vector3.Lerp(c, new Vector3(60f, 34f, 40f) / 255f, FM.Clamp01((b - s.r * 0.86f) / edge + 0.5f));      // the lid's shadow
                    }
                    px[y * S + x] = Px.C((byte)(c.X * 255f + 0.5f), (byte)(c.Y * 255f + 0.5f), (byte)(c.Z * 255f + 0.5f), 255);
                }
            return new RulerTex(px, S, S, new(u0, v0), new(u1 - u0, v1 - v0));
        }

        // ------------------------------------------------------------ where its eyes look
        /// <summary>One of its irises as it is posed, as seen in the picture: the middle first, then points round it.</summary>
        internal Vector3[] Iris(bool right)
        {
            Vector3[] Round(Vector3 c)
            {
                var ring = new Vector3[9];
                for (int i = 0; i < 9; i++) ring[i] = T(OnHead(i == 0 ? c : c + new Vector3(MathF.Cos(i * 0.7854f), MathF.Sin(i * 0.7854f), 0f) * (0.03f * size)));
                return ring;
            }
            if (_iris != null) return Round(_iris[right ? 0 : 1]);
            if (found == Found.No) return Round(About(right));
            var o = new List<Vector3>();
            if (found != Found.Game)
            {
                foreach (var p in parts.Where(p => p.eye == Eye.Iris))
                {
                    var at = Skin(p).at;
                    for (int i = 0; i < at.Length; i++) if (p.at[i].X > 0f == right) o.Add(at[i]);
                }
                if (o.Count == 0) return Round(About(right));       // (only one eye, or no part of them is an iris)
                var (lo, hi) = Box(o);
                int step = Math.Max(1, o.Count / 40);
                return o.Where((_, i) => i % step == 0).Prepend((lo + hi) / 2f).ToArray();
            }
            // the game's own: by where the iris falls on the texture
            var e = parts.First(p => p.eye != Eye.None);
            var v = Skin(e).at;
            var tris = Enumerable.Range(0, e.tris.Length / 3).Select(i => (a: e.tris[i * 3], b: e.tris[i * 3 + 1], c: e.tris[i * 3 + 2])).Where(t => e.at[t.a].X > 0f == right).ToArray();
            var uv = tris.SelectMany(t => new[] { e.uv[t.a], e.uv[t.b], e.uv[t.c] }).ToArray();
            float ux = Mid(uv.Select(u => u.X).ToArray()), low = uv.Min(u => u.Y), top = uv.Max(u => u.Y), rad = (top - low) * 0.47f;
            var mid = new Vector2(ux + (ux > Mid(e.uv.Select(u => u.X).ToArray()) ? -0.006f : 0.006f) + _gaze, (low + top) / 2f + 0.001f);
            for (int n = 0; n < 25; n++)
            {
                float a = n * MathF.PI / 6f, k = n == 0 ? 0f : n < 13 ? 0.45f : 0.8f;
                var q = mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (rad * k);
                foreach (var t in tris)
                    if (Inside(e.uv[t.a], e.uv[t.b], e.uv[t.c], q) is Vector3 w) { o.Add(v[t.a] * w.X + v[t.b] * w.Y + v[t.c] * w.Z); break; }
                if (n == 0 && o.Count == 0) o.Add(Eye0);
            }
            return o.ToArray();
        }

        /// <summary>How much of each corner is at that point; null outside the triangle.</summary>
        static Vector3? Inside(Vector2 a, Vector2 b, Vector2 c, Vector2 p)
        {
            float d = (b.Y - c.Y) * (a.X - c.X) + (c.X - b.X) * (a.Y - c.Y);
            if (Math.Abs(d) < 1e-14f) return null;
            float x = ((b.Y - c.Y) * (p.X - c.X) + (c.X - b.X) * (p.Y - c.Y)) / d, y = ((c.Y - a.Y) * (p.X - c.X) + (a.X - c.X) * (p.Y - c.Y)) / d, z = 1f - x - y;
            return x >= -1e-6f && y >= -1e-6f && z >= -1e-6f ? new(x, y, z) : null;
        }

        static Vector2 Flat(Vector3 v) => new(v.X, v.Y);

        /// <summary>How much of an iris (Iris) nothing stands in front of, 0 to 1.</summary>
        internal float Seen(Vector3[] iris)
        {
            var (lo, hi) = Box(iris);
            var hid = new bool[iris.Length];
            foreach (var p in parts.Where(p => p.eye == Eye.None))
            {
                var v = Skin(p).at;
                for (int i = 0; i < p.tris.Length; i += 3)
                {
                    Vector3 a = v[p.tris[i]], b = v[p.tris[i + 1]], c = v[p.tris[i + 2]];
                    if (Math.Max(a.X, Math.Max(b.X, c.X)) < lo.X || Math.Min(a.X, Math.Min(b.X, c.X)) > hi.X || Math.Max(a.Y, Math.Max(b.Y, c.Y)) < lo.Y || Math.Min(a.Y, Math.Min(b.Y, c.Y)) > hi.Y) continue;
                    for (int k = 0; k < hid.Length; k++)
                        if (!hid[k] && Inside(Flat(a), Flat(b), Flat(c), Flat(iris[k])) is Vector3 w && w.X * a.Z + w.Y * b.Z + w.Z * c.Z > iris[k].Z + 0.002f) hid[k] = true;
                }
            }
            return 1f - hid.Count(h => h) / (float)hid.Length;
        }

        /// <summary>Its eyes turned aside: k, how far towards the corner (1), to its right or its left; roll: how far eyes of one
        /// piece turn, in degrees (flat ones stay).</summary>
        internal void LookAside(bool right, float k, float roll)
        {
            if (found == Found.No) return;
            if (found == Found.Game)
            {
                var e = parts.First(p => p.eye != Eye.None);
                int lo = -1, hi = -1;
                for (int i = 0; i < e.at.Length; i++)
                {
                    if (e.at[i].X <= 0f) continue;
                    if (lo < 0 || e.at[i].X < e.at[lo].X) lo = i;
                    if (hi < 0 || e.at[i].X > e.at[hi].X) hi = i;
                }
                if (lo >= 0) _gaze = (right ? k : -k) * (e.uv[hi].X - e.uv[lo].X) / 2f;
            }
            else if (_iris != null) Roll(right ? roll : -roll);
            else
            {
                var eyes = parts.Where(p => p.eye != Eye.None).ToArray();
                void Mirror() { foreach (var p in eyes) for (int i = 0; i < p.at.Length; i++) p.at[i].X = -p.at[i].X; }
                if (!right) Mirror();
                Glance(k);
                if (!right) Mirror();
            }
        }

        /// <summary>Slides the irises over the whites of the eyes to its right.</summary>
        void Glance(float k)
        {
            const float Cell = 0.0015f, Lift = 0.0022f;                         // Lift: a little forward, or the white would show through
            var white = parts.Where(p => p.eye == Eye.White).SelectMany(p => p.at).ToArray();
            var iris = parts.Where(p => p.eye == Eye.Iris).SelectMany(p => p.at).ToArray();
            if (!white.Any(v => v.X > 0f) || !iris.Any(v => v.X > 0f) || !iris.Any(v => v.X <= 0f)) return;
            // how far forward the white is
            var near = white.GroupBy(v => ((int)MathF.Round(v.X / Cell), (int)MathF.Round(v.Y / Cell))).Select(g => (at: g.Key, z: g.Average(v => v.Z))).ToArray();
            float Z(float x, float y)
            {
                int cx = (int)MathF.Round(x / Cell), cy = (int)MathF.Round(y / Cell);
                float s = 0f, all = 0f;
                foreach (var (d, z) in near.Select(g => (d: (g.at.Item1 - cx) * (g.at.Item1 - cx) + (g.at.Item2 - cy) * (g.at.Item2 - cy), g.z)).OrderBy(g => g.d).Take(5)) { float w = 1f / (d + 0.3f); s += z * w; all += w; }
                return s / all;
            }
            float go = k * (white.Where(v => v.X > 0f).Max(v => v.X) - iris.Where(v => v.X > 0f).Max(v => v.X));
            // each eye's iris, pupil and shine as one piece: carried round the white and turned with it, so the layers stay in order
            foreach (bool right in new[] { false, true })
            {
                var own = iris.Where(v => v.X > 0f == right).ToArray();
                float a = own.Min(v => v.X), c = own.Max(v => v.X), y = own.Average(v => v.Y), da = Z(a + go, y) - Z(a, y), dc = Z(c + go, y) - Z(c, y);
                foreach (var p in parts.Where(p => p.eye is Eye.Iris or Eye.Pupil or Eye.Shine))
                    for (int i = 0; i < p.at.Length; i++)
                    {
                        ref var v = ref p.at[i];
                        if (v.X > 0f != right) continue;
                        v.Z += da + (dc - da) * (v.X - a) / (c - a) + Lift * Math.Min(1f, k * 3f);
                        v.X += go;
                    }
            }
        }

        /// <summary>Eyes of one piece that are balls turn to its right.</summary>
        void Roll(float deg)
        {
            var eyes = new List<(bool right, Vector2 mid, List<(Part p, int i)> at)>();
            foreach (bool right in new[] { true, false })
            {
                var at = OneEye(right).SelectMany(x => x.tris.Distinct().Select(i => (x.p, i))).ToList();
                var (lo, hi) = Box(at.Select(x => x.p.at[x.i]));
                float w = hi.X - lo.X;
                if (at.Count == 0 || hi.Z - lo.Z < 0.45f * w) return;
                eyes.Add((right, new((lo.X + hi.X) / 2f, hi.Z - w / 2f), at));
            }
            float s = MathF.Sin(deg * MathF.PI / 180f), c = MathF.Cos(deg * MathF.PI / 180f);
            _iris = (Vector3[])_iris.Clone();
            foreach (var (right, mid, at) in eyes)
            {
                Vector3 Go(Vector3 v) { float x = v.X - mid.X, z = v.Z - mid.Y; return new(mid.X + x * c + z * s, v.Y, mid.Y - x * s + z * c); }
                foreach (var (p, i) in at) p.at[i] = Go(p.at[i]);
                _iris[right ? 0 : 1] = Go(_iris[right ? 0 : 1]);
            }
        }

        // ------------------------------------------------------------ finding its eyes and teeth
        /// <summary>A separate piece of its head.</summary>
        sealed class Island
        {
            public Part part; public List<int> tris = new(); public Vector3 lo, hi;
            public float W => hi.X - lo.X;
            public float H => hi.Y - lo.Y;
            public Vector3 Mid => (lo + hi) / 2f;
        }

        List<Island> Islands()
        {
            var on = Under(Head);
            var all = new List<Island>();
            foreach (var p in parts)
            {
                bool InHead(int v) { float w = 0f; for (int k = v * 4; k < v * 4 + 4; k++) if (on[p.bones[k]]) w += p.weights[k]; return w > 0.5f; }
                var place = new Dictionary<(int, int, int), int>(); var at = new int[p.at.Length]; var up = new List<int>();
                for (int i = 0; i < at.Length; i++)
                {
                    var c = ((int)MathF.Round(p.at[i].X * 5000f), (int)MathF.Round(p.at[i].Y * 5000f), (int)MathF.Round(p.at[i].Z * 5000f));
                    if (!place.TryGetValue(c, out at[i])) { place[c] = at[i] = up.Count; up.Add(at[i]); }
                }
                int Top(int a) { while (up[a] != a) a = up[a] = up[up[a]]; return a; }
                var tris = new List<int>();
                for (int i = 0; i < p.tris.Length; i += 3) if (InHead(p.tris[i]) && InHead(p.tris[i + 1]) && InHead(p.tris[i + 2])) tris.Add(i);
                foreach (int i in tris) { int a = Top(at[p.tris[i]]); up[Top(at[p.tris[i + 1]])] = a; up[Top(at[p.tris[i + 2]])] = Top(a); }
                var by = new Dictionary<int, Island>();
                foreach (int i in tris)
                {
                    int a = Top(at[p.tris[i]]);
                    if (!by.TryGetValue(a, out var q)) all.Add(by[a] = q = new Island { part = p });
                    for (int k = i; k < i + 3; k++) q.tris.Add(p.tris[k]);
                }
                foreach (var q in by.Values) (q.lo, q.hi) = Box(q.tris.Select(i => p.at[i]));
            }
            return all;
        }

        /// <summary>No names: a small round piece inside a slightly bigger one, the same on both sides of the face; else one piece
        /// with its iris painted on.</summary>
        Found Shaped(out Vector3 guess)
        {
            var all = Islands();
            guess = default;
            if (all.Count == 0) return Found.No;
            float mid = At(Head).X, low = At(Head).Y;
            var (lo, hi) = Box(all.SelectMany(q => new[] { q.lo, q.hi }));
            var twins = new List<(Island r, Island l)>();
            foreach (var r in all.Where(q => q.Mid.X > mid))
            {
                float tol = 0.15f * Math.Max(r.W, r.H) + 0.0005f;
                if (r.W <= 0.004f || r.H <= 0.003f) continue;
                bool Near(float a, float b) => Math.Abs(a - b) < tol;
                var l = all.FirstOrDefault(l => l.Mid.X < mid && Near(l.lo.X + r.hi.X, 2f * mid) && Near(l.hi.X + r.lo.X, 2f * mid) && Near(l.lo.Y, r.lo.Y) && Near(l.hi.Y, r.hi.Y) && Near(l.hi.Z, r.hi.Z));
                if (l != null) twins.Add((r, l));
            }
            twins.RemoveAll(q => q.r.Mid.Y <= low || q.r.hi.Z <= (lo.Z + hi.Z) / 2f);
            float tall = 0.4f * (hi.Y - low);
            var balls = twins.Where(q => q.r.W / q.r.H is >= 0.7f and <= 3f && q.r.H <= tall && (q.r.Mid.X - mid) / q.r.W is >= 0.55f and <= 1.8f).ToList();
            ((Island r, Island l) ball, List<(Island r, Island l)> inside) best = default;
            float most = float.MaxValue;
            foreach (var o in balls)
            {
                var a = o.r;
                var inn = twins.Where(q => q != o && q.r.W / q.r.H is >= 0.55f and <= 1.6f && q.r.W / a.W is >= 0.15f and <= 0.85f && Math.Abs(q.r.Mid.X - a.Mid.X) < 0.25f * a.W && Math.Abs(q.r.Mid.Y - a.Mid.Y) < 0.3f * a.H
                                           && q.r.H < 1.15f * a.H && q.r.lo.X >= a.lo.X && q.r.hi.X <= a.hi.X && Math.Abs(q.r.hi.Z - a.hi.Z) < a.W).ToList();
                if (inn.Count > 0 && a.W * a.H < most) { most = a.W * a.H; best = (o, inn); }
            }
            if (best.inside != null)
            {
                var got = new List<(Island at, Eye eye)> { (best.ball.r, Eye.White), (best.ball.l, Eye.White) };
                foreach (var q in best.inside) { got.Add((q.r, Eye.Iris)); got.Add((q.l, Eye.Iris)); }
                // the shine, not the same in both eyes: goes where the iris goes
                var big = best.inside.OrderByDescending(q => q.r.W).First();
                got.AddRange(all.Where(x => !got.Exists(g => g.at == x) && new[] { big.r, big.l }.Any(e => x.W < 0.7f * e.W && x.H < 0.7f * e.H && x.Mid.X >= e.lo.X && x.Mid.X <= e.hi.X && x.Mid.Y >= e.lo.Y && x.Mid.Y <= e.hi.Y && Math.Abs(x.hi.Z - e.hi.Z) < 0.5f * e.W))
                                .Select(x => (x, Eye.Shine)).ToList());
                Apart(got);
                return Found.Shape;
            }
            foreach (var o in balls.OrderByDescending(q => q.r.W * q.r.H))
                if (Blob(o.r.part, o.r.tris) != null && Blob(o.l.part, o.l.tris) != null) { Apart(new() { (o.r, Eye.Whole), (o.l, Eye.Whole) }); return Found.Colour; }
            guess = balls.Count > 0 ? new(mid, balls.Average(q => q.r.Mid.Y), balls.Max(q => q.r.hi.Z)) : new(mid, lo.Y + 0.4f * (hi.Y - lo.Y), hi.Z);
            return Found.No;
        }

        /// <summary>Makes parts of their own of some pieces.</summary>
        void Apart(List<(Island at, Eye eye)> got)
        {
            foreach (var by in got.GroupBy(g => (g.at.part, g.eye)).ToList()) parts.Add(by.Key.part.Only(by.SelectMany(g => g.at.tris).ToArray(), by.Key.eye));
            foreach (var by in got.GroupBy(g => g.at.part).ToList())
            {
                var gone = new HashSet<(int, int, int)>();
                foreach (var g in by) for (int i = 0; i < g.at.tris.Count; i += 3) gone.Add((g.at.tris[i], g.at.tris[i + 1], g.at.tris[i + 2]));
                var left = new List<int>(); var t = by.Key.tris;
                for (int i = 0; i < t.Length; i += 3) if (!gone.Contains((t[i], t[i + 1], t[i + 2]))) { left.Add(t[i]); left.Add(t[i + 1]); left.Add(t[i + 2]); }
                parts[parts.IndexOf(by.Key)] = by.Key.Only(left.ToArray(), by.Key.eye);
            }
            parts.RemoveAll(p => p.tris.Length == 0);
        }

        /// <summary>A dark or coloured spot in the middle of something pale: its middle.</summary>
        static Vector3? Blob(Part p, IReadOnlyList<int> tris)
        {
            if (p.tex == null) return null;
            var s = new List<(float w, Vector3 at, float pale)>();
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                var n = Vector3.Cross(p.at[b] - p.at[a], p.at[c] - p.at[a]);
                float w = Math.Abs(n.Z);
                if (w < 0.35f * n.Length() || w == 0f) continue;
                for (int i = 0; i < 5; i++)
                    for (int j = 0; j < 5 - i; j++)
                    {
                        float x = (i + 0.33f) / 5f, y = (j + 0.33f) / 5f, z = 1f - x - y;
                        var col = p.tex.Pixel(p.uv[a] * x + p.uv[b] * y + p.uv[c] * z);
                        s.Add((w, p.at[a] * x + p.at[b] * y + p.at[c] * z, Math.Min(col.r, Math.Min(col.g, col.b))));
                    }
            }
            if (s.Count == 0) return null;
            if (s.Count > 200) { float z = s.Select(q => q.at.Z).OrderBy(q => q).ElementAt(s.Count / 3); s.RemoveAll(q => q.at.Z < z); }
            float top = s.Select(q => q.pale).OrderBy(q => q).ElementAt((int)(s.Count * 0.9f));
            if (top < 90f) return null;
            var dark = s.Where(q => q.pale < top * 0.62f).ToList();
            float all = dark.Sum(q => q.w), k = all / s.Sum(q => q.w);
            if (k is <= 0.06f or >= 0.75f) return null;
            var (lo, hi) = Box(s.Select(q => q.at));
            var mid = dark.Aggregate(Vector3.Zero, (m, q) => m + q.at * q.w) / all;
            return Math.Abs((mid.X - (lo.X + hi.X) / 2f) / (hi.X - lo.X)) < 0.3f && Math.Abs((mid.Y - (lo.Y + hi.Y) / 2f) / (hi.Y - lo.Y)) < 0.3f ? mid : null;
        }

        /// <summary>One of its eyes of one piece.</summary>
        IEnumerable<(Part p, List<int> tris)> OneEye(bool right)
        {
            float mid = _headRest.X;
            foreach (var p in parts.Where(p => p.eye == Eye.Whole))
            {
                var t = new List<int>();
                for (int i = 0; i < p.tris.Length; i += 3) if (p.at[p.tris[i]].X > mid == right) { t.Add(p.tris[i]); t.Add(p.tris[i + 1]); t.Add(p.tris[i + 2]); }
                if (t.Count > 0) yield return (p, t);
            }
        }
        Vector3? Coloured(bool right) => OneEye(right).Select(x => Blob(x.p, x.tris)).FirstOrDefault(c => c != null);
        Vector3 Middle(bool right)
        {
            var (lo, hi) = Box(OneEye(right).SelectMany(x => x.tris.Select(i => x.p.at[i])));
            return lo.X > hi.X ? About(right) : new((lo.X + hi.X) / 2f, (lo.Y + hi.Y) / 2f, hi.Z);
        }

        /// <summary>Its teeth, if they are pieces of their own: exactly two rows, light and nearly without colour, where a mouth is.
        /// They go last, in a soft white.</summary>
        float Teeth()
        {
            var rows = new List<(Island at, Vector3 col)>();
            foreach (var q in Islands())
            {
                float below = _eyes.Y - q.Mid.Y;
                if (Math.Abs(q.Mid.X - _eyes.X) > 0.02f * size || q.W <= 0.07f * size || q.W >= 0.40f * size || q.H <= 0.015f * size || q.H >= 0.12f * size || below <= 0.15f * size || below >= 0.65f * size
                    || q.tris.Count < 24 || q.part.tex == null) continue;
                Vector3 sum = default; int n = 0, step = Math.Max(1, q.tris.Count / 3 / 60) * 3;
                for (int i = 0; i < q.tris.Count; i += step, n++) { var c = q.part.tex.Pixel(q.part.uv[q.tris[i]]); sum += new Vector3(c.r, c.g, c.b); }
                sum /= n;
                float hi = Math.Max(sum.X, Math.Max(sum.Y, sum.Z)), lo = Math.Min(sum.X, Math.Min(sum.Y, sum.Z));
                if (hi >= 120f && hi - lo <= 32f) rows.Add((q, sum));
            }
            if (rows.Count != 2) return 0f;
            rows.Sort((a, b) => b.at.Mid.Y.CompareTo(a.at.Mid.Y));
            int was = parts.Count;
            foreach (var (q, col) in rows)
            {
                var p = q.part.Only(q.tris.ToArray(), Eye.None);
                var c = (col * 0.35f + new Vector3(246f, 241f, 232f) * 0.65f) / 255f;
                p.tex = null;
                p.tint = new(MathF.Pow(c.X, 2.2f), MathF.Pow(c.Y, 2.2f), MathF.Pow(c.Z, 2.2f));
                parts.Add(p);
            }
            foreach (var by in rows.GroupBy(r => r.at.part).ToList())
            {
                var gone = new HashSet<int>(by.SelectMany(r => r.at.tris));     // (their vertices are only theirs)
                parts[parts.IndexOf(by.Key)] = by.Key.Only(by.Key.tris.Where(i => !gone.Contains(i)).ToArray(), by.Key.eye);
            }
            return rows[0].at.H;
        }
    }
}
