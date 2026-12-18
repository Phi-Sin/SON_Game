using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Máu, lá chắn và Năng Lượng Nguyên Tố (Spirit) của SON. Bản tối thiểu cho P2-04 (lá chắn, hồi máu, hồi Spirit);
    /// nhận sát thương, bất tử ngắn, chết/hồi sinh làm ở P2-12.
    /// </summary>
    public class PlayerVitals
    {
        float _shieldTimer;

        public float MaxHp { get; private set; }
        public float Hp { get; private set; }
        public float Shield { get; private set; }
        public float MaxSpirit { get; private set; }
        public float Spirit { get; private set; }
        public float ShieldRemaining => Shield > 0f ? _shieldTimer : 0f;

        public PlayerVitals(float maxHp, float maxSpirit)
        {
            MaxHp = Mathf.Max(1f, maxHp);
            MaxSpirit = Mathf.Max(1f, maxSpirit);
            Hp = MaxHp;
        }

        public void Heal(float amount) => Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0f, amount));

        public void GainSpirit(float amount) => Spirit = Mathf.Clamp(Spirit + amount, 0f, MaxSpirit);

        /// <summary>Lá chắn tạm: lấy giá trị lớn hơn nếu đang có, làm mới thời gian.</summary>
        public void AddShield(float amount, float duration)
        {
            Shield = Mathf.Max(Shield, amount);
            _shieldTimer = Mathf.Max(_shieldTimer, duration);
        }

        /// <summary>Nhận sát thương: lá chắn đỡ trước. Trả về phần trừ vào máu.</summary>
        public float TakeDamage(float amount)
        {
            if (amount <= 0f) return 0f;
            float absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            float toHp = amount - absorbed;
            Hp = Mathf.Max(0f, Hp - toHp);
            return toHp;
        }

        /// <summary>Dùng để test / sửa máu trong phòng thử.</summary>
        public void SetHp(float hp) => Hp = Mathf.Clamp(hp, 0f, MaxHp);

        public void Tick(float dt)
        {
            if (_shieldTimer <= 0f) return;
            _shieldTimer -= dt;
            if (_shieldTimer <= 0f) Shield = 0f;
        }
    }
}
