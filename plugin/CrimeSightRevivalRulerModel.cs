// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures with another model: turns the model into plain data (RulerBody).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace CrimeSightRevival.Mods
{
    static class RulerModel
    {
        /// <summary>A .glb as the character wears it. tex: its images; scale: its size (Models.Inputs); eyes: which part of them each part is.</summary>
        internal static RulerBody Of(Glb.Model m, RulerTex[] tex, float scale, Models.Eye[] eyes)
        {
            // its bones, each after the one it hangs from, with those between them that move nothing themselves
            var bones = new List<RulerBody.Bone>();
            var index = new Dictionary<string, int>();
            Vector3 At(float[] p) => new Vector3(p[0], p[1], p[2]) * scale;
            int Add(string name, Vector3 at, IEnumerable<string> above)
            {
                if (index.TryGetValue(name, out int have)) return have;
                int parent = -1;
                var up = above.ToList();
                for (int i = 0; i < up.Count && parent < 0; i++)
                    if (index.TryGetValue(up[i], out int p)) parent = p;
                    else if (m.joints.Find(j => j.name == up[i])?.pos is float[] own || m.nodePos.TryGetValue(up[i], out own)) parent = Add(up[i], At(own), up.Skip(i + 1));
                bones.Add(new RulerBody.Bone { name = name, parent = parent, at = at, skin = at });
                return index[name] = bones.Count - 1;
            }
            var of = m.joints.ConvertAll(j => Add(j.name, At(j.pos), j.ancestors)).ToArray();
            var parts = new List<RulerBody.Part>();
            for (int i = 0; i < m.parts.Count; i++)
            {
                var p = m.parts[i];
                int n = p.pos.Length / 3;
                var part = new RulerBody.Part
                {
                    eye = eyes[i], tex = p.image >= 0 && p.image < tex.Length ? tex[p.image] : null, tint = new Vector3(p.color[0], p.color[1], p.color[2]),
                    at = Points(p.pos), normal = p.nrm != null ? Points(p.nrm) : Normals(p), uv = p.uv != null ? MemoryMarshal.Cast<float, Vector2>(p.uv).ToArray() : new Vector2[n],
                    bones = Array.ConvertAll(p.boneIdx, j => of[j]), weights = p.boneW, tris = p.tris, faces = p.faces?.ConvertAll(f => (f.name, f.at, Points(f.move))),
                };
                for (int v = 0; v < n; v++) part.at[v] *= scale;
                if (scale != 1f) foreach (var f in part.faces ?? new()) for (int v = 0; v < f.move.Length; v++) f.move[v] *= scale;
                parts.Add(part);
            }
            return RulerBody.Of(bones, parts, false);
        }

        /// <summary>Which way each point faces, for a model that doesn't say: as the triangles it is in do.</summary>
        static Vector3[] Normals(Glb.Part p)
        {
            var at = Points(p.pos); var o = new Vector3[at.Length];
            for (int i = 0; i < p.tris.Length; i += 3)
            {
                int a = p.tris[i], b = p.tris[i + 1], c = p.tris[i + 2];
                var n = Vector3.Cross(at[b] - at[a], at[c] - at[a]);
                o[a] += n; o[b] += n; o[c] += n;
            }
            for (int i = 0; i < o.Length; i++) o[i] = o[i].LengthSquared() > 0f ? Vector3.Normalize(o[i]) : Vector3.UnitY;
            return o;
        }

        static Vector3[] Points(float[] a) => MemoryMarshal.Cast<float, Vector3>(a).ToArray();
    }
}
