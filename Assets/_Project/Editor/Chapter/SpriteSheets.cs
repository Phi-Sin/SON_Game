using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SON.Chapter;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.VFX;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Đưa mọi hình vẽ của chương vào Unity: sprite sheet (Tools/son-sprites) thành clip, atlas gạch, nền xa, vật liệu,
    /// rồi điền <c>Resources/SpriteBank</c>. File không đổi thì bỏ qua nên chạy lại rất nhanh.
    /// </summary>
    public static class SpriteSheets
    {
        public const string SheetDir = "Assets/_Project/Art/Sprites/Generated";
        public const string ClipDir = "Assets/_Project/Data/Sprites/Clips";
        public const string TileDir = "Assets/_Project/Art/Tiles";
        public const string DecorDir = "Assets/_Project/Art/Decor";
        public const string BackdropDir = "Assets/_Project/Art/Backdrops";
        public const string MatDir = "Assets/_Project/Art/Materials/Chapter";
        public const string BankPath = "Assets/_Project/Resources/SpriteBank.asset";

        [MenuItem("SON/Chapter 1/1. Import Sprites")]
        public static void ImportMenu() => Debug.Log("[SON] " + Import());

        public static string Import()
        {
            foreach (string d in new[] { ClipDir, MatDir, "Assets/_Project/Resources" }) WorldManifestImporter.EnsureFolder(d);
            int done = 0, total = 0;
            foreach (string json in Directory.GetFiles(SheetDir, "*.json").OrderBy(p => p, StringComparer.Ordinal))
            {
                total++;
                if (PixelfxImporter.ImportIfChanged(json.Replace('\\', '/'), SheetDir, ClipDir)) done++;
            }
            // quầng sáng phóng rất to nên lọc mượt, khác mọi hình pixel còn lại
            var glow = (TextureImporter)AssetImporter.GetAtPath(SheetDir + "/fx_glow.png");
            if (glow.filterMode != FilterMode.Bilinear) { glow.filterMode = FilterMode.Bilinear; glow.SaveAndReimport(); }
            foreach (string f in Directory.GetFiles(TileDir, "*.png")) Texture(f.Replace('\\', '/'), f.Contains("Noise") ? Use.Data : Use.Tile);
            foreach (string f in Directory.GetFiles(BackdropDir, "*.png")) Texture(f.Replace('\\', '/'), f.Contains("Hall_") || f.Contains("Than_") ? Use.Hall : Use.Sky);
            foreach (string f in Directory.GetFiles(DecorDir, "*.png")) Texture(f.Replace('\\', '/'), Use.Decor);
            PropAtlas.ImportAll();

            var bank = AssetDatabase.LoadAssetAtPath<SpriteBankSO>(BankPath);
            if (bank == null) { bank = ScriptableObject.CreateInstance<SpriteBankSO>(); AssetDatabase.CreateAsset(bank, BankPath); }
            bank.sprites = Clips(ClipDir);
            bank.effects = Clips(PixelfxImporter.ClipDir);
            bank.sprite = Mat("Sprite", "SON/Sprite", null, false);
            bank.sprite.SetFloat("_Lit", 1f);
            bank.additive = Mat("SpriteAdditive", "SON/Sprite", null, true);
            // hiệu ứng tự sáng nhưng vẫn đứng đúng trên mặt đất lượn
            Material fx = SON.EditorTools.Combat.CombatContentBuilder.EnsureSpriteMaterial();
            if (fx.shader.name != "SON/Sprite") { fx.shader = Shader.Find("SON/Sprite"); fx.SetFloat("_Src", 5f); fx.SetFloat("_Dst", 10f); fx.SetFloat("_Lit", 0f); EditorUtility.SetDirty(fx); }
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return $"Sprite: nạp mới {done}/{total} sheet, kho có {bank.sprites.Length} clip hình và {bank.effects.Length} hiệu ứng";
        }

        static VfxClipSO[] Clips(string dir) => Directory.GetFiles(dir, "*.asset").OrderBy(p => p, StringComparer.Ordinal)
            .Select(p => AssetDatabase.LoadAssetAtPath<VfxClipSO>(p.Replace('\\', '/'))).Where(c => c != null).ToArray();

        public static VfxClipSO Clip(string name)
        {
            var c = AssetDatabase.LoadAssetAtPath<VfxClipSO>($"{ClipDir}/{name}.asset");
            if (c == null) throw new InvalidOperationException($"Thiếu clip '{name}'");
            return c;
        }

        /// <summary>Cách dùng ảnh môi trường: chất liệu lặp, dữ liệu nhiễu, trời (lặp ngang), nội thất (lặp hai chiều), cây cỏ.</summary>
        enum Use { Tile, Data, Sky, Hall, Decor }

        static void Texture(string path, Use use)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureWrapMode u = use == Use.Decor ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, v = use == Use.Decor || use == Use.Sky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            // BC7: tranh độ phân giải cao, giữ được mép mịn mà nhẹ bộ nhớ bằng một phần tư
            TextureImporterCompression c = use == Use.Data ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            bool mips = use == Use.Tile || use == Use.Decor, color = use != Use.Data, alpha = use != Use.Tile && use != Use.Data;
            if (ti.textureType == TextureImporterType.Default && ti.filterMode == FilterMode.Bilinear && ti.mipmapEnabled == mips && ti.npotScale == TextureImporterNPOTScale.None
                && ti.textureCompression == c && ti.wrapModeU == u && ti.wrapModeV == v && ti.sRGBTexture == color && ti.alphaIsTransparency == alpha && ti.maxTextureSize == 4096) return;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = mips;
            ti.textureCompression = c;
            ti.sRGBTexture = color;
            ti.alphaIsTransparency = alpha;
            ti.wrapModeU = u;
            ti.wrapModeV = v;
            ti.maxTextureSize = 4096;
            ti.SaveAndReimport();
        }

        /// <summary>Vật liệu môi trường (đất, cây, nước, sương): nạp hoặc tạo rồi đặt tham số.</summary>
        public static Material Make(string name, string shader, Action<Material> set)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader s = Shader.Find(shader);
            if (s == null) throw new InvalidOperationException($"Thiếu shader {shader}");
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s;
            set(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Texture2D Tex(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t == null) throw new InvalidOperationException($"Thiếu ảnh {path}");
            return t;
        }

        public static Material Mat(string name, string shader, Texture2D tex, bool additive)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader s = Shader.Find(shader);
            if (s == null) throw new InvalidOperationException($"Thiếu shader {shader}");
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s;
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_Dst", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            EditorUtility.SetDirty(m);
            return m;
        }

        public static readonly string[] Layers = { "sky", "far", "mid", "near" };
        public static Texture2D BackdropTex(string theme, string layer)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BackdropDir}/{theme}_{layer}.png");
            if (t == null) throw new InvalidOperationException($"Thiếu nền {theme}_{layer}");
            return t;
        }

        public static Material BackdropMat(string theme, string layer) => Mat($"Backdrop_{theme}_{layer}", "SON/World", BackdropTex(theme, layer), false);
    }
}
