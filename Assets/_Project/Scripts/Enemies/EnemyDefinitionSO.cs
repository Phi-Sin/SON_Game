using System;
using SON.Core;
using SON.Progression;
using SON.VFX;
using UnityEngine;

namespace SON.Enemies
{
    public enum EnemyAttackKind
    {
        /// <summary>Đứng tại chỗ chém vùng trước mặt.</summary>
        Swipe,
        /// <summary>Lao tới <see cref="EnemyAttackSpec.lungeDistance"/> u, vùng đánh đi theo thân.</summary>
        Lunge,
        /// <summary>Nhảy tới chỗ SON rồi đập xuống: vùng đánh hai bên thân lúc chạm đất (Boss).</summary>
        Slam,
        /// <summary>Đứng xa bắn đạn về phía SON.</summary>
        Shoot,
    }

    /// <summary>Một đòn của quái (spec §5.5: quái thường 2–3 đòn, báo trước rõ 0.4–0.6 s).</summary>
    [Serializable]
    public struct EnemyAttackSpec
    {
        public string displayName;
        public EnemyAttackKind kind;
        [Tooltip("SON trong khoảng ngang này (u, tính từ mép thân) thì có thể dùng đòn.")]
        public float triggerRange;
        [Tooltip("Báo trước (giây): dấu ! + thân sáng đỏ. Spec §5.5: 0.4–0.6 s.")]
        [Range(0.2f, 1.2f)] public float telegraph;
        [Tooltip("Thời gian vùng đánh có hiệu lực (giây).")]
        public float active;
        [Tooltip("Hồi sau đòn: đứng yên, dễ bị phản công (giây).")]
        public float recovery;
        public float damage;
        [Tooltip("Hệ số hất lùi SON (1 = mặc định trong CombatTuning).")]
        public float knockback;
        [Tooltip("Vùng đánh trước mặt: rộng × cao (u), canh giữa theo chiều cao thân.")]
        public Vector2 reach;
        [Tooltip("Lao (Lunge): quãng đường (u).")]
        public float lungeDistance;
        [Tooltip("Hiệu ứng lúc ra đòn (pixelfx), gốc ở chân quái.")]
        public VfxClipSO vfx;
        public Vector2 vfxOffset;
        [Tooltip("Boss: đòn chỉ dùng từ phase này trở đi (1–3). Quái thường để 1.")]
        [Range(1, 3)] public int minPhase;
        [Tooltip("Đập (Slam): độ cao cú nhảy (u).")]
        public float leapHeight;
        [Tooltip("Bắn (Shoot): đạn bay (u/s), số viên, độ xòe (độ), họng súng tính từ chân (x theo hướng mặt).")]
        public float shotSpeed;
        [Min(0)] public int shots;
        public float shotSpread;
        public Vector2 muzzle;
        public VfxClipSO shotVfx;
        public VfxClipSO shotImpact;
    }

    /// <summary>Món rơi khi quái bị hạ. Quái nhỏ chương 1: 10% ra món riêng của loài; mini boss và boss chắc chắn rơi.</summary>
    [Serializable]
    public struct EnemyDrop
    {
        public ResourceSO resource;
        [Min(0)] public int count;
        [Tooltip("Khả năng rơi 0..1. Để 0 = chắc chắn rơi.")]
        [Range(0f, 1f)] public float chance;

        /// <summary><paramref name="roll"/> là số ngẫu nhiên 0..1.</summary>
        public bool Drops(float roll) => chance <= 0f || roll < chance;
    }

    /// <summary>
    /// Dữ liệu một loài Bacterian (P2-10): hệ, giáp, máu, tốc độ, tầm phát hiện và bộ đòn. Không hardcode trong code.
    /// Asset: <c>Data/Enemies/Enemy_*.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Enemies/Enemy Definition")]
    public class EnemyDefinitionSO : ScriptableObject
    {
        public string displayName = "Bacterian";
        public ElementType element = ElementType.Kim;
        [Min(0f)] public float maxArmor = 60f;
        [Min(1f)] public float maxHp = 120f;
        [Tooltip("Thân (rộng × cao, u), gốc ở chân.")]
        public Vector2 size = new Vector2(1.6f, 2.6f);

