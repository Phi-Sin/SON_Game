using System.IO;
using SON.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SON.EditorTools.World
{
    /// <summary>
    /// P1-14 (spec §9.4): đọc <c>manifest.json</c> v2 → prefab cảnh nền 2.5D.
    /// - Các lớp sky → clouds → far → mid → valley → midwall → nearwall đặt đúng trục Z theo bảng §8.2.
    /// - Ảnh mỗi lớp được phóng (z + D) / D để khi camera đứng ở gốc prefab thì khớp khung 960×540 như bản web.
    /// - <c>animations[]</c> → quad + <see cref="SpriteAnimator"/>; <c>lights[]</c> → Point Light + quầng sáng (<see cref="GlowLight"/>);
    ///   <c>rays</c> → quad tia nắng; <c>emitters[]</c> → ParticleSystem theo loại (embers, sparkle, spray, birds, motes, petals).
    /// Chạy lại bao nhiêu lần cũng được: vật liệu và prefab được ghi đè.
    /// </summary>
    public static class WorldManifestImporter
    {
        public const string DefaultDepthTable = "Assets/_Project/Data/World/ParallaxDepthTable_Default.asset";

        const int QueueBase = 3000; // Transparent
        const int QueuePerLayer = 20;

        public class Options
        {
            [Tooltip("Nhân vật giữ chỗ trong tranh (hero) — trong game đã có SON thật nên mặc định bỏ.")]
            public bool includeHero;
            /// <summary>Phần dư của các lớp xa để không lộ mép khi camera đi xa điểm tham chiếu hoặc zoom lùi.</summary>
            public float overscanX = 3f;
            public float overscanY = 1.6f;
            public ParallaxDepthTableSO depthTable;
        }

        enum Blend { Alpha, Additive }

        public const string PrefabDir = "Assets/_Project/Prefabs/World";

        [MenuItem("SON/World/Import World Manifest...")]
        static void ImportPicked()
        {
            string abs = EditorUtility.OpenFilePanel("Chọn manifest.json (v2) nằm trong Assets", Application.dataPath, "json");
            if (string.IsNullOrEmpty(abs)) return;
            string root = Path.GetFullPath(Application.dataPath + "/..").Replace('\\', '/') + "/";
            abs = Path.GetFullPath(abs).Replace('\\', '/');
            if (!abs.StartsWith(root + "Assets/"))
            {
                EditorUtility.DisplayDialog("SON", "manifest.json và ảnh các lớp phải nằm trong thư mục Assets của project.", "OK");
                return;
            }
            ImportToPrefabDir(abs.Substring(root.Length));
        }

        static void ImportToPrefabDir(string manifestPath)
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(manifestPath));
            string prefabPath = $"{PrefabDir}/{folder}.prefab";
            var prefab = Import(manifestPath, prefabPath, new Options());
            EditorGUIUtility.PingObject(prefab);
            Debug.Log($"[SON] Đã dựng {prefabPath} từ {manifestPath}");
        }

        [MenuItem("Assets/SON/Import World Manifest", true)]
        static bool CanImportSelected() =>
            Selection.activeObject is TextAsset && AssetDatabase.GetAssetPath(Selection.activeObject).EndsWith("manifest.json");

        [MenuItem("Assets/SON/Import World Manifest")]
        static void ImportSelected() => ImportToPrefabDir(AssetDatabase.GetAssetPath(Selection.activeObject));

        public static GameObject Import(string manifestPath, string prefabPath, Options options)
        {
            options ??= new Options();
            var table = options.depthTable != null
                ? options.depthTable
                : AssetDatabase.LoadAssetAtPath<ParallaxDepthTableSO>(DefaultDepthTable);
            if (table == null) throw new FileNotFoundException("Thiếu bảng Z parallax", DefaultDepthTable);

            var manifest = WorldManifest.Parse(File.ReadAllText(manifestPath));
            string dir = Path.GetDirectoryName(manifestPath).Replace('\\', '/');
            var ctx = new Context(manifest, table, dir, options);

            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                for (int i = 0; i < manifest.layers.Length; i++) BuildLayer(ctx, root.transform, i);
                var adapter = root.AddComponent<Parallax3DAdapter>();
                adapter.DepthTable = table;

                EnsureFolder(Path.GetDirectoryName(prefabPath).Replace('\\', '/'));
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ dựng lớp

        sealed class Context
        {
            public readonly WorldManifest M;
            public readonly ParallaxDepthTableSO Table;
            public readonly string Dir;
            public readonly string MatDir;
            public readonly Options O;
            public readonly float D;
            public readonly Mesh Quad;
            public Texture2D Glow, Rays, Dot, Bird;

            public Context(WorldManifest m, ParallaxDepthTableSO table, string dir, Options o)
            {
                M = m;
                Table = table;
                Dir = dir;
                O = o;
                D = table.referenceCameraDistance;
                MatDir = dir + "/Materials";
                EnsureFolder(MatDir);
                EnsureFolder(dir + "/Generated");
                Quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                Glow = GeneratedTextures.Glow(dir + "/Generated/glow.png");
                Rays = GeneratedTextures.Rays(dir + "/Generated/rays.png");
                Dot = GeneratedTextures.Dot(dir + "/Generated/dot.png");
                Bird = GeneratedTextures.Bird(dir + "/Generated/bird.png");
            }

            public float Ppu => M.pixelsPerUnit > 0 ? M.pixelsPerUnit : 16;
        }

        static void BuildLayer(Context c, Transform root, int index)
        {
            var layer = c.M.layers[index];
            if (!WorldManifest.TryMapGroup(layer.name, out var group))
            {
                Debug.LogWarning($"[SON] Lớp '{layer.name}' không có trong bảng §8.2, bỏ qua.");
                return;
            }
            c.Table.TryGet(group, out var entry);
            float z = entry.z;
            float k = WorldManifest.DepthScale(z, c.D);

            var go = new GameObject($"L{index}_{layer.name}");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            var pl = go.AddComponent<ParallaxLayer>();
            pl.group = group;

            float width = c.M.Width / c.Ppu * k;
            float height = c.M.Height / c.Ppu * k;
            bool drifting = layer.drift > 0f;
            bool farLayer = group <= ParallaxGroup.Valley;
            float ox = farLayer ? Mathf.Max(1f, c.O.overscanX) : 1f;
            float oy = farLayer ? Mathf.Max(1f, c.O.overscanY) : 1f;
            if (drifting)
            {
                // Ảnh lặp kiểu soi gương (chu kỳ 2 ảnh) để mép trái/phải không tạo vết cắt khi ảnh gốc không liền mạch;
                // 5 ảnh để trôi trọn một chu kỳ mà vẫn phủ kín khung.
                ox = Mathf.Max(5f, 2f * Mathf.Ceil((ox - 1f) * 0.5f) + 1f);
                pl.driftSpeed = -width / layer.drift; // web: trôi sang trái hết một ảnh trong `drift` giây
                pl.driftWrap = width * 2f;
            }

            TextureWrapMode wrapU = group == ParallaxGroup.Sky || !farLayer ? TextureWrapMode.Clamp : TextureWrapMode.Mirror;
            var tex = ConfigureTexture($"{c.Dir}/{layer.src}", wrapU, TextureWrapMode.Clamp, FilterMode.Point);

            int sub = 0;
            var mat = Mat(c, $"M_{layer.name}", tex, Blend.Alpha, Queue(index, sub),
                new Vector2(ox, oy), new Vector2((1f - ox) * 0.5f, (1f - oy) * 0.5f));
            Quad(c, go.transform, "Image", Vector2.zero, new Vector2(width * ox, height * oy), sub++, mat);

            foreach (var a in c.M.animations)
            {
                if (a.after != layer.name) continue;
                if (a.name == "hero" && !c.O.includeHero) continue;
                BuildAnimation(c, go.transform, a, z, Queue(index, sub), sub++);
            }
            foreach (var l in c.M.lights)
            {
                if (l.after != layer.name) continue;
                if (l.name == "hero" && !c.O.includeHero) continue;
                BuildLight(c, go.transform, l, z, Queue(index, sub), sub++);
            }
            if (c.M.rays != null && c.M.rays.after == layer.name)
                BuildRays(c, go.transform, c.M.rays, z, Queue(index, sub), sub++);
            int e = 0;
            foreach (var em in c.M.emitters)
            {
                if (em.after != layer.name) continue;
                BuildEmitter(c, go.transform, em, z, Queue(index, sub), sub++, e++);
            }
        }

        static int Queue(int layer, int sub) => QueueBase + layer * QueuePerLayer + Mathf.Min(sub, QueuePerLayer - 1);

        static void BuildAnimation(Context c, Transform parent, WorldManifest.Animation a, float z, int queue, int sub)
        {
            var tex = ConfigureTexture($"{c.Dir}/{a.src}", TextureWrapMode.Clamp, TextureWrapMode.Clamp, FilterMode.Point);
            int frames = Mathf.Max(1, a.frames);
            var mat = Mat(c, $"M_anim_{a.name}", tex, Blend.Alpha, queue, new Vector2(1f / frames, 1f), Vector2.zero);
            float k = WorldManifest.DepthScale(z, c.D);
            Vector2 center = c.M.PixelToLocal(a.x + a.w * 0.5f, a.y + a.h * 0.5f, z, c.D);
            var go = Quad(c, parent, $"Anim_{a.name}", center, new Vector2(a.w, a.h) / c.Ppu * k, sub, mat);
            var anim = go.AddComponent<SpriteAnimator>();
            anim.frames = frames;
            anim.fps = a.fps;
        }

        static void BuildLight(Context c, Transform parent, WorldManifest.Light l, float z, int queue, int sub)
        {
            float k = WorldManifest.DepthScale(z, c.D);
            Vector2 center = c.M.PixelToLocal(l.x, l.y, z, c.D);
            float diameter = l.size * c.M.Width / c.Ppu * k;
            Color color = WorldManifest.ParseColor(l.color);

            var go = new GameObject($"Light_{l.name}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(center.x, center.y, -0.02f * sub);

            var mat = Mat(c, "M_glow", c.Glow, Blend.Additive, queue, Vector2.one, Vector2.zero, $"M_glow_q{queue}");
            float aspect = l.name == "sun" ? 1.7f : 1f; // bản web: quầng mặt trời dẹt
            var glow = Quad(c, go.transform, "Glow", Vector2.zero, new Vector2(diameter * aspect, diameter), 0, mat);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = diameter * 0.5f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;

            var g = go.AddComponent<GlowLight>();
            g.mode = GlowLight.ParseMode(l.anim);
            g.period = g.mode == GlowLight.Mode.Flicker ? 2.6f : l.name == "sun" ? 9f : 6f;
            g.timeOffset = sub * 1.3f;
            g.color = color;
            g.alpha = l.alpha;
            g.pointLight = light;
            g.glow = glow.GetComponent<MeshRenderer>();
            g.lightIntensity = 2f * l.alpha;
        }

        static void BuildRays(Context c, Transform parent, WorldManifest.Rays r, float z, int queue, int sub)
        {
            // Bản web: 5 tia toả xuống từ mặt trời, dài 70% chiều cao tranh, quay quanh đỉnh tia
            float k = WorldManifest.DepthScale(z, c.D);
            float len = c.M.Height * 0.7f;
            Vector2 top = c.M.PixelToLocal(r.x, r.y, z, c.D);
            var size = new Vector2(len * 2f, len) / c.Ppu * k;
            var mat = Mat(c, "M_rays", c.Rays, Blend.Additive, queue, Vector2.one, Vector2.zero);
            var go = Quad(c, parent, "Rays", top + new Vector2(0f, -size.y * 0.5f), size, sub, mat);
            var g = go.AddComponent<GlowLight>();
            g.mode = GlowLight.Mode.Pulse;
            g.period = 12f;
            g.color = new Color(1f, 0.89f, 0.67f);
            g.alpha = 1f;
            g.glow = go.GetComponent<MeshRenderer>();
        }

        static void BuildEmitter(Context c, Transform parent, WorldManifest.Emitter e, float z, int queue, int sub, int n)
        {
            float k = WorldManifest.DepthScale(z, c.D);
            float px = k / c.Ppu; // 1 pixel tranh ở tầng này (u)
            Vector2 center = c.M.PixelToLocal(e.x + e.w * 0.5f, e.y + e.h * 0.5f, z, c.D);
            var go = new GameObject($"Emit_{e.kind}_{n}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(center.x, center.y, -0.02f * sub);
            var tex = e.kind == "birds" ? c.Bird : c.Dot;
            var mat = Mat(c, $"M_fx_{e.kind}", tex, Blend.Alpha, queue, Vector2.one, Vector2.zero, $"M_fx_{e.kind}_q{queue}",
                "Universal Render Pipeline/Particles/Unlit");
            ParticlePresets.Build(go, e, px, mat);
        }

        static GameObject Quad(Context c, Transform parent, string name, Vector2 center, Vector2 size, int sub, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(center.x, center.y, -0.02f * sub);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = c.Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        // ------------------------------------------------------------------ tài sản

        internal static Texture2D ConfigureTexture(string path, TextureWrapMode u, TextureWrapMode v, FilterMode filter)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) throw new FileNotFoundException("Thiếu ảnh trong manifest", path);
            bool dirty = imp.textureType != TextureImporterType.Default || imp.filterMode != filter || imp.mipmapEnabled
                || imp.textureCompression != TextureImporterCompression.Uncompressed || !imp.alphaIsTransparency
                || imp.npotScale != TextureImporterNPOTScale.None || imp.wrapModeU != u || imp.wrapModeV != v
                || imp.maxTextureSize < 4096;
            if (dirty)
            {
                imp.textureType = TextureImporterType.Default;
                imp.filterMode = filter;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.alphaIsTransparency = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.wrapModeU = u;
                imp.wrapModeV = v;
                imp.maxTextureSize = 4096;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(Context c, string baseName, Texture tex, Blend blend, int queue, Vector2 tiling, Vector2 offset,
            string fileName = null, string shaderName = "Universal Render Pipeline/Unlit")
        {
            string path = $"{c.MatDir}/{fileName ?? baseName}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new FileNotFoundException("Thiếu shader", shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;

            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTextureOffset("_BaseMap", offset);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", blend == Blend.Additive ? 2f : 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", blend == Blend.Additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", blend == Blend.Additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = queue;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
