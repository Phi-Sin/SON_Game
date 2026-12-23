using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.EditorTools.Chapter;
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
        public void EverythingIsReachableAndNothingTrapsThePlayer(string area, bool wall)
        {
            ChapterReach.Handicap = true;
            ChapterReach.Check(area, wall, out List<string> missing, out float exit);
            if (!wall) missing.RemoveAll(m => m.StartsWith("dew:dew_hoang")); // phần thưởng để quay lại sau khi có Bám Tường
            Assert.IsEmpty(missing, "không tới được");
            Assert.Greater(exit, 0f, "không có đường ra");
            Assert.IsEmpty(ChapterReach.Traps(area, wall), "hố kẹt");
        }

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
