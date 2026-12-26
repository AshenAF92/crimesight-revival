// CRIMESIGHT Revival - the poses of Sherlock's and Moriarty's pictures, for the photos of another model.
//
// Each pose is one of the game's drawings: where the body, the head and the hands are in it. The hands go to their place
// whatever the model's proportions (each arm is bent to reach it), measured in heads (from the neck to the top) so any
// model takes up the same room as the drawing.
// At rest every bone of the game's skeleton is unturned (arms out, palms down, facing +Z), and a model on its own
// skeleton follows it, so turning the game's bones poses any model.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class RulerPose
    {
        // As seen in the picture: x to the right, y up, z towards you; places from the neck, in heads.
        //   body, chest, head: where each one faces, and its up
        //   right and left arm: the wrist's place, the elbow's, where the fingers point, where the palm faces
        //   (a wrist at Hip: on the model's own, that arm bent outwards)
        //   how closed the right hand and the left are (0 to 1), and where the left thumb points: up, and so much to the
        //   right (0: as it is)
        const float Hip = 99f;
        internal static readonly Dictionary<string, float[]> All = new()
        {
            ["book"] = new[] {          // Sherlock, the book in one hand and the other at his glasses
                0.05f, 0f, 1f,   0f, 1f, 0f,    -0.12f, 0f, 1f,   0.04f, 1f, 0f,    0.02f, -0.14f, 1f,   -0.05f, 1f, 0f,
                -0.42f, 0f, 0.5f,   -1.2f, -1.4f, 0.3f,   0.3f, 1f, -0.05f,   0.7f, -0.2f, -0.7f,
                1.13f, -0.84f, 0.75f,   2f, -1.4f, -0.6f,   -1f, 0.05f, 0.3f,   -0.1f, 0.4f, -0.95f,
                0.35f, 0.42f, -0.2f },
            ["reach"] = new[] {         // Sherlock, an arm across in front of him
                -0.45f, 0f, 1f,   0f, 1f, 0f,    -0.4f, -0.05f, 1f,   0f, 1f, 0f,    -0.2f, -0.06f, 1f,   0.06f, 1f, 0f,
                -0.05f, -0.68f, 0.9f,   -1f, -0.7f, 0.3f,   1f, -0.12f, 0.3f,   0f, -0.4f, -1f,
                0.72f, -2.1f, 0.15f,   0.9f, -1.2f, -0.25f,   0f, -1f, 0.2f,   -1f, 0f, 0f,
                0.75f, 0.5f, 0f },
            ["temple"] = new[] {        // Sherlock's lines: a hand at his temple
                -0.25f, 0f, 1f,   0f, 1f, 0f,    -0.2f, 0f, 1f,   0.05f, 1f, 0f,    -0.32f, -0.12f, 1f,   0.05f, 1f, 0f,
                -0.42f, -0.02f, 0.4f,   -1.25f, -1f, 0.4f,   0.35f, 1f, 0f,   0.7f, -0.3f, -0.6f,
                0.72f, -2.1f, 0.15f,   0.9f, -1.2f, -0.25f,   0f, -1f, 0.2f,   -1f, 0f, 0f,
                0.4f, 0.3f, 0f },
            ["back"] = new[] {          // Moriarty from behind, looking aside, a hand up
                0.35f, 0f, -1f,   0f, 1f, 0f,    0.3f, 0.05f, -1f,   0f, 1f, 0f,    1f, 0.02f, 0.12f,   0f, 1f, 0f,
                1.06f, -0.45f, -0.3f,   1.35f, -1.8f, -0.15f,   0.65f, 0.6f, -0.1f,   -0.5f, 0.8f, -0.25f,
                Hip, 0f, 0f,   -2f, -1.1f, 0.4f,   0.45f, -0.5f, -0.75f,   0.85f, 0f, 0.3f,
                0.3f, 0.42f, 0f },
            ["front"] = new[] {         // Moriarty, the winner: a hand held out, palm up
                -0.08f, 0f, 1f,   0f, 1f, 0f,    -0.05f, 0.05f, 1f,   0f, 1f, 0f,    -0.03f, 0.16f, 1f,   0f, 1f, 0f,
                -0.85f, -2.1f, 0.1f,   -1.1f, -1.1f, -0.2f,   0f, -1f, 0.1f,   1f, 0f, 0f,
                1.06f, -0.72f, 0.72f,   0.95f, -2.6f, -0.5f,   0.35f, 0.75f, 0.4f,   -0.7f, 0.6f, -0.35f,
                0.3f, 0.42f, 0f },
            ["laugh"] = new[] {         // Moriarty's lines: leaning back, a hand up
                0.1f, 0f, 1f,   -0.1f, 1f, 0f,    0.05f, 0.15f, 1f,   -0.14f, 1f, 0f,    -0.14f, 0.12f, 1f,   -0.08f, 1f, 0f,
                -1.12f, -0.02f, 0.35f,   -1.35f, -1.8f, 0.1f,   -0.4f, 0.8f, 0.3f,   0.75f, 0.5f, -0.2f,
                0.95f, -1.75f, 0.1f,   1.15f, -1f, -0.2f,   0f, -1f, 0.1f,   -1f, 0f, 0f,
                0.42f, 0.3f, 0f },
        };

        static Vector3 To(float[] p, int n) => new(-p[n * 3], p[n * 3 + 1], p[n * 3 + 2]);          // seen from the front: right is -X

        /// <summary>The bones a pose turns, and those seen: the model's own if it is on its own skeleton.</summary>
        sealed class Body
        {
            readonly Dictionary<string, Transform> _game = new(), _own = new();
            internal Body(GameObject holder)
            {
                foreach (var t in holder.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name;
                    if (n.StartsWith("CSR_SKL_")) _own.TryAdd(n.Substring(4), t);
                    else if (n.StartsWith("SKL_")) _game.TryAdd(n, t);
                }
            }
            internal Transform Game(string n) => _game.GetValueOrDefault(n);
            internal Transform Seen(string n) => _own.GetValueOrDefault(n) ?? _game.GetValueOrDefault(n);
            internal void Turn(string n, Quaternion q) { var t = Game(n); if (t != null) t.rotation = q; }
        }

        /// <summary>From the neck to the top of the head, by its eyes (hair, hats and ears aside): 0 if it has no head.</summary>
        internal static float Head(Models.Preview pv)
        {
            var b = new Body(pv.holder);
            Transform neck = b.Seen("SKL_003_NECK"), head = b.Seen("SKL_004_HEAD");
            if (neck == null || head == null) return 0f;
            float eyes = Models.PreviewEyes(pv) is Vector3 e ? e.y - neck.position.y : 0f;
            return Math.Max(eyes, (head.position.y - neck.position.y) * 1.2f) / 0.45f;
        }

        /// <summary>The left hand, that holds the book: its wrist, then each finger's joints and its tip (none if it lacks
        /// any).</summary>
        internal static Vector3[] Hand(Models.Preview pv)
        {
            var b = new Body(pv.holder);
            var all = new List<Vector3>();
            if (b.Seen("SKL_013_LHAND") is not Transform hand) return all.ToArray();
            all.Add(hand.position);
            foreach (var finger in new List<string[]>(FingerBones) { Thumb })
            {
                foreach (var n in finger)
                {
                    if (b.Seen(Left(n)) is not Transform t) return Array.Empty<Vector3>();
                    all.Add(t.position);
                }
                all.Add(all[all.Count - 1] * 1.7f - all[all.Count - 2] * 0.7f);
            }
            return all.ToArray();
        }

        /// <summary>Poses a preview (after its idle animation has been put on it). size: its Head.</summary>
        internal static void Set(Models.Preview pv, string pose, float size)
        {
            var p = All[pose];
            var b = new Body(pv.holder);
            Quaternion hips = Quaternion.LookRotation(To(p, 0), To(p, 1)), chest = Quaternion.LookRotation(To(p, 2), To(p, 3)),
                       head = Quaternion.LookRotation(To(p, 4), To(p, 5));
            b.Turn("SKL_000_WAIST", hips);
            b.Turn("SKL_001_SPINE", Quaternion.Slerp(hips, chest, 0.5f));
            b.Turn("SKL_002_CHEST", chest);
            b.Turn("SKL_003_NECK", Quaternion.Slerp(chest, head, 0.45f));
            b.Turn("SKL_004_HEAD", head);
            Arm(b, p, 6, true, size, p[42]);
            Arm(b, p, 10, false, size, p[43], p[44]);
        }

        static void Arm(Body b, float[] p, int at, bool right, float size, float closed, float thumb = 0f)
        {
            string ua = right ? "SKL_021_RUARM" : "SKL_011_LUARM", fa = right ? "SKL_022_RFARM" : "SKL_012_LFARM", ha = right ? "SKL_023_RHAND" : "SKL_013_LHAND";
            Transform u = b.Seen(ua), f = b.Seen(fa), h = b.Seen(ha), neck = b.Seen("SKL_003_NECK");
            if (u == null || f == null || h == null || neck == null) return;
            float side = right ? 1f : -1f;                                  // where the arm goes at rest: +X the right one
            Vector3 fingers = To(p, at + 2).normalized, palm = To(p, at + 3);
            palm = (palm - fingers * Vector3.Dot(palm, fingers)).normalized;
            var hand = Along(fingers * side, -palm);
            Vector3 want = p[at * 3] == Hip ? OnHip() : neck.position + To(p, at) * size, hint = neck.position + To(p, at + 1) * size, aim = want;
            float upper = (f.position - u.position).magnitude, lower = (h.position - f.position).magnitude;
            // the shoulder gives as the arm turns, and a model's arm may not be quite along its bones: again from where
            // the hand ended up, and the nearest of them stays
            var best = aim;
            float nearest = float.MaxValue;
            for (int k = 0; k < 8; k++)
            {
                Reach();
                var off = want - h.position;
                if (off.magnitude < nearest) { nearest = off.magnitude; best = aim; }
                if (off.magnitude < 0.01f * size) return;
                aim = want + Vector3.ClampMagnitude(aim + off * 0.6f - want, 0.6f * size);
            }
            aim = best;
            Reach();

            Vector3 OnHip()
            {
                Transform hip = b.Seen("SKL_000_WAIST"), leg = b.Seen(right ? "SKL_040_RTHIGH" : "SKL_030_LTHIGH") ?? hip;
                if (hip == null) return neck.position + To(p, at + 1) * size;
                Vector3 over = To(p, 1), aside = Vector3.Cross(over, To(p, 0)).normalized * side;
                float leg0 = Vector3.Dot(leg.position - hip.position, aside), arm0 = Vector3.Dot(u.position - hip.position, aside);
                return leg.position + aside * Math.Max(0.35f * size, arm0 - leg0) + over * (0.45f * size);
            }

            void Reach()
            {
                var from = u.position;
                var to = aim - from;
                float far = FM.Clamp(to.magnitude, Math.Abs(upper - lower) + 0.01f * size, (upper + lower) * 0.995f);
                to = to.normalized;
                var bend = hint - from;
                bend = (bend - to * Vector3.Dot(bend, to)).normalized;
                float x = (upper * upper - lower * lower + far * far) / (2f * far), y = FM.Sqrt(Math.Max(0f, upper * upper - x * x));
                Vector3 elbow = to * x + bend * y, down = to * far - elbow;
                var hinge = Vector3.Cross(elbow, down).normalized * -side;
                if (hinge.sqrMagnitude < 0.5f) hinge = -palm;
                // (the upper arm only partly turns to the elbow's bend: turned whole, a sleeve that is a piece of its own
                // comes off its shoulder)
                Vector3 along = elbow.normalized * side;
                var body = (b.Game("SKL_002_CHEST") ?? u).rotation;
                Quaternion uq = Quaternion.Slerp(Quaternion.FromToRotation(body * Vector3.right, along) * body, Along(along, hinge), 0.4f), fq = Along(down.normalized * side, hinge);
                // the forearm turns half as far as the hand
                var dir = down.normalized;
                var level = -palm - dir * Vector3.Dot(-palm, dir);
                if (level.sqrMagnitude > 0.05f) fq = Quaternion.AngleAxis(Vector3.SignedAngle(fq * Vector3.up, level, dir) * 0.5f, dir) * fq;
                b.Turn(ua, uq); b.Turn(fa, fq); b.Turn(ha, hand);
                // the game's helper bones, between the two they join
                var sh = b.Game(right ? "SKL_020_RSHLD" : "SKL_010_LSHLD");
                if (sh != null) b.Turn(right ? "SKL_509_RightSLD_HLP" : "SKL_514_LeftSLD_HLP", Quaternion.Slerp(sh.rotation, uq, 0.5f));
                b.Turn(right ? "SKL_510_RUARM_HLP" : "SKL_515_LUARM_HLP", uq);
                b.Turn(right ? "SKL_511_RightElbow_HLP" : "SKL_516_LeftElbow_HLP", Quaternion.Slerp(uq, fq, 0.5f));
                b.Turn(right ? "SKL_513_RFARM_HLP" : "SKL_518_LFARM_HLP", Quaternion.Slerp(fq, Quaternion.FromToRotation(fingers, dir) * hand, 0.5f));
                Fingers(b, right, closed);
                if (thumb != 0f)                                            // (its root gives a little, and the next one the rest)
                    for (int k = 0; k < 2; k++)
                    {
                        Models.PreviewFollow();
                        if (b.Seen(Left(Thumb[1])) is not Transform root || b.Seen(Left(Thumb[2])) is not Transform tip || b.Game(Left(Thumb[k])) is not Transform t) break;
                        var q = Quaternion.FromToRotation(tip.position - root.position, new Vector3(-thumb, 1f, 0f));
                        t.rotation = Quaternion.Slerp(Quaternion.identity, q, k == 0 ? 0.35f : 1f) * t.rotation;
                    }
                Models.PreviewFollow();
            }
        }

        static string Left(string finger) => "SKL_1" + finger.Substring(0, 2) + "_LF" + finger.Substring(2);
        static readonly string[] Thumb = { "0110", "0211", "0312" };
        static readonly string[][] FingerBones = { new[] { "0421", "0522", "0623" }, new[] { "0731", "0832", "0933" }, new[] { "1141", "1242", "1343" }, new[] { "1451", "1552", "1653" } };

        static void Fingers(Body b, bool right, float closed)
        {
            string s = right ? "SKL_2" : "SKL_1", c = right ? "_RF" : "_LF";
            float side = right ? -1f : 1f;
            void Bend(string n, float deg) { var t = b.Game(s + n.Substring(0, 2) + c + n.Substring(2)); if (t != null) t.localRotation = Quaternion.AngleAxis(deg * side, Vector3.forward); }
            for (int k = 0; k < 4; k++)
                for (int j = 0; j < 3; j++) Bend(FingerBones[k][j], (j == 0 ? 70f : j == 1 ? 95f : 60f) * closed * (0.85f + 0.1f * k));
            Bend(Thumb[1], 25f * closed); Bend(Thumb[2], 35f * closed);
        }

        /// <summary>The turn that takes X to x and Y as near to y as it can be.</summary>
        static Quaternion Along(Vector3 x, Vector3 y)
        {
            y = (y - x * Vector3.Dot(x, y)).normalized;
            return Quaternion.LookRotation(Vector3.Cross(x, y), y);
        }
    }
}
