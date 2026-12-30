// CRIMESIGHT Revival - custom model textures decoded off the game thread.
//
// ImageConversion.LoadImage can only be used on the game thread, and a 4096x4096 PNG takes half a second:
// when the match started the picture froze (with the characters still in T). Here the PNG is decoded on another thread
// (pure computation), reduced to 2048 at most (plenty for a character on screen) and its mipmaps are computed; on the
// game thread only copying the bytes into the texture is left (LoadRawTextureData). What can't be read (JPEG,
// interlaced PNG or under 8 bits) returns null and loads as before.
using System;
using System.IO;
using System.IO.Compression;

namespace CrimeSightRevival.Mods
{
    static class TexDec
    {
        public const int Max = 2048;

        /// <summary>Fills raw/rw/rh/rmips of the image if it is a PNG that can be read.</summary>
        public static void Prepare(Glb.Image img)
        {
            try
            {
                var px = Png(img.data, out int w, out int h);
                if (px == null) return;
                while (Math.Max(w, h) > Max && w > 1 && h > 1) px = Half(px, ref w, ref h);
                Tint(px, img.tint);
                img.raw = Mips(px, w, h, out img.rmips);
                img.rw = w; img.rh = h;
            }
            catch { img.raw = null; }
        }

        /// <summary>Puts a colour over these pixels (RGBA; null: none).</summary>
        internal static void Tint(Span<byte> px, float[] by)
        {
            if (by == null) return;
            var to = new byte[3 * 256];
            for (int i = 0; i < to.Length; i++) to[i] = (byte)(i % 256 * by[i / 256] + 0.5f);
            for (int i = 0; i + 3 < px.Length; i += 4) { px[i] = to[px[i]]; px[i + 1] = to[256 + px[i + 1]]; px[i + 2] = to[512 + px[i + 2]]; }
        }

        public static int MipCount(int w, int h) { int n = 1, m = Math.Max(w, h); while (m > 1) { m >>= 1; n++; } return n; }

        /// <summary>Whether Pixels can read this file (with w and h: and it is that size).</summary>
        internal static bool Reads(string path, int w = 0, int h = 0)
        {
            var d = new byte[29];
            try { using var f = File.OpenRead(path); if (f.Read(d, 0, 29) < 29) return false; } catch { return false; }
            int Int(int p) => (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3];
            return d[0] == 0x89 && d[1] == 'P' && d[2] == 'N' && d[3] == 'G' && (d[24] == 8 || d[24] == 16) && (d[25] != 3 || d[24] == 8) && d[28] == 0
                && (w == 0 || Int(16) == w && Int(20) == h);
        }

        /// <summary>A PNG's pixels, bottom to top (halved until it is no bigger than most).</summary>
        internal static UnityEngine.Color32[] Pixels(byte[] png, out int w, out int h, int most = int.MaxValue, float[] tint = null)
        {
            var d = Png(png, out w, out h) ?? throw new InvalidDataException("not a PNG it can read");
            while (Math.Max(w, h) > most && w > 1 && h > 1) d = Half(d, ref w, ref h);
            Tint(d, tint);
            var px = new UnityEngine.Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Px.C(d[i * 4], d[i * 4 + 1], d[i * 4 + 2], d[i * 4 + 3]);
            return px;
        }

