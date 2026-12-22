using System.IO;
using NUnit.Framework;
using SON.EditorTools.World;
using SON.World;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>
    /// P7-01: bộ nền thế giới thật trong <c>Art/World</c> (sinh bởi <c>Tools/son-world</c>) đủ 7 lớp, dải animation không
    /// vượt giới hạn texture, prefab có đủ tầng và âm nền nằm đúng chỗ.
    /// </summary>
    public class WorldArtTests
    {
        static readonly string[] Layers = { "sky", "clouds", "far", "mid", "valley", "midwall", "nearwall" };

        [Test]
        public void EveryRegion_HasSevenLayersAndValidAnimations()
        {
            foreach (var (folder, _, ambience, _) in WorldShowcaseBuilder.Regions)
            {
                string dir = $"{WorldShowcaseBuilder.ArtDir}/{folder}";
                string path = $"{dir}/manifest.json";
                Assert.IsTrue(File.Exists(path), $"thiếu {path}");
                var m = WorldManifest.Parse(File.ReadAllText(path));
                Assert.AreEqual(960, m.Width, folder);
                Assert.AreEqual(540, m.Height, folder);
                CollectionAssert.AreEqual(Layers, System.Array.ConvertAll(m.layers, l => l.name), folder);
                foreach (var l in m.layers) Assert.IsTrue(File.Exists($"{dir}/{l.src}"), $"{folder}: thiếu {l.src}");
                foreach (var a in m.animations)
                {
                    Assert.IsTrue(File.Exists($"{dir}/{a.src}"), $"{folder}: thiếu {a.src}");
                    Assert.LessOrEqual(a.w * a.frames, 8192f, $"{folder}/{a.name}: dải quá rộng");
                    Assert.GreaterOrEqual(m.LayerIndex(a.after), 0, $"{folder}/{a.name}: after '{a.after}' không có");
                }
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AudioClip>($"{WorldShowcaseBuilder.AmbienceDir}/{ambience}.wav"), $"thiếu âm nền {ambience}");
            }
        }

        [Test]
        public void EveryRegion_HasARestoredVariantWithItsAmbience()
        {
            foreach (var (folder, _, ambience, _) in WorldShowcaseBuilder.Regions)
            {
                if (folder.StartsWith("Hub_")) continue;   // Thung Lũng Lõi hồi sinh qua 6 giai đoạn thay vì một bản riêng
                string dir = $"{WorldShowcaseBuilder.ArtDir}/{folder}{WorldShowcaseBuilder.RestoredSuffix}";
                Assert.IsTrue(File.Exists($"{dir}/manifest.json"), $"thiếu bản đã giải phóng {dir}");
                var m = WorldManifest.Parse(File.ReadAllText($"{dir}/manifest.json"));
                CollectionAssert.AreEqual(Layers, System.Array.ConvertAll(m.layers, l => l.name), dir);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AudioClip>($"{WorldShowcaseBuilder.AmbienceDir}/{ambience}{WorldShowcaseBuilder.RestoredSuffix}.wav"), $"thiếu âm nền {ambience}_Restored");
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"{WorldManifestImporter.PrefabDir}/{folder}{WorldShowcaseBuilder.RestoredSuffix}.prefab"), $"chưa dựng prefab {folder}_Restored");
            }
        }

        [Test]
        public void ImportedPrefabs_HaveAllParallaxLayers()
        {
            foreach (var (folder, _, _, _) in WorldShowcaseBuilder.Regions)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{WorldManifestImporter.PrefabDir}/{folder}.prefab");
                Assert.IsNotNull(prefab, $"chưa dựng prefab {folder} (SON/World/Build World Showcase)");
                Assert.AreEqual(7, prefab.GetComponentsInChildren<ParallaxLayer>(true).Length, folder);
                Assert.IsNotNull(prefab.GetComponent<Parallax3DAdapter>(), folder);
            }
        }
    }
}
