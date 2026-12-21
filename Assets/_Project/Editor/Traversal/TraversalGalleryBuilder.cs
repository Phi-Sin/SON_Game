using System.IO;
using SON.Core;
using SON.EditorTools.Combat;
using SON.EditorTools.Enemies;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Player;
using SON.Traversal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.Traversal
{
    /// <summary>
    /// GĐ3 tuần 1 (P3-01..03, P3-07): dựng phòng thử khóa–chìa <c>Traversal_Gallery</c> theo ma trận §3.3 (hình giữ chỗ).
    /// SON vào phòng chỉ có Lướt + Tàn Hỏa, đi lần lượt: chốt thép (đánh Hỏa) → nhận Bám Tường + Kim → leo vách →
    /// rào dây leo (đánh Kim) → nhận Móc Dây Leo + Nhảy Kép + Mộc → đu qua vực 48 u → tảng đá (đánh Mộc) →
    /// nhận Đập Đất + Cột Hổ Phách + Thổ → đập xuyên sàn nứt xuống hang dưới (Tinh Anh để thử vỡ vỏ, chỗ thử Cột Hổ Phách)
    /// → (tuần 2) nhận Thủy → hồ nước lặn qua hầm có dòng chảy xiết → giếng giọt sương Tidal Bash lên Vùng Hỏa →
    /// đánh Thủy làm nguội hồ dung nham → nhận Lướt Khí Nóng + Chân Hỏa → luồng khí nóng qua vực → bậc Chân Hỏa.
    /// Tạo luôn dữ liệu (bộ kỹ năng bắt đầu, thông số kỹ năng) và gắn PlayerAbilities + TraversalAbilities vào prefab SON.
    /// Chạy lại là dựng lại từ đầu.
    /// </summary>
    public static class TraversalGalleryBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Traversal_Gallery.unity";
        public const string StartLoadoutPath = "Assets/_Project/Data/Player/AbilityLoadout_Start.asset";
        public const string SettingsPath = "Assets/_Project/Data/Player/TraversalAbilities_Default.asset";
        const string MatDir = "Assets/_Project/Art/Materials/";

        [MenuItem("SON/Traversal/Build Traversal Gallery (phòng thử khóa–chìa)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static AbilityLoadoutSO EnsureStartLoadout()
        {
            var l = AssetDatabase.LoadAssetAtPath<AbilityLoadoutSO>(StartLoadoutPath);
            if (l == null)
            {
                l = ScriptableObject.CreateInstance<AbilityLoadoutSO>();
                AssetDatabase.CreateAsset(l, StartLoadoutPath);
            }
            l.abilities = Ability.Dash;
            l.elements = new[] { ElementType.Hoa };
            EditorUtility.SetDirty(l);
            return l;
        }

        public static TraversalAbilitySO EnsureSettings()
        {
            var s = AssetDatabase.LoadAssetAtPath<TraversalAbilitySO>(SettingsPath);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<TraversalAbilitySO>();
                AssetDatabase.CreateAsset(s, SettingsPath);
            }
            s.slamVfx = PixelfxImporter.LoadClip("slam_impact");
            s.breakVfx = PixelfxImporter.LoadClip("shatter_tho");
            s.pillarVfx = PixelfxImporter.LoadClip("pillar_rise");
            s.bloomJumpVfx = PixelfxImporter.LoadClip("bloom_jump");
            s.latchVfx = PixelfxImporter.LoadClip("hit_moc");
            s.pickupVfx = PixelfxImporter.LoadClip("collect");
            s.deniedVfx = PixelfxImporter.LoadClip("guard_block");
            s.splashVfx = PixelfxImporter.LoadClip("water_splash");
            s.hydroDashVfx = PixelfxImporter.LoadClip("hydro_dash");
            s.glideVfx = PixelfxImporter.LoadClip("glide_open");
            s.solarVfx = PixelfxImporter.LoadClip("solar_burst");
            s.lavaCoolVfx = PixelfxImporter.LoadClip("lava_cool");
            s.lavaCrustMaterial = EnemyArenaBuilder.Lit(MatDir + "M_LavaCrust_Placeholder.mat", new Color(0.24f, 0.2f, 0.22f));
            s.pillarMaterial = EnemyArenaBuilder.Lit(MatDir + "M_AmberPillar_Placeholder.mat", new Color(1f, 0.72f, 0.3f));
            s.ropeMaterial = EnemyArenaBuilder.Lit(MatDir + "M_VineRope_Placeholder.mat", new Color(0.4f, 0.78f, 0.25f), true);
            EditorUtility.SetDirty(s);
            return s;
        }

        /// <summary>Gắn PlayerAbilities (mặc định mở hết) + TraversalAbilities vào prefab SON.</summary>
        public static void EnsurePlayerTraversal(TraversalAbilitySO settings)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CombatArenaBuilder.PlayerPrefabPath);
            try
            {
                if (root.GetComponent<PlayerAbilities>() == null) root.AddComponent<PlayerAbilities>();
                var t = root.GetComponent<TraversalAbilities>();
                if (t == null) t = root.AddComponent<TraversalAbilities>();
                var so = new SerializedObject(t);
                so.FindProperty("settings").objectReferenceValue = settings;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CombatArenaBuilder.PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static Scene Build()
        {
            // phòng quái dựng trước: kit, VFX, prefab SON (chiến đấu, máu, túi), Đài Hoa Nhụy, Tinh Anh
            EnemyArenaBuilder.Build();
            var loadout = EnsureStartLoadout();
            var settings = EnsureSettings();
            EnsurePlayerTraversal(settings);
            var shrinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyArenaBuilder.ShrinePrefabPath);
            var elitePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyArenaBuilder.ElitePrefabPath);
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g);

            var b = new GreyboxRoomsBuilder.Builder(scene);

            // --- Nền dưới (y = 0): phòng 1 Tàn Hỏa + chân vách Kim ---
            for (float x = -16f; x < 34f; x += 16f) b.Place("Ground_16x4", x, -4f);
            b.Place("Ground_16x4", 34f, -4f);
            for (float y = 0f; y < 30f; y += 6f) b.Place("Wall_1x6", -17f, y);
            // vách Kim: mặt đứng liền x = 50 từ 0 lên 12
            b.Place("Pillar_2x8", 50f, 0f);

            // --- Tầng trên (y = 12): đỉnh vách → rào dây leo → nhận Mộc → vực 48 u → tảng đá → nhận Thổ → sàn nứt ---
            foreach (float x in new[] { 50f, 66f, 74f }) b.Place("Ground_16x4", x, 8f);            // 50..90
            foreach (float x in new[] { 138f, 152f }) b.Place("Ground_16x4", x, 8f);              // 138..168
            var cracked = b.Place("Slab_8x1", 168f, 11f);                                        // 168..176 sàn nứt
            foreach (float x in new[] { 176f, 184f }) b.Place("Ground_16x4", x, 8f);              // 176..200
            b.Place("Wall_1x6", 200f, 12f);
            b.Place("Wall_1x6", 200f, 18f);
            for (float x = 50f; x < 226f; x += 8f) b.Place("Slab_8x1", x, 24f);                  // trần y = 24

            // --- Hang dưới (y = 0, trần là tầng trên) ---
            b.Place("Pillar_2x8", 138f, 0f);                                                     // chắn vực, không lách xuống được
            for (float x = 138f; x < 226f; x += 16f) b.Place("Ground_16x4", x, -4f);
            b.Place("Ground_16x4", 212f, -4f);
            for (float y = 6f; y < 24f; y += 6f) b.Place("Wall_1x6", 226f, y);                   // cửa thấp sang Vùng Thủy
            b.Place("Slab_8x1", 208f, 14f);                                                      // bậc cao thử Cột Hổ Phách

            // --- GĐ3 tuần 2 · Vùng Thủy (x 226..356): hồ nước, vách ngăn chỉ lặn qua hầm dưới, dòng chảy xiết ---
            b.Place("Ground_16x4", 226f, -4f);                                                   // bờ trái 226..242
            for (float x = 242f; x < 306f; x += 16f) b.Place("Ground_16x4", x, -16f);            // đáy hồ y = -12
            foreach (float y in new[] { -12f, -6f }) { b.Place("Wall_1x6", 241f, y); b.Place("Wall_1x6", 304f, y); }
            foreach (float y in new[] { -6f, 2f, 10f, 18f }) b.Place("Pillar_2x8", 270f, y);     // vách ngăn 270..272, hầm y -12..-6
            for (float x = 226f; x < 338f; x += 8f) b.Place("Slab_8x1", x, 24f);                 // trần
            foreach (float x in new[] { 304f, 320f, 336f, 340f }) b.Place("Ground_16x4", x, -4f); // bờ phải 304..356
            // giếng Tidal Bash (x 340..356): chỉ có giọt sương, không có vách để bám
            b.Dew(343f, 7f);
            b.Dew(346f, 14f);
            b.Dew(349f, 21f);
            b.Dew(352f, 28f);

            // --- Vùng Hỏa (y = 30): hồ dung nham dưới trần thấp → nhận Hỏa → vực khí nóng → gờ xa → bậc Chân Hỏa ---
            foreach (float x in new[] { 356f, 368f }) b.Place("Ground_16x4", x, 26f);            // gờ 356..384
            foreach (float x in new[] { 384f, 400f, 408f }) b.Place("Ground_16x4", x, 22f);      // đáy hồ dung nham y = 26
            for (float x = 384f; x < 424f; x += 8f) b.Place("Slab_8x1", x, 33.5f);               // trần thấp: không nhảy qua được
            foreach (float x in new[] { 424f, 434f }) b.Place("Ground_16x4", x, 26f);            // 424..450
            foreach (float x in new[] { 450f, 466f, 474f }) b.Place("Ground_16x4", x, -4f);      // đáy vực có dung nham
            foreach (float x in new[] { 490f, 498f }) b.Place("Ground_16x4", x, 32f);            // gờ xa 490..514, mặt y = 36
            foreach (float x in new[] { 515f, 523f }) b.Place("Slab_8x1", x, 52f);               // bậc Chân Hỏa 515..531, mặt y = 53
            foreach (float x in new[] { 514f, 530f }) b.Place("Ground_16x4", x, -4f);            // đáy cuối phòng
            foreach (float y in new[] { 0f, 8f, 16f, 24f, 32f, 40f, 48f, 56f }) b.Place("Pillar_2x8", 544f, y); // tường cuối

            b.Room("Room_TraversalGallery", -17f, 547f, -20f, 66f);
            b.Spawn(new Vector2(-10f, 0.5f));

            var actors = new GameObject("Actors");
            SceneManager.MoveGameObjectToScene(actors, scene);
            GameObject Put(GameObject prefab, string name, float x, float y)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.name = name;
                go.transform.SetParent(actors.transform, false);
                go.transform.position = new Vector3(x, y, 0f);
                return go;
            }
            Put(shrinePrefab, "BloomShrine_Start", -5f, 0f);
            Put(shrinePrefab, "BloomShrine_Cliff", 56f, 12f);
            Put(shrinePrefab, "BloomShrine_FarLedge", 142f, 12f);
            Put(shrinePrefab, "BloomShrine_Cave", 146f, 0f);
            Put(elitePrefab, "TinhAnh_KhienThiet", 186f, 0f);
            Put(shrinePrefab, "BloomShrine_Thuy", 312f, 0f);
            Put(shrinePrefab, "BloomShrine_Hoa", 430f, 30f);

            var gates = new GameObject("Gates").transform;
            gates.SetParent(actors.transform, false);
            var steel = EnemyArenaBuilder.Lit(MatDir + "M_GateSteel_Placeholder.mat", new Color(0.42f, 0.46f, 0.56f));
            var hot = EnemyArenaBuilder.Lit(MatDir + "M_GateLatch_Placeholder.mat", new Color(1f, 0.45f, 0.15f), true);
            var vine = EnemyArenaBuilder.Lit(MatDir + "M_GateVine_Placeholder.mat", new Color(0.28f, 0.62f, 0.25f));
            var rock = EnemyArenaBuilder.Lit(MatDir + "M_GateRock_Placeholder.mat", new Color(0.5f, 0.44f, 0.38f));
            var crack = EnemyArenaBuilder.Lit(MatDir + "M_GateCrack_Placeholder.mat", new Color(0.2f, 0.14f, 0.1f));
            var amber = EnemyArenaBuilder.Lit(MatDir + "M_GateCracked_Placeholder.mat", new Color(0.78f, 0.6f, 0.36f));

            // 1. Chốt thép: đánh hệ Hỏa (Tàn Hỏa Sơ Khai mở cửa vào Vùng Kim)
            var g1 = Gate(gates, "Gate_ChotThep_Hoa", new Vector2(30f, 0f), new Vector2(1.6f, 12f), steel, GateKey.ElementStrike, ElementType.Hoa,
                "Nung chảy chốt thép!", "hoa_blast");
            EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Latch", g1.transform, new Vector3(0f, 1.8f, -0.9f), new Vector3(1.2f, 1.4f, 0.6f), hot);
            // 2. Rào dây leo: đánh hệ Kim (cắt dây leo vào Vùng Mộc)
            var g2 = Gate(gates, "Gate_RaoDayLeo_Kim", new Vector2(70f, 12f), new Vector2(1.4f, 12f), vine, GateKey.ElementStrike, ElementType.Kim,
                "Cắt đứt rào dây leo!", "shatter_moc");
            for (int i = 0; i < 3; i++)
                EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Vine_" + i, g2.transform, new Vector3(-0.5f + i * 0.5f, 6f, -0.9f), new Vector3(0.18f, 12f, 0.3f), crack);
            // 3. Tảng đá: đánh hệ Mộc (rễ phá đá vào Vùng Thổ)
            var g3 = Gate(gates, "Gate_TangDa_Moc", new Vector2(149.5f, 12f), new Vector2(3f, 12f), rock, GateKey.ElementStrike, ElementType.Moc,
                "Rễ cây phá vỡ tảng đá!", "shatter_tho");
            EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Crack", g3.transform, new Vector3(0f, 5f, -1.6f), new Vector3(0.2f, 7f, 0.2f), crack);
            // 4. Sàn nứt: Đập Đất Địa Chấn (rơi xuống Vùng Thủy)
            Object.DestroyImmediate(cracked);
            var g4 = Gate(gates, "Gate_SanNut_Tho", new Vector2(172f, 11f), new Vector2(8f, 1f), amber, GateKey.SeismicSlam, ElementType.Tho,
                "Sàn nứt vỡ toang!", "shatter_tho");
            for (int i = 0; i < 3; i++)
                EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Crack_" + i, g4.transform, new Vector3(-2.6f + i * 2.6f, 0.5f, -2.05f), new Vector3(0.15f, 1.02f, 0.1f), crack);

            // --- Điểm nhận kỹ năng ---
            var picks = new GameObject("AbilityPickups").transform;
            picks.SetParent(actors.transform, false);
            Pickup(picks, "Pickup_Kim", new Vector2(40f, 1.8f), Ability.WallCling, ElementType.Kim, "Bám Tường Từ Tính + Nguyên Tố Kim", settings);
            Pickup(picks, "Pickup_Moc", new Vector2(80f, 13.8f), Ability.VineGrapple | Ability.BloomJump, ElementType.Moc,
                "Móc Dây Leo + Nhảy Kép Nở Hoa + Nguyên Tố Mộc", settings);
            Pickup(picks, "Pickup_Tho", new Vector2(159f, 13.8f), Ability.SeismicSlam | Ability.AmberPillar, ElementType.Tho,
                "Đập Đất Địa Chấn + Dựng Cột Hổ Phách + Nguyên Tố Thổ", settings);
            Pickup(picks, "Pickup_Thuy", new Vector2(234f, 1.8f), Ability.TidalBash | Ability.HydroDash, ElementType.Thuy,
                "Lặn Sâu & Lướt Nước + Tidal Bash + Nguyên Tố Thủy", settings);
            Pickup(picks, "Pickup_Hoa", new Vector2(442f, 31.8f), Ability.ThermalGlide | Ability.SolarAwakening, ElementType.Hoa,
                "Lướt Khí Nóng + Chân Hỏa Hoàn Mỹ", settings);

            // --- Nước, dung nham, luồng khí nóng ---
            var env = new GameObject("Environment").transform;
            env.SetParent(actors.transform, false);
            var waterMat = EnemyArenaBuilder.Lit(MatDir + "M_Water_Placeholder.mat", new Color(0.13f, 0.45f, 0.75f));
            var lavaMat = EnemyArenaBuilder.Lit(MatDir + "M_Lava_Placeholder.mat", new Color(1f, 0.42f, 0.16f), true);
            var heatMat = EnemyArenaBuilder.Lit(MatDir + "M_Updraft_Placeholder.mat", new Color(1f, 0.66f, 0.3f), true);
            Water(env, "Water_HoNgam", new Rect(242f, -12f, 62f, 11f), Vector2.zero, waterMat);
            Water(env, "Water_DongChayXiet", new Rect(262f, -12f, 18f, 6f), new Vector2(-7f, 0f), null);
            Lava(env, "Lava_HoDungNham", new Rect(384f, 26f, 40f, 3f), new Vector2(362f, 30.2f), lavaMat, settings);
            Lava(env, "Lava_DayVuc", new Rect(450f, 0f, 40f, 1f), new Vector2(444f, 30.2f), lavaMat, settings);
            var draft = new GameObject("ThermalUpdraft");
            draft.transform.SetParent(env, false);
            var column = new Rect(454f, 0f, 10f, 60f);
            draft.AddComponent<ThermalUpdraft>().Configure(column, 40f);
            for (int i = 0; i < 4; i++)
                EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Heat_Placeholder_" + i, draft.transform,
                    new Vector3(455.2f + i * 2.5f, 30f, 1.6f), new Vector3(0.12f, 60f, 0.12f), heatMat);

            // --- Nụ hoa neo trên vực (90..138) ---
            var bud = EnemyArenaBuilder.Lit(MatDir + "M_GrappleBud_Placeholder.mat", new Color(0.96f, 0.55f, 0.75f), true);
            var anchors = new GameObject("GrappleAnchors").transform;
            anchors.SetParent(actors.transform, false);
            foreach (float x in new[] { 97f, 111f, 125f })
            {
                var a = new GameObject("GrappleBud_" + x);
                a.transform.SetParent(anchors, false);
                a.transform.position = new Vector3(x, 19.5f, 0f);
                EnemyArenaBuilder.Primitive(PrimitiveType.Sphere, "Bud_Placeholder", a.transform, Vector3.zero, Vector3.one * 0.9f, bud);
                EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Stem_Placeholder", a.transform, new Vector3(0f, 2.3f, 0.2f), new Vector3(0.12f, 4f, 0.12f), vine);
                a.AddComponent<GrappleAnchor>();
            }

            // --- Biển chỉ dẫn ---
            var signs = new GameObject("Signs").transform;
            signs.SetParent(actors.transform, false);
            Sign(signs, new Vector2(8f, 7f), "1 · TÀN HỎA\nĐánh chốt thép bằng hệ Hỏa (J)");
            Sign(signs, new Vector2(42f, 7f), "2 · KIM: nhận Bám Tường\nGiữ Ctrl sát vách + W để leo");
            Sign(signs, new Vector2(62f, 19f), "Cắt rào dây leo bằng hệ Kim (phím 4)");
            Sign(signs, new Vector2(84f, 19.5f), "3 · MỘC: Móc Dây Leo + Nhảy Kép\nGiữ L gần nụ hoa hồng để đu, thả để văng");
            Sign(signs, new Vector2(144f, 20f), "Phá đá bằng hệ Mộc (phím 1)");
            Sign(signs, new Vector2(163f, 19.5f), "4 · THỔ: Đập Đất + Cột Hổ Phách\nTrên không: S + Shift đập xuyên sàn nứt");
            Sign(signs, new Vector2(172f, 6f), "Đập Đất cạnh Tinh Anh: choáng, vỡ vỏ chắn");
            Sign(signs, new Vector2(212f, 7f), "Cột Hổ Phách: đứng trên đất, S + Shift");
            Sign(signs, new Vector2(236f, 8f), "5 · THỦY: Lặn Sâu + Lướt Nước + Tidal Bash\nChưa có Lặn Sâu thì chỉ nổi; lặn qua hầm dưới vách");
            Sign(signs, new Vector2(284f, 4f), "Dòng chảy xiết trong hầm: Shift để Lướt Nước");
            Sign(signs, new Vector2(326f, 8f), "Giếng giọt sương: Tidal Bash (giữ L) lên vách cao Vùng Hỏa");
            Sign(signs, new Vector2(372f, 37f), "Đánh hệ Thủy (phím 5) xuống dung nham: nguội thành đá");
            Sign(signs, new Vector2(440f, 37f), "6 · HỎA: Lướt Khí Nóng + Chân Hỏa\nGiữ Ctrl trên không để lướt, vào luồng khí nóng để bay lên");
            Sign(signs, new Vector2(502f, 42f), "Chân Hỏa: nhảy hết lượt rồi W + Shift");
            Sign(signs, new Vector2(524f, 58f), "HẾT · đường xuống Tâm Địa Cầu (GĐ sau)");

            var loadoutGo = new GameObject("SceneAbilityLoadout");
            SceneManager.MoveGameObjectToScene(loadoutGo, scene);
            loadoutGo.AddComponent<SceneAbilityLoadout>().Configure(loadout);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            GreyboxRoomsBuilder.AddToBuildSettings(ScenePath);
            return scene;
        }

        static GameObject Gate(Transform parent, string name, Vector2 bottomCenter, Vector2 size, Material mat, GateKey key, ElementType e,
            string notice, string vfx)
        {
            var go = new GameObject(name) { layer = GreyboxKit.WorldLayer };
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(bottomCenter.x, bottomCenter.y, 0f);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, size.y * 0.5f, 0f);
            col.size = new Vector3(size.x, size.y, 4f);
            var body = EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Body_Placeholder", go.transform, new Vector3(0f, size.y * 0.5f, 0f),
                new Vector3(size.x, size.y, 4f), mat);
            body.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var gate = go.AddComponent<ElementGate>();
            gate.Configure(key, e, notice, PixelfxImporter.LoadClip(vfx), PixelfxImporter.LoadClip("guard_block"));
            return go;
        }

        static void Water(Transform parent, string name, Rect area, Vector2 current, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<WaterVolume>().Configure(area, current);
            if (mat == null) return;
            var body = EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Water_Placeholder", go.transform,
                new Vector3(area.center.x, area.center.y, 1.6f), new Vector3(area.width, area.height, 0.4f), mat);
            body.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var surf = EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Surface_Placeholder", go.transform,
                new Vector3(area.center.x, area.yMax - 0.06f, -1.2f), new Vector3(area.width, 0.12f, 0.12f), mat);
            surf.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Lava(Transform parent, string name, Rect area, Vector2 respawn, Material mat, TraversalAbilitySO s)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<LavaPool>().Configure(area, respawn, GreyboxKit.WorldLayer, s.lavaCrustMaterial, s.lavaCoolVfx);
            var body = EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Lava_Placeholder", go.transform,
                new Vector3(area.center.x, area.center.y, 0f), new Vector3(area.width, area.height, 3.8f), mat);
            body.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Pickup(Transform parent, string name, Vector2 at, Ability a, ElementType e, string label, TraversalAbilitySO s)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var mat = EnemyArenaBuilder.Lit(MatDir + "M_AbilityPickup_" + e + "_Placeholder.mat", Elements.Color(e), true);
            var v = EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Orb_Placeholder", go.transform, Vector3.zero, Vector3.one * 0.9f, mat);
            v.transform.localRotation = Quaternion.Euler(35f, 45f, 0f);
            go.AddComponent<AbilityPickup>().Configure(a, e, label, s.pickupVfx, v.transform);
        }

        static void Sign(Transform parent, Vector2 at, string text)
        {
            var go = new GameObject("Sign");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, at.y, 1.5f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 48;
            tm.characterSize = 0.09f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.92f, 0.7f);
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }
    }
}
