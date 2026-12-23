using SON.Combat;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Thanh giáp và máu nhỏ trên đầu quái; chỉ hiện sau khi trúng đòn.</summary>
    [RequireComponent(typeof(CombatTarget))]
    public class EnemyBar : MonoBehaviour
    {
        [SerializeField] SpriteRenderer back, hp, armor;
        [SerializeField] float width = 2.4f;
        CombatTarget _t;
        float _show;

        public void Configure(SpriteRenderer b, SpriteRenderer h, SpriteRenderer a, float w) { back = b; hp = h; armor = a; width = w; }

        void Awake()
        {
            _t = GetComponent<CombatTarget>();
            _t.Hit += (t, r) => _show = 3.5f;
        }

        void OnEnable() { _show = 0f; Set(0f); }

        void Set(float a)
        {
            bool on = a > 0f;
            back.enabled = hp.enabled = on;
            armor.enabled = on && _t != null && _t.Armor != null && _t.Armor.HasArmor;
        }

        void LateUpdate()
        {
            if (_show <= 0f) return;
            _show -= Time.deltaTime;
            Set(_t.IsAlive ? _show : 0f);
            if (!_t.IsAlive) { _show = 0f; return; }
            Fill(hp, _t.Armor.HpFraction);
            Fill(armor, _t.Armor.ArmorFraction);
        }

        void Fill(SpriteRenderer r, float k)
        {
            // sprite chấm 2 px (0.125 u)
            Transform x = r.transform;
            Vector3 s = x.localScale;
            s.x = Mathf.Max(0f, k) * width / 0.125f;
            x.localScale = s;
            Vector3 p = x.localPosition;
            p.x = -width * 0.5f + k * width * 0.5f;
            x.localPosition = p;
        }
    }
}
