using SON.Core;
using SON.Enemies;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>Phần một Ấn Ngũ Hành cộng thêm cho chiêu của hệ đó.</summary>
    public struct SealPower
    {
        /// <summary>Phần Linh Lực được bớt, phần tầm chiêu được thêm (0..1).</summary>
        public float thrift, reach;
        /// <summary>Trị số hiệu ứng riêng của bậc 3; 0 = chưa có.</summary>
        public float special;
    }

    public partial class PlayerCombat
    {
        readonly SealPower[] _seals = new SealPower[6];
        /// <summary>Phần thưởng một lần của chiêu này (hồi máu, hoàn Linh Lực) đã nhận chưa.</summary>
        bool _sealSpent;

        public void SetSeal(ElementType e, SealPower s) => _seals[(int)e] = s;
        public SealPower Seal(ElementType e) => _seals[(int)e];

        /// <summary>Linh Lực thật sự phải trả cho chiêu của món đang cầm.</summary>
        public float SkillCost(float cost, ElementType e) => cost * (1f - _seals[(int)e].thrift);

        Vector2 SealReach(Vector2 reach, ElementType e) => reach * (1f + _seals[(int)e].reach);

        /// <summary>Kim bậc 3: mọi nhát chém đều chém vỡ đạn thù trong tầm.</summary>
        void SealCut(Rect area, ElementType e)
        {
            if (e == ElementType.Kim && _seals[(int)e].special > 0f) EnemyProjectile.Cut(area);
        }

        /// <summary>Chiêu vừa trúng <paramref name="n"/> mục tiêu trong _hits: hiệu ứng riêng của ấn bậc 3.</summary>
        void SealHit(ElementType e, int n)
        {
            float v = _seals[(int)e].special;
            if (v <= 0f || n <= 0) return;
            for (int i = 0; i < n; i++)
            {
                if (e == ElementType.Hoa) _hits[i].ApplyBurn(tuning.basicDamage * v, tuning.wildfireDuration);
                else if (e == ElementType.Tho) _hits[i].ApplyStun(v);
            }
            if (_sealSpent) return;
            _sealSpent = true;
            if (e == ElementType.Moc) { Vitals.Heal(Vitals.MaxHp * v); Feed(FeedKind.Heal, Vitals.MaxHp * v); }
            else if (e == ElementType.Thuy) { Vitals.GainSpirit(v); Feed(FeedKind.Spirit, v); }
        }
    }
}
