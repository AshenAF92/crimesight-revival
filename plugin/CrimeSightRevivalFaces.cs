// CRIMESIGHT Revival - the expressions of a custom Sherlock or Moriarty.
//
// The game's own two make faces in their scenes with a few shapes of their meshes (the animations move them). A .glb can
// bring shapes of its own: Pick() finds by their names which of them stand for the game's, whatever program they come
// from (the game's names, VRoid, VRM, ARKit, MMD, plain words), and LateFaces() moves them as the original's. A shape
// whose name isn't clearly one of these is left alone, and so is a model without any.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CrimeSightRevival.Mods
{
    static class Faces
    {
        /// <summary>One of the game's shapes and the model's that stand for it (one, or its left and right halves).
        /// whole: they move all the face, not only that part of it.</summary>
        public class Picked { public string shape; public List<string> from; public bool whole; }

        public const string Closed = "eye_closedown";

        // the words for each of the game's shapes, the best first. "": a name without a part of the face
        static readonly (string shape, string area, string[] words)[] Table =
        {
            (Closed, "eye", new[] { "closedown", "blink", "close", "closed", "shut" }),
            (Closed, "", new[] { "blink" }),
            ("eye_closeup", "eye", new[] { "closeup", "joy", "happy", "smile", "squint" }),
            ("eye_open", "eye", new[] { "open", "wide", "widen", "spread", "surprised", "surprise" }),
            ("eye_nihil", "eye", new[] { "nihil" }),
            ("eyeblow_smile", "brow", new[] { "smile", "fun", "happy", "joy" }),
            ("eyeblow_angry", "brow", new[] { "angry", "anger", "mad", "down", "drop", "lower" }),
            ("eyeblow_angry", "", new[] { "angry", "anger" }),
            ("eyeblow_cry", "brow", new[] { "cry", "sad", "sorrow", "worried", "inner up", "inner raise" }),
            ("eyeblow_cry", "", new[] { "sad", "sorrow" }),
            ("mouth_smile", "mouth", new[] { "smile", "fun", "happy", "joy" }),
            ("mouth_smile", "", new[] { "smile", "fun", "happy", "joy" }),
            ("mouth_angry", "mouth", new[] { "angry", "anger", "frown", "sad", "sorrow" }),
            ("mouth_open", "mouth", new[] { "open", "aa", "a", "ah" }),
            ("mouth_open", "", new[] { "aa", "a", "ah" }),
            ("mouth_teeth", "mouth", new[] { "teeth" }),
            ("mouth_shrink", "mouth", new[] { "shrink", "pucker", "small", "narrow" }),
            ("mouth_nihil", "mouth", new[] { "nihil" }),
        };

        static readonly Dictionary<string, string> Areas = new()
        {
            ["eye"] = "eye", ["eyes"] = "eye", ["eyelid"] = "eye", ["eyelids"] = "eye", ["lid"] = "eye", ["lids"] = "eye",
            ["brow"] = "brow", ["brows"] = "brow", ["eyebrow"] = "brow", ["eyebrows"] = "brow", ["eyeblow"] = "brow", ["brw"] = "brow",
            ["mouth"] = "mouth", ["mth"] = "mouth", ["lip"] = "mouth", ["lips"] = "mouth", ["jaw"] = "mouth",
        };

        static readonly HashSet<string> Filler = new() { "face", "facial", "fcl", "all", "shape", "blend", "blendshape", "morph", "target", "expression",
                                                         "exp", "key", "mesh", "hum", "c", "ctrl", "e", "vrc", "vrm", "v" };

        // MMD's names
        static readonly Dictionary<string, string> Japanese = new()
        {
            ["まばたき"] = "eye blink", ["笑い"] = "eye joy", ["びっくり"] = "eye wide", ["にこり"] = "brow smile", ["怒り"] = "brow angry", ["困る"] = "brow sad",
            ["にっこり"] = "mouth smile", ["口角上げ"] = "mouth happy", ["口角下げ"] = "mouth frown", ["へ"] = "mouth sad", ["あ"] = "mouth a",
        };

        static readonly Regex Word = new(@"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[^\x00-\x7F]+");
        static readonly HashSet<string> Known = new(Table.SelectMany(t => t.words).SelectMany(w => w.Split(' ')).Concat(Areas.Keys).Concat(Filler).Where(w => w.Length > 2));

        /// <summary>A name written together (eyesclosed, mouthsmile), in its words; as it is if any of it isn't one.</summary>
        static IEnumerable<string> Apart(string w)
        {
            List<string> Cut(string s)
            {
                if (s.Length == 0) return new List<string>();
                for (int n = s.Length; n > 2; n--)
                    if (Known.Contains(s.Substring(0, n)) && Cut(s.Substring(n)) is { } rest) { rest.Insert(0, s.Substring(0, n)); return rest; }
                return null;
            }
            return Cut(w) ?? new List<string> { w };
        }

        /// <summary>What a shape's name says: the part of the face, the words left and its side (0: both).</summary>
        static (string area, string words, int side) Say(string name)
        {
            name = Regex.Replace(name, @"\.\d+$", "");                          // Blender's copies: Smile.001
            name = name.Substring(name.LastIndexOf('.') + 1);                   // blendShape1.Smile
            if (Japanese.TryGetValue(name.Trim(), out var known)) name = known;
            string area = ""; int side = 0;
            var words = new List<string>();
            foreach (Match m in Word.Matches(name))
                foreach (var w in Apart(m.Value.ToLowerInvariant()))
                    if (Areas.TryGetValue(w, out var a)) area = area == "brow" ? area : a;          // eye_brow: the brow
                    else if (w is "l" or "left") side = 1;
                    else if (w is "r" or "right") side = 2;
                    else if (!Filler.Contains(w)) words.Add(w);
            words.Sort(StringComparer.Ordinal);
            return (area, string.Join(" ", words), side);
        }

        public static List<Picked> Pick(IEnumerable<string> names)
        {
            var said = names.Distinct().Select(n => (name: n, say: Say(n))).ToList();
            var got = new List<Picked>();
            foreach (var (shape, area, words) in Table)
            {
                if (got.Exists(p => p.shape == shape)) continue;
                foreach (var word in words)
                {
                    var with = said.Where(x => x.say.area == area && x.say.words == word).ToList();
                    if (with.Count == 0) continue;
                    var both = with.FirstOrDefault(x => x.say.side == 0).name;
                    var from = both != null ? new List<string> { both }
                                            : new[] { 1, 2 }.Select(s => with.FirstOrDefault(x => x.say.side == s).name).Where(n => n != null).ToList();
                    got.Add(new Picked { shape = shape, from = from, whole = area == "" && shape != Closed && shape != "mouth_open" });
                    break;
                }
            }
            return got;
        }
    }

    static partial class Models
    {
        static readonly Regex FaceShape = new(@"^(eye|eyeblow|mouth)\..*_\d\d_([a-z]+)$");      // eye.face_target_eye_01_closedown

        /// <summary>Adds a part's expressions to its mesh (after the iris's own shapes: Look goes by their place).</summary>
        static void FaceShapes(Glb.Part p, Mesh mesh, float s)
        {
            if (p.faces == null) return;
            foreach (var f in p.faces)
            {
                var d = new Vector3[p.pos.Length / 3];
                for (int k = 0; k < f.at.Length; k++) d[f.at[k]] = new Vector3 { x = f.move[k * 3] * s, y = f.move[k * 3 + 1] * s, z = f.move[k * 3 + 2] * s };
                mesh.AddBlendShapeFrame(f.name, 100f, Px.Il2(d), null, null);
            }
        }

        /// <summary>Finds which of the original's shapes lead the model's.</summary>
        static void FollowFace(Applied a)
        {
            foreach (var r in a.shown)
            {
                var to = r.TryCast<SkinnedMeshRenderer>();
                foreach (var s in a.saved)
                    for (int i = 0; s.mesh != null && i < s.mesh.blendShapeCount; i++)
                    {
                        var m = FaceShape.Match(s.mesh.GetBlendShapeName(i));
                        int j = m.Success ? to.sharedMesh.GetBlendShapeIndex(m.Groups[1].Value + "_" + m.Groups[2].Value) : -1;
                        if (j >= 0) a.faces.Add((s.smr, i, to, j));
                    }
            }
            Plugin.L.LogInfo($"[Models] {a.key}: {a.faces.Count} face shapes follow the original's");
        }

        static void LateFaces()
        {
            foreach (var a in _applied.Values)
                foreach (var (from, i, to, j) in a.faces) if (from != null && to != null) to.SetBlendShapeWeight(j, from.GetBlendShapeWeight(i));
        }
    }
}
