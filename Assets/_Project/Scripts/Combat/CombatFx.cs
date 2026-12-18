using SON.Core;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Điểm phát hiệu ứng chung của chiến đấu: tia trúng đòn, vỡ giáp, chí mạng, phản ứng. Thư viện do
    /// <see cref="PlayerCombat"/> nạp khi khởi động; chưa nạp thì mọi lệnh bỏ qua (test logic không cần hình).
    /// </summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class CombatFx
    {
        public static CombatVfxSO Library { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Library = null;

        public static void Install(CombatVfxSO library)
        {
            Library = library;
            if (library == null) return;
            VfxPool.Configure(library.spriteMaterial);
            DamageNumbers.Configure(library.digits, library.spriteMaterial);
        }

        public static VfxHandle Play(VfxClipSO clip, Vector2 position, bool flip = false, float loopDuration = 0f, Transform follow = null)
            => VfxPool.Play(clip, position, flip, loopDuration, follow);

        /// <summary>Tia lửa trúng đòn theo hệ tấn công (chí mạng thì thêm vụ nổ vàng).</summary>
        public static void Hit(ElementType attacker, Vector2 at, int facing, bool critical)
        {
            if (Library == null) return;
            VfxPool.Play(Library.Hit(attacker), at, facing < 0);
            if (critical) VfxPool.Play(Library.crit, at, facing < 0);
        }

        /// <summary>Kích Hệ Phá Giáp: giáp vỡ tung theo màu hệ của giáp.</summary>
        public static void Shatter(ElementType armorElement, Vector2 at, int facing)
        {
            if (Library != null) VfxPool.Play(Library.Shatter(armorElement), at, facing < 0);
        }

        public static void Reaction(SynergyReaction reaction, Vector2 at)
        {
            if (Library == null) return;
            VfxClipSO clip = reaction switch
            {
                SynergyReaction.Wildfire => Library.wildfire,
                SynergyReaction.MagmaForge => Library.magmaShield,
                SynergyReaction.TemperedEdge => Library.tempered,
                SynergyReaction.Condense => Library.condense,
                SynergyReaction.BloomMend => Library.bloom,
                _ => null,
            };
            VfxPool.Play(clip, at);
        }
    }
}
