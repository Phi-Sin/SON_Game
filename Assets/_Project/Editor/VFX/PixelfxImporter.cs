using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SON.EditorTools.World;
using SON.VFX;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SON.EditorTools.VFX
{
    /// <summary>
    /// Nạp sprite sheet xuất từ pixelfx (Tools/pixelfx/export.mjs → Art/VFX/Generated): pixel-perfect 16 PPU, lọc Point,
    /// không nén, cắt khung theo JSON, pivot theo <c>meta.pixelfx.pivot</c>; tạo / cập nhật một <see cref="VfxClipSO"/> mỗi
    /// hiệu ứng ở Data/VFX/Clips và <see cref="PixelDigitsSO"/> cho số sát thương. Chạy lại an toàn: giữ nguyên ID sprite.
    /// </summary>
    public static class PixelfxImporter
    {
        public const string SheetDir = "Assets/_Project/Art/VFX/Generated";
        public const string ClipDir = "Assets/_Project/Data/VFX/Clips";
        public const string DigitsPath = "Assets/_Project/Data/VFX/PixelDigits.asset";
        public const float PixelsPerUnit = 16f;

        [Serializable] class Sheet { public Frame[] frames; public Meta meta; }
        [Serializable] class Frame { public string filename; public Box frame; }
        [Serializable] class Box { public int x, y, w, h; }
        [Serializable] class Meta { public string image; public Size size; public Pfx pixelfx; }
        [Serializable] class Size { public int w, h; }
        [Serializable] class Pfx { public string id; public float fps; public bool loop; public float ppu; public float[] pivot; public bool font; public string chars; public float[] hands; }

        [MenuItem("SON/VFX/Import Pixelfx Sheets")]
        public static void ImportAllMenu()
        {
            int n = ImportAll();
            Debug.Log($"[SON] Đã nạp {n} sprite sheet pixelfx vào {ClipDir}");
        }

        /// <summary>Nạp mọi sheet. Trả về số sheet đã nạp.</summary>
        public static int ImportAll()
        {
            WorldManifestImporter.EnsureFolder(ClipDir);
            int count = 0;
            foreach (string json in Directory.GetFiles(SheetDir, "*.json").OrderBy(p => p, StringComparer.Ordinal))
            {
                Import(json.Replace('\\', '/'), SheetDir, ClipDir);
                count++;
            }
            AssetDatabase.SaveAssets();
            return count;
        }

        public static VfxClipSO LoadClip(string name) => AssetDatabase.LoadAssetAtPath<VfxClipSO>($"{ClipDir}/{name}.asset");

        /// <summary>Nạp một sheet ở folder khác; bỏ qua nếu ảnh và JSON chưa đổi từ lần nạp trước (dấu vân tay lưu ở userData của ảnh).</summary>
        public static bool ImportIfChanged(string jsonPath, string sheetDir, string clipDir)
        {
            string name = Path.GetFileNameWithoutExtension(jsonPath), png = $"{sheetDir}/{name}.png";
            string print = Hash128.Compute(File.ReadAllText(jsonPath) + Convert.ToBase64String(File.ReadAllBytes(png))).ToString();
            var ti = AssetImporter.GetAtPath(png);
            if (ti != null && ti.userData == print && AssetDatabase.LoadAssetAtPath<VfxClipSO>($"{clipDir}/{name}.asset") != null) return false;
            Import(jsonPath, sheetDir, clipDir);
            ti = AssetImporter.GetAtPath(png);
            ti.userData = print;
            ti.SaveAndReimport();
            return true;
        }

        static void Import(string jsonPath, string sheetDir, string clipDir)
        {
            var sheet = JsonUtility.FromJson<Sheet>(File.ReadAllText(jsonPath));
            string name = Path.GetFileNameWithoutExtension(jsonPath);
            string pngPath = $"{sheetDir}/{sheet.meta.image}";
            if (!File.Exists(pngPath)) throw new FileNotFoundException("Thiếu ảnh của sheet", pngPath);

            ConfigureTexture(pngPath, sheet.meta.pixelfx.ppu > 0f ? sheet.meta.pixelfx.ppu : PixelsPerUnit);
            SliceFrames(pngPath, name, sheet);
            Sprite[] sprites = LoadFrames(pngPath, name, sheet.frames.Length);

            if (sheet.meta.pixelfx.font) SaveDigits(sprites, sheet.meta.pixelfx.chars);
            else SaveClip(name, sprites, sheet.meta.pixelfx, clipDir);
        }

        /// <summary>16 px/u: pixel to, lọc Point. Dày hơn: lọc mượt, shader SON/Sprite giữ mép sắc.</summary>
        static void ConfigureTexture(string pngPath, float ppu)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            FilterMode filter = ppu > PixelsPerUnit ? FilterMode.Bilinear : FilterMode.Point;
            bool dirty = ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Multiple
                || !Mathf.Approximately(ti.spritePixelsPerUnit, ppu) || ti.filterMode != filter
                || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.mipmapEnabled || ti.maxTextureSize < 4096;
            if (!dirty) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = ppu;
            ti.filterMode = filter;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 4096;
            ti.isReadable = false;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // khung đầy đủ, không cắt viền trong suốt
            settings.spriteGenerateFallbackPhysicsOutline = false;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
        }

        static void SliceFrames(string pngPath, string name, Sheet sheet)
        {
            var importer = AssetImporter.GetAtPath(pngPath);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dp == null) throw new InvalidOperationException($"{pngPath}: importer không hỗ trợ sửa sprite");
            dp.InitSpriteEditorDataProvider();

            // bắt buộc: kiểm tra quyền trước khi tạo / sửa khung
            var edit = dp.GetDataProvider<ISpriteFrameEditCapability>();
            if (edit == null) throw new InvalidOperationException($"{pngPath}: không có ISpriteFrameEditCapability, dừng.");
            var cap = edit.GetEditCapability();
            foreach (EEditCapability need in new[] { EEditCapability.CreateAndDeleteSprite, EEditCapability.EditSpriteRect, EEditCapability.EditPivot, EEditCapability.EditSpriteName })
                if (!cap.HasCapability(need)) throw new InvalidOperationException($"{pngPath}: importer không cho {need}, dừng.");

            var existing = dp.GetSpriteRects().ToDictionary(r => r.name, r => r);
            int texH = sheet.meta.size.h;
            float[] pv = sheet.meta.pixelfx.pivot;
            var rects = new List<SpriteRect>(sheet.frames.Length);
            for (int i = 0; i < sheet.frames.Length; i++)
            {
                Box f = sheet.frames[i].frame;
                string spriteName = FrameName(name, i);
                if (!existing.TryGetValue(spriteName, out SpriteRect r))
                    r = new SpriteRect { name = spriteName, spriteID = GUID.Generate() };
                // JSON: gốc trên-trái, y xuống; Unity: gốc dưới-trái
                r.rect = new Rect(f.x, texH - f.y - f.h, f.w, f.h);
                r.alignment = SpriteAlignment.Custom;
                r.pivot = pv != null && pv.Length == 2 ? new Vector2(pv[0] / f.w, 1f - pv[1] / f.h) : new Vector2(0.5f, 0.5f);
                r.border = Vector4.zero;
                rects.Add(r);
            }
            dp.SetSpriteRects(rects.ToArray());

            var ids = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            ids?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            dp.Apply();
            importer.SaveAndReimport();
        }

        static string FrameName(string name, int i) => $"{name}_{i:000}";

        static Sprite[] LoadFrames(string pngPath, string name, int count)
        {
            var byName = AssetDatabase.LoadAllAssetsAtPath(pngPath).OfType<Sprite>().ToDictionary(s => s.name, s => s);
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
                if (!byName.TryGetValue(FrameName(name, i), out frames[i]))
                    throw new InvalidOperationException($"{pngPath}: thiếu sprite {FrameName(name, i)} sau khi cắt");
            return frames;
        }

        static void SaveClip(string name, Sprite[] frames, Pfx meta, string clipDir)
        {
            string path = $"{clipDir}/{name}.asset";
            var clip = AssetDatabase.LoadAssetAtPath<VfxClipSO>(path);
            if (clip == null)
            {
                clip = ScriptableObject.CreateInstance<VfxClipSO>();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frames = frames;
            clip.fps = meta.fps > 0f ? meta.fps : 30f;
            clip.loop = meta.loop;
            clip.source = meta.id;
            // toạ độ tay trong sheet tính theo pixel gốc (16 px = 1 u)
            clip.hands = meta.hands == null ? null : (float[])meta.hands.Clone();
            if (clip.hands != null) for (int i = 0; i < clip.hands.Length; i++) if (i % 3 != 2) clip.hands[i] /= PixelsPerUnit;
            EditorUtility.SetDirty(clip);
        }

        static void SaveDigits(Sprite[] glyphs, string chars)
        {
            if (chars != PixelDigitsSO.Chars) throw new InvalidOperationException($"Bộ chữ số '{chars}' khác thứ tự '{PixelDigitsSO.Chars}'");
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(DigitsPath).Replace('\\', '/'));
            var d = AssetDatabase.LoadAssetAtPath<PixelDigitsSO>(DigitsPath);
            if (d == null)
            {
                d = ScriptableObject.CreateInstance<PixelDigitsSO>();
                AssetDatabase.CreateAsset(d, DigitsPath);
            }
            d.glyphs = glyphs;
            d.gap = 0; // mỗi chữ đã có viền 1 px
            EditorUtility.SetDirty(d);
        }
    }
}
