using NUnit.Framework;
using SON.Combat;
using SON.Core;
using SON.EditorTools.Combat;
using SON.EditorTools.VFX;
using SON.VFX;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>GĐ2 tuần 2: Spirit / Nộ Hoa, giáp với kỹ năng (phá giáp nhanh, phá ngay, choáng), dữ liệu 5 bộ chiêu + hiệu ứng pixelfx.</summary>
    public class AbilityDataTests
    {
        CombatTuningSO _t;

        [SetUp] public void SetUp() => _t = ScriptableObject.CreateInstance<CombatTuningSO>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_t);

        [Test]
        public void Vitals_SpiritIsSpentOnlyWhenEnough()
        {
            var v = new PlayerVitals(100f, 100f, 100f);
            Assert.That(v.SpendSpirit(30f), Is.False);
            v.GainSpirit(45f);
            Assert.That(v.SpendSpirit(30f), Is.True);
            Assert.That(v.Spirit, Is.EqualTo(15f).Within(1e-4f));
            Assert.That(v.SpendSpirit(30f), Is.False, "không đủ thì không trừ");
            Assert.That(v.Spirit, Is.EqualTo(15f).Within(1e-4f));
        }

        [Test]
        public void Vitals_UltimateNeedsFullBloomAndEmptiesIt()
        {
            var v = new PlayerVitals(100f, 100f, 100f);
            v.GainBloom(99f);
            Assert.That(v.BloomFull, Is.False);
            Assert.That(v.SpendBloom(), Is.False);
            v.GainBloom(50f);
            Assert.That(v.Bloom, Is.EqualTo(100f), "chặn ở mức tối đa");
            Assert.That(v.SpendBloom(), Is.True);
            Assert.That(v.Bloom, Is.EqualTo(0f));
        }

        [Test]
        public void Armor_SkillScaleOnlyMultipliesArmorDamage()
        {
            var plain = new ElementalArmor(ElementType.Kim, 60f, 150f, _t);
            var skill = new ElementalArmor(ElementType.Kim, 60f, 150f, _t);
            HitReport a = plain.ApplyHit(ElementType.Hoa, 10f);
            HitReport b = skill.ApplyHit(ElementType.Hoa, 10f, 2f);
            Assert.That(b.Outcome.ArmorDamage, Is.EqualTo(a.Outcome.ArmorDamage * 2f).Within(1e-4f));
            Assert.That(b.Outcome.HpDamage, Is.EqualTo(a.Outcome.HpDamage).Within(1e-4f), "máu không đổi");
        }

        [Test]
        public void Armor_ForceShatterBreaksOnceAndStuns()
        {
            var armor = new ElementalArmor(ElementType.Hoa, 60f, 150f, _t);
            Assert.That(armor.ForceShatter(), Is.True);
            Assert.That(armor.IsBroken && armor.IsStunned, Is.True);
            Assert.That(armor.ForceShatter(), Is.False, "đã vỡ rồi");
            var bare = new ElementalArmor(ElementType.None, 0f, 50f, _t);
            Assert.That(bare.ForceShatter(), Is.False, "không có giáp");
        }

        [Test]
        public void Armor_StunDoesNotBreakArmor()
        {
            var armor = new ElementalArmor(ElementType.Tho, 60f, 150f, _t);
            armor.ApplyStun(1.2f);
            Assert.That(armor.IsStunned, Is.True);
            Assert.That(armor.IsBroken, Is.False);
            armor.Tick(1.3f);
            Assert.That(armor.IsStunned, Is.False);
        }

        [Test]
        public void Clip_DurationFollowsFramesAndFps()
        {
            var clip = ScriptableObject.CreateInstance<VfxClipSO>();
            clip.frames = new Sprite[30];
            clip.fps = 20f;
            Assert.That(clip.Duration, Is.EqualTo(1.5f).Within(1e-4f));
            Object.DestroyImmediate(clip);
        }

        [Test]
        public void DefaultMovesets_CoverSpecForAllFiveElements()
        {
            for (int i = 1; i <= Elements.Count; i++)
            {
                var e = (ElementType)i;
                var m = AssetDatabase.LoadAssetAtPath<ElementMovesetSO>(CombatContentBuilder.MovesetPath(e));
                Assert.That(m, Is.Not.Null, $"thiếu bộ chiêu {e} (SON/Combat/Build Combat Arena)");
                Assert.That(m.element, Is.EqualTo(e));
                Assert.That(m.combo, Has.Length.EqualTo(3), $"{e}: combo 3 nhịp (§5.4)");
                foreach (ComboStep s in m.combo)
                {
                    Assert.That(s.damage, Is.GreaterThan(0f));
                    Assert.That(s.lockout, Is.GreaterThan(0f));
                    Assert.That(s.projectile ? s.shot.flight : s.vfx, Is.Not.Null, $"{e}: mỗi nhịp có hiệu ứng pixelfx");
                }
                Assert.That(m.skill.cost, Is.GreaterThan(0f), $"{e}: kỹ năng tốn Spirit");
                Assert.That(m.skill.displayName, Is.Not.Empty);
                Assert.That(m.ultimate.cost, Is.EqualTo(100f), $"{e}: tuyệt kỹ tốn 100% Nộ Hoa");
                Assert.That(m.ultimate.displayName, Is.Not.Empty);
                Assert.That(m.ultimate.vfx, Is.Not.Null);
            }
        }

        [Test]
        public void PixelfxClips_AreImportedPixelPerfect()
        {
            var clip = PixelfxImporter.LoadClip("kim_slash");
            Assert.That(clip, Is.Not.Null, "chạy SON/VFX/Import Pixelfx Sheets");
            Assert.That(clip.frames.Length, Is.GreaterThan(1));
            Sprite f = clip.frames[0];
            Assert.That(f.pixelsPerUnit, Is.EqualTo(PixelfxImporter.PixelsPerUnit));
            Assert.That(f.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(f.rect.width, Is.EqualTo(136f), "khung đúng kích thước sheet");
            Assert.That(f.pivot.x, Is.EqualTo(44f).Within(0.01f), "pivot theo meta.pixelfx.pivot (chân nhân vật)");
            Assert.That(f.pivot.y, Is.EqualTo(104f - 92f).Within(0.01f));

            var digits = AssetDatabase.LoadAssetAtPath<PixelDigitsSO>(PixelfxImporter.DigitsPath);
            Assert.That(digits, Is.Not.Null);
            Assert.That(digits.glyphs, Has.Length.EqualTo(PixelDigitsSO.Chars.Length));
            Assert.That(digits.glyphs, Has.None.Null);
        }
    }
}
