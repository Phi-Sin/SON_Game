using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.Core;
using SON.Combat;
using SON.Progression;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>P4-02: dữ liệu vũ khí, giáp, đồ nghề, đền phép đủ và đúng luật nâng cấp tuyến tính; save cũ chuyển sang được.</summary>
    public class ItemDataTests
    {
        static CraftingSO Craft => CraftingSO.Current;

        static IEnumerable<(string who, Recipe r)> AllRecipes()
        {
            for (int i = 0; i < Craft.weaponRecipes.Length; i++) yield return ("vũ khí bước " + i, Craft.weaponRecipes[i]);
            foreach (GearLine g in Craft.gear) for (int i = 1; i < g.recipes.Length; i++) yield return (g.displayName + " bậc " + (i + 1), g.recipes[i]);
            foreach (ToolItem t in Craft.tools) yield return (t.displayName, t.recipe);
            foreach (ShrineCost s in Craft.shrines) yield return ("đền " + s.area, s.recipe);
            foreach (ValleySite s in Craft.sites) yield return (s.title, s.recipe);
        }

        /// <summary>P4-11: năm công trình căn cứ, mỗi hệ một cái, đủ giá, công dụng, lời tả và có chỗ đứng ở Vùng Đất Hoang.</summary>
        [Test]
        public void FiveValleySitesOnePerElement()
        {
            CollectionAssert.AreEquivalent(Realms.All.Where(r => r.Element != SON.Core.ElementType.None).Select(r => r.Element), Craft.sites.Select(s => s.element));
            var placed = SON.EditorTools.Chapter.ChapterReach.Load("DatHoang").ents.Where(e => e.t == "site").Select(e => e.kind).ToList();
            foreach (ValleySite s in Craft.sites)
            {
                Assert.IsTrue(s.recipe.Exists, s.title);
                Assert.Greater(s.value, 0f, s.title);
                Assert.IsNotEmpty(s.description, s.title);
                StringAssert.DoesNotContain("{", s.PerkText);
                Assert.AreEqual(1, placed.Count(k => k == s.element.ToString()), s.title + ": chỗ đứng trên bản đồ");
            }
        }

        /// <summary>P8-06: mỗi nguyên tố một ấn, bậc 2 và 3 có giá, có hình, bậc 3 cần đúng con hai màu có thật trong nhiệm vụ.</summary>
        [Test]
        public void FiveSealsWithTwoUpgradesEach()
        {
            CraftingSO c = CraftingSO.Current;
            CollectionAssert.AreEquivalent(new[] { ElementType.Kim, ElementType.Moc, ElementType.Tho, ElementType.Thuy, ElementType.Hoa }, c.seals.Select(s => s.element));
            foreach (SealLine s in c.seals)
            {
                Assert.IsTrue(s.second.Exists && s.third.Exists, s.title);
                foreach (ItemCost x in s.second.costs.Concat(s.third.costs)) { Assert.IsNotNull(x.item, s.title); Assert.IsNotEmpty(x.item.source, x.item.id); }
                Assert.Greater(s.value, 0f, s.title);
                for (int t = 0; t < CraftingSO.SealMax; t++) Assert.IsNotNull(SpriteBankSO.Frame("gear_seal_" + s.element.ToString().ToLowerInvariant(), t), s.title + " bậc " + (t + 1));
                StringAssert.Contains(CraftingSO.SealTrophy(s.element), ChapterContentSO.Current.story.text);
            }
        }

        [Test]
        public void TwelveWeaponsEachWithTwoOwnSkillsAndSevenLooks()
        {
            Assert.AreEqual(8, Craft.weapons.Count(w => !w.ranged), "vũ khí gần");
            Assert.AreEqual(4, Craft.weapons.Count(w => w.ranged), "vũ khí xa");
            var names = new HashSet<string>();
            foreach (WeaponSO w in Craft.weapons)
            {
                Assert.IsTrue(names.Add(w.skill.displayName), w.id + ": kỹ năng 1 trùng tên");
                Assert.IsTrue(names.Add(w.burst.displayName), w.id + ": kỹ năng 2 trùng tên");
                Assert.AreEqual(3, w.beats.Length, w.id);
                Assert.AreEqual(Tiers.Max, w.body.frames.Length, w.id);
                Assert.AreEqual(Tiers.Max, w.iconRects.Length, w.id);
                foreach (RectInt r in w.iconRects) Assert.IsTrue(r.width > 4 && r.height > 4, w.id + ": khung biểu tượng rỗng");
                Assert.IsNotNull(Craft.Trait(w), w.id + " thiếu món quái riêng");
            }
        }

        [Test]
        public void UpgradesOnlyGetStronger()
        {
            Assert.AreEqual(Tiers.Max, Craft.weaponPower.Length);
            for (int i = 1; i < Tiers.Max; i++) Assert.Greater(Craft.weaponPower[i], Craft.weaponPower[i - 1]);
            Assert.AreEqual(6, Craft.gear.Length);
            foreach (GearLine g in Craft.gear) for (int i = 1; i < Tiers.Max; i++) Assert.Greater(g.values[i], g.values[i - 1], g.displayName);
        }

        [Test]
        public void EveryRecipeUsesRealItemsThatSayWhereToFindThem()
        {
            foreach ((string who, Recipe r) in AllRecipes())
            {
                Assert.IsTrue(r.Exists, who + " không có công thức");
                Assert.IsNotEmpty(r.costs, who);
                foreach (ItemCost c in r.costs)
                {
                    Assert.IsNotNull(c.item, who);
                    Assert.Greater(c.count, 0, who);
                    Assert.IsNotNull(c.item.icon, c.item.id + " thiếu hình");
                    Assert.IsNotEmpty(c.item.source, c.item.id + " thiếu nơi tìm");
                }
            }
        }

        [Test]
        public void ToolsHavePicturesAndFitTheSave()
        {
            Assert.AreEqual(SaveData.ToolKinds, Craft.tools.Length);
            foreach (ToolItem t in Craft.tools) Assert.IsNotNull(SpriteBankSO.Frame("gear_tool_" + t.id), t.id);
            foreach (string s in new[] { "head", "body", "arms", "gloves", "legs", "boots" }) Assert.AreEqual(Tiers.Max, SpriteBankSO.Get("gear_" + s).frames.Length, s);
        }

        /// <summary>Nguyên liệu dựng đền phải có đủ trong một lượt chơi chương 1, không bắt người chơi thoát ra vào lại để cày.</summary>
        [Test]
        public void ChapterOneHoldsEnoughStoneToRebuildEveryShrine()
        {
            var need = new Dictionary<string, int>();
            var have = new Dictionary<string, int>();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene Ch", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    string file = System.IO.Path.GetFileNameWithoutExtension(path);
                    if (!Realms.IsAreaScene(file)) continue;
                    string area = Realms.AreaOfScene(file);
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        foreach (ShrineView s in root.GetComponentsInChildren<ShrineView>(true))
                        {
                            Recipe r = Craft.Shrine(area);
                            Assert.IsTrue(r.Exists, "đền ở " + area + " chưa có giá");
                            foreach (ItemCost c in r.costs) { need.TryGetValue(c.item.id, out int n); need[c.item.id] = n + c.count; }
                        }
                        foreach (GatherNode g in root.GetComponentsInChildren<GatherNode>(true))
                        {
                            var so = new SerializedObject(g);
                            var item = so.FindProperty("resource").objectReferenceValue as ResourceSO;
                            if (item == null) continue;
                            have.TryGetValue(item.id, out int n);
                            have[item.id] = n + so.FindProperty("amount").intValue;
                        }
                    }
                }
                finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
            }
            Assert.IsNotEmpty(need);
            foreach (var kv in need) { have.TryGetValue(kv.Key, out int n); Assert.GreaterOrEqual(n, kv.Value, $"{kv.Key}: cần {kv.Value}, cả chương có {n}"); }
        }

        [Test]
        public void OldSaveKeepsItsSwordShrinesAndInlay()
        {
            var d = JsonUtility.FromJson<SaveData>("{\"version\":1,\"area\":\"DatHoang\",\"weaponTier\":2,\"flags\":[\"shrine_DatHoang|hub\",\"boss_goblin\"]}");
            d.Upgrade();
            Assert.AreEqual(2, d.Weapon("kiem").tier);
            Assert.IsNotNull(d.Weapon("cung"));
            CollectionAssert.Contains(d.flags, "rebuilt_DatHoang|hub");
            CollectionAssert.Contains(d.flags, WorldState.Inlay);
            Assert.AreEqual(SaveData.ToolKinds, d.tools.Length);
            int n = d.flags.Count;
            d.Upgrade();
            Assert.AreEqual(n, d.flags.Count, "chạy lại không được nhân đôi");
        }

        [Test]
        public void TierColoursAreAllDifferent()
        {
            var seen = new HashSet<Color>();
            for (int t = 1; t < Tiers.Max; t++) Assert.IsTrue(seen.Add(Tiers.Color(t)), "bậc " + t);
            Assert.AreNotEqual(Tiers.Hue(0f), Tiers.Hue(0.3f));
        }
    }
}
