using NUnit.Framework;
using SON.Core;
using SON.EditorTools.Enemies;
using SON.Enemies;

namespace SON.Tests
{
    /// <summary>GĐ2 tuần 4: dữ liệu Tinh Anh, Đột Biến, Boss thử nằm trong khung spec §5.5.</summary>
    public class EliteBossDataTests
    {
        [Test]
        public void Elite_HasThickArmorAndAFrontShell()
        {
            var normal = EnemyContentBuilder.EnsureKimEnemy(false);
            var d = EnemyContentBuilder.EnsureElite(false);
            Assert.That(d.maxArmor, Is.GreaterThanOrEqualTo(normal.maxArmor * 2f), "Tinh Anh: Giáp Nguyên Tố dày");
            Assert.That(d.frontShell, Is.True, "có cơ chế bảo vệ");
            Assert.That(d.shellBreakTime, Is.GreaterThan(0f));
            Assert.That(d.blockVfx, Is.Not.Null);
            foreach (var a in d.attacks) Assert.That(a.telegraph, Is.InRange(0.4f, 0.6f), a.displayName);
            Assert.That(d.drops[0].resource, Is.Not.Null);
        }

        [Test]
        public void Mutant_SwapsBetweenTwoElementsWithAOneSecondShift()
        {
            var d = EnemyContentBuilder.EnsureMutant(false);
            Assert.That(d.IsMutant, Is.True);
            Assert.That(d.secondElement, Is.Not.EqualTo(d.element));
            Assert.That(Elements.CounteredBy(d.secondElement), Is.Not.EqualTo(Elements.CounteredBy(d.element)), "đổi hệ buộc người chơi đổi hệ khắc");
            Assert.That(d.shiftTime, Is.EqualTo(1f).Within(1e-4f), "spec: đổi màu 1.0 s rõ rệt");
            Assert.That(d.shiftVfx, Is.Not.Null);
        }

        [Test]
        public void Boss_PhasesFollowSpecThresholdsAndEnrageKeepsTelegraphReadable()
        {
            var d = EnemyContentBuilder.EnsureBoss(false);
            var p = EnemyContentBuilder.EnsureBossPhases(false);
            Assert.That(p.phase2At, Is.EqualTo(0.65f).Within(1e-4f));
            Assert.That(p.phase3At, Is.EqualTo(0.30f).Within(1e-4f));
            bool hasSlam = false, hasPhase1 = false;
            foreach (var a in d.attacks)
            {
                Assert.That(a.telegraph, Is.InRange(0.4f, 0.6f), a.displayName);
                Assert.That(a.telegraph * p.enrageTelegraph, Is.GreaterThanOrEqualTo(0.4f), a.displayName + ": cuồng nộ vẫn kịp né");
                Assert.That(a.vfx, Is.Not.Null, a.displayName);
                hasSlam |= a.kind == EnemyAttackKind.Slam && a.minPhase >= 2;
                hasPhase1 |= a.minPhase <= 1;
            }
            Assert.That(hasSlam, Is.True, "phase 2 mở đòn Đập");
            Assert.That(hasPhase1, Is.True);
            Assert.That(p.counterWindow, Is.GreaterThan(1.5f), "cửa sổ phản công đủ dài để Bash");
            Assert.That(p.hazardVfx, Is.Not.Null);
            Assert.That(d.drops[0].resource.displayName, Is.EqualTo("Mảnh Giáp Thiết Lân"));
        }
    }
}