        /// <summary>Saves a picture (rows from the bottom), all of it or nothing.</summary>
        internal static void Save(string path, UnityEngine.Color32[] px, int w, int h)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path + ".part", ToPng(px, w, h));
            File.Move(path + ".part", path, true);
        }

        /// <summary>A PNG of these pixels (rows bottom to top), on any thread.</summary>
        internal static byte[] ToPng(UnityEngine.Color32[] px, int w, int h)
        {
            var data = new MemoryStream();
            using (var z = new ZLibStream(data, CompressionLevel.Fastest, true))
            {
                var row = new byte[w * 4 + 1];
                row[0] = 2;                                                     // each row, what changes from the one above
                for (int y = h - 1; y >= 0; y--)
                {
                    for (int x = 0; x < w; x++)
                    {
                        var c = px[y * w + x];
                        var up = y < h - 1 ? px[(y + 1) * w + x] : default;
                        row[x * 4 + 1] = (byte)(c.r - up.r); row[x * 4 + 2] = (byte)(c.g - up.g); row[x * 4 + 3] = (byte)(c.b - up.b); row[x * 4 + 4] = (byte)(c.a - up.a);
                    }
                    z.Write(row, 0, row.Length);
                }
            }
            var crcs = new uint[256];
            for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; crcs[n] = c; }
            var png = new MemoryStream();
            void Int(uint v) { for (int s = 24; s >= 0; s -= 8) png.WriteByte((byte)(v >> s)); }
            void Chunk(string tag, byte[] d)
            {
                Int((uint)d.Length);
                uint crc = uint.MaxValue;
                void Put(byte b) { png.WriteByte(b); crc = crcs[(crc ^ b) & 255] ^ (crc >> 8); }
                foreach (char t in tag) Put((byte)t);
                foreach (byte b in d) Put(b);
                Int(~crc);
            }
            png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            Chunk("IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 6, 0, 0, 0 });
            Chunk("IDAT", data.ToArray());
            Chunk("IEND", Array.Empty<byte>());
            return png.ToArray();
        }

        /// <summary>RGBA bottom to top (like Unity textures), or null.</summary>
        static byte[] Png(byte[] d, out int w, out int h)
        {
            w = h = 0;
            if (d == null || d.Length < 33 || d[0] != 0x89 || d[1] != 'P' || d[2] != 'N' || d[3] != 'G') return null;
            int depth = 0, type = 0, inter = 0;
            byte[] pal = null, palA = null;
            var idat = new MemoryStream();
            int p = 8;
            while (p + 8 <= d.Length)
            {
                int len = (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3];
                string tag = "" + (char)d[p + 4] + (char)d[p + 5] + (char)d[p + 6] + (char)d[p + 7];
                int s = p + 8;
                if (len < 0 || s + len > d.Length) return null;
                if (tag == "IHDR")
                {
                    w = (d[s] << 24) | (d[s + 1] << 16) | (d[s + 2] << 8) | d[s + 3];
                    h = (d[s + 4] << 24) | (d[s + 5] << 16) | (d[s + 6] << 8) | d[s + 7];
                    depth = d[s + 8]; type = d[s + 9]; inter = d[s + 12];
                }
                else if (tag == "PLTE") { pal = new byte[len]; Buffer.BlockCopy(d, s, pal, 0, len); }
                else if (tag == "tRNS") { palA = new byte[len]; Buffer.BlockCopy(d, s, palA, 0, len); }
                else if (tag == "IDAT") idat.Write(d, s, len);
                else if (tag == "IEND") break;
                p = s + len + 4;
            }
            if (w <= 0 || h <= 0 || w > 16384 || h > 16384 || inter != 0 || (depth != 8 && depth != 16)) return null;
            int ch = type switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => 0 };
            if (ch == 0 || (type == 3 && (pal == null || depth != 8))) return null;
            int bpp = ch * depth / 8, stride = w * bpp;
            var raw = new byte[(long)h * (stride + 1)];
            idat.Position = 0;
            using (var z = new ZLibStream(idat, CompressionMode.Decompress))
            {
                int got = 0;
                while (got < raw.Length) { int r = z.Read(raw, got, raw.Length - got); if (r <= 0) return null; got += r; }
            }
            // remove the filters row by row (in the same array)
            for (int y = 0; y < h; y++)
            {
                int row = y * (stride + 1), f = raw[row], cur = row + 1, prev = row - stride;   // prev: previous row (its data)
                bool first = y == 0;
                switch (f)
                {
                    case 0: break;
                    case 1: for (int x = bpp; x < stride; x++) raw[cur + x] += raw[cur + x - bpp]; break;
                    case 2: if (!first) for (int x = 0; x < stride; x++) raw[cur + x] += raw[prev + x]; break;
                    case 3:
                        for (int x = 0; x < stride; x++)
                        {
                            int a = x >= bpp ? raw[cur + x - bpp] : 0, b = first ? 0 : raw[prev + x];
                            raw[cur + x] += (byte)((a + b) >> 1);
                        }
                        break;
                    case 4:
                        for (int x = 0; x < stride; x++)
                        {
                            int a = x >= bpp ? raw[cur + x - bpp] : 0, b = first ? 0 : raw[prev + x], c = (x >= bpp && !first) ? raw[prev + x - bpp] : 0;
                            int pp = a + b - c, pa = Math.Abs(pp - a), pb = Math.Abs(pp - b), pc = Math.Abs(pp - c);
                            raw[cur + x] += (byte)(pa <= pb && pa <= pc ? a : pb <= pc ? b : c);
                        }
                        break;
                    default: return null;
                }
            }
            var o = new byte[(long)w * h * 4];
            int step = depth / 8;                                     // 16 bits: the high byte is kept
            for (int y = 0; y < h; y++)
            {
                int src = y * (stride + 1) + 1, dst = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++, dst += 4)
                {
                    int q = src + x * bpp;
                    switch (type)
                    {
                        case 0: { byte g = raw[q]; o[dst] = o[dst + 1] = o[dst + 2] = g; o[dst + 3] = 255; break; }
                        case 4: { byte g = raw[q]; o[dst] = o[dst + 1] = o[dst + 2] = g; o[dst + 3] = raw[q + step]; break; }
                        case 2: o[dst] = raw[q]; o[dst + 1] = raw[q + step]; o[dst + 2] = raw[q + 2 * step]; o[dst + 3] = 255; break;
                        case 6: o[dst] = raw[q]; o[dst + 1] = raw[q + step]; o[dst + 2] = raw[q + 2 * step]; o[dst + 3] = raw[q + 3 * step]; break;
                        case 3:
                            {
                                int i = raw[q];
                                if (i * 3 + 2 < pal.Length) { o[dst] = pal[i * 3]; o[dst + 1] = pal[i * 3 + 1]; o[dst + 2] = pal[i * 3 + 2]; }
                                o[dst + 3] = palA != null && i < palA.Length ? palA[i] : (byte)255;
                                break;
                            }
                    }
                }
            }
            return o;
        }

        /// <summary>Half the size (average of each 2x2).</summary>
        static byte[] Half(byte[] s, ref int w, ref int h)
        {
            int nw = Math.Max(1, w >> 1), nh = Math.Max(1, h >> 1);
            var o = new byte[(long)nw * nh * 4];
            for (int y = 0; y < nh; y++)
            {
                int y0 = Math.Min(h - 1, y * 2), y1 = Math.Min(h - 1, y * 2 + 1);
                for (int x = 0; x < nw; x++)
                {
                    int x0 = Math.Min(w - 1, x * 2), x1 = Math.Min(w - 1, x * 2 + 1);
                    int a = (y0 * w + x0) * 4, b = (y0 * w + x1) * 4, c = (y1 * w + x0) * 4, e = (y1 * w + x1) * 4, d = (y * nw + x) * 4;
                    for (int k = 0; k < 4; k++) o[d + k] = (byte)((s[a + k] + s[b + k] + s[c + k] + s[e + k] + 2) >> 2);
                }
            }
            w = nw; h = nh;
            return o;
        }

        /// <summary>Level 0 followed by all its mipmaps (as LoadRawTextureData expects them).</summary>
        static byte[] Mips(byte[] px, int w, int h, out int count)
        {
            count = MipCount(w, h);
            long total = 0;
            for (int l = 0; l < count; l++) total += (long)Math.Max(1, w >> l) * Math.Max(1, h >> l) * 4;
            var o = new byte[total];
            Buffer.BlockCopy(px, 0, o, 0, px.Length);
            long at = px.Length;
            int cw = w, chh = h;
            var cur = px;
            for (int l = 1; l < count; l++)
            {
                cur = Half(cur, ref cw, ref chh);
                Buffer.BlockCopy(cur, 0, o, (int)at, cur.Length);
                at += cur.Length;
            }
            return o;
        }
    }
}
