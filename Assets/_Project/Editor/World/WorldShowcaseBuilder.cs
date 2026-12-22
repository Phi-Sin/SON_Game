using System.Collections.Generic;
using System.IO;
using SON.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.World
{
    /// <summary>
    /// P7-01: dựng bộ nền thế giới từ <c>Art/World/&lt;Vùng&gt;/manifest.json</c> (sinh bởi <c>Tools/son-world</c>) thành prefab,
    /// đặt âm nền lặp, rồi dựng scene <c>World_Showcase</c>: một dải đất dài cho SON chạy, đổi vùng bằng phím [ ], phím R
    /// chuyển một vùng sang bản đã giải phóng (thư mục <c>&lt;Vùng&gt;_Restored</c>).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // chỉ có bảng hằng
    public static class WorldShowcaseBuilder
    {
        public const string ArtDir = "Assets/_Project/Art/World";
        public const string AmbienceDir = "Assets/_Project/Audio/Ambience";
        public const string ScenePath = "Assets/_Project/Scenes/World_Showcase.unity";

        /// <summary>Thứ tự trong scene: thư mục tranh, nhãn, âm nền, âm lượng. Vùng nào có thư mục <c>&lt;folder&gt;_Restored</c>
        /// thì có thêm bản đã giải phóng, âm nền <c>&lt;ambience&gt;_Restored</c>.</summary>
        public static readonly (string folder, string label, string ambience, float volume)[] Regions =
        {
            ("Hub_Stage0", "Thung Lũng Lõi — giai đoạn 0 (đất hoang)", "Amb_Hub_Ash", 0.6f),
            ("Hub_Stage1", "Thung Lũng Lõi — giai đoạn 1 (sau Kim: vòm bạc)", "Amb_Hub_Ash", 0.5f),
            ("Hub_Stage2", "Thung Lũng Lõi — giai đoạn 2 (sau Mộc: cỏ, cây, hoa)", "Amb_Hub_Alive", 0.5f),
            ("Hub_Stage3", "Thung Lũng Lõi — giai đoạn 3 (sau Thổ: đá, pha lê hổ phách)", "Amb_Hub_Alive", 0.55f),
            ("Hub_Stage4", "Thung Lũng Lõi — giai đoạn 4 (sau Thủy: thác, suối, hồ sen)", "Amb_Hub_Alive", 0.6f),
            ("Hub_Stage5", "Thung Lũng Lõi — giai đoạn 5 (sau Hỏa: trời vàng, hoa lõi nở)", "Amb_Hub_Alive", 0.65f),
            ("Biome_Kim", "Kim — Phế Đô Giả Kim", "Amb_Kim", 0.6f),
            ("Biome_Moc", "Mộc — Rừng Nguyên Sinh Cổ Thụ", "Amb_Moc", 0.6f),
            ("Biome_Tho", "Thổ — Dãy Núi Vạn Động", "Amb_Tho", 0.6f),
            ("Biome_Thuy", "Thủy — Lưu Vực Mưa", "Amb_Thuy", 0.6f),
            ("Biome_Hoa", "Hỏa — Đỉnh Hỏa Diệm", "Amb_Hoa", 0.65f),
        };

        public const string RestoredSuffix = "_Restored";

        static GameObject ImportFolder(string folder)
        {
            string manifest = $"{ArtDir}/{folder}/manifest.json";
            if (!File.Exists(manifest)) return null;
            return WorldManifestImporter.Import(manifest, $"{WorldManifestImporter.PrefabDir}/{folder}.prefab", new WorldManifestImporter.Options());
        }

        [MenuItem("SON/World/Build World Showcase (import all regions)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>Nạp mọi manifest có mặt thành prefab; trả về số vùng đã nạp.</summary>
        public static List<WorldShowcase.Entry> ImportAll()
        {
            var list = new List<WorldShowcase.Entry>();
            foreach (var (folder, label, ambience, volume) in Regions)
            {
                var prefab = ImportFolder(folder);
                if (prefab == null) { Debug.LogWarning($"[SON] Chưa có {ArtDir}/{folder}/manifest.json, bỏ qua."); continue; }
                var restored = ImportFolder(folder + RestoredSuffix);
                list.Add(new WorldShowcase.Entry
                {
                    label = label, prefab = prefab, ambience = LoadAmbience(ambience), volume = volume,
                    restoredPrefab = restored, restoredAmbience = restored != null ? LoadAmbience(ambience + RestoredSuffix) : null,
                });
            }
            return list;
        }

        static AudioClip LoadAmbience(string name)
        {
            string path = $"{AmbienceDir}/{name}.wav";
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) { Debug.LogWarning($"[SON] Thiếu âm nền {path}"); return null; }
            var s = imp.defaultSampleSettings;
            if (imp.forceToMono || !imp.loadInBackground || s.loadType != AudioClipLoadType.Streaming || s.compressionFormat != AudioCompressionFormat.Vorbis)
            {
                imp.forceToMono = false;
                imp.loadInBackground = true;
                s.loadType = AudioClipLoadType.Streaming;   // vòng dài: đọc dần, không nằm hết trong RAM
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        public static Scene Build()
        {
            var entries = ImportAll();
            GreyboxKit.Build();

            EditorSceneManager.OpenScene(GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g);

            GameObject Root(string name)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                return go;
            }

            var geo = Root("Geometry").transform;
            for (float x = -48f; x < 50f; x += 16f)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(GreyboxKit.Load("Ground_16x4"), scene);
                g.transform.SetParent(geo, false);
                g.transform.position = new Vector3(x, -4f, 0f);
            }
            Root("CameraRoom").AddComponent<CameraRoom>().SetBounds(Rect.MinMaxRect(-48f, -6f, 48f, 30f));
            var spawn = Root("PlayerSpawn");
            spawn.transform.position = new Vector3(0f, 0f, 0f);
            spawn.AddComponent<PlayerSpawnPoint>();

            var show = Root("WorldShowcase").AddComponent<WorldShowcase>();
            show.SetEntries(entries.ToArray());

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            GreyboxRoomsBuilder.AddToBuildSettings(ScenePath);
            Debug.Log($"[SON] World Showcase: {entries.Count} vùng → {ScenePath}");
            return scene;
        }
    }
}
