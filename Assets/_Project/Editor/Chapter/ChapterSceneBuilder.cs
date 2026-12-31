using System.Collections.Generic;
using System.IO;
using System.Linq;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Player;
using SON.Traversal;
using SON.VFX;
using SON.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Dựng scene từng khu của mọi chương (bảng <see cref="Realms"/>) từ <c>Data/Levels/ch&lt;n&gt;/*.json</c> (vẽ bằng Tools/son-levels). Mỗi lần chạy dựng lại từ đầu,
    /// nên muốn sửa bản đồ thì sửa file nguồn rồi chạy lại, không sửa tay trong scene.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // chỉ dùng trong một lần dựng
    public static partial class ChapterSceneBuilder
    {
        public static string LevelPath(string area) => $"Assets/_Project/Data/Levels/ch{Realms.Of(area).Chapter}/{area}.json";
        public static string SceneDir(string area) => "Assets/_Project/Scenes/Chapter" + Realms.Of(area).Chapter;
        public static string ScenePath(string area) => $"{SceneDir(area)}/{Realms.SceneOf(area)}.unity";
        public static readonly string[] Areas = Realms.All.SelectMany(r => r.Areas).ToArray();
        const float T = LevelFile.Tile;

        [MenuItem("SON/Chapter 1/4. Build All Areas")]
        public static void BuildAreas()
        {
            foreach (string a in Areas) Debug.Log("[SON] " + BuildArea(a));
        }

        [MenuItem("SON/Chapter 2/Build Areas (Mộc)")] static void BuildMoc() => BuildRealm(Realms.Moc);
        [MenuItem("SON/Chapter 3/Build Areas (Thổ)")] static void BuildTho() => BuildRealm(Realms.Tho);
        [MenuItem("SON/Chapter 4/Build Areas (Thủy)")] static void BuildThuy() => BuildRealm(Realms.Thuy);
        [MenuItem("SON/Chapter 5/Build Areas (Hỏa)")] static void BuildHoa() => BuildRealm(Realms.Hoa);
        [MenuItem("SON/Chapter 6/Build Areas (Tâm Địa Cầu)")] static void BuildLoi() => BuildRealm(Realms.Loi);
        public static void BuildRealm(Realm r) { foreach (string a in r.Areas) Debug.Log("[SON] " + BuildArea(a)); }

        [MenuItem("SON/Chapter 1/Build All (1-4)")]
        public static void BuildAll()
        {
            Debug.Log("[SON] " + SpriteSheets.Import());
            ChapterContentBuilder.Build(false);
            ChapterCoreBuilder.Build();
            BuildAreas();
            EditorSceneManager.OpenScene(GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
        }

        // ---------- ngữ cảnh của khu đang dựng ----------
        static LevelFile s_l;
        static Transform s_root, s_props, s_actors, s_hazards, s_barren, s_alive;
        static PropAtlas s_atlas;
        static PropScatter s_scatter;
        static readonly List<AreaFieldBaker.Lamp> s_lamps = new List<AreaFieldBaker.Lamp>();
        static readonly List<Area.Entry> s_entries = new List<Area.Entry>();
        static ChapterContentSO s_content;
        static Realm s_realm;
        static AreaArtBuilder.Style s_style;

        static float Hash(float x, float y, int s) => Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f + s * 37.719f) * 43758.547f, 1f);

        static Transform Node(string n, Transform p)
        {
            var g = new GameObject(n);
            g.transform.SetParent(p, false);
            return g.transform;
        }

        static GameObject Obj(string n, Transform p, float x, float y, float z = 0f)
        {
            var g = new GameObject(n);
            g.transform.SetParent(p, false);
            g.transform.position = new Vector3(x, y, z);
            return g;
        }

        static SpriteActor Actor(Transform p, string name, string clip, float x, float y, float z, int order, bool additive = false, float phase = 0f)
        {
            VfxClipSO c = SpriteSheets.Clip(clip);
            SpriteRenderer r = ChapterContentBuilder.Sprite(p, name, c.frames[0], Vector3.zero, order, additive);
            r.transform.position = new Vector3(x, y, z);
            var a = r.gameObject.AddComponent<SpriteActor>();
            a.Configure(c, phase);
            return a;
        }

        static SpriteRenderer Still(Transform p, string name, string clip, float x, float y, float z, int order, bool additive = false)
        {
            VfxClipSO c = SpriteSheets.Clip(clip);
            if (c.frames.Length > 1 && !additive) return Actor(p, name, clip, x, y, z, order, false, Hash(x, y, 3) * c.Duration).Renderer;
            SpriteRenderer r = ChapterContentBuilder.Sprite(p, name, c.frames[0], Vector3.zero, order, additive);
            r.transform.position = new Vector3(x, y, z);
            return r;
        }

        static SpriteRenderer Glow(Transform p, float x, float y, float size, Color c, float flicker = 0.12f, int order = SortOrder.Glow)
        {
            SpriteRenderer r = Still(p, "Glow", "fx_glow", x, y, 0.5f, order, true);
            r.transform.localScale = Vector3.one * (size / 8f);
            r.color = c;
            if (flicker > 0f) r.gameObject.AddComponent<Flicker>().Configure(flicker, 2.6f + Hash(x, y, 7));
            return r;
        }

        static void Light(float x, float y, float radius, Color c, float power) => s_lamps.Add(new AreaFieldBaker.Lamp { position = new Vector2(x, y), radius = radius, color = c * power });

        static BoxCollider Box(GameObject g, Vector2 size, Vector2 center, int layer)
        {
            g.layer = layer;
            var b = g.AddComponent<BoxCollider>();
            b.size = new Vector3(size.x, size.y, 4f);
            b.center = new Vector3(center.x, center.y, 0f);
            return b;
        }

        static readonly Color Warm = new Color(1f, 0.66f, 0.34f), Blue = new Color(0.55f, 0.75f, 1f), Rose = new Color(1f, 0.55f, 0.72f), Green = new Color(0.5f, 1f, 0.45f), Fire = new Color(1f, 0.45f, 0.16f);

        public static string BuildArea(string name)
        {
            string json = LevelPath(name), path = ScenePath(name);
            s_realm = Realms.Of(name);
            s_style = AreaArtBuilder.StyleOf(JsonUtility.FromJson<LevelFile>(AssetDatabase.LoadAssetAtPath<TextAsset>(json).text).theme);
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(json);
            s_l = JsonUtility.FromJson<LevelFile>(asset.text);
            s_content = AssetDatabase.LoadAssetAtPath<ChapterContentSO>(ChapterContentBuilder.ContentPath);
            WorldManifestImporter.EnsureFolder(SceneDir(name));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            s_lamps.Clear();
            s_entries.Clear();
            var rootGo = new GameObject("Area_" + name);
            s_root = rootGo.transform;
            var area = rootGo.AddComponent<Area>();
            Transform terrain = Node("Terrain", s_root);
            s_props = Node("Props", s_root);
            s_hazards = Node("Hazards", s_root);
            s_actors = Node("Actors", s_root);
            s_barren = Node("Barren_Only", s_root);
            s_alive = Node("Restored_Only", s_root);

            Transform rooms = Node("Rooms", s_root);
            foreach (LevelRoom r in s_l.rooms) Node("Room_" + r.name, rooms).gameObject.AddComponent<CameraRoom>().SetBounds(new Rect(r.x, r.y, r.w, r.h));
            s_atlas = PropAtlas.Load(s_l.theme);
            s_scatter = new PropScatter(s_l, s_atlas, s_props, s_barren, s_alive, Light, (p, x, y, size, c) => Glow(p, x, y, size, c, 0f));
            foreach (LevelEnt e in s_l.ents) if (e.t == "boss") s_scatter.Arena = new Rect(e.x0, e.y, e.x1 - e.x0, 40f);
            foreach (LevelEnt e in s_l.ents) Ent(e);
            s_scatter.Scatter();
            PropEffects();
            HazardTiles();
            Arches();
            int boxes = Colliders(terrain);
            AreaArtBuilder.Style style = AreaArtBuilder.StyleOf(s_l.theme);
            var (field, light) = AreaFieldBaker.Bake(s_l, s_lamps);
            var off = new List<GameObject> { s_barren.gameObject };
            var on = new List<GameObject> { s_alive.gameObject };
            Backdrops(style, off, on);
            var swaps = new List<AreaLook.Swap>();
            AreaStage stage = AreaArtBuilder.Stage(s_l, s_root, field, light, style);
            Motes(s_l.theme);
            AreaArtBuilder.Shells(s_l.theme, s_root, style, swaps);
            AreaArtBuilder.Decor(s_l, asset, s_root, s_barren, s_alive, style);
            var (falls, pools) = AreaArtBuilder.Waters(s_l, s_root, s_barren, s_alive, style);

            bool valley = s_l.theme == "HoangMac", still = s_l.theme == "Than";
            rootGo.AddComponent<AreaLook>().Configure(swaps.ToArray(), off.ToArray(), on.ToArray(), stage);

            area.areaName = name;
            area.title = s_l.title;
            area.music = s_l.music;
            area.restoredMusic = valley ? "music_wasteland_alive" : "";
            area.ambience = style.amb ?? (still ? "amb_cave" : valley ? "amb_wasteland" : "amb_city");
            area.restoredAmbience = style.amb != null ? style.amb + "_alive" : still ? "amb_cave" : valley ? "amb_wasteland_alive" : "amb_city_alive";
            area.entries = s_entries.ToArray();
            area.size = new Vector2(s_l.w * T, s_l.h * T);
            s_alive.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            GreyboxRoomsBuilder.AddToBuildSettings(path);
            return $"{name}: {boxes} khối va chạm, {s_l.ents.Length} vật thể, {s_lamps.Count} đèn, {falls} thác, {pools} vũng nước";
        }

        // ---------- địa hình ----------

        static int Colliders(Transform parent)
        {
            var solid = Node("Colliders", parent).gameObject;
            solid.layer = WorldLayers.World;
            var thin = Node("OneWay", parent).gameObject;
            thin.layer = WorldLayers.OneWay;
            int w = s_l.w, h = s_l.h, n = 0;
            var used = new bool[w * h];
            // gom tham lam: chạy ngang dài nhất rồi kéo lên; chỉ cần lớp đất ngoài (sâu quá 3 ô thì bỏ)
            bool Need(int x, int y)
            {
                if (!s_l.Solid(x, y) || used[y * w + x]) return false;
                return true;
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!Need(x, y)) continue;
                    int len = 0;
                    while (x + len < w && Need(x + len, y)) len++;
                    int up = 1;
                    for (; y + up < h; up++)
                    {
                        bool ok = true;
                        for (int i = 0; i < len && ok; i++) ok = Need(x + i, y + up);
                        // không kéo lên nếu hàng trên còn rộng hơn: giữ mặt sàn liền mạch
                        if (!ok || (x > 0 && Need(x - 1, y + up)) || (x + len < w && Need(x + len, y + up))) break;
                    }
                    for (int j = 0; j < up; j++) for (int i = 0; i < len; i++) used[(y + j) * w + x + i] = true;
                    var b = solid.AddComponent<BoxCollider>();
                    b.center = new Vector3((x + len * 0.5f) * T, (y + up * 0.5f) * T, 0f);
                    b.size = new Vector3(len * T, up * T, 4f);
                    n++;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (s_l.At(x, y) != '-') continue;
                    int len = 1;
                    while (s_l.At(x + len, y) == '-') len++;
                    var b = thin.AddComponent<BoxCollider>();
                    b.center = new Vector3((x + len * 0.5f) * T, (y + 1) * T - 0.2f, 0f);
                    b.size = new Vector3(len * T, 0.4f, 4f);
                    n++;
                    x += len;
                }
            return n;
        }

        static void HazardTiles()
        {
            for (int y = 0; y < s_l.h; y++)
                for (int x = 0; x < s_l.w; x++)
                {
                    char c = s_l.At(x, y);
                    if (c == '^' || c == 'v')
                    {
                        int n = 1;
                        while (s_l.At(x + n, y) == c) n++;
                        var g = Obj(c == '^' ? "Spikes" : "Spikes_Ceiling", s_hazards, x * T, y * T);
                        g.AddComponent<HazardZone>().Configure(new Rect(x * T + 0.3f, y * T + (c == '^' ? 0f : 0.9f), n * T - 0.6f, 1.1f), false);
                        x += n;
                    }
                    else if (c == '~' && s_l.At(x, y + 1) != '~')
                    {
                        int n = 1, d = 1;
                        while (s_l.At(x + n, y) == '~') n++;
                        while (s_l.At(x, y - d) == '~') d++;
                        var g = Obj("Toxic", s_hazards, x * T, y * T);
                        float top = (y + 1) * T;
                        g.AddComponent<HazardZone>().Configure(new Rect(x * T + 0.2f, (y - d + 1) * T, n * T - 0.4f, d * T - 0.9f), true);
                        AreaArtBuilder.Pool(g.transform, s_root, x * T, top - 0.55f, n * T, d * T - 0.3f, s_realm.Id == "tho" ? 8 : s_realm.Id == "thuy" ? 7 : s_realm.Id == "hoa" || s_realm.Id == "loi" ? 3 : 5, -1f, 2.2f);
                        Color pool = s_realm.Id == "tho" ? new Color(0.95f, 0.7f, 0.3f) : s_realm.Id == "thuy" ? new Color(0.3f, 0.5f, 0.9f) : s_realm.Id == "hoa" || s_realm.Id == "loi" ? new Color(1f, 0.45f, 0.15f) : new Color(0.35f, 0.9f, 0.3f);
                        Glow(g.transform, (x + n * 0.5f) * T, top, 12f + n * 1.5f, new Color(pool.r, pool.g, pool.b, 0.32f));
                        Light((x + n * 0.5f) * T, top, 9f + n, s_realm.Id == "kim" || s_realm.Id == "moc" ? Green : pool, 0.34f);
                        x += n;
                    }
                }
        }

        /// <summary>Hai cổng hoa bạc quanh Hoa Đàn lớn của vùng đất đã hồi sinh.</summary>
        static void Arches()
        {
            if (s_l.theme != "HoangMac") return;
            foreach (LevelEnt e in s_l.ents)
                if (e.t == "shrine")
                {
                    Still(s_alive, "SilverArch", "prop_silver_arch", e.x + 26f, e.y, 1.6f, SortOrder.BackProps);
                }
        }

        // ---------- nền xa, bụi ----------

        /// <summary>Khu ngoài trời có hai nền (hoang, hồi sinh); phòng kín đè nền nội thất lên; khu toàn nội thất chỉ có nền nội thất.</summary>
        static void Backdrops(AreaArtBuilder.Style style, List<GameObject> off, List<GameObject> on)
        {
            bool outdoor = style.hall == null || style.open || s_l.theme == "NgoaiO";
            if (outdoor)
            {
                off.Add(Backdrop(s_l.backdrop, "Backdrop", 0, false, System.Array.Empty<Rect>()));
                on.Add(Backdrop(style.back1 ?? (s_l.backdrop == "DatHoang" ? "DatHoang1" : "ThanhPho_R"), "Backdrop_Restored", 0, false, System.Array.Empty<Rect>()));
            }
            if (style.hall == null) return;
            Rect[] rooms = outdoor ? s_l.rooms.Where(r => r.name.StartsWith("Cống") || r.name.StartsWith("Trong ")).Select(r => new Rect(r.x, r.y, r.w, r.h)).ToArray() : System.Array.Empty<Rect>();
            if (!outdoor || rooms.Length > 0) Backdrop(style.hall, "Backdrop_Hall", 20, true, rooms);
        }

        static GameObject Backdrop(string theme, string n, int order, bool tiled, Rect[] rooms)
        {
            Transform b = Node(n, s_root);
            var rs = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = SpriteSheets.Layers[i];
                q.transform.SetParent(b, false);
                q.transform.localPosition = new Vector3(0f, 0f, 40f);
                rs[i] = q.GetComponent<Renderer>();
                rs[i].sharedMaterial = SpriteSheets.BackdropMat(theme, SpriteSheets.Layers[i]);
                rs[i].sortingOrder = SortOrder.Sky + order + i * 5;
                rs[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            LevelEnt mark = s_l.ents.FirstOrDefault(e => e.t == "shrine") ?? s_l.ents.First(e => e.t == "entry");
            b.gameObject.AddComponent<AreaBackdrop>().Configure(rs, mark.y + 6f, tiled, rooms);
            return b.gameObject;
        }

        static void Motes(string theme)
        {
            if (s_style.motes != null)
            {
                foreach (AreaArtBuilder.MoteSpec m in s_style.motes) Mote(m.when < 0 ? s_barren : m.when > 0 ? s_alive : s_root, m.name, m.color, m.rate, m.drift, m.size, m.glow);
                return;
            }
            switch (theme)
            {
                case "Than": Mote(s_root, "Embers", new Color(1f, 0.55f, 0.2f, 0.9f), 26f, new Vector2(0.2f, 1.6f), 0.2f, true); break;
                case "HoangMac":
                    Mote(s_barren, "Dust", new Color(0.8f, 0.76f, 0.78f, 0.4f), 30f, new Vector2(-2.4f, 0.1f), 0.2f, false);
                    Mote(s_alive, "Pollen", new Color(1f, 0.93f, 0.6f, 0.9f), 26f, new Vector2(0.7f, 0.5f), 0.2f, true);
                    Mote(s_alive, "Petals", new Color(1f, 0.66f, 0.82f, 0.95f), 12f, new Vector2(1.8f, -1.1f), 0.42f, false);
                    break;
                case "Xuong": Mote(s_root, "Sparks", new Color(1f, 0.7f, 0.3f, 0.8f), 18f, new Vector2(0.4f, 1f), 0.2f, true); break;
                case "ThuVien": Mote(s_root, "PaperDust", new Color(0.9f, 0.85f, 1f, 0.55f), 20f, new Vector2(0.3f, 0.35f), 0.2f, true); break;
                case "KhoVuKhi": Mote(s_root, "Ash", new Color(1f, 0.6f, 0.45f, 0.6f), 20f, new Vector2(-0.6f, 0.5f), 0.2f, true); break;
                case "DaiTanTich": Mote(s_root, "Glint", new Color(0.55f, 1f, 0.85f, 0.75f), 22f, new Vector2(0.2f, 0.7f), 0.2f, true); break;
                default: Mote(s_root, "Rust", new Color(0.75f, 0.85f, 0.6f, 0.45f), 24f, new Vector2(-1.1f, 0.25f), 0.2f, false); break;
            }
            if (theme != "HoangMac" && theme != "Than") Mote(s_alive, "Petals", new Color(1f, 0.75f, 0.86f, 0.9f), 7f, new Vector2(1.4f, -0.9f), 0.4f, false);
        }

        static void Mote(Transform parent, string n, Color c, float rate, Vector2 drift, float size, bool glow)
        {
            var g = Obj("Motes_" + n, parent, 0f, 0f, -1f);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.duration = 8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size, size * 1.9f);
            main.startColor = c;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 320;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(80f, 46f, 3f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(drift.x * 0.5f, drift.x * 1.5f); v.y = new ParticleSystem.MinMaxCurve(drift.y * 0.5f, drift.y * 1.5f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var no = ps.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 0.25f; no.scrollSpeed = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>();
            bool petal = n.StartsWith("Petals") || n.StartsWith("Leaves");
            if (petal) { main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f); }
            r.sharedMaterial = petal ? AssetDatabase.LoadAssetAtPath<Material>(SpriteSheets.MatDir + "/Leaf.mat") : SpriteSheets.Mat(glow ? "MoteGlow" : "Mote", "SON/World", SpriteSheets.Tex(SpriteSheets.DecorDir + "/Mote.png"), glow);
            r.sortingOrder = SortOrder.Foreground;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.AddComponent<CameraFollower>().Configure(new Vector3(0f, 0f, -1f));
        }

        /// <summary>Mảnh vỡ và đốm sáng dùng chung cho mọi vật thể tương tác của khu.</summary>
        static void PropEffects()
        {
            var g = Obj("PropFx", s_root, 0f, 0f);
            Material mote = SpriteSheets.Mat("MoteGlow", "SON/World", SpriteSheets.Tex(SpriteSheets.DecorDir + "/Mote.png"), true);
            g.AddComponent<PropFx>().Configure(s_atlas.Run("shard", 8), SpriteSheets.Mat("Sprite", "SON/Sprite", null, false), AreaArtBuilder.Particles("Sparks", g.transform, mote, SortOrder.Player + 5, 0.25f, 0.8f, 1.4f), SortOrder.Actors + 1);
        }

        // ---------- vật thể ----------

        static void Ent(LevelEnt e)
        {
            string id = $"{s_l.name}_{e.id}";
            switch (e.t)
            {
                case "entry": s_entries.Add(new Area.Entry { id = e.id, position = new Vector2(e.x, e.y) }); break;
                case "exit":
                {
                    var g = Obj("Exit_" + e.to, s_actors, e.x, e.y);
                    g.AddComponent<ExitZone>().Configure(e.to, e.entry, e.kind, e.kind == "heal" ? s_realm.CoreFlag : e.need, new Vector2(Mathf.Max(3f, e.w), Mathf.Max(8f, e.h)));
                    bool heal = e.kind == "heal", rise = e.kind == "rise";
                    Color c = heal ? Rose : rise ? new Color(1f, 0.95f, 0.8f) : s_l.theme == "HoangMac" ? Blue : s_style.exit.a > 0f ? s_style.exit : new Color(1f, 0.86f, 0.62f);
                    Glow(g.transform, e.x + 1f, e.y + 4f, rise ? 30f : 17f, new Color(c.r, c.g, c.b, 0.5f), 0.06f);
                    Light(e.x, e.y + 5f, 18f, c, 0.45f);
                    if (rise) for (int i = 0; i < 3; i++) { SpriteRenderer b = Still(g.transform, "Beam", "fx_beam", e.x - 3f + i * 3f, e.y + 2f, 1f, SortOrder.Glow, true); b.transform.localScale = new Vector3(1f, 2f, 1f); b.color = new Color(1f, 0.95f, 0.8f, 0.4f); }
                    break;
                }
                case "hint": Obj("Hint_" + e.text, s_actors, e.x, e.y).AddComponent<HintZone>().Configure("hint." + e.text, new Vector2(18f, 12f)); break;
                case "sign":
                {
                    var g = Obj("Sign", s_actors, e.x, e.y);
                    s_scatter.Put("sign_0", e.x, e.y - 0.15f, 0.6f, SortOrder.Props + 3, 1.05f, false, 1f, null, g.transform);
                    g.AddComponent<SignPost>().Configure(e.text, "", null);
                    break;
                }
                case "stele":
                {
                    var g = Obj("Stele", s_actors, e.x, e.y);
                    s_scatter.Put("stele_0", e.x, e.y - 0.2f, 0.6f, SortOrder.Props + 3, 1f, false, 1f, null, g.transform);
                    SpriteRenderer gl = Glow(g.transform, e.x, e.y + 2.6f, 12f, new Color(0.75f, 0.65f, 1f, 0.6f));
                    g.AddComponent<SignPost>().Configure(e.text, "stele_" + e.text.Substring(5), gl);
                    Light(e.x, e.y + 3f, 11f, new Color(0.7f, 0.6f, 1f), 0.35f);
                    break;
                }
                case "shrine": Shrine(e); break;
                case "npc": Npc(e); break;
                case "forge":
                {
                    var g = Obj("Forge", s_actors, e.x, e.y);
                    s_scatter.Put("forge_0", e.x, e.y - 0.25f, 0.8f, SortOrder.Props + 3, 1f, false, 1f, null, g.transform);
                    Glow(g.transform, e.x - 1f, e.y + 2.6f, 17f, new Color(1f, 0.5f, 0.2f, 0.55f), 0.2f);
                    Light(e.x, e.y + 3f, 20f, Fire, 0.7f);
                    var f = g.AddComponent<ForgeStation>();
                    f.SetRange(new Vector2(7f, 6f), 7.2f);
                    break;
                }
                case "enemy":
                {
                    GameObject prefab = s_content.EnemyPrefab(e.kind, e.weak);
                    if (prefab == null) throw new System.InvalidOperationException($"{s_l.name}: quái lạ '{e.kind}'");
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, s_actors);
                    g.name = $"Enemy_{e.kind}_{e.id}";
                    g.transform.position = new Vector3(e.x, e.y, 0f);
                    break;
                }
                case "zone": Zone(e, e.x).Gate(e.need, false); break;
                case "siege": Siege(e); break;
                case "site": Site(e); break;
                case "gate": GateObj(e); break;
                case "ability": Altar(e); break;
                case "ore":
                {
                    if (string.IsNullOrEmpty(e.kind)) Gather("kim_ore", "item_node_quang_bac", Mathf.Max(1, e.n), 3, id, e.x, e.y, new Color(0.7f, 0.85f, 1f, 0.45f));
                    else Gather(e.kind, "item_node_" + e.kind, Mathf.Max(1, e.n), 3, id, e.x, e.y, new Color(0.8f, 0.85f, 0.9f, 0.45f));
                    break;
                }
                case "plant": Gather(e.kind, "item_node_" + e.kind, 1, 0, id, e.x, e.y, new Color(1f, 0.85f, 0.6f, 0.3f)); break;
                case "mineral": Gather(e.kind, "item_node_" + e.kind, e.kind == "da_den" ? 2 : 1, e.kind == "thep_co" || e.kind == "sat_re" ? 5 : 3, id, e.x, e.y, new Color(1f, 0.75f, 0.85f, 0.3f)); break;
                case "critter":
                {
                    bool rabbit = e.kind == "tho", bird = e.kind == "co";
                    var g = Obj("Critter_" + e.kind, s_actors, e.x, e.y);
                    string rest = rabbit ? "item_tho_idle" : bird ? "item_co_idle" : e.kind == "ca" ? "item_ca_jump" : e.kind == "tom" ? "item_tom_jump" : $"item_{e.kind}_jump", run = rabbit ? "item_tho_run" : bird ? "item_co_fly" : rest;
                    SpriteActor a = Actor(g.transform, "Sprite", rest, e.x, e.y, 0f, SortOrder.Actors);
                    g.AddComponent<Wildlife>().Configure(rabbit ? WildlifeKind.Hopper : bird ? WildlifeKind.Wader : WildlifeKind.Fish,
                        Item(rabbit ? "da_mem" : bird ? "long_vu" : e.kind == "ca" ? "ca_mu_cong" : e.kind == "tom" ? "tom_kinh" : e.kind), "node_" + id, a, SpriteSheets.Clip(rest), SpriteSheets.Clip(run),
                        rabbit ? new Vector2(1.8f, 1.5f) : bird ? new Vector2(2.4f, 3f) : new Vector2(1.8f, 1.6f), Hash(e.x, e.y, 6) * 4f);
                    break;
                }
                case "crate":
                {
                    var g = Obj("Crate", s_actors, e.x, e.y);
                    var cr = ChapterContentBuilder.Sprite(g.transform, "Sprite", s_atlas.Sprite("crate_0"), Vector3.zero, SortOrder.Actors);
                    cr.transform.localScale = Vector3.one * 1.18f;
                    Box(g, new Vector2(2.5f, 2.5f), new Vector2(0f, 1.25f), WorldLayers.World);
                    g.AddComponent<Breakable>().Configure(new Vector2(3f, 2.7f), 2, 0, "");
                    break;
                }
                case "dew":
                case "hammer":
                case "core":
                {
                    var g = Obj(e.t, s_actors, e.x, e.y);
                    Transform v = Node("View", g.transform);
                    bool core = e.t == "core", ham = e.t == "hammer";
                    Color c = core ? new Color(0.85f, 0.95f, 1f) : ham ? Warm : Rose;
                    SpriteActor a = Actor(v, "Sprite", core ? "prop_core_" + s_realm.Id : ham ? "prop_hammer_item" : "prop_dew", e.x, e.y + (core ? 1f : 0f), 0f, SortOrder.Actors);
                    if (core) a.transform.localScale = Vector3.one * 1.5f;
                    Glow(v, e.x, e.y + 2f, core ? 26f : 11f, new Color(c.r, c.g, c.b, 0.65f), 0.15f);
                    Light(e.x, e.y + 2f, core ? 26f : 12f, c, core ? 0.7f : 0.4f);
                    string flag = core ? s_realm.CoreFlag : ham ? "hammer" : e.id;
                    g.AddComponent<KeyItem>().Configure(flag, core ? (s_realm.Chapter == 1 ? "item.core" : "item." + s_realm.CoreFlag) : ham ? "item.hammer" : "item.dew", core ? s_realm.BossFlag : "", core ? s_realm.CoreFlag : ham ? "hammer_item" : "dew", e.t == "dew" ? 1 : 0, v.gameObject);
                    break;
                }
                case "anchor":
                {
                    var g = Obj("GrappleBud", s_actors, e.x, e.y);
                    Actor(g.transform, "Sprite", "prop_anchor_bud", e.x, e.y, 0f, SortOrder.Actors, false, Hash(e.x, e.y, 2));
                    Glow(g.transform, e.x, e.y, 7f, new Color(1f, 0.62f, 0.82f, 0.5f), 0.12f);
                    Light(e.x, e.y, 8f, Rose, 0.3f);
                    g.AddComponent<GrappleAnchor>();
                    break;
                }
                case "seed": Seed(e); break;
                case "water":
                {
                    var g = Obj("Water", s_hazards, e.x, e.y);
                    g.AddComponent<WaterVolume>().Configure(new Rect(e.x, e.y, e.w * T, e.h * T), new Vector2(e.dx, e.dy));
                    if (s_realm.Chapter >= 4 && s_actors.GetComponentInChildren<BreathMeter>() == null) Obj("BreathMeter", s_actors, 0f, 0f).AddComponent<BreathMeter>();
                    if (string.IsNullOrEmpty(e.kind)) AreaArtBuilder.Pool(g.transform, s_root, e.x, e.y + e.h * T - 0.3f, e.w * T, e.h * T, s_realm.Id == "thuy" ? 7 : 1, -1f, 1.6f);
                    break;
                }
                case "updraft":
                {
                    var g = Obj("Updraft", s_hazards, e.x, e.y);
                    g.AddComponent<ThermalUpdraft>().Configure(new Rect(e.x - e.w, e.y, e.w * T, e.h * T), 40f);
                    for (float yy = 2f; yy < e.h * T; yy += 6f) { SpriteRenderer b = Still(g.transform, "Heat", "fx_beam", e.x, e.y + yy, 1f, SortOrder.Glow, true); b.transform.localScale = new Vector3(e.w * 0.6f, 1.5f, 1f); b.color = new Color(1f, 0.6f, 0.3f, 0.16f); }
                    AreaArtBuilder.Rise(g.transform, new Rect(e.x - e.w, e.y, e.w * T, e.h * T));
                    Light(e.x, e.y + 3f, 14f, Fire, 0.5f);
                    break;
                }
                case "gust":
                {
                    var g = Obj("Gust", s_hazards, e.x, e.y);
                    Color c = s_realm.Id == "thuy" ? new Color(0.62f, 0.8f, 0.95f) : s_realm.Id == "hoa" ? new Color(1f, 0.6f, 0.36f) : new Color(0.96f, 0.76f, 0.44f);
                    var st = new SpriteRenderer[34];
                    for (int i = 0; i < st.Length; i++)
                    {
                        st[i] = Still(g.transform, "Streak", "fx_glow", e.x, e.y, -0.6f, SortOrder.Foreground + 1, true);
                        st[i].transform.localScale = new Vector3(3.2f + (i % 5) * 0.7f, 0.1f + (i % 3) * 0.05f, 1f);
                        if (s_realm.Id == "thuy") st[i].transform.localRotation = Quaternion.Euler(0f, 0f, e.dx < 0f ? 24f : -24f);
                        st[i].enabled = false;
                    }
                    SpriteRenderer veil = Still(g.transform, "Veil", "fx_glow", e.x, e.y, -0.5f, SortOrder.Foreground, false);
                    veil.transform.localScale = new Vector3(60f, 40f, 1f);
                    veil.enabled = false;
                    g.AddComponent<GustZone>().Configure(new Rect(e.x - e.w, e.y - 2f, e.w * T, e.h * T), e.dx, e.period > 0f ? e.period : 9f, e.time > 0f ? e.time : 4f, st, veil, c);
                    break;
                }
                case "dark":
                {
                    var g = Obj("Dark_" + e.id, s_hazards, e.x, e.y);
                    var r = new Rect(e.x, e.y, e.w * T, e.h * T);
                    g.AddComponent<DarkZone>().Configure(r, e.done, e.z > 0f ? e.z : 0.93f, s_realm.Id == "thuy" ? new Color(0.01f, 0.03f, 0.07f) : new Color(0.03f, 0.02f, 0.03f));
                    // đèn trong hang vẫn thấy từ xa: đốm sáng nằm trên lớp tối
                    foreach (LevelEnt q in s_l.ents)
                        if ((q.t == "lamp" || q.t == "hang" || q.t == "shrine" || q.t == "ability" || q.t == "stele") && r.Contains(new Vector2(q.x, q.y + 0.5f)))
                            Glow(g.transform, q.x, q.y + (q.t == "hang" ? 0.6f : 2.6f), q.t == "shrine" || q.t == "ability" ? 13f : 7f, new Color(1f, 0.8f, 0.45f, 0.5f), 0.14f, SortOrder.Foreground - 1);
                    break;
                }
                case "bubble":
                {
                    var g = Obj("AirBubble", s_actors, e.x, e.y);
                    SpriteRenderer v = Still(g.transform, "View", "prop_bubble", e.x, e.y, -0.1f, SortOrder.Actors);
                    Glow(g.transform, e.x, e.y, 6f, new Color(0.5f, 0.9f, 1f, 0.4f), 0.15f);
                    Light(e.x, e.y, 9f, Blue, 0.35f);
                    g.AddComponent<AirBubble>().Configure(v);
                    break;
                }
                case "drop":
                {
                    SpriteActor a = Actor(s_actors, "BashDrop", "prop_bash_drop", e.x, e.y, 0f, SortOrder.Actors, false, Hash(e.x, e.y, 3));
                    a.gameObject.AddComponent<BashTarget>();
                    Glow(s_actors, e.x, e.y, 8f, new Color(0.45f, 0.85f, 1f, 0.5f), 0.15f);
                    Light(e.x, e.y, 9f, Blue, 0.4f);
                    break;
                }
                case "socket":
                {
                    var g = Obj("AmberSocket", s_actors, e.x, e.y);
                    Still(g.transform, "Plate", "prop_amber_socket", e.x, e.y, 0.2f, SortOrder.Actors - 2);
                    Glow(g.transform, e.x, e.y + 0.6f, 8f, new Color(1f, 0.76f, 0.34f, 0.5f), 0.12f);
                    Light(e.x, e.y + 1f, 9f, Warm, 0.35f);
                    break;
                }
                case "relic":
                {
                    var g = Obj("Relic_" + e.id, s_actors, e.x, e.y);
                    Transform v = Node("View", g.transform);
                    Color c = e.kind == "relic_pearl" ? new Color(0.5f, 0.95f, 1f) : e.kind == "relic_page" ? new Color(0.85f, 0.78f, 1f) : Warm;
                    Actor(v, "Sprite", "prop_" + e.kind, e.x, e.y, 0f, SortOrder.Actors);
                    Glow(v, e.x, e.y + 1.6f, 10f, new Color(c.r, c.g, c.b, 0.6f), 0.18f);
                    Light(e.x, e.y + 2f, 11f, c, 0.4f);
                    g.AddComponent<KeyItem>().Configure(e.id, e.text, e.need, e.kind, 0, v.gameObject);
                    break;
                }
                case "chime":
                {
                    var g = Obj("Chime_" + e.id, s_actors, e.x, e.y);
                    if (e.kind != "chime" && e.kind != "sun_mirror") { Puzzle(e, g); break; }
                    bool mirror = e.kind == "sun_mirror";
                    // màu của chuông là lời giải: bình minh đỏ, giữa trưa vàng, đêm xanh
                    Color c = mirror ? new Color(1f, 0.82f, 0.4f) : e.order == 0 ? new Color(1f, 0.36f, 0.26f) : e.order == 1 ? new Color(1f, 0.85f, 0.32f) : new Color(0.36f, 0.62f, 1f);
                    SpriteActor a = Actor(g.transform, "Sprite", mirror ? "prop_sun_mirror" : "prop_chime_" + e.order, e.x, e.y, 0.4f, SortOrder.Actors - 2);
                    SpriteRenderer gl = Glow(g.transform, e.x, e.y + (mirror ? 3.6f : 3.2f), 11f, c, 0f);
                    g.AddComponent<PuzzleChime>().Configure(e.done, e.need, e.text, e.order, e.time, a.Renderer, gl, c);
                    break;
                }
                case "event": Obj("Scene_" + e.id, s_actors, e.x, e.y).AddComponent<StoryTrigger>().Configure(e.id, e.need, new Vector2(e.w, e.h)); break;
                case "boss": Boss(e); break;
                case "saw":
                {
                    float cy = e.y + 1.2f;
                    var rail = Still(s_hazards, "Rail", "fx_dot", e.x + e.dx * 0.5f, cy + e.dy * 0.5f, 1.2f, SortOrder.Props);
                    float len = Mathf.Sqrt(e.dx * e.dx + e.dy * e.dy);
                    rail.transform.localScale = new Vector3((len + 1f) / 0.125f, 0.3f / 0.125f, 1f);
                    rail.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(e.dy, e.dx) * Mathf.Rad2Deg);
                    rail.color = new Color(0.16f, 0.16f, 0.22f);
                    Actor(s_hazards, "Saw", "prop_saw", e.x, cy, -0.2f, SortOrder.Hazard).gameObject.AddComponent<SawBlade>().Configure(new Vector2(e.dx, e.dy), e.time, e.phase);
                    break;
                }
                case "press":
                {
                    var g = Obj("Press", s_hazards, e.x, e.y);
                    Transform head = Node("Head", g.transform);
                    head.localPosition = new Vector3(0f, PressHammer.Lift, 0f);
                    var r = Still(head, "Sprite", "prop_press", e.x, e.y, 0.1f, SortOrder.Hazard);
                    r.transform.localPosition = new Vector3(0f, 11.6f, 0.1f);
                    var shaft = Still(head, "Shaft", "prop_press", e.x, e.y, 0.2f, SortOrder.Hazard - 1);
                    shaft.transform.localPosition = new Vector3(0f, 18.4f, 0.2f); // nối cán búa lên khuất trần
                    g.AddComponent<PressHammer>().Configure(head, e.period > 0f ? e.period : 2.4f, e.phase);
                    break;
                }
                case "magnet":
                {
                    float len = Mathf.Max(4, e.len) * T;
                    var g = Obj("Magnet", s_hazards, e.x, e.y);
                    Actor(g.transform, "Coil", "prop_magnet", e.x + (e.dir > 0 ? -0.5f : len + 0.5f), e.y + 2.4f, 0.4f, SortOrder.Props + 3);
                    var arcs = new SpriteRenderer[10];
                    for (int i = 0; i < arcs.Length; i++)
                    {
                        arcs[i] = Still(g.transform, "Arc", "fx_dot", e.x, e.y + 1f, -0.3f, SortOrder.Player + 3, true);
                        arcs[i].transform.localScale = new Vector3(18f + i % 3 * 7f, 1.2f, 1f);
                        arcs[i].color = new Color(0.55f, 0.7f, 1f, 0f);
                    }
                    g.AddComponent<MagnetField>().Configure(new Rect(e.x, e.y - 1f, len, 9f), e.dir >= 0 ? 1 : -1, arcs);
                    Light(e.x, e.y + 2.4f, 10f, Blue, 0.4f);
                    break;
                }
                case "vent":
                {
                    var g = Obj("Vent", s_hazards, e.x, e.y);
                    Still(g.transform, "Base", "prop_vent", e.x, e.y, 0.1f, SortOrder.Hazard);
                    SpriteActor jet = Actor(g.transform, "Jet", "fx_jet", e.x, e.y + 0.6f, -0.2f, SortOrder.Player + 2);
                    jet.Renderer.color = new Color(1f, 1f, 1f, 0.85f);
                    g.AddComponent<SteamVent>().Configure(jet, e.h > 0f ? e.h : 5f, e.phase);
                    break;
                }
                case "gearplat":
                case "crumble":
                {
                    bool gear = e.t == "gearplat";
                    var g = Obj(gear ? "GearPlatform" : "CrumblePlatform", s_hazards, e.x, e.y);
                    Box(g, new Vector2(6.2f, 0.4f), new Vector2(0f, -0.2f), WorldLayers.OneWay);
                    SpriteRenderer r = Still(g.transform, "Sprite", gear ? "fx_plat_gear" : "fx_plat_crumble", e.x, e.y, 0f, SortOrder.Hazard);
                    if (gear) g.AddComponent<MovingPlatform>().Configure(new Vector2(e.dx, e.dy), e.time);
                    else g.AddComponent<CrumblePlatform>().Configure(r);
                    break;
                }
                case "trial":
                {
                    var g = Obj("ToxicTrial", s_hazards, e.x, e.y);
                    Transform s = Node("Surface", g.transform);
                    float w = e.w * T;
                    for (int i = 0; i < (int)e.w; i++) Actor(s, "Top", "prop_toxic_top", 0f, 0f, 0f, SortOrder.Player + 3).transform.localPosition = new Vector3(-w * 0.5f + i * T, -1.4f, -0.4f);
                    SpriteRenderer body = Still(s, "Body", "fx_dot", 0f, 0f, 0f, SortOrder.Player + 3);
                    body.transform.localPosition = new Vector3(0f, -1.4f - 20f, -0.4f);
                    body.transform.localScale = new Vector3(w / 0.125f, 40f / 0.125f, 1f);
                    body.color = new Color(0.12f, 0.3f, 0.14f, 0.96f);
                    Glow(s, 0f, 0f, 34f, new Color(0.35f, 1f, 0.35f, 0.5f), 0.1f, SortOrder.Player + 4).transform.localPosition = Vector3.zero;
                    s.gameObject.SetActive(false);
                    g.AddComponent<ToxicTrial>().Configure(new Rect(e.x - w * 0.5f, e.y, w, e.h * T), e.speed > 0f ? e.speed : 3.1f, s, "dew_trial", new Vector2(e.x, e.y - 16f + 0.1f));
                    break;
                }
                case "chase": Chase(e); break;
                case "door": Door(e); break;
                case "tree": break; // cây do AreaDecor trồng
                case "stop": break; // mốc của thử thách do bệ ấn dựng
                case "vista": Obj("Vista", s_actors, e.x, e.y).AddComponent<VistaZoneTrigger>().Configure(new Rect(e.x - e.w * 0.5f, e.y, e.w, e.h), Mathf.Max(0.25f, e.zoom)); break;
                case "prop": break; // công trình và vật thể dọc đường do PropScatter rải
                case "lamp": s_scatter.Put(Hash(e.x, e.y, 4) < 0.6f ? "lamp_0" : "lamp_1", e.x, e.y - 0.15f, 0.8f, SortOrder.Props + 1); break;
                case "hang": s_scatter.Put(Hash(e.x, e.y, 5) < 0.6f ? "lantern_0" : "lantern_1", e.x, e.y + T + 0.2f, 0.6f, SortOrder.Props + 2, 0.95f); break;
                default: throw new System.InvalidOperationException($"{s_l.name}: vật thể lạ '{e.t}'");
            }
        }

        static SON.Progression.ResourceSO Item(string id)
        {
            SON.Progression.ResourceSO r = s_content.Resource(id);
            if (r == null) throw new System.InvalidOperationException($"{s_l.name}: nguyên liệu lạ '{id}'");
            return r;
        }

        /// <summary>Cây cỏ, đá, kim loại: <paramref name="hits"/> đòn để vỡ, 0 = bấm F để hái.</summary>
        static void Gather(string item, string clip, int n, int hits, string id, float x, float y, Color glow)
        {
            var g = Obj("Gather_" + item, s_actors, x, y);
            Transform v = Node("View", g.transform);
            Still(v, "Sprite", clip, x, y - 0.1f, 0f, SortOrder.Actors - 1);
            Glow(g.transform, x, y + 1.1f, 6f, glow);
            var node = g.AddComponent<GatherNode>();
            node.SetRange(new Vector2(4f, 5f), 3.6f);
            node.Configure(Item(item), n, hits, "node_" + id, v);
        }

        static void Shrine(LevelEnt e)
        {
            var g = Obj("BloomShrine_" + e.id, s_actors, e.x, e.y);
            if (e.big)
            {
                Heart(e, Still(s_barren, "GreatBud", "prop_core_bud", e.x, e.y, 2.2f, SortOrder.BackProps).transform,
                    Still(s_alive, "GreatBud_Silver", "prop_core_bud_silver", e.x, e.y, 2.2f, SortOrder.BackProps).transform);
                Glow(s_barren, e.x, e.y + 6f, 30f, new Color(1f, 0.5f, 0.3f, 0.3f), 0.1f, SortOrder.BackProps - 1);
                Glow(s_alive, e.x, e.y + 6f, 40f, new Color(1f, 0.85f, 0.95f, 0.5f), 0.1f, SortOrder.BackProps - 1);
                Light(e.x, e.y + 5f, 30f, Rose, 0.4f);
            }
            SpriteActor a = Actor(g.transform, "Sprite", "gear_temple_ruin", e.x, e.y, 0.6f, SortOrder.Props + 4);
            SpriteRenderer gl = Glow(g.transform, e.x, e.y + 2.2f, 15f, new Color(1f, 0.55f, 0.75f, 0.6f));
            g.AddComponent<BloomShrine>().Configure(e.id, new Vector2(3f, 4f), PixelfxImporter.LoadClip("shrine_bloom"), null);
            var v = g.AddComponent<ShrineView>();
            v.Configure(a, gl, SpriteSheets.Clip("gear_temple_ruin"), SpriteSheets.Clip("gear_temple_lit"), SpriteSheets.Clip("gear_temple_rise"), SpriteSheets.Clip("gear_temple_open"), e.id);
            v.SetRange(new Vector2(4f, 5f), 4.6f);
            Light(e.x, e.y + 3f, 15f, Rose, 0.45f);
        }

        static void Npc(LevelEnt e)
        {
            var g = Obj("NPC_" + e.id, s_actors, e.x, e.y);
            bool kiem = e.id == "kiem";
            string clip = "npc_" + e.id;
            SpriteActor a = Actor(g.transform, "Sprite", clip + "_idle", e.x, e.y, 0.3f, SortOrder.Actors - 1);
            GameObject cage = null;
            if (kiem) cage = Still(g.transform, "Cage", "prop_kiem_cage", e.x, e.y, 0.2f, SortOrder.Actors).gameObject;
            var n = g.AddComponent<NpcTalker>();
            n.Configure(e.id, a, SpriteSheets.Clip(clip + "_idle"), kiem ? null : SpriteSheets.Clip(clip + "_talk"), kiem ? SpriteSheets.Clip("npc_kiem_bound") : null,
                kiem ? SpriteSheets.Clip("npc_kiem_forge") : null, cage, kiem ? "kiem_free" : "", kiem ? "sq01_done" : "");
            float top = a.Renderer.sprite.bounds.max.y;
            SpriteRenderer mark = Still(g.transform, "Mark", "prop_mark_new", e.x, e.y + top + 1.1f, 0f, SortOrder.Player + 2);
            mark.enabled = false;
            n.SetPresence(e.need, e.done, mark);
            n.SetRange(new Vector2(6f, 5f), Mathf.Max(5.4f, top + 2.6f));
        }

        static Transform ArenaGate(Transform p, float x, float y)
        {
            var g = Obj("ArenaGate", p, x, y);
            Box(g, new Vector2(1.6f, 14f), new Vector2(0f, 7f), WorldLayers.World);
            for (int i = 0; i < 2; i++) s_scatter.Put("gate_0", x, y - 0.2f + i * 8.9f, -0.1f + i * 0.15f, SortOrder.Hazard - i, 1f, false, 1f, null, g.transform, false);
            return g.transform;
        }

        static float FloorAt(float x, float y)
        {
            int tx = Mathf.FloorToInt(x / T), ty = Mathf.FloorToInt(y / T);
            while (ty > 0 && !s_l.Solid(tx, ty - 1)) ty--;
            while (ty < s_l.h - 1 && s_l.Solid(tx, ty)) ty++;
            return ty * T;
        }

        static EncounterZone Zone(LevelEnt e, float cx)
        {
            var g = Obj("Encounter_" + e.id, s_actors, e.x, e.y);
            float w = e.w * T, h = e.h * T, x0 = cx - w * 0.5f, x1 = cx + w * 0.5f;
            string[] parts = e.waves.Split('|');
            var waves = new EncounterZone.Wave[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string[] kinds = parts[i].Split('+');
                waves[i].spawns = new EncounterZone.Spawn[kinds.Length];
                for (int k = 0; k < kinds.Length; k++)
                {
                    // xen kẽ hai bên phòng để SON không bị vây ngay lúc quái hiện ra
                    float f = kinds.Length == 1 ? 0.72f : Mathf.Lerp(0.2f, 0.82f, k / (float)(kinds.Length - 1));
                    // giữ thung lũng: chúng kéo xuống từ hai đầu, không hiện ra ngay cạnh đài hoa
                    if (e.t == "siege") f = k % 2 == 0 ? 0.06f + 0.05f * k : 0.94f - 0.05f * k;
                    float sx = x0 + w * f;
                    waves[i].spawns[k] = new EncounterZone.Spawn { kind = kinds[k], position = new Vector2(sx, FloorAt(sx, e.y + 1f) + (ChapterContentBuilder.Flying(kinds[k]) ? 7f : 0f)) };
                }
            }
            var gates = new[] { ArenaGate(g.transform, x0 + 1f, FloorAt(x0 + 1f, e.y + 1f)), ArenaGate(g.transform, x1 - 1f, FloorAt(x1 - 1f, e.y + 1f)) };
            var zone = g.AddComponent<EncounterZone>();
            zone.Configure(new Rect(x0, e.y - 1f, w, h), waves, string.IsNullOrEmpty(e.done) ? $"zone_{s_l.name}_{e.id}" : e.done, gates, ChapterContentBuilder.MiniTitle(e.waves));
            return zone;
        }

        /// <summary>Trận giữ thung lũng: chuông để bắt đầu, phòng khóa đặt quanh Đài Hoa Lõi (lệch dx so với chuông).</summary>
        static void Siege(LevelEnt e)
        {
            EncounterZone zone = Zone(e, e.x + e.dx);
            zone.Gate(e.need, true);
            var g = Obj("Siege_" + e.id, s_actors, e.x, e.y);
            Actor(g.transform, "Sprite", "prop_chime_1", e.x, e.y, 0.4f, SortOrder.Actors - 2);
            SpriteRenderer gl = Glow(g.transform, e.x, e.y + 3.2f, 13f, new Color(1f, 0.62f, 0.32f), 0f);
            LevelEnt hub = s_l.ents.First(q => q.t == "shrine" && q.big);
            var core = Obj("Core", g.transform, hub.x, hub.y);
            var c = g.AddComponent<SiegeCore>();
            c.SetRange(new Vector2(5f, 6f), 6.6f);
            c.Configure(ChapterContentSO.Current.siege, zone, e.need, e.done, e.text, "Đài Hoa Lõi", core.transform, gl);
        }

        /// <summary>Chiều cao một khúc cửa (`STEP` trong Tools/son-sprites/lib/gates.mjs): xếp đúng khoảng này thì các khúc liền nhau.</summary>
        const float GateStep = 8.25f;

        /// <summary>Xếp các khúc `_up` từ đầu khúc gốc lên tới trần, cùng nhịp hoạt ảnh nên nước và lửa chảy liền.</summary>
        static void GateColumn(SpriteActor root, LevelEnt e, string clip)
        {
            int tx = Mathf.FloorToInt(e.x / T), ty = Mathf.FloorToInt((e.y + 1f) / T);
            while (ty < s_l.h && !s_l.Solid(tx, ty)) ty++;
            Material m = SpriteSheets.Make("SpriteColumn", "SON/Sprite", k => { k.SetFloat("_Lit", 1f); k.SetFloat("_Column", 1f); });
            root.Renderer.sharedMaterial = m;
            for (float y = e.y + GateStep; y < ty * T && y < e.y + 30f; y += GateStep) Actor(root.transform, "Upper", clip, e.x, y, 0f, SortOrder.Hazard - 1).Renderer.sharedMaterial = m;
        }

        static void GateObj(LevelEnt e)
        {
            if (e.kind == "arena") return; // cửa sau của boss: Boss() dựng
            if (s_gates.TryGetValue(e.kind, out GateLook look)) { Barrier(e, look); return; }
            bool steel = e.kind == "steel";
            var wrap = Obj("Gate_" + e.id, s_actors, e.x, e.y);
            var g = Obj("Lock", wrap.transform, e.x, e.y);
            Box(g, new Vector2(2.6f, 24f), new Vector2(0f, 12f), WorldLayers.World);
            SpriteActor v = Actor(wrap.transform, "Sprite", steel ? "prop_gate_steel" : "prop_gate_chain", e.x, e.y, 0f, SortOrder.Hazard);
            GateColumn(v, e, steel ? "prop_gate_steel_up" : "prop_gate_chain_up");
            g.AddComponent<ElementGate>().Configure(GateKey.ElementStrike, steel ? ElementType.Hoa : ElementType.Kim, steel ? "Nung chảy chốt thép!" : "Cắt đứt dây xích!", PixelfxImporter.LoadClip(steel ? "hoa_impact" : "shatter_kim"), PixelfxImporter.LoadClip("guard_block"));
            wrap.AddComponent<Gate>().Configure(e.id, v, steel ? SpriteSheets.Clip("prop_gate_melt") : null);
            Light(e.x, e.y + 4f, 13f, steel ? Fire : Blue, 0.4f);
            Glow(wrap.transform, e.x, e.y + 4f, 12f, steel ? new Color(1f, 0.45f, 0.2f, 0.3f) : new Color(0.6f, 0.8f, 1f, 0.3f));
        }

        static void Altar(LevelEnt e)
        {
            var g = Obj("Ability_" + e.id, s_actors, e.x, e.y);
            if (s_altars.TryGetValue(e.kind, out AltarLook look)) { Altar(e, g, look); return; }
            bool kim = e.kind == "Kim";
            Still(g.transform, "Base", "prop_emblem_wall", e.x, e.y, 1.6f, SortOrder.Props + 1);
            Transform v = Node("View", g.transform);
            Color c = kim ? new Color(0.85f, 0.94f, 1f) : new Color(0.65f, 0.75f, 1f);
            Actor(v, "Sprite", kim ? "prop_core_kim" : "prop_magnet", e.x, e.y + (kim ? 0.4f : 2.2f), 0f, SortOrder.Actors);
            Glow(v, e.x, e.y + 2.2f, 18f, new Color(c.r, c.g, c.b, 0.6f), 0.18f);
            Light(e.x, e.y + 3f, 18f, c, 0.5f);
            var a = g.AddComponent<AbilityAltar>();
            a.Configure(kim ? Ability.None : Ability.WallCling, kim ? ElementType.Kim : ElementType.None, e.id, e.need, "ability." + e.kind, v.gameObject, kim ? "ui_petal_kim" : "magnet");
            a.SetRange(new Vector2(5f, 6f), 5f);
            if (kim) g.AddComponent<KimForgeTrial>();
        }

        /// <summary>Boss ghép từ các khúc của atlas Props_Colossus (Tools/son-art/build-colossus.mjs).</summary>
        static void Boss(LevelEnt e)
        {
            BossTable.Look look = BossTable.Of(e.id);
            ColossusTuningSO tuning = BossTable.Tuning(e.id);
            PropAtlas atlas = PropAtlas.Load(look.atlas);
            Material mat = SpriteSheets.Mat("Sprite", "SON/Sprite", null, false);
            const int Back = SortOrder.Ledge + 2;
            SpriteRenderer Part(string n, string sprite, Transform p, float x, float y, float z, int order)
            {
                var t = Node(n, p);
                t.localPosition = new Vector3(x, y, z);
                var r = t.gameObject.AddComponent<SpriteRenderer>();
                r.sprite = atlas.Sprite(sprite);
                r.sharedMaterial = mat;
                r.sortingOrder = order;
                return r;
            }
            SpriteRenderer Shine(Transform p, float x, float y, float size, Color c, int order)
            {
                SpriteRenderer r = Glow(p, 0f, 0f, size, c, 0f, order);
                r.transform.localPosition = new Vector3(x, y, -0.1f);
                return r;
            }
            var g = Obj("Boss_" + e.id, s_actors, e.x, e.y);
            Transform root = g.transform;
            Transform body = Part("Body", "torso", root, 0f, 0f, 0.6f, Back + 2).transform;
            Part("Core", "core", body, 0f, 15.9f, -0.05f, Back + 3);
            SpriteRenderer coreGlow = Shine(body, 0f, 15.9f, 22f, new Color(look.glow.r, look.glow.g, look.glow.b, 0f), Back + 9);
            Transform door = Part("Door", "door", body, 0f, 15.9f, -0.1f, Back + 4).transform;
            Transform head = Part("Head", "head", body, 0f, 23.1f, -0.2f, Back + 7).transform;
            Transform jaw = Part("Jaw", "jaw", head, 0f, 1.9f, 0.02f, Back + 6).transform;
            var eyes = new[] { Shine(head, -look.eye.x, look.eye.y, 6f, look.eyeColor, Back + 8), Shine(head, look.eye.x, look.eye.y, 6f, look.eyeColor, Back + 8) };
            var arms = new ColossusArm[2];
            var anchors = new Dictionary<string, Transform>();
            Transform Anchor(string n, Transform p, float x, float y) { Transform t = Node("Anchor_" + n, p); t.localPosition = new Vector3(x, y, -0.3f); return anchors[n] = t; }
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                Transform a = Node(i == 0 ? "ArmL" : "ArmR", root);
                Transform sh = Node("Shoulder" + i, body);
                sh.localPosition = new Vector3(side * 12.5f, 19.4f, 0f);
                Transform u = Part("Upper", "upper", a, 0f, 0f, 0.5f, Back + 1).transform;
                SpriteRenderer pad = Part("Pauldron", "pauldron", body, side * 12.5f, 20f, -0.15f, Back + 5);
                pad.transform.localScale = new Vector3(side, 1f, 1f);
                pad.transform.localRotation = Quaternion.Euler(0f, 0f, side * -7f);
                Transform f = Part("Fore", "fore", a, 0f, 0f, 0.3f, SortOrder.Hazard - 3).transform;
                SpriteRenderer fist = Part("Fist", "fist", a, 0f, 0f, 0.2f, SortOrder.Hazard - 2), palm = Part("Palm", "palm", a, 0f, 0f, 0.2f, SortOrder.Hazard - 2);
                palm.transform.localScale = new Vector3(side, 1f, 1f);
                var ride = Node("Ride", fist.transform).gameObject;
                BoxCollider top = Box(ride, new Vector2(10f, 0.4f), new Vector2(0f, 0.35f), WorldLayers.OneWay);
                top.enabled = false;
                arms[i] = a.gameObject.AddComponent<ColossusArm>();
                arms[i].Configure(side, sh, u, f, fist.transform, palm.transform, new[] { fist, palm }, top, Anchor("hand" + i, a, 0f, -4.4f));
                Anchor("rib" + i, body, side * 6.4f, 9.6f);
                Anchor("shoulder" + i, body, side * 13.4f, 21.6f);
                Anchor("elbow" + i, f, 0f, 0f);
            }
            Anchor("brow", head, 0f, 11.25f);
            // thứ tự mọc theo phase: dễ với tới trước
            string[] order = { "hand0", "hand1", "rib0", "rib1", "brow", "shoulder0", "shoulder1", "elbow0", "elbow1" };
            var weak = new ColossusWeakPoint[order.Length];
            Transform points = Node("WeakPoints", root);
            for (int i = 0; i < order.Length; i++)
            {
                GameObject w = Obj("Weak_" + order[i], points, e.x, e.y);
                var ct = w.AddComponent<CombatTarget>();
                ct.SetSize(new Vector2(3.4f, 3.4f));
                bool front = order[i].StartsWith("hand") || order[i].StartsWith("elbow");
                int so = front ? SortOrder.Hazard : order[i].StartsWith("rib") ? Back + 5 : Back + 10;
                SpriteRenderer on = Part("On", "weak", w.transform, 0f, 1.7f, -0.3f, so), off = Part("Off", "weak_off", w.transform, 0f, 1.7f, -0.3f, so);
                weak[i] = w.AddComponent<ColossusWeakPoint>();
                weak[i].Configure(anchors[order[i]], on, off, Shine(w.transform, 0f, 1.7f, 9f, new Color(0.45f, 0.95f, 1f, 0.55f), so + 1));
            }
            var core = Obj("CoreTarget", root, e.x, e.y);
            var target = core.AddComponent<CombatTarget>();
            target.SetSize(new Vector2(9f, 7f));
            core.AddComponent<CombatTargetFx>();
            SpriteRenderer beam = Still(root, "Breath", "fx_beam", e.x, e.y, -0.3f, SortOrder.Player + 1, true);
            beam.color = look.beam;
            SpriteRenderer halo = Shine(root, 0f, 0f, 10f, new Color(0.8f, 0.76f, 1f, 0.5f), SortOrder.Player - 1);
            Transform gates = Node("BossGates", s_actors);
            var list = new List<Transform> { ArenaGate(gates, e.x0 + 1f, FloorAt(e.x0 + 1f, e.y + 1f)) };
            LevelEnt after = s_l.ents.FirstOrDefault(q => q.t == "gate" && q.kind == "arena");
            list.Add(ArenaGate(gates, after != null ? after.x : e.x1 - 1f, e.y));
            g.AddComponent<ColossusBoss>().Configure(tuning, target, list.ToArray(), e.x0, e.x1, body, head, jaw, door, arms, weak, coreGlow, beam, eyes, halo);
            // lùi máy quay cho thấy trọn người nó
            Obj("BossVista", s_actors, e.x, e.y).AddComponent<VistaZoneTrigger>().Configure(new Rect(e.x0 + 2f, e.y - 4f, e.x1 - e.x0 - 4f, 56f), 0.35f);
            foreach (float lx in new[] { -30f, 0f, 30f }) Light(e.x + lx, e.y + 6f, 30f, look.light, 0.4f);
            Light(e.x, e.y + 26f, 34f, Color.Lerp(look.light, Color.white, 0.4f), 0.4f);
        }
    }
}