        [Header("Di chuyển")]
        public float moveSpeed = 2.6f;
        [Tooltip("Đi tuần quanh chỗ đứng gốc trong bán kính này (u). 0 = đứng gác.")]
        public float patrolRadius = 3f;
        public float patrolSpeed = 1.2f;
        [Tooltip("Thấy SON trong khoảng ngang / dọc này thì đuổi.")]
        public float aggroRange = 9f;
        public float aggroHeight = 4f;
        [Tooltip("SON đi xa quá khoảng này (u, tính từ chỗ gốc) thì bỏ đuổi, quay về.")]
        public float leashRange = 16f;

        [Header("Đi lại tự do (quái chương 1)")]
        [Tooltip("Bật: không bị buộc vào chỗ gốc. Tự đi khắp nơi đi được, nghỉ, ngó quanh, nhảy bậc / khe, thả mình xuống tầng dưới; thấy hoặc nghe SON thì đuổi, mất dấu thì tới chỗ thấy cuối để tìm. Tắt: đi tuần và dây buộc như cũ.")]
        public bool roams;
        [Tooltip("Nghe thấy SON trong khoảng này dù quay lưng hoặc bị che (u).")]
        public float hearRange = 5f;
        [Tooltip("Sững lại khi vừa phát hiện (giây).")]
        public float alertTime = 0.35f;
        [Tooltip("Không thấy SON bao lâu thì coi là mất dấu (giây).")]
        public float loseTime = 2.5f;
        [Tooltip("Tìm quanh chỗ thấy cuối trong bao lâu (giây).")]
        public float searchTime = 4f;
        [Tooltip("Phát hiện SON thì gọi đồng bọn trong khoảng này (u). 0 = không gọi.")]
        public float callRange = 10f;
        [Tooltip("Nhảy cao nhất / xa nhất, và dám thả mình xuống sâu nhất (u). 0 = không làm được.")]
        public float jumpHeight = 4.4f;
        public float jumpGap = 5f;
        public float dropDepth = 12f;

        [Header("Bay")]
        [Tooltip("Quái bay: lượn trên đầu SON, đòn Lao thành cú bổ nhào.")]
        public bool flying;
        public float hoverHeight = 4.5f;

        [Header("Đánh")]
        public EnemyAttackSpec[] attacks = Array.Empty<EnemyAttackSpec>();
        [Tooltip("Nghỉ giữa hai đòn (giây).")]
        public float attackCooldown = 0.9f;
        [Tooltip("Chạm thân quái khi nó không choáng: mất máu nhẹ.")]
        public float contactDamage = 5f;
        [Tooltip("Khựng khi trúng đòn lúc đang đi / đuổi (giây). Lúc báo trước / ra đòn thì không khựng (chỉ Choáng mới cắt đòn).")]
        public float flinchTime = 0.22f;

        [Header("Rơi đồ & hiệu ứng")]
        public EnemyDrop[] drops = Array.Empty<EnemyDrop>();
        [Tooltip("Dấu ! báo trước đòn (pixelfx), gốc ở đỉnh đầu.")]
        public VfxClipSO alert;
        [Tooltip("Hiệu ứng khi bị hạ.")]
        public VfxClipSO death;

        [Header("Tinh Anh: vỏ chắn phía trước (P2-13, spec §5.5)")]
        [Tooltip("Có vỏ: lúc đi / đuổi / về thì đòn đánh từ phía trước bị chặn. Đánh sau lưng, đánh lúc nó ra đòn, hoặc làm Choáng (Địa Chấn) để vỡ vỏ.")]
        public bool frontShell;
        [Tooltip("Vỏ vỡ bao lâu (giây) sau khi bị Choáng.")]
        public float shellBreakTime = 5f;
        public VfxClipSO blockVfx;
        public VfxClipSO shellBreakVfx;

        [Header("Đột Biến 2 hệ (P2-13, spec §5.5)")]
        [Tooltip("Hệ thứ hai. None = quái một hệ.")]
        public ElementType secondElement = ElementType.None;
        [Tooltip("Giữ một hệ bao lâu rồi đổi (giây).")]
        public float shiftInterval = 8f;
        [Tooltip("Đổi hệ: đứng yên, thân chuyển màu (spec: 1.0 s rõ rệt).")]
        [Range(0.5f, 2f)] public float shiftTime = 1f;
        public VfxClipSO shiftVfx;

        public bool IsMutant => secondElement != ElementType.None && secondElement != element;
    }
}
