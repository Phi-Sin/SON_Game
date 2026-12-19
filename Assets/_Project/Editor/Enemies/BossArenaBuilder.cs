using System.IO;
using SON.Combat;
using SON.EditorTools.Combat;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Enemies;
using SON.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.Enemies
{
    /// <summary>
    /// GĐ2 tuần 4 (P2-14): dựng phòng Boss thử <c>Boss_Arena</c> (hình giữ chỗ): sàn phẳng 96 u chia 6 dải gai,
    /// 3 bục đá ẩn trên trần hạ xuống ở phase 2, lõi Bash (tắt sẵn) cho cửa sổ phản công phase 3, Đài Hoa Nhụy ở đầu phòng.
    /// Chạy lại là dựng lại từ đầu.
    /// </summary>
    public static class BossArenaBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Boss_Arena.unity";
        public const string BossPrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_Boss_KySinhThietLan.prefab";
        const string WarnMatPath = "Assets/_Project/Art/Materials/M_HazardWarn_Placeholder.mat";
        const string CoreMatPath = "Assets/_Project/Art/Materials/M_BossCore_Placeholder.mat";

        const float FloorMin = -48f, FloorMax = 48f;
        const int Strips = 6;

        [MenuItem("SON/Enemies/Build Boss Arena (phòng Boss thử)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static Scene Build()
        {
            // phòng quái thường dựng trước: đảm bảo kit, VFX, prefab SON (máu, túi), prefab Đài Hoa Nhụy
            EnemyArenaBuilder.Build();
            var tuning = CombatArenaBuilder.EnsureTuning();
            var bossDef = EnemyContentBuilder.EnsureBoss(false);
            var phases = EnemyContentBuilder.EnsureBossPhases(false);
            var bossPrefab = EnemyArenaBuilder.EnsureEnemyPrefab(tuning, bossDef, BossPrefabPath);
            var shrinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyArenaBuilder.ShrinePrefabPath);
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g);

            var b = new GreyboxRoomsBuilder.Builder(scene);
            for (float x = FloorMin; x < FloorMax; x += 16f) b.Place("Ground_16x4", x, -4f);
            for (float y = 0f; y < 26f; y += 6f)
            {
                b.Place("Wall_1x6", FloorMin - 1f, y);
                b.Place("Wall_1x6", FloorMax, y);
            }
            b.Room("Room_BossArena", FloorMin - 1f, FloorMax + 1f, -6f, 26f);
            b.Spawn(new Vector2(-42f, 0.5f));

            // phase 2: bục đá từ trên trần hạ xuống (bốn mép ra khỏi khung hình khi ẩn)
            var platforms = new[]
            {
                b.Place("Slab_8x1", -30f, 4.5f),
                b.Place("Slab_8x1", -4f, 7.5f),
                b.Place("Slab_8x1", 22f, 4.5f),
            };
            var shifts = new BossTerrainShift[platforms.Length];
            for (int i = 0; i < platforms.Length; i++)
            {
                platforms[i].name = "BossPlatform_" + i;
                shifts[i] = platforms[i].AddComponent<BossTerrainShift>();
                shifts[i].Configure(new Vector3(0f, 24f, 0f), 1.2f);
            }

            var actors = new GameObject("Actors");
            SceneManager.MoveGameObjectToScene(actors, scene);

            var shrine = (GameObject)PrefabUtility.InstantiatePrefab(shrinePrefab, scene);
            shrine.name = "BloomShrine_Boss";
            shrine.transform.SetParent(actors.transform, false);
            shrine.transform.position = new Vector3(-40f, 0f, 0f);

            // gai sàn: 6 dải, đợt chẵn / lẻ xen kẽ
            var warnMat = EnemyArenaBuilder.Lit(WarnMatPath, new Color(0.9f, 0.2f, 0.12f), true);
            var hazards = new BossArenaHazard[Strips];
            float w = (FloorMax - FloorMin) / Strips;
            for (int i = 0; i < Strips; i++)
            {
                var h = new GameObject("Hazard_" + i);
                h.transform.SetParent(actors.transform, false);
                h.transform.position = new Vector3(FloorMin + w * (i + 0.5f), 0f, 0f);
                var strip = EnemyArenaBuilder.Primitive(PrimitiveType.Cube, "Warn_Placeholder", h.transform, new Vector3(0f, 0.06f, -0.2f),
                    new Vector3(w - 0.4f, 0.12f, 2.4f), warnMat);
                hazards[i] = h.AddComponent<BossArenaHazard>();
                hazards[i].Configure(new Vector2(w, 3.5f), strip.GetComponent<Renderer>());
            }

            // lõi Bash phase 3 (tắt sẵn; Boss bật khi kiệt sức sau cú Đập)
            var core = (GameObject)PrefabUtility.InstantiatePrefab(GreyboxKit.Load(GreyboxKit.DewDrop), scene);
            core.name = "BossCore_Bash";
            core.transform.SetParent(actors.transform, false);
            core.transform.position = new Vector3(20f, 4.6f, 0f);
            core.transform.localScale = Vector3.one * 1.3f;
            core.GetComponent<Renderer>().sharedMaterial = EnemyArenaBuilder.Lit(CoreMatPath, new Color(0.55f, 0.85f, 1f), true);
            core.SetActive(false);

            var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, scene);
            boss.name = "Boss_KySinhThietLan";
            boss.transform.SetParent(actors.transform, false);
            boss.transform.position = new Vector3(20f, 0f, 0f);
            var ctl = boss.AddComponent<BossPhaseController>();
            ctl.Configure(phases, hazards, shifts, core.GetComponent<BashTarget>());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            GreyboxRoomsBuilder.AddToBuildSettings(ScenePath);
            return scene;
        }
    }
}
