using System.Collections.Generic;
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
    /// P1-15: scene thử 4 phòng nối nhau dựng từ bộ khối greybox, nền là tranh toàn cảnh nhập từ manifest.json.
    /// Phòng 1 chính là khung tranh: SON đứng trên mỏm đá đúng chỗ nhân vật trong tranh (camera đứng yên, tranh khớp 960×540).
    /// Phòng 2 bậc thang (nhảy đôi, leo Ctrl, Bash), phòng 3 giếng đứng (bám/bật tường, nhảy ba), phòng 4 hành lang ngắm cảnh (dash, chuỗi Bash, zoom lùi).
    /// Chạy lại là dựng lại từ đầu.
    /// </summary>
    public static class GreyboxRoomsBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Greybox_Rooms.unity";
        public const string CorePath = "Assets/_Project/Scenes/PersistentCore.unity";

        /// <summary>Chỗ camera đứng khi tranh khớp khung = tâm phòng 1.</summary>
        public static readonly Vector2 VistaAnchor = new Vector2(0f, 2f);
        const float HalfViewW = 30f, HalfViewH = 16.875f;

        [MenuItem("SON/Greybox/Build Test Rooms (4 phòng)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static Scene Build()
        {
            GreyboxKit.Build();
            var vista = AssetDatabase.LoadAssetAtPath<GameObject>(WorldManifestImporter.DefaultPrefab);
            if (vista == null)
            {
                WorldManifestImporter.Import(WorldManifestImporter.DefaultManifest, WorldManifestImporter.DefaultPrefab, new WorldManifestImporter.Options());
                vista = AssetDatabase.LoadAssetAtPath<GameObject>(WorldManifestImporter.DefaultPrefab);
            }

            EditorSceneManager.OpenScene(CorePath, OpenSceneMode.Single);
            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g);

            var b = new Builder(scene);

            // ---------- Nền: tranh toàn cảnh ----------
            var v = (GameObject)PrefabUtility.InstantiatePrefab(vista, scene);
            v.transform.position = new Vector3(VistaAnchor.x, VistaAnchor.y, 0f);

            // ---------- Phòng 1: mỏm đá trong tranh ----------
            var cliffTops = b.CliffFromMidwall(WorldManifestImporter.DefaultManifest);
            float g2 = cliffTops[cliffTops.Count - 1].top; // độ cao mép phải mỏm đá = nền phòng 2
            b.Room("Room_1_Overlook", -HalfViewW, HalfViewW, VistaAnchor.y - HalfViewH, VistaAnchor.y + HalfViewH);
            b.Spawn(new Vector2(14.25f, cliffTops.Where(c => c.x0 <= 14.25f && c.x1 > 14.25f).Select(c => c.top).DefaultIfEmpty(0f).First() + 0.5f));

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

            /// <summary>
            /// Va chạm vô hình bám theo mép trên mỏm đá trong <c>midwall.png</c>: mỗi cột 8 px lấy trung vị đỉnh khối đặc
            /// (bỏ qua thân cây mảnh), gộp các đoạn cùng độ cao. Toạ độ khớp chỗ tranh hiện trên màn hình khi camera ở <see cref="VistaAnchor"/>.
            /// </summary>
            public List<(float x0, float x1, float top)> CliffFromMidwall(string manifestPath)
            {
                var m = WorldManifest.Parse(File.ReadAllText(manifestPath));
                string dir = Path.GetDirectoryName(manifestPath);
                var layer = m.layers.First(l => l.name == "midwall");
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(Path.Combine(dir, layer.src)));
                int w = tex.width, h = tex.height;
                float ppu = m.pixelsPerUnit;
                Color32[] px = tex.GetPixels32();
                Object.DestroyImmediate(tex);

                // đỉnh của khối đặc nối liền từ đáy tranh lên (toạ độ pixel tính từ trên xuống)
                int TopOf(int x)
                {
                    int y = h - 1;
                    if (px[(h - 1 - y) * w + x].a < 128) return -1;
                    while (y > 0 && px[(h - 1 - (y - 1)) * w + x].a >= 128) y--;
                    return y;
                }

                const int seg = 4, startX = 560;
                var raw = new List<(float x0, float x1, float top)>();
                for (int x = startX; x < w; x += seg)
                {
                    var tops = new List<int>();
                    for (int i = x; i < Mathf.Min(w, x + seg); i++) { int t = TopOf(i); if (t >= 0) tops.Add(t); }
                    if (tops.Count < seg / 2) continue;
                    tops.Sort();
                    int median = tops[tops.Count / 2];
                    float wx0 = VistaAnchor.x + (x - w * 0.5f) / ppu;
                    float wx1 = VistaAnchor.x + (Mathf.Min(w, x + seg) - w * 0.5f) / ppu;
                    float wy = VistaAnchor.y + (h * 0.5f - median) / ppu;
                    raw.Add((wx0, wx1, wy));
                }

                // bỏ gai mảnh (thân cây, ngọn cỏ cao): đoạn nhô hơn cả hai bên quá 6 px thì hạ về bên cao hơn
                for (int i = 1; i + 1 < raw.Count; i++)
                {
                    float side = Mathf.Max(raw[i - 1].top, raw[i + 1].top);
                    if ((raw[i].top - side) * ppu > 6f) raw[i] = (raw[i].x0, raw[i].x1, side);
                }

                // làm mượt sườn thoải (trung bình 3 đoạn, làm tròn 1 px) để mỗi bậc ≤ 4 px: đi bộ lên xuống được;
                // vách dốc (chênh > 8 px) giữ nguyên để thành tường bám được
                var smooth = new List<(float x0, float x1, float top)>(raw);
                for (int i = 1; i + 1 < raw.Count; i++)
                {
                    float a = raw[i - 1].top, b0 = raw[i].top, c = raw[i + 1].top;
                    if (Mathf.Abs(b0 - a) * ppu > 8f || Mathf.Abs(c - b0) * ppu > 8f) continue;
                    smooth[i] = (raw[i].x0, raw[i].x1, Mathf.Round((a + b0 + c) / 3f * ppu) / ppu);
                }
                raw = smooth;

                // gộp đoạn liền nhau cùng độ cao
                var merged = new List<(float x0, float x1, float top)>();
                foreach (var r in raw)
                {
                    if (merged.Count > 0 && Mathf.Approximately(merged[^1].top, r.top) && Mathf.Approximately(merged[^1].x1, r.x0))
                        merged[^1] = (merged[^1].x0, r.x1, r.top);
                    else merged.Add(r);
                }

                var root = new GameObject("Cliff_Collision (midwall)") { layer = GreyboxKit.WorldLayer, isStatic = true };
                root.transform.SetParent(_geometry, false);
                float bottom = VistaAnchor.y - HalfViewH - 4f;
                foreach (var r in merged)
                {
                    var col = root.AddComponent<BoxCollider>();
                    col.center = new Vector3((r.x0 + r.x1) * 0.5f, (r.top + bottom) * 0.5f, 0f);
                    col.size = new Vector3(r.x1 - r.x0, r.top - bottom, 4f);
                }
                return merged;
            }
        }
    }
}
