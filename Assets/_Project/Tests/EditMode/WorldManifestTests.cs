using System.IO;
using System.Linq;
using NUnit.Framework;
using SON.EditorTools.World;
using SON.World;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>
    /// Bộ tranh tham khảo không nằm trong game (Phi chốt đồ họa map sau), nên các test dựng một manifest v2 thu nhỏ
    /// cùng cấu trúc vào thư mục tạm rồi xoá sau khi chạy.
    /// </summary>
    public class WorldManifestTests
    {
        const string TempRoot = "Assets/_SONTestTemp";
        const string FixtureDir = TempRoot + "/MiniWorld";
        const string FixturePrefab = TempRoot + "/MiniWorld.prefab";
        static readonly string[] LayerNames = { "sky", "clouds", "far", "mid", "valley", "midwall", "nearwall" };

        const string FixtureJson = @"{
  ""name"": ""Mini"", ""version"": 2, ""size"": [960, 540], ""pixelsPerUnit"": 16,
  ""sun"": { ""x"": 432, ""y"": 246 }, ""hero"": { ""x"": 708, ""y"": 300 }, ""focus"": { ""x"": 640, ""y"": 300 },
  ""layers"": [
    { ""name"": ""sky"", ""src"": ""sky.png"", ""group"": ""backwall"", ""depth"": 0.0 },
    { ""name"": ""clouds"", ""src"": ""clouds.png"", ""group"": ""backwall"", ""depth"": 0.015, ""drift"": 240 },
    { ""name"": ""far"", ""src"": ""far.png"", ""group"": ""backwall"", ""depth"": 0.03 },
    { ""name"": ""mid"", ""src"": ""mid.png"", ""group"": ""backwall"", ""depth"": 0.06 },
    { ""name"": ""valley"", ""src"": ""valley.png"", ""group"": ""backwall"", ""depth"": 0.09 },
    { ""name"": ""midwall"", ""src"": ""midwall.png"", ""group"": ""midwall"", ""depth"": 0.16 },
    { ""name"": ""nearwall"", ""src"": ""nearwall.png"", ""group"": ""nearwall"", ""depth"": 0.28 }
  ],
  ""animations"": [
    { ""name"": ""smoke"", ""src"": ""smoke.png"", ""x"": 600, ""y"": 0, ""w"": 30, ""h"": 14, ""frames"": 8, ""fps"": 5, ""after"": ""far"" },
    { ""name"": ""falls"", ""src"": ""falls.png"", ""x"": 354, ""y"": 236, ""w"": 24, ""h"": 126, ""frames"": 6, ""fps"": 10, ""after"": ""mid"" },
    { ""name"": ""hero"", ""src"": ""hero.png"", ""x"": 688, ""y"": 246, ""w"": 40, ""h"": 56, ""frames"": 8, ""fps"": 6, ""after"": ""midwall"" }
  ],
  ""lights"": [
    { ""name"": ""sun"", ""x"": 432, ""y"": 246, ""size"": 0.9, ""color"": ""#ffe2b0"", ""alpha"": 0.5, ""anim"": ""pulse"", ""after"": ""valley"" },
    { ""name"": ""lava"", ""x"": 846, ""y"": 140, ""size"": 0.2, ""color"": ""#ff6a2a"", ""alpha"": 0.6, ""anim"": ""flicker"", ""after"": ""far"" },
    { ""name"": ""hero"", ""x"": 704, ""y"": 270, ""size"": 0.07, ""color"": ""#ffe08a"", ""alpha"": 0.5, ""anim"": ""pulse"", ""after"": ""midwall"" }
  ],
  ""rays"": { ""x"": 432, ""y"": 246, ""after"": ""valley"" },
  ""emitters"": [
    { ""kind"": ""embers"", ""x"": 820, ""y"": 126, ""w"": 52, ""h"": 8, ""count"": 28, ""after"": ""mid"" },
    { ""kind"": ""petals"", ""x"": 0, ""y"": 0, ""w"": 380, ""h"": 140, ""count"": 34, ""after"": ""nearwall"" }
  ]
}";

        static WorldManifest Load() => WorldManifest.Parse(FixtureJson);

        [OneTimeSetUp]
        public void WriteFixture()
        {
            WorldManifestImporter.EnsureFolder(FixtureDir);
            File.WriteAllText(FixtureDir + "/manifest.json", FixtureJson);
            foreach (var n in LayerNames) Png(n + ".png", 16, 9);
            Png("smoke.png", 30 * 8, 14);
            Png("falls.png", 24 * 6, 126);
            Png("hero.png", 40 * 8, 56);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        [OneTimeTearDown]
        public void DeleteFixture() => AssetDatabase.DeleteAsset(TempRoot);

        static void Png(string name, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(200, 180, 220, 255);
            t.SetPixels32(px);
            File.WriteAllBytes(FixtureDir + "/" + name, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }

        [Test]
        public void Manifest_ParsesV2WithAllSevenLayers()
        {
            var m = Load();
            Assert.That(m.version, Is.EqualTo(2));
            Assert.That(m.Width, Is.EqualTo(960));
            Assert.That(m.Height, Is.EqualTo(540));
            Assert.That(m.pixelsPerUnit, Is.EqualTo(16));
            CollectionAssert.AreEqual(LayerNames, m.layers.Select(l => l.name).ToArray());
            Assert.That(m.layers[1].drift, Is.EqualTo(240f));
            Assert.That(m.animations.Length, Is.EqualTo(3));
            Assert.That(m.lights.Length, Is.EqualTo(3));
            Assert.That(m.emitters.Length, Is.EqualTo(2));
            Assert.That(m.rays.after, Is.EqualTo("valley"));
            foreach (var l in m.layers) Assert.That(WorldManifest.TryMapGroup(l.name, out _), Is.True, l.name);
        }

        [Test]
        public void Manifest_RejectsV1AndEmpty()
        {
            Assert.Throws<System.ArgumentException>(() => WorldManifest.Parse(""));
            Assert.Throws<System.FormatException>(() => WorldManifest.Parse("{\"version\":1,\"layers\":[{\"name\":\"sky\"}]}"));
            Assert.Throws<System.FormatException>(() => WorldManifest.Parse("{\"version\":2}"));
        }

        [Test]
        public void PixelToLocal_CenterIsOriginAndDepthScalesUp()
        {
            var m = Load();
            Assert.That(m.PixelToLocal(480f, 270f, 0f, 63f), Is.EqualTo(Vector2.zero));
            // góc trên-trái ở mặt chơi: (−30, +16.875)
            Vector2 tl = m.PixelToLocal(0f, 0f, 0f, 63f);
            Assert.That(tl.x, Is.EqualTo(-30f).Within(1e-4f));
            Assert.That(tl.y, Is.EqualTo(16.875f).Within(1e-4f));
            // tầng z = 63 ở xa gấp đôi nên phải to gấp đôi
            Assert.That(m.PixelToLocal(0f, 0f, 63f, 63f).x, Is.EqualTo(-60f).Within(1e-4f));
        }

        [Test]
        public void DepthTable_ScreenParallaxMatchesSpec()
        {
            var t = ScriptableObject.CreateInstance<ParallaxDepthTableSO>();
            float D = t.referenceCameraDistance;
            foreach (var e in t.entries)
            {
                Vector2 f = t.CameraFollow(e);
                // trôi trên màn hình = (1 − f) · D / (z + D)
                float screen = (1f - f.x) * D / (e.z + D);
                if (e.fixedInWorld) Assert.That(f, Is.EqualTo(Vector2.zero), e.group.ToString());
                else Assert.That(screen, Is.EqualTo(e.parallax).Within(1e-4f), e.group.ToString());
            }
            t.TryGet(ParallaxGroup.Sky, out var sky);
            Assert.That(t.CameraFollow(sky).x, Is.EqualTo(1f), "bầu trời dính theo camera");
            t.TryGet(ParallaxGroup.Far, out var far);
            Assert.That(far.parallax, Is.EqualTo(0.03f), "spec §8.2");
            Object.DestroyImmediate(t);
        }

        [Test]
        public void Importer_BuildsLayersAtSpecDepthAndPixelExactSize()
        {
            var prefab = WorldManifestImporter.Import(FixtureDir + "/manifest.json", FixturePrefab, new WorldManifestImporter.Options());
            var table = AssetDatabase.LoadAssetAtPath<ParallaxDepthTableSO>(WorldManifestImporter.DefaultDepthTable);
            var layers = prefab.GetComponentsInChildren<ParallaxLayer>(true);
            Assert.That(layers.Length, Is.EqualTo(7));
            Assert.That(prefab.GetComponent<Parallax3DAdapter>(), Is.Not.Null);
            foreach (var l in layers)
            {
                table.TryGet(l.group, out var e);
                Assert.That(l.transform.localPosition.z, Is.EqualTo(e.z), l.name);
                var image = l.transform.Find("Image");
                var mat = image.GetComponent<MeshRenderer>().sharedMaterial;
                float k = WorldManifest.DepthScale(e.z, table.referenceCameraDistance);
                // phần ảnh gốc (một ô UV) phải rộng đúng 960 px / 16 · k
                float shown = image.localScale.x / mat.GetTextureScale("_BaseMap").x;
                Assert.That(shown, Is.EqualTo(60f * k).Within(1e-3f), l.name);
            }
            Assert.That(prefab.GetComponentsInChildren<SpriteAnimator>(true).Length, Is.EqualTo(2), "bỏ nhân vật giữ chỗ trong tranh");
            Assert.That(prefab.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(2), "bỏ đèn của nhân vật giữ chỗ");
            Assert.That(prefab.GetComponentsInChildren<ParticleSystem>(true).Length, Is.EqualTo(2));
            var clouds = layers.First(l => l.group == ParallaxGroup.Clouds);
            Assert.That(clouds.driftSpeed, Is.LessThan(0f), "mây trôi sang trái như bản web");
        }

        [Test]
        public void SpriteAnimator_StepsFramesAtFps()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var a = go.AddComponent<SpriteAnimator>();
            a.frames = 8;
            a.fps = 6f;
            Assert.That(a.FrameAt(0f), Is.EqualTo(0));
            Assert.That(a.FrameAt(1f / 6f + 1e-4f), Is.EqualTo(1));
            Assert.That(a.FrameAt(8f / 6f + 1e-4f), Is.EqualTo(0), "vòng lại sau 8 khung");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GlowLight_PulseAndFlickerStayInRange()
        {
            var go = new GameObject("glow");
            var g = go.AddComponent<GlowLight>();
            g.mode = GlowLight.Mode.Pulse;
            g.period = 6f;
            Assert.That(g.Level(0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(g.Level(3f), Is.EqualTo(0.62f).Within(1e-3f), "giữa chu kỳ mờ còn 62% như bản web");
            g.mode = GlowLight.Mode.Flicker;
            for (float t = 0f; t < 3f; t += 0.1f) Assert.That(g.Level(t), Is.InRange(0.7f, 1f));
            Assert.That(GlowLight.ParseMode("flicker"), Is.EqualTo(GlowLight.Mode.Flicker));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TexelDensity_PlayPlaneIsTwoPixelsPerTexelAt1080p()
        {
            float v = CameraFraming.ScreenPixelsPerTexel(1f / 16f, 63f, 30f, 1080f);
            Assert.That(v, Is.EqualTo(2f).Within(0.01f));
            // tầng xa đã bù (z + D) / D giữ nguyên cỡ pixel
            float k = WorldManifest.DepthScale(65f, 63f);
            Assert.That(CameraFraming.ScreenPixelsPerTexel(k / 16f, 128f, 30f, 1080f), Is.EqualTo(v).Within(1e-3f));
        }

        [Test]
        public void GreyboxKit_BlocksAre16TexelsPerUnitWithColliders()
        {
            GreyboxKit.Build();
            foreach (var b in GreyboxKit.Blocks)
            {
                var p = GreyboxKit.Load(b.name);
                Assert.That(p, Is.Not.Null, b.name);
                Assert.That(p.layer, Is.EqualTo(GreyboxKit.WorldLayer), b.name);
                var col = p.GetComponent<BoxCollider>();
                Assert.That(col.size.x, Is.EqualTo(b.w), b.name);
                Assert.That(col.size.y, Is.EqualTo(b.h), b.name);
                Assert.That(col.center.z, Is.EqualTo(0f), "va chạm quanh mặt chơi Z = 0");
                var mesh = p.GetComponent<MeshFilter>().sharedMesh;
                // mặt trước: UV trải đúng số đơn vị thế giới (1 u = 1 ô 16 texel)
                var uv = mesh.uv;
                float uSpan = uv.Max(u => u.x) - uv.Min(u => u.x);
                Assert.That(uSpan, Is.GreaterThanOrEqualTo(b.w - 1e-4f), b.name);
            }
            Assert.That(GreyboxKit.Load(GreyboxKit.Stairs).GetComponents<BoxCollider>().Length, Is.EqualTo(3));
            Assert.That(GreyboxKit.Load(GreyboxKit.DewDrop).GetComponent<SON.Player.BashTarget>(), Is.Not.Null);

            // dốc pixel: 8 bậc cao đúng 4 px, đi lên rồi đi xuống
            var up = GreyboxKit.Load(GreyboxKit.RampUp).GetComponents<BoxCollider>();
            var down = GreyboxKit.Load(GreyboxKit.RampDown).GetComponents<BoxCollider>();
            Assert.That(up.Length, Is.EqualTo(8));
            for (int i = 0; i < 8; i++)
            {
                Assert.That(up[i].size.y, Is.EqualTo((i + 1) * 0.25f).Within(1e-5f), "bậc lên " + i);
                Assert.That(down[i].size.y, Is.EqualTo((8 - i) * 0.25f).Within(1e-5f), "bậc xuống " + i);
            }
        }
    }
}
