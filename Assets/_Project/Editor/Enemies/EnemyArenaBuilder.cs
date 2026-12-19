using System.IO;
using SON.Combat;
using SON.EditorTools.Combat;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Enemies;
using SON.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.Enemies
{
    /// <summary>
    /// GĐ2 tuần 3: dựng phòng thử quái <c>Enemy_Arena</c>: 2 Đài Hoa Nhụy, Bacterian Vảy Bạc (Kim) đứng lẻ, trên bục và
    /// theo cặp, một hố có bậc giữa để thử rơi vực mất máu. Tạo prefab quái và prefab Đài Hoa Nhụy (hình giữ chỗ),
    /// gắn máu + túi đồ vào prefab SON. Chạy lại là dựng lại từ đầu.
    /// </summary>
    public static class EnemyArenaBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Enemy_Arena.unity";
        public const string EnemyPrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_BacterianVayBac.prefab";
        public const string ShrinePrefabPath = "Assets/_Project/Prefabs/World/BloomShrine.prefab";
        const string BodyMatPath = "Assets/_Project/Art/Materials/M_Dummy_Placeholder.mat";
        const string StoneMatPath = "Assets/_Project/Art/Materials/M_ShrineStone_Placeholder.mat";
        const string GlowMatPath = "Assets/_Project/Art/Materials/M_ShrineGlow_Placeholder.mat";
        const string EyeMatPath = "Assets/_Project/Art/Materials/M_EnemyEye_Placeholder.mat";

        [MenuItem("SON/Enemies/Build Enemy Arena (phòng thử quái)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        static Material Lit(string path, Color color, bool emissive = false)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                m = new Material(Shader.Find(emissive ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { enableInstancing = true };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static GameObject EnsureEnemyPrefab(CombatTuningSO tuning, EnemyDefinitionSO def)
        {
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(EnemyPrefabPath).Replace('\\', '/'));
            var root = new GameObject("Enemy_BacterianVayBac");
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                // thân + "mắt" lệch về phía trước để thấy hướng mặt (hình giữ chỗ tới GĐ6)
                Primitive(PrimitiveType.Capsule, "Body_Placeholder", visual, new Vector3(0f, 1.3f, 0f), new Vector3(1.5f, 1.3f, 1.2f),
                    AssetDatabase.LoadAssetAtPath<Material>(BodyMatPath));
                Primitive(PrimitiveType.Cube, "Eye_Placeholder", visual, new Vector3(0.55f, 1.85f, -0.55f), new Vector3(0.35f, 0.25f, 0.1f),
                    Lit(EyeMatPath, new Color(0.08f, 0.07f, 0.2f)));

                var target = root.AddComponent<CombatTarget>();
                var enemy = root.AddComponent<EnemyController>();
                enemy.Configure(def, tuning, 1 << GreyboxKit.WorldLayer);
                root.AddComponent<CombatTargetView>();
                root.AddComponent<CombatTargetFx>();
                var so = new SerializedObject(enemy);
                so.FindProperty("visual").objectReferenceValue = visual;
                so.ApplyModifiedPropertiesWithoutUndo();
                var tv = new SerializedObject(root.GetComponent<CombatTargetView>());
                tv.FindProperty("body").objectReferenceValue = visual.Find("Body_Placeholder").GetComponent<Renderer>();
                tv.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static GameObject EnsureShrinePrefab()
        {
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(ShrinePrefabPath).Replace('\\', '/'));
            var root = new GameObject("BloomShrine");
            try
            {
                Primitive(PrimitiveType.Cube, "Pedestal_Placeholder", root.transform, new Vector3(0f, 0.4f, 0.6f), new Vector3(2.8f, 0.8f, 1.6f),
                    Lit(StoneMatPath, new Color(0.33f, 0.32f, 0.42f)));
                Primitive(PrimitiveType.Cylinder, "Stem_Placeholder", root.transform, new Vector3(0f, 1.9f, 0.6f), new Vector3(0.35f, 1.1f, 0.35f),
                    Lit(StoneMatPath, new Color(0.33f, 0.32f, 0.42f)));
                var glow = Primitive(PrimitiveType.Sphere, "Bloom_Placeholder", root.transform, new Vector3(0f, 3.4f, 0.6f), new Vector3(1.8f, 1.1f, 1.8f),
                    Lit(GlowMatPath, Color.white, true));
                var shrine = root.AddComponent<BloomShrine>();
                shrine.Configure("shrine", new Vector2(3f, 4f), PixelfxImporter.LoadClip("shrine_bloom"), glow.GetComponent<Renderer>());
                return PrefabUtility.SaveAsPrefabAsset(root, ShrinePrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static Scene Build()
        {
            GreyboxKit.Build();
            var tuning = CombatArenaBuilder.EnsureTuning();
            PixelfxImporter.ImportAll();
            var vfx = CombatContentBuilder.EnsureVfxLibrary();
            var movesets = CombatContentBuilder.EnsureMovesets(false);
            var def = EnemyContentBuilder.EnsureKimEnemy(false);
            CombatArenaBuilder.EnsureDummyPrefab(tuning);
            var enemyPrefab = EnsureEnemyPrefab(tuning, def);
            var shrinePrefab = EnsureShrinePrefab();
            CombatArenaBuilder.EnsurePlayerCombat(tuning, vfx, movesets);
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g);

            var b = new GreyboxRoomsBuilder.Builder(scene);
            // nền: -64..0 và 16..112, hố 0..16 có bậc đá ở giữa (rơi vực = mất 15% máu, về chỗ đứng vững)
            for (float x = -64f; x < 0f; x += 16f) b.Place("Ground_16x4", x, -4f);
            for (float x = 16f; x < 112f; x += 16f) b.Place("Ground_16x4", x, -4f);
            b.Place("Slab_4x1", 6f, -1f);
            for (float y = 0f; y < 24f; y += 6f)
            {
                b.Place("Wall_1x6", -65f, y);
                b.Place("Wall_1x6", 112f, y);
            }
            // bục cao để thấy quái không tự bước khỏi mép
            b.Place("Slab_8x1", -16f, 3f);
            b.Room("Room_EnemyArena", -65f, 113f, -8f, 28f);
            b.Spawn(new Vector2(-58f, 0.5f));

            var actors = new GameObject("Actors");
            SceneManager.MoveGameObjectToScene(actors, scene);
            void Put(GameObject prefab, string name, float x, float y)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.name = name;
                go.transform.SetParent(actors.transform, false);
                go.transform.position = new Vector3(x, y, 0f);
            }

            Put(shrinePrefab, "BloomShrine_A", -52f, 0f);
            Put(enemyPrefab, "VayBac_Solo", -34f, 0f);
            Put(enemyPrefab, "VayBac_Ledge", -12f, 4f);
            Put(shrinePrefab, "BloomShrine_B", 22f, 0f);
            Put(enemyPrefab, "VayBac_PairA", 40f, 0f);
            Put(enemyPrefab, "VayBac_PairB", 44f, 0f);
            Put(enemyPrefab, "VayBac_Far", 84f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            GreyboxRoomsBuilder.AddToBuildSettings(ScenePath);
            return scene;
        }
    }
}
