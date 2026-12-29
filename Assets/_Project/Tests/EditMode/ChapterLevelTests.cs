using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.EditorTools.Chapter;
using SON.Traversal;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>
    /// P7-05: bản đồ chương 1 đi được từ đầu tới cuối. Dò bằng <c>PlayerMotor</c> thật nhưng yếu hơn một chút
    /// (nhảy thấp, chạy chậm, lướt ngắn) để không có bước nhảy nào quá sát sao.
    /// </summary>
    public class ChapterLevelTests
    {
        [TearDown] public void TearDown() => ChapterReach.Handicap = false;

        [TestCase("LongThan", false)]
        [TestCase("DatHoang", false)]
        [TestCase("DatHoang", true)]
        [TestCase("NgoaiO", false)]
        [TestCase("XuongGiaKim", false)]
        [TestCase("ThuVien", true)]
        [TestCase("KhoVuKhi", true)]
        [TestCase("DaiTanTich", true)]
        [TestCase("LoPhanUng", true)]
        [TestCase("DongCo", true)]
        [TestCase("LongCay", true)]
        [TestCase("LongNui", true)]
        [TestCase("ThanhPhoChim", true)]
        [TestCase("DongTro", true)]
        [TestCase("MiengLua", true)]
        [TestCase("HanhLang", true)]
        [TestCase("TamLoi", true)]
        public void EverythingIsReachableAndNothingTrapsThePlayer(string area, bool wall)
        {
            ChapterReach.Handicap = true;
            Ability ab = wall ? ChapterReach.AbilityAt(area) | Ability.WallCling : Ability.Dash;
            ChapterReach.Check(area, ab, out List<string> missing, out float exit);
            if (!wall) missing.RemoveAll(m => m.StartsWith("dew:dew_hoang") || area == "DatHoang" && ChapterReach.Load(area).ents.Any(e => e.to == "DongCo" && m.StartsWith("exit:" + e.id))); // phần thưởng để quay lại sau khi có Bám Tường
            Assert.IsEmpty(missing, "không tới được");
            Assert.Greater(exit, 0f, "không có đường ra");
            Assert.IsEmpty(ChapterReach.Traps(area, ab), "hố kẹt");
        }

        /// <summary>P8-05: đền thử thách đi được bằng SON yếu, và thứ đuổi theo luôn chừa một khoảng thở.</summary>
        [TestCase("DenKim")]
        [TestCase("DenMoc")]
        [TestCase("DenTho")]
        [TestCase("DenThuy")]
        [TestCase("DenHoa")]
        public void TempleCanBeOutrun(string area)
        {
            ChapterReach.Handicap = true;
            Ability ab = ChapterReach.AbilityAt(area);
            var tune = AssetDatabase.LoadAssetAtPath<SON.Chapter.ChaseTuningSO>("Assets/_Project/Data/World/ChaseTuning.asset");
            ChapterReach.Check(area, ab, out List<string> missing, out _);
            Assert.IsEmpty(missing, "không tới được");
            Assert.IsEmpty(ChapterReach.Traps(area, ab), "hố kẹt");
            float margin = ChapterReach.ChaseMargin(area, ab, tune, out float time, out _);
            Assert.That(time, Is.InRange(30f, 120f), "độ dài đường chạy (giây)");
            Assert.Greater(margin, 3f, "SON yếu bị bắt trên đường đi tốt nhất");
        }

        /// <summary>Cổng đá nào cũng dẫn tới một khu có thật, có lối quay lại, và mọi lý do khóa đều có lời.</summary>
        [Test]
        public void StoneDoorsLeadSomewhereAndBack()
        {
            int doors = 0;
            foreach (string area in Realms.All.SelectMany(r => r.Areas))
            {
                foreach (LevelEnt d in ChapterReach.Load(area).ents.Where(e => e.t == "door"))
                {
                    doors++;
                    LevelFile there = ChapterReach.Load(d.to);
                    Assert.IsTrue(there.ents.Any(e => e.t == "entry" && e.id == d.entry), $"{area}: {d.to} không có lối vào {d.entry}");
                    Assert.IsTrue(there.ents.Any(e => (e.t == "door" || e.t == "exit") && e.to == area), $"{d.to} không có đường về {area}");
                    foreach (string f in d.need.Split('|'))
                    {
                        string key = f.StartsWith("visit_") ? "door.far" : "door." + f;
                        Assert.AreNotEqual(key, Story.Text(key), $"{area}: thiếu lời cho cổng khóa bởi {f}");
                        Assert.IsNotEmpty(Story.Text(key));
                    }
                }
            }
            Assert.AreEqual(15, doors, "5 cửa đền và 5 lối tắt hai chiều");
        }

        /// <summary>Khu có bệ ấn: với kỹ năng lúc mới vào phải tới được bệ và không kẹt trên đường tới đó; có kỹ năng rồi thì tới được mọi thứ.</summary>
        [TestCase("BiaRung", "ab_vine", Ability.VineGrapple)]
        [TestCase("RungGia", "ab_bloom", Ability.BloomJump)]
        [TestCase("ReCo", "ab_moc", Ability.None)]
        [TestCase("HemNui", "ab_slam", Ability.None)]
        [TestCase("SaMac", "ab_pillar", Ability.AmberPillar)]
        [TestCase("MoQuang", "ab_tho", Ability.None)]
        [TestCase("BoSuoi", "ab_dive", Ability.HydroDash)]
        [TestCase("ThacNuoc", "ab_bash", Ability.TidalBash)]
        [TestCase("DaySau", "ab_thuy", Ability.None)]
        [TestCase("RungChay", "ab_glide", Ability.ThermalGlide)]
        [TestCase("SuonLua", "ab_hoa", Ability.None)]
        public void AltarOpensTheRestOfTheArea(string area, string altar, Ability gift)
        {
            ChapterReach.Handicap = true;
            Ability before = ChapterReach.AbilityAt(area), after = before | gift;
            ChapterReach.Check(area, before, out List<string> early, out _);
            Assert.IsFalse(early.Any(m => m.StartsWith("ability:" + altar)), "chưa có kỹ năng thì phải tới được bệ ấn");
            if (gift != Ability.None) Assert.IsTrue(early.Contains(Out(area)), "không cần kỹ năng mới vẫn ra được");
            ChapterReach.Check(area, after, out List<string> missing, out float exit);
            Assert.IsEmpty(missing, "không tới được");
            Assert.Greater(exit, 0f, "không có đường ra");
            LevelEnt a = ChapterReach.Load(area).ents.First(e => e.id == altar);
            Assert.IsEmpty(ChapterReach.Traps(area, before, new Vector2(a.x, a.y)), "hố kẹt trước bệ ấn");
            Assert.IsEmpty(ChapterReach.Traps(area, after), "hố kẹt");
        }

        static string Out(string area) { LevelEnt e = ChapterReach.Load(area).ents.Last(q => q.t == "exit"); return $"exit:{e.id}@{e.x},{e.y}"; }

        [Test]
        public void LibraryCannotTrapPlayerBeforeWallCling()
        {
            LevelEnt altar = ChapterReach.Load("ThuVien").ents.First(e => e.id == "ab_wall");
            Assert.IsEmpty(ChapterReach.Traps("ThuVien", false, new Vector2(altar.x, altar.y)));
        }

        [Test]
        public void ExitsLeadToRealEntries()
        {
            foreach (string area in ChapterSceneBuilder.Areas)
                foreach (LevelEnt e in ChapterReach.Load(area).ents.Where(e => e.t == "exit"))
                    Assert.IsTrue(ChapterReach.Load(e.to).ents.Any(x => x.t == "entry" && x.id == e.entry), $"{area} → {e.to}/{e.entry}");
        }

        /// <summary>Boss: đứng được đủ cao để với tới vai, sườn và trán của nó.</summary>
        [TestCase("LoPhanUng")]
        [TestCase("LongCay")]
        [TestCase("LongNui")]
        [TestCase("ThanhPhoChim")]
        [TestCase("MiengLua")]
        [TestCase("TamLoi")]
        public void BossArenaPlatformsReachTheShoulders(string arena)
        {
            ChapterReach.Handicap = true;
            LevelFile l = ChapterReach.Load(arena);
            LevelEnt boss = l.ents.First(e => e.t == "boss"), start = l.ents.First(e => e.id == "start");
            ChapterReach.Route r = new ChapterReach.Route(l, true).Flood(new Vector2(start.x, start.y));
            foreach (float dx in new[] { -13f, 13f }) Assert.IsTrue(r.SetGoal(new Rect(boss.x + dx - 4f, boss.y + 15.5f, 8f, 7f)), $"vai {dx}");
            Assert.IsTrue(r.SetGoal(new Rect(boss.x - 7f, boss.y + 7.5f, 14f, 4f)), "bệ giữa");
        }

        [Test]
        public void ColossusTuningGrowsHarderEachPhase()
        {
            var t = ScriptableObject.CreateInstance<ColossusTuningSO>();
            t.Defaults();
            Assert.AreEqual(t.phases.Length - 1, t.thresholds.Length);
            for (int i = 0; i < t.phases.Length; i++)
            {
                ColossusTuningSO.Phase p = t.phases[i];
                Assert.Greater(p.collapse, 5f);
                Assert.IsTrue(p.combos.All(c => c.beats.Length > 1 && c.beats.Last().move == ColossusMove.Rest), "chuỗi nào cũng phải có nhịp nghỉ ở cuối");
                if (i == 0) continue;
                Assert.Greater(p.weakPoints, t.phases[i - 1].weakPoints);
                Assert.Less(p.pace, t.phases[i - 1].pace);
            }
            Object.DestroyImmediate(t);
        }

        /// <summary>Điểm yếu trên trán chỉ với tới được sau hơi thở (đầu còn cúi). Giai đoạn nào thiếu chiêu đó thì trận đấu kẹt vĩnh viễn.</summary>
        [Test]
        public void EveryBossPhaseLowersItsHead([Values("goblin", "vien", "ret", "megalo", "phuong", "honmang")] string boss)
        {
            string path = boss == "goblin" ? "Assets/_Project/Data/Enemies/Chapter1/ColossusTuning.asset" : $"Assets/_Project/Data/Enemies/Bosses/Colossus_{boss}.asset";
            var t = AssetDatabase.LoadAssetAtPath<ColossusTuningSO>(path);
            Assert.IsNotNull(t, path);
            for (int i = 0; i < t.phases.Length; i++) Assert.IsTrue(t.phases[i].combos.Any(c => c.beats.Any(b => b.move == ColossusMove.Breath)), $"{boss} giai đoạn {i + 1}");
        }

        [Test]
        public void EveryCreatureRoamsAndEveryCityAreaHasItsOwnMiniBoss()
        {
            var minis = new HashSet<string>();
            foreach (string area in ChapterSceneBuilder.Areas)
                foreach (LevelEnt e in ChapterReach.Load(area).ents.Where(e => e.t == "enemy" || e.t == "zone"))
                    foreach (string kind in e.t == "enemy" ? new[] { e.kind } : e.waves.Split('+', '|'))
                    {
                        var d = AssetDatabase.LoadAssetAtPath<SON.Enemies.EnemyDefinitionSO>(ChapterContentBuilder.DataPath(kind));
                        Assert.IsNotNull(d, $"{area}: thiếu loài {kind}");
                        Assert.IsTrue(d.roams, kind);
                        if (e.t == "zone" && ChapterContentBuilder.IsMini(kind)) minis.Add(kind);
                    }
            Assert.GreaterOrEqual(minis.Count, 5 + 3 * (Realms.All.Length - 2));
        }

        /// <summary>Lớp MonoBehaviour đặt nhầm tên file thì Editor vẫn chạy, còn bản xuất sập khi nạp scene ("levelN is corrupted").</summary>
        [Test]
        public void NoPlayableSceneHasALostScript()
        {
            var bad = new List<string>();
            foreach (Realm r in Realms.All)
                foreach (string a in r.Areas)
                {
                    string f = $"Assets/_Project/Scenes/Chapter{r.Chapter}/{Realms.SceneOf(a)}.unity";
                    int n = System.IO.File.ReadLines(f).Count(l => l.Contains("m_Script: {") && !l.Contains("guid: "));
                    if (n > 0) bad.Add($"{a}: {n}");
                }
            Assert.IsEmpty(bad, "script mất tham chiếu: " + string.Join(", ", bad));
        }

        [Test]
        public void FlowerMapMatchesTheLevels()
        {
            WorldMapSO map = ChapterContentSO.Current.map;
            Assert.AreEqual(ChapterSceneBuilder.Areas.Length, map.areas.Length);
            int steles = 0, mutants = 0;
            foreach (MapArea a in map.areas)
            {
                LevelFile l = ChapterReach.Load(a.name);
                Assert.AreEqual(l.w, a.w, a.name); Assert.AreEqual(l.h, a.h, a.name);
                for (int y = 0; y < l.h; y += 3) for (int x = 0; x < l.w; x += 3) if (l.Solid(x, y) != a.Solid(x, y)) Assert.Fail($"{a.name}: bản đồ cũ, ô {x},{y} khác file khu");
                steles += a.pins.Count(p => p.kind == MapPinKind.Stele);
                mutants += a.pins.Count(p => p.kind == MapPinKind.Mutant);
                Assert.IsTrue(a.pins.Where(p => p.kind == MapPinKind.Gate).All(p => !string.IsNullOrEmpty(p.flag)), a.name);
            }
            Assert.AreEqual(Story.Memories, steles, "mỗi Mảnh Hồi Ức phải có một tấm bia trên bản đồ");
            Assert.AreEqual(5, mutants);
        }

        [Test]
        public void EveryTestStartIsReachableFromTheMenu()
        {
            // trang menu chứa tối đa 14 dòng, dòng cuối là "Quay lại"
            for (int c = 1; c <= Realms.All.Length; c++)
            {
                int n = GameFlow.TestStarts.Count(t => Realms.ChapterOf(t.Area, t.Flags) == c);
                Assert.That(n, Is.InRange(1, 13), "chương " + c);
            }
        }

        [Test]
        public void StoryDialogsAllExist()
        {
            var file = JsonUtility.FromJson<StoryFile>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/chapter1.json").text);
            var ids = new HashSet<string>(file.dialogs.Select(d => d.id));
            foreach (StoryNpc n in file.npcs)
                foreach (StoryTalk t in n.talks) Assert.IsTrue(ids.Contains(t.dialog), $"{n.id}: {t.dialog}");
        }
    }
}
