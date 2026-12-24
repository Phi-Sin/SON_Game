using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>Atlas công trình và vật thể của một chủ đề (Tools/son-art/build-props.mjs): cắt sprite theo file json và tra cứu theo tên.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // bộ nhớ đệm của một lần dựng
    public class PropAtlas
    {
        public const string Dir = "Assets/_Project/Art/Props";
        public const float Ppu = 32f;

        [Serializable] public class LampInfo { public float x, y, r, cr, cg, cb; public Color Color => new Color(cr, cg, cb); }
        [Serializable] public class Item
        {
            public string n = "", k = "", act = "";
            public int x, y, w, h, ox, oy;
            public float vx, vy;
            public LampInfo[] lamps = Array.Empty<LampInfo>();
            public float Left => ox / Ppu;
            public float Right => (w - ox) / Ppu;
            public float Up => (h - oy) / Ppu;
            public float Down => oy / Ppu;
        }
        [Serializable] class FileData { public int w = 1, h = 1; public Item[] items = Array.Empty<Item>(); }

        readonly Dictionary<string, Item> _items = new Dictionary<string, Item>();
        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        public IEnumerable<Item> Items => _items.Values;

        static string Json(string theme) => $"{Dir}/Props_{theme}.json";

        public static PropAtlas Load(string theme)
        {
            var a = new PropAtlas();
            foreach (Item i in JsonUtility.FromJson<FileData>(File.ReadAllText(Json(theme))).items) a._items[i.n] = i;
            foreach (Sprite s in AssetDatabase.LoadAllAssetsAtPath($"{Dir}/Props_{theme}.png").OfType<Sprite>()) a._sprites[s.name] = s;
            foreach (string n in a._items.Keys) if (!a._sprites.ContainsKey(n)) throw new InvalidOperationException($"Props_{theme}: thiếu sprite {n}, chạy lại Import Sprites");
            return a;
        }

        public bool Has(string n) => _items.ContainsKey(n);
        public Item Get(string n) => _items.TryGetValue(n, out Item i) ? i : throw new InvalidOperationException($"Thiếu vật thể '{n}'");
        public Sprite Sprite(string n) => _sprites[n];
        public Sprite[] Run(string prefix, int count) => Enumerable.Range(0, count).Select(i => _sprites[$"{prefix}_{i}"]).ToArray();

        public static void ImportAll()
        {
            foreach (string f in Directory.GetFiles(Dir, "*.json")) Import(f.Replace('\\', '/'));
        }

        static void Import(string json)
        {
            string png = Path.ChangeExtension(json, ".png");
            var ti = (TextureImporter)AssetImporter.GetAtPath(png);
            string key = "props:" + Hash128.Compute(File.ReadAllText(json));
            if (ti.userData == key && ti.textureType == TextureImporterType.Sprite) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = Ppu;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.mipmapEnabled = true; // công trình to đứng xa thu nhỏ lại vẫn mịn
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 4096;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteGenerateFallbackPhysicsOutline = false;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();

            FileData data = JsonUtility.FromJson<FileData>(File.ReadAllText(json));
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r);
            var rects = new List<SpriteRect>();
            foreach (Item i in data.items)
            {
                if (!old.TryGetValue(i.n, out SpriteRect r)) r = new SpriteRect { name = i.n, spriteID = GUID.Generate() };
                r.rect = new Rect(i.x, data.h - i.y - i.h, i.w, i.h);
                r.alignment = SpriteAlignment.Custom;
                r.pivot = new Vector2(i.ox / (float)i.w, i.oy / (float)i.h);
                rects.Add(r);
            }
            dp.SetSpriteRects(rects.ToArray());
            dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            dp.Apply();
            ti.userData = key;
            ti.SaveAndReimport();
        }
    }
}
