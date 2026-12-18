using SON.VFX;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Hiệu ứng trạng thái trên một mục tiêu: vỡ giáp, lửa cháy (lặp tới khi hết thiêu đốt), sao choáng quanh đầu,
    /// rễ trói ở chân. Hình nộm và quái đều gắn.
    /// </summary>
    [RequireComponent(typeof(CombatTarget))]
    public class CombatTargetFx : MonoBehaviour
    {
        CombatTarget _target;
        VfxHandle _burn;
        VfxHandle _stun;

        void Awake() => _target = GetComponent<CombatTarget>();

        void OnEnable()
        {
            _target.Shattered += OnShattered;
            _target.Rooted += OnRooted;
        }

        void OnDisable()
        {
            _target.Shattered -= OnShattered;
            _target.Rooted -= OnRooted;
            _burn.Stop(true);
            _stun.Stop(true);
        }

        void OnShattered(CombatTarget t)
        {
            Vector2 at = (Vector2)t.transform.position + Vector2.up * (t.Size.y * 0.25f);
            CombatFx.Shatter(t.Element, at, 1);
        }

        void OnRooted(CombatTarget t)
        {
            if (CombatFx.Library != null) CombatFx.Play(CombatFx.Library.rooted, t.transform.position);
        }

        void LateUpdate()
        {
            CombatVfxSO lib = CombatFx.Library;
            if (lib == null) return;
            bool alive = _target.IsAlive;

            bool burning = alive && _target.BurnRemaining > 0f;
            if (burning && !_burn.IsPlaying)
                _burn = CombatFx.Play(lib.burning, (Vector2)transform.position + Vector2.up * 0.4f, false, 0f, transform);
            else if (!burning && _burn.IsPlaying) _burn.Stop();

            bool stunned = alive && _target.IsStunned;
            if (stunned && !_stun.IsPlaying)
                _stun = CombatFx.Play(lib.stunned, (Vector2)transform.position + Vector2.up * (_target.Size.y - 0.4f), false, 0f, transform);
            else if (!stunned && _stun.IsPlaying) _stun.Stop();
        }
    }
}
