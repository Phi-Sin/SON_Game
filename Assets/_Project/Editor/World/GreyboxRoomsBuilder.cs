using System.IO;
using System.Linq;
using SON.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.World
{
    /// <summary>
    /// P1-15: scene thử 4 phòng nối nhau dựng hoàn toàn từ bộ khối greybox (chưa có đồ họa map — Phi chốt sau, xem ROADMAP).
    /// Phòng 1 khởi đầu: dốc pixel bậc 4 px lên/xuống một mỏm cao 4 u.
    /// Phòng 2 bậc thang (nhảy đôi, leo Ctrl, Bash), phòng 3 giếng đứng (bám/bật tường, nhảy ba), phòng 4 hành lang ngắm cảnh (dash, chuỗi Bash, zoom lùi).
    /// Chạy lại là dựng lại từ đầu.
    /// </summary>
    public static class GreyboxRoomsBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Greybox_Rooms.unity";
        public const string CorePath = "Assets/_Project/Scenes/PersistentCore.unity";


        [MenuItem("SON/Greybox/Build Test Rooms (4 phòng)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static Scene Build()
        {
            GreyboxKit.Build();

            EditorSceneManager.OpenScene(CorePath, OpenSceneMode.Single);
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g);

            var b = new Builder(scene);

            const float g2 = 0f; // mặt đất chung phòng 1–3
            for (float x = -32f; x < 158f; x += 16f) b.Place("Ground_16x4", x, g2 - 4f);

            // ---------- Phòng 1: khởi đầu, dốc pixel ----------
            b.Room("Room_1_Start", -32f, 30f, g2 - 6f, g2 + 28f);
            b.Place("Wall_1x6", -32f, g2);
            b.Place("Wall_1x6", -32f, g2 + 6f);
            b.Spawn(new Vector2(-24f, g2 + 0.5f));
            b.Place(GreyboxKit.RampUp, -18f, g2);          // 0 → 2 u, mỗi bậc 4 px
            b.Place("Block_2x2", -14f, g2);
            b.Place("Block_2x2", -12f, g2);
            b.Place("Block_2x2", -10f, g2);
            b.Place(GreyboxKit.RampUp, -12f, g2 + 2f);     // 2 → 4 u
            b.Place("Slab_8x1", -8f, g2 + 3f);             // mỏm cao 4 u
            b.Place("Block_2x2", -2f, g2);
            b.Place("Block_2x2", 0f, g2);
            b.Place("Block_2x2", 2f, g2);
            b.Place(GreyboxKit.RampDown, 0f, g2 + 2f);     // 4 → 2 u
            b.Place(GreyboxKit.RampDown, 4f, g2);          // 2 → 0 u

            // ---------- Phòng 2: bậc thang ----------
            float x2 = 30f;
            b.Room("Room_2_Terraces", x2, 120f, g2 - 6f, g2 + 28f);
            for (float x = x2; x < 158f; x += 16f) b.Place(GreyboxKit.Blocks[4].name, x, g2 - 4f); // Ground_16x4 tới hết giếng
            b.Place(GreyboxKit.Stairs, 38f, g2);
            b.Place("Slab_8x1", 44f, g2 + 2f);               // nối đỉnh cầu thang, bên dưới là hầm thấp
            b.Place("Block_2x2", 52f, g2);
            b.Place("Pillar_2x8", 60f, g2);                  // cao 8: nhảy + nhảy đôi
            b.Place("Slab_4x1", 62f, g2 + 7f);
            b.Place(GreyboxKit.Stairs, 70f, g2);
            b.Place("Wall_1x6", 84f, g2);                    // tường 12 u: giữ Ctrl leo
            b.Place("Wall_1x6", 84f, g2 + 6f);
            b.Place("Slab_8x1", 85f, g2 + 11f);
            b.Dew(98f, g2 + 9f);                              // Bash băng qua khoảng trống
            b.Place("Slab_8x1", 104f, g2 + 11f);
            b.Place("Block_1x1", 112f, g2 + 11f);
            b.Place("Block_1x1", 113f, g2 + 12f);

            // ---------- Phòng 3: giếng đứng ----------
            float top3 = g2 + 48f;
            b.Room("Room_3_Shaft", 120f, 156f, g2 - 6f, top3 + 16f);
            for (float y = g2 + 7f; y < top3 + 12f; y += 6f) b.Place("Wall_1x6", 120f, y);   // vách trái, chừa cửa vào 7 u
            for (float y = g2; y < top3; y += 6f) b.Place("Wall_1x6", 155f, y);               // vách phải, đỉnh = sàn phòng 4
            b.Place("Slab_4x1", 121f, g2 + 12f);
            b.Place("Slab_4x1", 151f, g2 + 19f);
            b.Place("Slab_4x1", 121f, g2 + 26f);
            b.Place("Block_2x2", 137f, g2 + 30f);
            b.Place("Slab_4x1", 151f, g2 + 34f);
            b.Place("Slab_4x1", 121f, g2 + 41f);
            b.Dew(138f, g2 + 44f);

            // ---------- Phòng 4: hành lang ngắm cảnh ----------
            float f4 = top3;
            b.Room("Room_4_Gallery", 156f, 272f, f4 - 10f, f4 + 28f);
            b.Place("Ground_16x4", 156f, f4 - 4f);
            b.Place("Slab_4x1", 172f, f4 - 1f);               // mép vực 1
            b.Place("Ground_16x4", 188f, f4 - 4f);            // vực 1 rộng 12 u: nhảy + dash
            b.Dew(209f, f4 + 5f);                             // vực 2 rộng 24 u: chuỗi Bash
            b.Dew(216f, f4 + 9f);
            b.Dew(223f, f4 + 5f);
            for (float x = 228f; x < 272f; x += 16f) b.Place("Ground_16x4", x, f4 - 4f);
            b.Place("Pillar_2x8", 270f, f4);
            b.Place("Pillar_2x8", 270f, f4 + 8f);
            b.Vista("Vista_Gallery", 156f, 272f, f4 - 10f, f4 + 28f, 0.3f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            return scene;
        }

        public static void AddToBuildSettings(string path)
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (list.Any(s => s.path == path)) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        internal sealed class Builder
        {
            readonly Scene _scene;
            readonly Transform _geometry, _rooms, _fx;

            public Builder(Scene scene)
            {
                _scene = scene;
                _geometry = Root("Geometry");
                _rooms = Root("CameraRooms");
                _fx = Root("Interactables");
            }

            Transform Root(string name)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, _scene);
                return go.transform;
            }

            public GameObject Place(string kit, float x, float y)
            {
                var prefab = GreyboxKit.Load(kit);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
                go.transform.SetParent(_geometry, false);
                go.transform.position = new Vector3(x, y, 0f);
                return go;
            }

            public void Dew(float x, float y)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(GreyboxKit.Load(GreyboxKit.DewDrop), _scene);
                go.transform.SetParent(_fx, false);
                go.transform.position = new Vector3(x, y, 0f);
            }

            public void Room(string name, float minX, float maxX, float minY, float maxY)
            {
                var go = new GameObject(name);
                go.transform.SetParent(_rooms, false);
                go.AddComponent<CameraRoom>().SetBounds(Rect.MinMaxRect(minX, minY, maxX, maxY));
            }

            public void Vista(string name, float minX, float maxX, float minY, float maxY, float zoom)
            {
                var go = new GameObject(name);
                go.transform.SetParent(_rooms, false);
                go.AddComponent<VistaZoneTrigger>().Configure(Rect.MinMaxRect(minX, minY, maxX, maxY), zoom);
            }

            public void Spawn(Vector2 p)
            {
                var go = new GameObject("PlayerSpawn");
                SceneManager.MoveGameObjectToScene(go, _scene);
                go.transform.position = p;
                go.AddComponent<PlayerSpawnPoint>();
            }

        }
    }
}
