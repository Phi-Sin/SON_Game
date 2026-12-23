using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using SON.Chapter;
using SON.EditorTools.World;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Nướng hai tấm bản đồ cho shader của một khu:
    /// Field (0,5 u/điểm): R khoảng cách tới mặt đất, G tới mép tường nền (u, ±16; góc được bo tròn sẵn);
    /// Light (1 u/điểm): rgb đèn đã chặn bởi địa hình, a phần trời lọt tới.
    /// </summary>
    public static class AreaFieldBaker
    {
        public struct Lamp { public Vector2 position; public float radius; public Color color; }

        public const string Dir = "Assets/_Project/Art/AreaMaps";
        const int Sub = 4; // điểm mỗi ô
        const float T = LevelFile.Tile, Range = 16f;

        public static (Texture2D field, Texture2D light) Bake(LevelFile l, List<Lamp> lamps)
        {
            WorldManifestImporter.EnsureFolder(Dir);
            int w = l.w * Sub, h = l.h * Sub;
            var solid = new bool[w * h]; var wall = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int tx = x / Sub, ty = y / Sub;
                    bool s = l.Solid(tx, ty);
                    solid[y * w + x] = s;
                    wall[y * w + x] = s || Backed(l, tx, ty);
                }
            float[] d = Distance(solid, w, h, true), g = Distance(wall, w, h, true);
            Round(d, w, h); Round(g, w, h); Round(g, w, h);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(Enc(d[i]), Enc(g[i]), 0f, 1f);
            Texture2D field = Save($"{Dir}/Field_{l.name}.png", px, w, h);
            Color[] li = Light(l, lamps, d, w, h, out int lw, out int lh);
            return (field, Save($"{Dir}/Light_{l.name}.png", li, lw, lh));
        }

        static float Enc(float v) => Mathf.Clamp01((v + Range) / (2f * Range));

        /// <summary>Bệ mỏng, gai, độc: có tường nền hay không thì theo ô bên cạnh.</summary>
        static bool Backed(LevelFile l, int x, int y)
        {
            char c = l.At(x, y);
            if (c == '.') return true;
            if (c == ' ') return false;
            for (int r = 1; r < 9; r++)
            {
                char a = l.At(x, y + r);
                if (a == '.') return true;
                if (a == ' ') return false;
                if (a == '#') break;
            }
            for (int r = 1; r < 9; r++)
            {
                char a = l.At(x - r, y), b = l.At(x + r, y);
                if (a == '.' || b == '.') return true;
                if (a == ' ' || b == ' ') return false;
            }
            return true;
        }

        /// <summary>Khoảng cách có dấu (u), âm ở trong; ngoài bản đồ coi là đặc.</summary>
        static float[] Distance(bool[] m, int w, int h, bool border)
        {
            const int pad = 34; int W = w + pad * 2, H = h + pad * 2;
            var a = new float[W * H]; var b = new float[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int X = x - pad, Y = y - pad;
                    bool s = X < 0 || Y < 0 || X >= w || Y >= h ? border : m[Y * w + X];
                    a[y * W + x] = s ? 0f : 1e9f; b[y * W + x] = s ? 1e9f : 0f;
                }
            Edt(a, W, H); Edt(b, W, H);
            var o = new float[w * h]; const float u = T / Sub;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y + pad) * W + x + pad;
                    float to = Mathf.Sqrt(a[i]), away = Mathf.Sqrt(b[i]);
                    o[y * w + x] = (to > 0f ? to - 0.5f : -(away - 0.5f)) * u;
                }
            return o;
        }

        static void Edt(float[] f, int w, int h)
        {
            Parallel.For(0, w, x => { var q = new float[h]; for (int y = 0; y < h; y++) q[y] = f[y * w + x]; Line(q, h); for (int y = 0; y < h; y++) f[y * w + x] = q[y]; });
            Parallel.For(0, h, y => { var q = new float[w]; Array.Copy(f, y * w, q, 0, w); Line(q, w); Array.Copy(q, 0, f, y * w, w); });
        }

        static void Line(float[] f, int n)
        {
            var d = new float[n]; var v = new int[n]; var z = new double[n + 1];
            int k = 0; z[0] = double.NegativeInfinity; z[1] = double.PositiveInfinity;
            for (int q = 1; q < n; q++)
            {
                double s;
                do { int r = v[k]; s = ((f[q] + (double)q * q) - (f[r] + (double)r * r)) / (2.0 * q - 2.0 * r); } while (s <= z[k] && --k > -1);
                k++; v[k] = q; z[k] = s; z[k + 1] = double.PositiveInfinity;
            }
            k = 0;
            for (int q = 0; q < n; q++) { while (z[k + 1] < q) k++; double t = q - v[k]; d[q] = (float)Math.Min(1e9, t * t + f[v[k]]); }
            Array.Copy(d, f, n);
        }

        /// <summary>Làm mờ nhẹ trường khoảng cách: mặt phẳng giữ nguyên, góc lồi mòn đi, góc lõm đầy lên.</summary>
        static void Round(float[] d, int w, int h)
        {
            float[] k = { 0.06f, 0.24f, 0.4f, 0.24f, 0.06f };
            var t = new float[d.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { float s = 0f; for (int i = -2; i <= 2; i++) s += d[y * w + Mathf.Clamp(x + i, 0, w - 1)] * k[i + 2]; t[y * w + x] = s; } });
                Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { float s = 0f; for (int i = -2; i <= 2; i++) s += t[Mathf.Clamp(y + i, 0, h - 1) * w + x] * k[i + 2]; d[y * w + x] = s; } });
            }
        }

        static Color[] Light(LevelFile l, List<Lamp> lamps, float[] d, int fw, int fh, out int w, out int h)
        {
            int W = (int)(l.w * T), H = (int)(l.h * T); w = W; h = H;
            var o = new Color[W * H]; Lamp[] ls = lamps.ToArray();
            float Sdf(float x, float y)
            {
                float u = Mathf.Clamp(x * Sub / T - 0.5f, 0f, fw - 1.001f), v = Mathf.Clamp(y * Sub / T - 0.5f, 0f, fh - 1.001f);
                int i = (int)u, j = (int)v; float a = u - i, b = v - j; int q = j * fw + i;
                return Mathf.Lerp(Mathf.Lerp(d[q], d[q + 1], a), Mathf.Lerp(d[q + fw], d[q + fw + 1], a), b);
            }
            const int rays = 28;
            Parallel.For(0, H, y =>
            {
                for (int x = 0; x < W; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, here = Sdf(px, py);
                    if (here < -5f) { o[y * W + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    Color c = new Color(0f, 0f, 0f, 0f);
                    // trời: bắn tia khắp nơi, chạm khoảng trống nhìn ra nền xa thì sáng
                    float sky = 0f, sum = 0f;
                    for (int r = 0; r < rays; r++)
                    {
                        float an = (r + 0.5f) / rays * Mathf.PI * 2f, dx = Mathf.Cos(an), dy = Mathf.Sin(an), k = 0.55f + 0.45f * dy; sum += k;
                        float t = Mathf.Max(0.6f, here < 0f ? 0.6f : 0f), open = 0f; bool wasIn = here < 0f;
                        for (int s = 0; s < 26 && t < 26f; s++)
                        {
                            float qx = px + dx * t, qy = py + dy * t, q = Sdf(qx, qy);
                            if (q < 0.05f) { if (wasIn && t < 5.5f) { t += 0.7f; continue; } break; }
                            wasIn = false;
                            char ch = l.At(Mathf.FloorToInt(qx / T), Mathf.FloorToInt(qy / T));
                            float step = Mathf.Clamp(q, 0.6f, 3f);
                            open += (ch == '.' ? 0.3f : 1f) * step * Mathf.Exp(-t * 0.05f);
                            t += step;
                        }
                        sky += k * Mathf.Clamp01(open / 9f);
                    }
                    c.a = Mathf.Pow(Mathf.Clamp01(sky / sum * 1.35f), 0.8f);
                    foreach (Lamp a in ls)
                    {
                        float R = a.radius * 1.25f, dx = a.position.x - px, dy = a.position.y - py, dd = dx * dx + dy * dy;
                        if (dd > R * R) continue;
                        float dist = Mathf.Sqrt(dd), k = 1f - dist / R; k = k * k * 1.7f;
                        // bóng mềm: đi từ đèn tới điểm, bỏ đoạn cuối nằm trong chính khối đất đang được chiếu
                        float end = dist - Mathf.Max(0.8f, here < 0f ? -here + 1.2f : 0.8f), t = 0.8f, sh = 1f, ux = -dx / Mathf.Max(dist, 0.01f), uy = -dy / Mathf.Max(dist, 0.01f);
                        while (t < end) { float q = Sdf(a.position.x + ux * t, a.position.y + uy * t); sh = Mathf.Min(sh, Mathf.Clamp01(0.5f + q * 5f / Mathf.Max(1.5f, t * 0.4f))); if (sh <= 0f) break; t += Mathf.Clamp(q, 0.4f, 2.5f); }
                        k *= Mathf.Lerp(0.1f, 1f, sh);
                        c.r += a.color.r * k; c.g += a.color.g * k; c.b += a.color.b * k;
                    }
                    if (here < -1f) { float f = Mathf.Clamp01(1f + (here + 1f) / 4f); c *= f; }
                    o[y * W + x] = new Color(Mathf.Clamp01(c.r * 0.25f), Mathf.Clamp01(c.g * 0.25f), Mathf.Clamp01(c.b * 0.25f), Mathf.Clamp01(c.a));
                }
            });
            return o;
        }

        static Texture2D Save(string path, Color[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA64, false, true);
            t.SetPixels(px); t.Apply();
            byte[] png = t.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(t);
            if (!File.Exists(path) || !((ReadOnlySpan<byte>)File.ReadAllBytes(path)).SequenceEqual(png)) { File.WriteAllBytes(path, png); AssetDatabase.ImportAsset(path); }
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings("Standalone");
            if (ti.sRGBTexture || !ps.overridden || ps.format != TextureImporterFormat.RGBA64 || ti.mipmapEnabled)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None;
                ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.alphaIsTransparency = false; ti.maxTextureSize = 2048;
                ps.overridden = true; ps.format = TextureImporterFormat.RGBA64; ps.maxTextureSize = 2048; ti.SetPlatformTextureSettings(ps);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
