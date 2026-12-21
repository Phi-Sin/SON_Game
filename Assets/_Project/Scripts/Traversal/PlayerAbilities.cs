using System;
using SON.Combat;
using SON.Core;
using SON.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// P3-01: giữ <see cref="AbilitySet"/> của SON và áp vào motor (nhảy trên không, bám tường, Dash, Đập Đất,
    /// Cột Hổ Phách), Vine Grapple, Tidal Bash và các hệ dùng được khi chiến đấu. Không gán bộ bắt đầu thì mở hết
    /// (phòng thử cũ, test). Phòng thử khóa–chìa đặt bộ riêng qua <see cref="SceneAbilityLoadout"/>.
    /// </summary>
    [NoAutoStaticsCleanup] // Current tự gán lại khi SON bật
    [DefaultExecutionOrder(-45)]
    [RequireComponent(typeof(OriMovementController))]
    public class PlayerAbilities : MonoBehaviour
    {
        [Tooltip("Bộ kỹ năng lúc vào game. Để trống = mở hết (bản thử). Khi có SaveSystem (P4-01) đọc từ save.")]
        [SerializeField] AbilityLoadoutSO startLoadout;

        OriMovementController _controller;
        PlayerCombat _combat;

        public static PlayerAbilities Current { get; private set; }
        public AbilitySet Set { get; private set; }
        /// <summary>Vừa nhận kỹ năng / nguyên tố mới.</summary>
        public event Action<Ability, int> Granted;

        void Awake()
        {
            _controller = GetComponent<OriMovementController>();
            _combat = GetComponent<PlayerCombat>();
            Set = startLoadout != null
                ? new AbilitySet(startLoadout.abilities, startLoadout.ElementMask)
                : new AbilitySet(Abilities.All, Elements.AllMask);
            Set.Changed += Apply;
        }

        void OnEnable() => Current = this;
        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        void Start() => Apply();

        public bool Has(Ability a) => Set != null && Set.Has(a);

        public bool Grant(Ability a, ElementType element)
        {
            bool changed = Set.Grant(a, Elements.Bit(element));
            if (changed) Granted?.Invoke(a, Elements.Bit(element));
            return changed;
        }

        public void ResetTo(AbilityLoadoutSO loadout)
        {
            if (loadout == null) UnlockAll();
            else Set.Set(loadout.abilities, loadout.ElementMask);
            Apply();
        }

        public void UnlockAll()
        {
            Set.Set(Abilities.All, Elements.AllMask);
            Apply();
        }

        /// <summary>Áp bộ kỹ năng hiện tại vào motor, dây leo, Bash và hệ chiến đấu.</summary>
        public void Apply()
        {
            if (Set == null) return;
            PlayerMotor m = _controller != null ? _controller.Motor : null;
            if (m != null)
            {
                m.AirJumpLimit = Set.Has(Ability.BloomJump) ? m.Tuning.maxAirJumps : 0;
                m.WallClingEnabled = Set.Has(Ability.WallCling);
                m.DashEnabled = Set.Has(Ability.Dash);
                m.SlamEnabled = Set.Has(Ability.SeismicSlam);
                m.PillarEnabled = Set.Has(Ability.AmberPillar);
                m.DiveEnabled = Set.Has(Ability.HydroDash);
                m.HydroDashEnabled = Set.Has(Ability.HydroDash);
                m.GlideEnabled = Set.Has(Ability.ThermalGlide);
                m.SolarEnabled = Set.Has(Ability.SolarAwakening);
            }
            if (_controller != null)
            {
                _controller.SetBashUnlocked(Set.Has(Ability.TidalBash));
                if (_controller.Grapple != null)
                {
                    _controller.Grapple.Enabled = Set.Has(Ability.VineGrapple);
                    if (!_controller.Grapple.Enabled) _controller.Grapple.Cancel(m);
                }
            }
            if (_combat != null && _combat.Stance != null && Set.ElementMask != 0)
                _combat.Stance.SetUnlocked(Set.ElementMask);
        }
    }
}
