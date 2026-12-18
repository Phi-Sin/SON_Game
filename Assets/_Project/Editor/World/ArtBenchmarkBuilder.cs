using System.Collections.Generic;
using System.IO;
using SON.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SON.EditorTools.World
{
    /// <summary>
    /// P1-16: Art Benchmark Scene — SON 40×56 đứng cạnh từng loại tài sản ở mặt chơi Z = 0 để soi 16 PPU (chống "mixels").
    /// Mỗi tài sản được đặt đúng kích thước pixel gốc / 16; <see cref="ArtBenchmarkProbe"/> đo trên màn hình và báo lệch.
    /// Chưa có đồ họa thật (làm sau phần cơ chế): ảnh giữ chỗ là ô bàn cờ 1 texel sinh bằng code, đúng kích thước từng loại.
    /// Khi có sprite thật chỉ cần thay ảnh trong <c>Art/Benchmark</c> (giữ tên) rồi dựng lại.
    /// Có thêm một mẫu ở tầng xa (Z = 65) đã bù (z + D) / D để thấy tầng xa vẫn giữ cỡ pixel trên màn hình.
    /// </summary>
    public static class ArtBenchmarkBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/ArtBenchmark.unity";
        public const string ArtDir = "Assets/_Project/Art/Benchmark";

        [MenuItem("SON/Greybox/Build Art Benchmark Scene")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static Scene Build()
        {
            GreyboxKit.Build();
            WorldManifestImporter.EnsureFolder(ArtDir + "/Materials");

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
            for (float x = -32f; x < 34f; x += 16f)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(GreyboxKit.Load("Ground_16x4"), scene);
                g.transform.SetParent(geo, false);
                g.transform.position = new Vector3(x, -4f, 0f);
            }
            var room = Root("CameraRoom");
            room.AddComponent<CameraRoom>().SetBounds(Rect.MinMaxRect(-32f, -6f, 32f, 28f));

            var spawn = Root("PlayerSpawn");
            spawn.transform.position = new Vector3(-26f, 0f, 0f);
            spawn.AddComponent<PlayerSpawnPoint>();

            var lineup = Root("Lineup").transform;
            var items = new List<ArtBenchmarkProbe.Item>();
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            Material SheetMat(string src, int frames, int frameW, int frameH, Color tint)
            {
                string texPath = $"{ArtDir}/{src}";
                if (!File.Exists(texPath)) PlaceholderSheet(texPath, frameW, frameH, frames, tint);
                var tex = WorldManifestImporter.ConfigureTexture(texPath, TextureWrapMode.Clamp, TextureWrapMode.Clamp, FilterMode.Point);
                string matPath = $"{ArtDir}/Materials/M_bench_{Path.GetFileNameWithoutExtension(src)}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    AssetDatabase.CreateAsset(m, matPath);
                }
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", new Vector2(1f / frames, 1f));
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(m);
                return m;
            }

            // Ảnh dải khung đặt đứng trên nền (y = 0), ở độ sâu z, kích thước = pixel gốc / 16 × (z + D) / D
            void Sprite(string label, string src, int frameW, int frameH, int frames, float fps, Color tint, float x, float z = 0f, float y = 0f)
            {
                float k = WorldManifest.DepthScale(z, 63f);
                var go = new GameObject(label);
                go.transform.SetParent(lineup, false);
                go.transform.position = new Vector3(x, y + frameH / 16f * k * 0.5f, z);
                go.transform.localScale = new Vector3(frameW / 16f * k, frameH / 16f * k, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = SheetMat(src, frames, frameW, frameH, tint);
                r.shadowCastingMode = ShadowCastingMode.Off;
                var anim = go.AddComponent<SpriteAnimator>();
                anim.frames = frames;
                anim.fps = fps;
                items.Add(new ArtBenchmarkProbe.Item { label = label, renderer = r, texelsWide = frameW });
            }

            void Kit(string label, string kit, float x, int texelsWide)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(GreyboxKit.Load(kit), scene);
                g.transform.SetParent(lineup, false);
                g.transform.position = new Vector3(x, 0f, 0f);
                items.Add(new ArtBenchmarkProbe.Item { label = label, renderer = g.GetComponent<Renderer>(), texelsWide = texelsWide });
            }

            Sprite("SON 40×56 (giữ chỗ)", "son.png", 40, 56, 4, 6f, new Color(0.95f, 0.55f, 0.7f), -20f);
            Sprite("Vật phẩm rơi 16×16", "item.png", 16, 16, 4, 6f, new Color(1f, 0.8f, 0.3f), -14f);
            Sprite("NPC 32×48", "npc.png", 32, 48, 4, 4f, new Color(0.5f, 0.8f, 1f), -9f);
            Sprite("Quái thường 48×40", "enemy.png", 48, 40, 4, 6f, new Color(0.75f, 0.78f, 0.85f), -2f);
            Sprite("Quái tinh anh 80×72", "elite.png", 80, 72, 4, 6f, new Color(0.6f, 0.9f, 0.5f), 5f);
            Kit("Khối greybox 1×1 (16 texel)", "Block_1x1", 12f, 16);
            Kit("Khối greybox 2×2 (32 texel)", "Block_2x2", 14f, 32);
            Kit("Cầu thang 3 bậc (96 texel)", GreyboxKit.Stairs, 18f, 96);
            // tầng xa: cùng ảnh SON, đặt ở Z = 65 đã bù độ sâu → trên màn hình vẫn đúng cỡ pixel
            Sprite("SON ở tầng xa Z = 65 (đã bù)", "son.png", 40, 56, 4, 6f, new Color(0.95f, 0.55f, 0.7f), 26f, 65f, 4f);

            var dew = (GameObject)PrefabUtility.InstantiatePrefab(GreyboxKit.Load(GreyboxKit.DewDrop), scene);
            dew.transform.SetParent(lineup, false);
            dew.transform.position = new Vector3(-16f, 6f, 0f);

            var probeGo = Root("ArtBenchmarkProbe");
            var probe = probeGo.AddComponent<ArtBenchmarkProbe>();
            probe.items = items.ToArray();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            GreyboxRoomsBuilder.AddToBuildSettings(ScenePath);
            return scene;
        }

        /// <summary>Dải <paramref name="frames"/> khung giữ chỗ: bàn cờ 1 texel trong viền tối 1 px, mỗi khung lệch pha bàn cờ để thấy hoạt ảnh.</summary>
        static void PlaceholderSheet(string path, int w, int h, int frames, Color tint)
        {
            var tex = new Texture2D(w * frames, h, TextureFormat.RGBA32, false);
            Color dark = tint * 0.45f, light = tint, mid = tint * 0.8f;
            dark.a = light.a = mid.a = 1f;
            for (int f = 0; f < frames; f++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                        Color c = edge ? dark : ((x + y + f) & 1) == 0 ? light : mid;
                        tex.SetPixel(f * w + x, y, c);
                    }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
    }
}
