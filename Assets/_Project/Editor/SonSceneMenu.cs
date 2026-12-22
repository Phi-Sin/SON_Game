using UnityEditor;
using UnityEditor.SceneManagement;

namespace SON.EditorTools
{
    /// <summary>Lối tắt mở các scene nền móng (luôn kèm PersistentCore có SON, camera, hệ thống).</summary>
    public static class SonSceneMenu
    {
        const string PersistentCore = "Assets/_Project/Scenes/PersistentCore.unity";
        const string SandboxGreybox = "Assets/_Project/Scenes/Sandbox_Greybox.unity";
        const string GreyboxRooms = "Assets/_Project/Scenes/Greybox_Rooms.unity";
        const string ArtBenchmark = "Assets/_Project/Scenes/ArtBenchmark.unity";
        const string CombatArena = "Assets/_Project/Scenes/Combat_Arena.unity";
        const string EnemyArena = "Assets/_Project/Scenes/Enemy_Arena.unity";
        const string BossArena = "Assets/_Project/Scenes/Boss_Arena.unity";
        const string TraversalGallery = "Assets/_Project/Scenes/Traversal_Gallery.unity";

        [MenuItem("SON/Scenes/Open Traversal Gallery (Core + phòng khóa–chìa)", priority = -4)]
        static void OpenTraversalGallery() => Open(TraversalGallery);

        [MenuItem("SON/Scenes/Open Boss Arena (Core + phòng Boss thử)", priority = -3)]
        static void OpenBossArena() => Open(BossArena);

        [MenuItem("SON/Scenes/Open Enemy Arena (Core + phòng thử quái)", priority = -2)]
        static void OpenEnemyArena() => Open(EnemyArena);

        [MenuItem("SON/Scenes/Open Combat Arena (Core + phòng hình nộm)", priority = -1)]
        static void OpenArena() => Open(CombatArena);

        [MenuItem("SON/Scenes/Open Greybox Rooms (Core + 4 phòng)", priority = 0)]
        static void OpenRooms() => Open(GreyboxRooms);

        [MenuItem("SON/Scenes/Open Sandbox (Core + Greybox)", priority = 1)]
        static void OpenSandbox() => Open(SandboxGreybox);

        [MenuItem("SON/Scenes/Open Art Benchmark (Core + Benchmark)", priority = 2)]
        static void OpenBenchmark() => Open(ArtBenchmark);

        [MenuItem("SON/Scenes/Open World Showcase (Core + Thung Lũng Lõi + 5 vùng)", priority = 3)]
        static void OpenWorldShowcase()
        {
            if (!System.IO.File.Exists(SON.EditorTools.World.WorldShowcaseBuilder.ScenePath)) SON.EditorTools.World.WorldShowcaseBuilder.Build();
            else Open(SON.EditorTools.World.WorldShowcaseBuilder.ScenePath);
        }

        static void Open(string content)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(PersistentCore, OpenSceneMode.Single);
            EditorSceneManager.OpenScene(content, OpenSceneMode.Additive);
        }
    }
}
