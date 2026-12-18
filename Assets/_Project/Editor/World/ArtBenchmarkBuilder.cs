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
    /// Có thêm một mẫu ở tầng xa (Z = 65) đã bù (z + D) / D để thấy tầng xa vẫn giữ cỡ pixel trên màn hình.
    /// </summary>
    public static class ArtBenchmarkBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/ArtBenchmark.unity";
        const string ArtDir = "Assets/_Project/Art/World/Vista_NguHanh";

        [MenuItem("SON/Greybox/Build Art Benchmark Scene")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static Scene Build()
        {
            GreyboxKit.Build();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(WorldManifestImporter.DefaultPrefab) == null)
                WorldManifestImporter.Import(WorldManifestImporter.DefaultManifest, WorldManifestImporter.DefaultPrefab, new WorldManifestImporter.Options());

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

            Material SheetMat(string src, int frames)
            {
                string texPath = $"{ArtDir}/{src}";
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
            void Sprite(string label, string src, int frameW, int frameH, int frames, float fps, float x, float z = 0f, float y = 0f)
            {
                float k = WorldManifest.DepthScale(z, 63f);
                var go = new GameObject(label);
                go.transform.SetParent(lineup, false);
                go.transform.position = new Vector3(x, y + frameH / 16f * k * 0.5f, z);
                go.transform.localScale = new Vector3(frameW / 16f * k, frameH / 16f * k, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = SheetMat(src, frames);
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

            Sprite("Nhân vật tranh (hero 40×56)", "hero.png", 40, 56, 8, 6f, -20f);
            Sprite("Đóa hoa 112×112", "flower.png", 112, 112, 8, 8f, -12f);
            Sprite("Thác nước 24×126", "falls.png", 24, 126, 6, 10f, -5f);
            Sprite("Miệng núi lửa 64×22", "crater.png", 64, 22, 6, 6f, 1f);
            Sprite("Lấp lánh 60×26", "glitter.png", 60, 26, 6, 4f, 7f);
            Kit("Khối greybox 1×1 (16 texel)", "Block_1x1", 11f, 16);
            Kit("Khối greybox 2×2 (32 texel)", "Block_2x2", 13f, 32);
            Kit("Cầu thang 3 bậc (96 texel)", GreyboxKit.Stairs, 17f, 96);
            // tầng xa: cùng ảnh, đặt ở Z = 65 đã bù độ sâu → trên màn hình vẫn đúng cỡ pixel
            Sprite("Thác nước ở tầng xa Z = 65 (đã bù)", "falls.png", 24, 126, 6, 10f, 26f, 65f, 4f);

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
    }
}
