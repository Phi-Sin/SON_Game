using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Máu, lá chắn, Năng Lượng Nguyên Tố (Spirit, cho Kỹ năng) và Nộ Hoa (cho Tuyệt kỹ Lõi) của SON.
    /// Nhận sát thương, bất tử ngắn, chết/hồi sinh làm ở P2-12.
    /// </summary>
    public class PlayerVitals
    {
        float _shieldTimer;

        public float MaxHp { get; private set; }
        public float Hp { get; private set; }
        public float Shield { get; private set; }
        public float MaxSpirit { get; private set; }
        public float Spirit { get; private set; }
        public float MaxBloom { get; private set; }
        public float Bloom { get; private set; }
        public bool BloomFull => Bloom >= MaxBloom - 0.001f;
        public float ShieldRemaining => Shield > 0f ? _shieldTimer : 0f;

        public PlayerVitals(float maxHp, float maxSpirit, float maxBloom = 100f)
        {
            MaxHp = Mathf.Max(1f, maxHp);
            MaxSpirit = Mathf.Max(1f, maxSpirit);
            MaxBloom = Mathf.Max(1f, maxBloom);
            Hp = MaxHp;
        }

        public void Heal(float amount) => Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0f, amount));

        public void GainSpirit(float amount) => Spirit = Mathf.Clamp(Spirit + amount, 0f, MaxSpirit);

        /// <summary>Trừ Spirit nếu đủ; không đủ thì không trừ và trả về false.</summary>
        public bool SpendSpirit(float amount)
        {
            if (Spirit + 0.001f < amount) return false;
            Spirit = Mathf.Max(0f, Spirit - amount);
            return true;
        }

        public void GainBloom(float amount) => Bloom = Mathf.Clamp(Bloom + amount, 0f, MaxBloom);

        /// <summary>Tuyệt kỹ Lõi tiêu 100% Nộ Hoa.</summary>
        public bool SpendBloom()
        {
            if (!BloomFull) return false;
            Bloom = 0f;
            return true;
        }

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

        /// <summary>Phòng thử: nạp đầy Spirit và Nộ Hoa.</summary>
        public void FillMeters()
        {
            Spirit = MaxSpirit;
            Bloom = MaxBloom;
        }

        public void Tick(float dt)
        {
            if (_shieldTimer <= 0f) return;
            _shieldTimer -= dt;
            if (_shieldTimer <= 0f) Shield = 0f;
        }
    }
}
