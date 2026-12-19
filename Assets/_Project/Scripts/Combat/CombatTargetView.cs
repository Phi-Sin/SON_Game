using SON.Core;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Hình giữ chỗ của <see cref="CombatTarget"/>: thân tô màu hệ (spec §10: hào quang màu nguyên tố),
    /// chớp trắng khi trúng đòn, nhấp nháy tối khi choáng, ẩn khi bị hạ. Đồ họa thật làm ở GĐ5–6.
    /// </summary>
    [RequireComponent(typeof(CombatTarget))]
    public class CombatTargetView : MonoBehaviour
    {
        [SerializeField] Renderer body;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        CombatTarget _target;
        SON.Enemies.EnemyController _enemy;
        static readonly Color Alert = new Color(1f, 0.25f, 0.2f);
        MaterialPropertyBlock _block;

        void Awake()
        {
            _target = GetComponent<CombatTarget>();
            _enemy = GetComponent<SON.Enemies.EnemyController>();
            if (body == null) body = GetComponentInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (body == null || _target.Armor == null) return;
            bool alive = _target.IsAlive;
            if (body.enabled != alive) body.enabled = alive;
            if (!alive) return;

            ElementalArmor a = _target.Armor;
            Color c = Elements.Color(_target.Element);
            if (a.IsBroken) c = Color.Lerp(c, new Color(0.25f, 0.2f, 0.3f), 0.55f); // lõi trần: mất lớp vỏ màu hệ
            if (a.IsStunned && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f) c *= 0.55f;
            if (_target.RootRemaining > 0f) c = Color.Lerp(c, Elements.Color(ElementType.Moc), 0.5f);
            if (_target.BurnRemaining > 0f) c = Color.Lerp(c, Elements.Color(ElementType.Hoa), 0.35f + 0.25f * Mathf.Sin(Time.time * 20f));
            if (_enemy != null)
            {
                // P2-10: báo trước đòn = thân nháy đỏ ngày càng nhanh; lúc ra đòn sáng hẳn lên
                if (_enemy.State == SON.Enemies.EnemyState.Telegraph)
                {
                    float k = _enemy.StateTime / Mathf.Max(0.05f, _enemy.TelegraphTime);
                    c = Color.Lerp(c, Alert, 0.45f + 0.4f * Mathf.Sin(Time.time * Mathf.Lerp(18f, 40f, k)));
                }
                else if (_enemy.State == SON.Enemies.EnemyState.Attack) c = Color.Lerp(c, Color.white, 0.5f);
                // P2-13 Đột Biến: 1.0 s chuyển màu hệ cũ → hệ mới, nhấp nháy hai màu rồi chốt
                else if (_enemy.State == SON.Enemies.EnemyState.Shift)
                {
                    float k = _enemy.ShiftProgress;
                    Color next = Elements.Color(_enemy.NextElement);
                    float flick = Mathf.Repeat(Time.time * Mathf.Lerp(6f, 16f, k), 1f) < 0.5f ? 0f : 1f;
                    c = Color.Lerp(c, next, Mathf.Clamp01(k * 0.7f + flick * 0.3f + (k > 0.85f ? 1f : 0f)));
                }
                // P2-14 Boss chuyển phase: sáng trắng chớp
                else if (_enemy.State == SON.Enemies.EnemyState.Hold)
                    c = Color.Lerp(c, Color.white, 0.35f + 0.35f * Mathf.Sin(Time.time * 30f));
            }
            if (_target.HitFlash > 0f) c = Color.white;
            c.a = 1f;

            _block.SetColor(BaseColorId, c);
            body.SetPropertyBlock(_block);
        }
    }
}
