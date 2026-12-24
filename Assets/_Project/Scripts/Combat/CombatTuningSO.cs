using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Mọi con số của chiến đấu Ngũ Hành (spec §5.2, §5.3, §5.4). Không hardcode trong code.
    /// Asset mặc định: <c>Data/Elements/CombatTuning_Default.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Combat/Combat Tuning")]
    public class CombatTuningSO : ScriptableObject
    {
        [Header("Hệ số sát thương §5.2 (giáp / máu khi còn giáp)")]
        public float counterArmor = 2.5f;
        public float counterHp = 1.25f;
        public float neutralArmor = 0.25f;
        public float neutralHp = 0.40f;
        [Tooltip("Cùng hệ: Bacterian hấp thụ, hồi giáp bằng phần này của sát thương đòn.")]
        public float sameArmorHeal = 0.10f;
        public float sameHp = 0f;
        public float resistedArmor = 0f;
        public float resistedHp = 0.15f;

        [Header("Kích Hệ Phá Giáp §5.2")]
        public float shatterStun = 2.5f;
        [Tooltip("Sóng nổ khi phá giáp: trừ thẳng vào máu mỗi mục tiêu trong vùng, theo % máu tối đa của mục tiêu đó.")]
        public float shatterAoePercent = 0.15f;
        public float shatterRadius = 4f;
        [Tooltip("Lõi trần nhận thêm sát thương từ mọi đòn.")]
        public float bareCoreMultiplier = 1.75f;
        [Tooltip("Sau khi hết choáng, chờ bấy nhiêu giây rồi giáp mọc lại (spec chưa nói — giá trị đề xuất).")]
        public float armorRecoverDelay = 4f;
        [Tooltip("Tốc độ giáp mọc lại, phần giáp tối đa mỗi giây.")]
        public float armorRecoverPerSecond = 0.25f;

        [Header("Chuỗi Tương Sinh §5.3")]
        public float synergyWindow = 4f;
        [Tooltip("Hỏa Thiêu Lâm: thiêu đốt lan quanh mục tiêu.")]
        public float wildfireDps = 4f;
        public float wildfireDuration = 4f;
        public float wildfireRadius = 4f;
        [Tooltip("Dung Nham Kết Thạch: lá chắn theo % máu tối đa của SON, làm chậm kẻ địch dính đòn.")]
        public float magmaShieldPercent = 0.25f;
        public float magmaShieldDuration = 5f;
        public float magmaSlow = 0.4f;
        public float magmaSlowDuration = 3f;
        [Tooltip("Tinh Luyện Bạc Sắc: đòn Kim kế tiếp +40% chí mạng và chém xuyên.")]
        public float temperedCritBonus = 0.4f;
        public float temperedReachMultiplier = 2f;
        [Tooltip("Ngưng Sương Hồi Năng: hồi % Spirit và tạo giọt sương cho Tidal Bash.")]
        public float condenseSpiritPercent = 0.2f;
        public float condenseDewLifetime = 5f;
        [Tooltip("Tưới Mầm Hồi Sinh: hồi % máu SON, trói chân quái thường.")]
        public float bloomHealPercent = 0.1f;
        public float bloomRoot = 1.5f;

        [Header("Đòn thường (P2-06..07). Sát thương / tầm từng nhịp combo nằm trong ElementMovesetSO của mỗi hệ")]
        [Tooltip("Sát thương gốc; nhịp combo, kỹ năng nhân với hệ số riêng.")]
        public float basicDamage = 10f;
        [Tooltip("Bấm tiếp trong khoảng này sau khi nhịp trước xong thì nối sang nhịp kế; quá thì về nhịp 1.")]
        public float comboWindow = 0.45f;
        [Tooltip("Gom phím tấn công bấm sớm (giây).")]
        public float attackBuffer = 0.15f;
        [Tooltip("Gom phím đánh / đổi vũ khí khi đang ra đòn (giây): bấm sớm vẫn nối được combo.")]
        public float weaponBuffer = 0.28f;
        [Tooltip("Đánh tiếp ngay trong động tác thu thế hoặc sau đòn tráo: nhân sát thương nhịp nối.")]
        public float linkBonus = 1.25f;
        public float basicCooldown = 0.28f;
        [Tooltip("Vùng chém trước mặt: rộng × cao (u).")]
        public Vector2 basicReach = new Vector2(2.6f, 2.6f);
        public float baseCritChance = 0.05f;
        public float critMultiplier = 1.5f;
        public float spiritPerHit = 4f;
        [Tooltip("Tàn lửa của nhịp chém Hỏa: thiêu đốt mỗi giây.")]
        public float emberDps = 2f;
        [Tooltip("Khóa đòn thường sau khi tung kỹ năng / tuyệt kỹ (giây).")]
        public float castLockout = 0.3f;

        [Header("SON")]
        public float playerMaxHp = 100f;
        public float playerMaxSpirit = 100f;
        [Tooltip("Nộ Hoa: đầy 100% mới dùng được Tuyệt kỹ Lõi (§5.4). Spec chưa ghi cách tích — giá trị đề xuất.")]
        public float playerMaxBloom = 100f;
        public float bloomPerHit = 3f;
        public float bloomPerShatter = 15f;
        public float bloomPerReaction = 8f;

        [Header("SON trúng đòn & hồi sinh (P2-12). Spec chưa ghi số — giá trị đề xuất")]
        [Tooltip("Bất tử sau khi trúng đòn (giây), SON nhấp nháy.")]
        public float hurtInvulnerability = 1f;
        [Tooltip("Hất lùi khi trúng đòn: ngang × đẩy của đòn, dọc cố định (u/s).")]
        public float hurtKnockbackX = 9f;
        public float hurtKnockbackY = 7f;
        [Tooltip("Khóa điều khiển ngang sau khi bị hất (giây).")]
        public float hurtControlLock = 0.22f;
        [Tooltip("Ngã xuống bao lâu thì hồi sinh ở Đài Hoa Nhụy gần nhất (giây).")]
        public float deathDelay = 1.4f;
        [Tooltip("Bất tử sau khi hồi sinh (giây).")]
        public float respawnInvulnerability = 1.5f;
        [Tooltip("Rơi xuống vực: mất phần này của máu tối đa rồi về chỗ đứng vững gần nhất.")]
        public float fallDamagePercent = 0.15f;

        [Header("Đổi hệ §5.4")]
        [Tooltip("Bánh xe Ngũ Hành làm chậm thời gian 70% → tỉ lệ 0.3.")]
        public float wheelTimeScale = 0.3f;
        [Tooltip("Cần/phím phải đẩy quá ngưỡng này mới chọn cánh.")]
        public float wheelDeadZone = 0.5f;
    }
}
