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
        MaterialPropertyBlock _block;

        void Awake()
        {
            _target = GetComponent<CombatTarget>();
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
            if (_target.HitFlash > 0f) c = Color.white;
            c.a = 1f;

            _block.SetColor(BaseColorId, c);
            body.SetPropertyBlock(_block);
        }
    }
}
