using System;
using SON.Core;
using SON.VFX;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Đánh bằng vũ khí: mang một món gần và một món xa, đổi qua lại bất cứ lúc nào. Nguyên tố lấy từ viên khảm của món đang cầm.
    /// Combo không có khoảng chết: nhịp 1 → 2 → 3 → thu thế (vẫn là một đòn) → nhịp 1 mạnh hơn. Đổi món giữa chừng ra
    /// đòn tráo và giữ nguyên nhịp combo. Chưa mang vũ khí nào (phòng thử cũ) thì dùng bộ chiêu nguyên tố như trước.
    /// </summary>
    public partial class PlayerCombat
    {
        enum MoveKind : byte { None, Beat, Flow, Draw, Skill }

        readonly WeaponSlot[] _slots = new WeaponSlot[2];
        MoveKind _move;
        WeaponBeat _beat;
        float _moveTime, _moveLength;
        bool _beatLanded;
        bool _linked;
        WeaponSkill _cast;
        bool _castBurst;
        int _castHits;
        float _castNext;
        bool _castChained;
        float _guardTime;
        /// <summary>Hồi chiêu riêng từng kỹ năng: [ô × 2 + (kỹ năng 2 ? 1 : 0)].</summary>
        readonly float[] _cooldown = new float[4];
        int _rainLeft;
        float _rainNext;
        WeaponSkill _rain;
        ElementType _rainElement;
        float _swapBuffer;
        Vector2 _rainAt;
        bool _dived;

        /// <summary>Đang mang vũ khí (luật mới); false = bộ chiêu nguyên tố của phòng thử.</summary>
        public bool Armed => _slots[HeldIndex].weapon != null;
        public int HeldIndex { get; private set; }
        public WeaponSlot Held => _slots[HeldIndex];
        public WeaponSlot Slot(int i) => _slots[i];
        /// <summary>Số đòn liền nhau trong chuỗi hiện tại, kể cả thu thế và đòn tráo.</summary>
        public int Chain { get; private set; }
        public float CooldownOf(int slot, bool burst) => Mathf.Max(0f, _cooldown[slot * 2 + (burst ? 1 : 0)]);
        /// <summary>Bốn kỹ năng dùng được ngay (nghỉ ở đền, thử đòn).</summary>
        public void RefreshSkills() { for (int i = 0; i < _cooldown.Length; i++) _cooldown[i] = 0f; }
        public bool Guarding => _guardTime > 0f;
        /// <summary>Đang trong động tác thu thế: bấm đánh lúc này là nối combo.</summary>
        public bool InFlow => _move == MoveKind.Flow;
        public bool Acting => _move != MoveKind.None;
        public bool Casting => _move == MoveKind.Skill;
        /// <summary>Đang giương cung, chưa buông dây.</summary>
        public bool Drawing => (_move == MoveKind.Beat && !_beatLanded) || (_move == MoveKind.Skill && _castHits < Mathf.Max(1, _cast.hits));

        /// <summary>Trang bị và thuốc: nhân sát thương gây ra / nhận vào.</summary>
        public float GearDamage { get; set; } = 1f;
        /// <summary>Thời gian hồi kỹ năng nhân với số này (Đài Khảm Hổ Phách).</summary>
        public float CooldownScale { get; set; } = 1f;
        public float BuffDamage { get; set; } = 1f;

        /// <summary>Bắt đầu một động tác: (clip, tốc độ, có kéo vệt chém không).</summary>
        public event Action<VfxClipSO, float, bool> MovePlayed;
        /// <summary>Động tác bị cắt (lướt né, trúng đòn).</summary>
        public event Action MoveCancelled;
        /// <summary>Vừa đổi sang món khác (ô mới).</summary>
        public event Action<int> Swapped;
        /// <summary>Vừa bắn (vị trí nòng).</summary>
        public event Action<Vector2> Fired;
        /// <summary>Vừa đỡ được một đòn.</summary>
        public event Action Guarded;

        /// <summary>Đặt vũ khí vào ô 0 (gần) hoặc 1 (xa).</summary>
        public void Equip(int slot, in WeaponSlot w)
        {
            _slots[slot] = w;
            if (slot == HeldIndex || !Armed) Hold(_slots[HeldIndex].weapon != null ? HeldIndex : slot);
        }

        void Hold(int slot)
        {
            HeldIndex = slot;
            WeaponSlot s = _slots[slot];
            if (s.weapon == null) return;
            WeaponPower = s.power > 0f ? s.power : 1f;
            AttackSpeed = s.speed > 0f ? s.speed : 1f;
            if (Stance != null && s.element != ElementType.None)
            {
                if (!Stance.IsUnlocked(s.element)) Stance.Unlock(s.element);
                Stance.Select(s.element);
            }
        }

        /// <summary>Cắt động tác đang chạy; nhịp combo vẫn giữ trong một khoảng ngắn để lướt né xong đánh tiếp được.</summary>
        void CancelMove()
        {
            if (_move == MoveKind.None) return;
            _move = MoveKind.None;
            _guardTime = 0f;
            _comboResetTimer = tuning.comboWindow;
            MoveCancelled?.Invoke();
        }

        void ResetWeapon()
        {
            _move = MoveKind.None;
            _guardTime = 0f;
            RefreshSkills();
            _rainLeft = 0;
            _linked = false;
            Chain = 0;
        }

        // ---------- nhịp combo ----------

        void UpdateWeapon(float dt)
        {
            for (int i = 0; i < _cooldown.Length; i++) if (_cooldown[i] > 0f) _cooldown[i] -= dt;
            if (_rainLeft > 0) UpdateRain(dt);
            if (_guardTime > 0f) _guardTime -= dt;
            if (_swapBuffer > 0f) _swapBuffer -= Time.unscaledDeltaTime;
            if (_move == MoveKind.None) { if (_comboResetTimer <= 0f) Chain = 0; return; }
            if (_move != MoveKind.Skill && _controller.Motor != null && _controller.Motor.IsDashing) { CancelMove(); return; }

            _moveTime += dt * (_move == MoveKind.Skill ? 1f : AttackSpeed);
            if (_move == MoveKind.Skill) { UpdateCast(); return; }
            if (!_beatLanded && _moveTime >= _beat.hitAt) { _beatLanded = true; Land(_beat); }
            if (_moveTime < _moveLength) return;
            // hết nhịp mà không bấm: nhịp cuối tự chảy vào thu thế, các nhịp khác trả người về thế thủ
            if (_move == MoveKind.Beat && ComboIndex == 0 && Held.weapon.flow.clip != null) { Begin(MoveKind.Flow, Held.weapon.flow, true); return; }
            _move = MoveKind.None;
            _comboResetTimer = tuning.comboWindow;
        }

        /// <summary>Nhịp đang chạy đã qua đoạn khóa: đánh tiếp, đổi món hoặc tung chiêu được.</summary>
        public bool BeatOpen => _move == MoveKind.None || (_move != MoveKind.Skill && _moveTime >= _beat.next);

        void ReadWeaponInput()
        {
            if (Pressed(attack)) _attackBuffer = tuning.weaponBuffer;
            if (Pressed(elementNext) || Pressed(elementPrevious)) _swapBuffer = tuning.weaponBuffer;
            if (WheelOpen || BashBusy) return;
            if (_swapBuffer > 0f && BeatOpen) { _swapBuffer = 0f; Swap(); return; }
            if (_attackBuffer > 0f && BeatOpen && AttackCooldown <= 0f) { _attackBuffer = 0f; AttackWithWeapon(); return; }
            if (!BeatOpen) return;
            if (Pressed(skill)) CastWeapon(false);
            else if (Pressed(ultimate) && !UltimateButtonIsGrab()) CastWeapon(true);
        }

        /// <summary>Ra nhịp kế tiếp của món đang cầm.</summary>
        public void AttackWithWeapon()
        {
            WeaponSO w = Held.weapon;
            if (w == null || w.beats.Length == 0) return;
            _linked = _move == MoveKind.Flow || (_move == MoveKind.Draw && Chain > 1);
            int beat = ComboIndex % w.beats.Length;
            ComboIndex = (beat + 1) % w.beats.Length;
            Begin(MoveKind.Beat, w.beats[beat], true);
            Attacked?.Invoke(beat, Held.element);
        }

        void Begin(MoveKind kind, in WeaponBeat beat, bool trail)
        {
            _move = kind;
            _beat = beat;
            _moveTime = 0f;
            _moveLength = beat.clip != null ? beat.clip.Duration : beat.next;
            _beatLanded = beat.damage <= 0f;
            Chain++;
            _comboResetTimer = 0f;
            MovePlayed?.Invoke(beat.clip, AttackSpeed, trail);
        }

        /// <summary>Đổi món gần ↔ xa. Giữa combo thì ra đòn tráo bằng nguyên tố của món mới, nhịp combo giữ nguyên.</summary>
        public bool Swap()
        {
            int other = 1 - HeldIndex;
            if (_slots[other].weapon == null) return false;
            bool inCombo = _move != MoveKind.None || _comboResetTimer > 0f;
            int beat = ComboIndex;
            Hold(other);
            WeaponSO w = Held.weapon;
            ComboIndex = inCombo ? beat % Mathf.Max(1, w.beats.Length) : 0;
            WeaponBeat d = w.draw;
            if (!inCombo) { d.damage = 0f; Chain = 0; }
            Begin(MoveKind.Draw, d, inCombo);
            Swapped?.Invoke(other);
            return true;
        }

        void Land(in WeaponBeat b)
        {
            WeaponSlot s = Held;
            int dir = Facing;
            float damage = b.damage * (_linked ? tuning.linkBonus : 1f);
            if (b.step != 0f && _controller.Motor != null && _controller.Motor.Grounded) _controller.Motor.ApplyKnockback(new Vector2(dir * b.step, 0f), 0.06f);
            if (b.shots > 0)
            {
                for (int i = 0; i < b.shots; i++) Fire(s.weapon.shot, (i - (b.shots - 1) * 0.5f) * b.spread, damage, 1f, false);
                return;
            }
            Streak(b.streak);
            Rect area = b.around ? AroundArea(b.reach) : FrontArea(b.reach, dir);
            LastAttackArea = area;
            int n = Strike(area, s.element, damage, 1f, 0f, b.knockback, b.around ? 0 : dir, out _);
            if (n == 0) return;
            Vitals.GainSpirit(tuning.spiritPerHit);
            RegisterSynergy(s.element, n);
        }

        Rect AroundArea(Vector2 size)
        {
            Vector2 c = (Vector2)transform.position + Vector2.up * (BodySize.y * 0.5f);
            return new Rect(c.x - size.x * 0.5f, c.y - size.y * 0.5f, size.x, size.y);
        }

        void Fire(ProjectileSpec shot, float angle, float damage, float armor, bool fromSkill)
        {
            if (fromSkill) { float k = 1f + _seals[(int)Held.element].reach; shot.range *= k; shot.blastRadius *= k; }
            int dir = Facing;
            float ahead = BodySize.x * 0.5f + 0.4f;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(dir * ahead, shot.muzzleHeight);
            float a = angle * Mathf.Deg2Rad;
            ProjectilePool.Fire(shot, muzzle, new Vector2(Mathf.Cos(a) * dir, Mathf.Sin(a)), Held.element, tuning.basicDamage * damage, armor, fromSkill, WorldMask, _onProjectileHit).SweepFromBody(ahead);
            LastAttackArea = new Rect(muzzle, Vector2.zero);
            Fired?.Invoke(muzzle);
        }

        // ---------- hai kỹ năng của món đang cầm ----------

        /// <summary>Kỹ năng 1 (tiêu Spirit) hoặc kỹ năng 2 (tiêu Nộ Hoa). Trả về false nếu chưa dùng được.</summary>
        public bool CastWeapon(bool burst)
        {
            WeaponSO w = Held.weapon;
            if (w == null) return false;
            WeaponSkill s = burst ? w.burst : w.skill;
            int cool = HeldIndex * 2 + (burst ? 1 : 0);
            float wait = _cooldown[cool];
            if (wait > 0f) { Feed(FeedKind.Denied, wait, OnCooldown); return false; }
            if (burst ? !Vitals.SpendBloom(s.cost) : !Vitals.SpendSpirit(SkillCost(s.cost, Held.element))) { Feed(FeedKind.Denied, s.cost, burst ? NoBloom : NoSpirit); return false; }
            _cooldown[cool] = s.cooldown * CooldownScale;

            _cast = s;
            _castBurst = burst;
            _castHits = 0;
            _sealSpent = false;
            _castNext = s.delay;
            _castChained = false;
            _dived = false;
            _move = MoveKind.Skill;
            _moveTime = 0f;
            _moveLength = Mathf.Max(s.clip != null ? s.clip.Duration : 0f, s.delay + (s.kind == WeaponSkillKind.Rain ? 0f : s.interval * Mathf.Max(0, s.hits - 1)), s.kind == WeaponSkillKind.Guard ? s.duration : 0f);
            Chain++;
            int dir = Facing;
            var motor = _controller.Motor;
            if (s.kind == WeaponSkillKind.Dash && motor != null) motor.ForceDash(dir);
            else if (s.push != Vector2.zero && motor != null) motor.ApplyKnockback(new Vector2(dir * s.push.x, s.push.y), 0.16f);
            if (s.kind == WeaponSkillKind.Guard) _guardTime = s.duration;
            if (s.kind == WeaponSkillKind.Rain)
            {
                float x = transform.position.x + dir * s.reach.x * 0.75f;
                _rainAt = new Vector2(x, GroundY(x, transform.position.y + 1f));
            }
            if (s.kind == WeaponSkillKind.Blink) BlinkBehind(s.reach.x);
            Feed(FeedKind.Ability, 0f, s.displayName);
            // clip ngắn hơn chiêu (loạt đòn dài) thì chạy lại trong UpdateCast
            MovePlayed?.Invoke(s.clip, s.kind == WeaponSkillKind.Guard && s.clip != null ? s.clip.Duration / Mathf.Max(0.1f, s.duration) : 1f, true);
            Casted?.Invoke(burst);
            return true;
        }

        void UpdateCast()
        {
            int hits = _cast.kind == WeaponSkillKind.Rain ? 1 : Mathf.Max(1, _cast.hits);
            if (_cast.kind == WeaponSkillKind.Leap && _castHits == 0 && _controller.Motor != null)
            {
                // bật lên, treo một nhịp rồi cắm thẳng xuống; chạm đất mới nện
                if (!_dived)
                {
                    if (_moveTime < _cast.delay) return;
                    _dived = true;
                    _controller.Motor.ApplyKnockback(new Vector2(Facing * _cast.push.x, -30f), 0.2f);
                    return;
                }
                if (!_controller.Motor.Grounded && _moveTime < _cast.delay + 1f) return;
                _castNext = _moveTime;
                _moveLength = Mathf.Max(_moveLength, _moveTime + 0.12f);
            }
            while (_castHits < hits && _moveTime >= _castNext && _cast.kind != WeaponSkillKind.Guard)
            {
                CastHit(_castHits);
                _castHits++;
                _castNext += _cast.interval;
                if (_move != MoveKind.Skill) return;
                if (_cast.interval <= 0f) continue;
                if (_castHits < hits && _cast.clip != null && _moveTime + 0.05f > _cast.clip.Duration * 0.7f) MovePlayed?.Invoke(_cast.clip, 1.6f, true);
            }
            if (_moveTime < _moveLength) return;
            // chiêu cũng là một mắt xích: xong chiêu thì thu thế, đánh tiếp ngay được
            if (Held.weapon.flow.clip != null && _cast.kind != WeaponSkillKind.Guard) Begin(MoveKind.Flow, Held.weapon.flow, true);
            else _move = MoveKind.None;
        }

        void CastHit(int index)
        {
            ElementType e = Held.element;
            int dir = Facing;
            Rect area;
            Vector2 reach = SealReach(_cast.reach, e);
            switch (_cast.kind)
            {
                case WeaponSkillKind.Shot:
                    if (_cast.interval > 0f) Fire(_cast.shot, ((index * 2) % 3 - 1) * _cast.spread, _cast.damage, _cast.armorScale, true);
                    else Fire(_cast.shot, (index - (_cast.hits - 1) * 0.5f) * _cast.spread, _cast.damage, _cast.armorScale, true);
                    return;
                case WeaponSkillKind.Rain:
                    // bắn lên trời xong là tay rảnh: mưa tự rơi trong lúc SON đánh tiếp hoặc đổi món
                    _rain = _cast; _rainElement = e; _rainLeft = _cast.hits; _rainNext = 0.18f;
                    Fired?.Invoke((Vector2)transform.position + new Vector2(dir * 0.6f, BodySize.y));
                    return;
                case WeaponSkillKind.Spin: area = AroundArea(reach); break;
                case WeaponSkillKind.Leap:
                    area = GroundArea(new Vector2(transform.position.x, GroundY(transform.position.x, transform.position.y)), reach.x, reach.y);
                    CombatFx.Play(SlamVfx, area.min + new Vector2(area.width * 0.5f, 0.3f));
                    break;
                case WeaponSkillKind.Dash:
                    area = AroundArea(reach); break;
                default: area = FrontArea(reach, dir); break;
            }
            LastAttackArea = area;
            Streak(_cast.streak);
            bool around = _cast.kind == WeaponSkillKind.Spin || _cast.kind == WeaponSkillKind.Leap || _cast.kind == WeaponSkillKind.Dash;
            _groundWave = _cast.kind == WeaponSkillKind.Leap;
            int n = Strike(area, e, _cast.damage, _cast.armorScale, _cast.kind == WeaponSkillKind.Blink ? 1f : 0f, _cast.knockback, around ? 0 : dir, out _);
            _groundWave = false;
            for (int i = 0; i < n; i++) { if (_cast.stun > 0f) _hits[i].ApplyStun(_cast.stun); if (_cast.root > 0f) _hits[i].ApplyRoot(_cast.root); }
            SealHit(e, n);
            if (n > 0 && !_castChained) { _castChained = true; RegisterSynergy(e, n); }
        }

        void UpdateRain(float dt)
        {
            _rainNext -= dt;
            while (_rainLeft > 0 && _rainNext <= 0f)
            {
                _rainNext += _rain.interval;
                // rải đều theo dãy số vàng để không viên nào chồng viên nào
                float x = _rainAt.x + (Mathf.Repeat(_rainLeft * 0.618f, 1f) - 0.5f) * _rain.reach.x;
                ProjectilePool.Fire(_rain.shot, new Vector2(x - 1.6f, _rainAt.y + _rain.reach.y), new Vector2(0.2f, -1f).normalized, _rainElement,
                    tuning.basicDamage * _rain.damage, _rain.armorScale, true, WorldMask, _onProjectileHit);
                _rainLeft--;
            }
        }

        void Streak(VfxClipSO clip)
        {
            if (clip == null) return;
            int dir = Facing;
            VfxPool.Play(clip, (Vector2)transform.position + new Vector2(dir * 0.4f, 0.4f), dir < 0, 0f, null, Elements.Color(Held.element), 0);
        }

        /// <summary>Hình sóng nện của chiêu nhảy cắm (gắn từ dữ liệu vũ khí).</summary>
        public VfxClipSO SlamVfx { get; set; }

        void BlinkBehind(float range)
        {
            CombatTarget best = null;
            float bestD = range;
            Vector2 me = transform.position;
            var all = CombatTarget.Active;
            for (int i = 0; i < all.Count; i++)
            {
                CombatTarget t = all[i];
                if (!t.IsAlive || t.Invulnerable || Mathf.Abs(t.Center.y - me.y - BodySize.y * 0.5f) > 3f) continue;
                float d = Mathf.Abs(t.Center.x - me.x);
                if (d < bestD) { bestD = d; best = t; }
            }
            if (best == null || _controller.Motor == null) return;
            int side = best.Center.x >= me.x ? 1 : -1;
            float gap = best.Size.x * 0.5f + BodySize.x * 0.5f + 0.5f;
            var to = new Vector2(best.Center.x + side * gap, me.y + 0.05f);
            Vector2 half = BodySize * 0.5f;
            // sau lưng có tường hoặc hụt chân thì đứng nguyên, chỉ đâm tới
            if (WorldMask != 0 && (Physics.CheckBox(to + Vector2.up * (half.y + 0.1f), new Vector3(half.x, half.y * 0.9f, 0.4f), Quaternion.identity, WorldMask, QueryTriggerInteraction.Ignore)
                || !Physics.Raycast(to + Vector2.up * 0.4f, Vector3.down, 1.6f, WorldMask, QueryTriggerInteraction.Ignore))) return;
            _controller.Teleport(to);
            _controller.Motor.Face(-side);
        }

        /// <summary>Đang trong thế đỡ: chặn đòn từ <paramref name="source"/>, phản lại và làm choáng. Trả về true nếu đã đỡ.</summary>
        public bool TryGuard(Vector2 source)
        {
            if (_guardTime <= 0f || _move != MoveKind.Skill) return false;
            HitstopService.Heavy();
            CombatFx.Play(GuardVfx, (Vector2)transform.position + new Vector2(Facing * 0.9f, BodySize.y * 0.55f), Facing < 0);
            Rect area = AroundArea(_cast.reach);
            LastAttackArea = area;
            int n = Strike(area, Held.element, _cast.damage, _cast.armorScale, 0f, _cast.knockback, 0, out _);
            for (int i = 0; i < n; i++) _hits[i].ApplyStun(_cast.stun);
            Vitals.GainSpirit(_cast.cost * 0.5f);
            SealHit(Held.element, n);
            if (n > 0) RegisterSynergy(Held.element, n);
            Guarded?.Invoke();
            return true;
        }

        public VfxClipSO GuardVfx { get; set; }

        void OnWeaponShotHit(Projectile p, CombatTarget t)
        {
            if (!p.FromSkill) return;
            if (p.Stun > 0f) t.ApplyStun(p.Stun);
            if (p.Root > 0f) t.ApplyRoot(p.Root);
        }
    }
}
