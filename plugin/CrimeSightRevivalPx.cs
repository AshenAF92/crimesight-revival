// CRIMESIGHT Revival - a texture's pixels without going one by one through Il2Cpp.
//
// GetPixels32/SetPixels32 return/take an Il2Cpp array: reading or filling it element by element from the plugin
// is very slow (on a big image, seconds). Here the array's memory is copied in one go (header of 4 pointers +
// data) and loaded with LoadRawTextureData (RGBA32: the same bytes as Color32).
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace CrimeSightRevival.Mods
{
    static class Px
    {
        /// <summary>A Color32 without calling its constructor (each call to a Unity method from the plugin goes
        /// through Il2Cpp and is costly; in a per-pixel loop, seconds). Same with Mathf: in the loops, C# maths.</summary>
        public static Color32 C(byte r, byte g, byte b, byte a) => new Color32 { r = r, g = g, b = b, a = a };

        public static unsafe Color32[] Get(Texture2D t)
        {
            var arr = t.GetPixels32();
            int n = arr.Length;
            var outp = new Color32[n];
            if (n == 0) return outp;
            var src = (byte*)IntPtr.Add(arr.Pointer, 4 * IntPtr.Size).ToPointer();
            fixed (Color32* dst = outp) Buffer.MemoryCopy(src, dst, (long)n * 4, (long)n * 4);
            return outp;
        }

        /// <summary>An array for the game with these values (given as it is, they would be copied one by one).</summary>
        public static Il2CppStructArray<Vector3> Il2(Vector3[] from) => Fill(new Il2CppStructArray<Vector3>(from.Length), from, 12);
        public static Il2CppStructArray<Vector2> Il2(Vector2[] from) => Fill(new Il2CppStructArray<Vector2>(from.Length), from, 8);
        public static Il2CppStructArray<BoneWeight> Il2(BoneWeight[] from) => Fill(new Il2CppStructArray<BoneWeight>(from.Length), from, 32);
        public static Il2CppStructArray<Color32> Il2(Color32[] from) => Fill(new Il2CppStructArray<Color32>(from.Length), from, 4);
        public static Il2CppStructArray<int> Il2(int[] from) => Fill(new Il2CppStructArray<int>(from.Length), from, 4);

        /// <summary>One of the game's arrays as one of ours, n long (of something laid out the same), all at once. What the game's
        /// doesn't have (a mesh without them) stays at zero.</summary>
        public static unsafe T[] Out<T>(Il2CppObjectBase from, int n) where T : struct
        {
            var to = new T[n];
            int have = (int)*(long*)IntPtr.Add(from.Pointer, 3 * IntPtr.Size).ToPointer();
            new Span<T>(IntPtr.Add(from.Pointer, 4 * IntPtr.Size).ToPointer(), Math.Min(have, n)).CopyTo(to);
            GC.KeepAlive(from);
            return to;
        }

        static unsafe T Fill<T>(T to, Array from, int size) where T : Il2CppObjectBase
        {
            var h = GCHandle.Alloc(from, GCHandleType.Pinned);
            try { Buffer.MemoryCopy(h.AddrOfPinnedObject().ToPointer(), IntPtr.Add(to.Pointer, 4 * IntPtr.Size).ToPointer(), (long)from.Length * size, (long)from.Length * size); }
            finally { h.Free(); }
            return to;
        }

        /// <summary>A new RGBA32 texture with these pixels (rows bottom to top, like GetPixels32). mips: with its smaller
        /// sizes, for one that is shown much smaller than it is.</summary>
        public static Texture2D Make(int w, int h, Color32[] px, string name, bool mips = false)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mips) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Clamp };
            if (mips) { t.SetPixels32(px); t.Apply(); } else Set(t, px);
            return t;
        }

        public static void Set(Texture2D t, Color32[] px)
        {
            var h = GCHandle.Alloc(px, GCHandleType.Pinned);
            try { t.LoadRawTextureData(h.AddrOfPinnedObject(), px.Length * 4); }
            finally { h.Free(); }
            t.Apply(false, false);
        }
    }

    /// <summary>Unity's Mathf, in plain C#: called per pixel in the portraits, Mathf's own (a call into the game
    /// each time) made them slow.</summary>
    static class FM
    {
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
        public static float Exp(float a) => (float)Math.Exp(a);
        public static float SmoothStep(float from, float to, float t)
        {
            t = Clamp01(t);
            t = -2f * t * t * t + 3f * t * t;
            return to * t + from * (1f - t);
        }
    }
}
