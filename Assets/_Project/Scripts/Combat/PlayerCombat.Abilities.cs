using SON.Core;
using SON.VFX;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Kỹ năng Nguyên Tố (K / Y, tiêu Spirit) và Tuyệt kỹ Lõi (U / RT, tiêu 100% Nộ Hoa) của 5 hệ (spec §5.4, P2-08).
    /// Con số nằm trong <see cref="ElementMovesetSO"/>; các nhát trễ (rễ trồi lên, cột pha lê rơi, sóng ập tới) đi qua
    /// hàng đợi cố định, không cấp phát.
    /// </summary>
    public partial class PlayerCombat
    {
        enum PendingKind : byte
        {
            KimCut,       // Liên Trảm Bạc: từng nhát chém lên các mục tiêu vừa lướt qua
            RootErupt,    // Rễ Đâm Xuyên Địa: rễ trồi lên
            Quake,        // Địa Chấn Hổ Phách: sóng đá
            PillarDrop,   // Thiên Thạch Tinh Thể: cột pha lê bắt đầu rơi
            PillarImpact, //   ... chạm đất
            Bloom,        // Cổ Thụ Nở Rộ: hoa nở
            Wave,         // Hải Lưu Tịnh Hóa: sóng ập
            Nova,         // Nhật Thực Nở Hoa: nổ mặt trời
        }

        struct Pending
        {
            public float At;
            public PendingKind Kind;
            public Vector2 Position;
            public int Direction;
            public int Index;
        }

        const int MaxPending = 16;
        const string NoSpirit = "Thiếu Spirit";
        const string NoBloom = "Nộ Hoa chưa đầy";
        const string OnCooldown = "Đang hồi chiêu";

        readonly Pending[] _pending = new Pending[MaxPending];
        int _pendingCount;
        readonly CombatTarget[] _cutTargets = new CombatTarget[8];
        int _cutCount;
        float _jetTimer, _jetTick;
        int _jetDir;
        bool _jetChained;
        VfxHandle _jetVfx;
        float _bladeTimer, _bladeTick, _bladeVfxTimer;
        VfxHandle _shieldVfx;

        public float SkillCooldown { get; private set; }
        /// <summary>Đang phun Thác Cuốn Xoáy: đứng yên, không đánh thường.</summary>
        public bool Channeling => _jetTimer > 0f;
        /// <summary>Bão Kiếm Cánh Bạc còn bao lâu.</summary>
        public float BladeStormRemaining => _bladeTimer;
        public int PendingCount => _pendingCount;

        /// <summary>Phòng thử (F3): nạp đầy Spirit, Nộ Hoa và bỏ hồi chiêu.</summary>
        public void DebugFillMeters()
        {
            Vitals?.FillMeters();
            SkillCooldown = 0f;
        }

        void ResetAbilities()
        {
            _pendingCount = 0;
            _cutCount = 0;
            SkillCooldown = 0f;
            _bladeTimer = 0f;
            EndChannels();
        }

        void EndChannels()
        {
            if (_jetTimer <= 0f) return;
            _jetTimer = 0f;
            _jetVfx.Stop(true);
            if (_reader != null && !WheelOpen) _reader.MovementLocked = false;
        }

        void UpdateAbilities(float dt)
        {
            if (SkillCooldown > 0f) SkillCooldown -= dt;
            UpdatePending();
            UpdateJet(dt);
            UpdateBladeStorm(dt);
        }

        // ---------- Kỹ năng Nguyên Tố ----------

        /// <summary>Tung Kỹ năng Nguyên Tố của hệ đang cầm. Trả về false nếu thiếu Spirit / đang hồi chiêu.</summary>
        public bool CastSkill()
        {
            ElementType e = Stance.Current;
            ElementMovesetSO set = Moveset(e);
            if (set == null) return false;
            ref AbilitySpec s = ref set.skill;
            if (SkillCooldown > 0f) { Feed(FeedKind.Denied, SkillCooldown, OnCooldown); return false; }
            if (!Vitals.SpendSpirit(s.cost)) { Feed(FeedKind.Denied, s.cost, NoSpirit); return false; }

            SkillCooldown = s.cooldown;
            AttackCooldown = Mathf.Max(AttackCooldown, tuning.castLockout);
            Feed(FeedKind.Ability, 0f, s.displayName);
            int dir = Facing;
            Vector2 feet = transform.position;
            float now = Time.time;

            switch (e)
            {
                case ElementType.Kim:
                {
                    // lướt xuyên qua: mục tiêu nằm trên đường lướt (tới tường) ăn hits nhát chém
                    float reach = s.range;
                    if (WorldMask != 0 && Physics.Raycast(feet + Vector2.up * (BodySize.y * 0.5f), new Vector3(dir, 0f, 0f), out RaycastHit wall,
                            s.range, WorldMask, QueryTriggerInteraction.Ignore))
                        reach = Mathf.Max(0f, wall.distance - BodySize.x * 0.5f);
                    if (_controller.Motor != null) _controller.Motor.ForceDash(dir);
                    var sweep = new Rect(dir > 0 ? feet.x : feet.x - reach, feet.y, reach, BodySize.y);
                    _cutCount = CombatTarget.Overlap(sweep, _cutTargets);
                    LastAttackArea = sweep;
                    for (int i = 0; i < s.hits; i++) Schedule(PendingKind.KimCut, now + s.delay + i * s.interval, feet, dir, i);
                    break;
                }
                case ElementType.Moc:
                {
                    Vector2 ground = new Vector2(feet.x, GroundY(feet.x, feet.y));
                    VfxPool.Play(s.vfx, ground, dir < 0);
                    Schedule(PendingKind.RootErupt, now + s.delay, ground, dir, 0);
                    break;
                }
                case ElementType.Tho:
                {
                    Vector2 ground = new Vector2(feet.x, GroundY(feet.x, feet.y));
                    VfxPool.Play(s.vfx, ground, dir < 0);
                    Schedule(PendingKind.Quake, now + s.delay, ground, dir, 0);
                    break;
                }
                case ElementType.Thuy:
                    _jetTimer = s.duration;
                    _jetTick = s.delay;
                    _jetDir = dir;
                    _jetChained = false;
                    _jetVfx = PlayVfx(s.vfx, s.vfxOffset, dir, s.duration, true);
                    if (_reader != null) _reader.MovementLocked = true;
                    break;
                case ElementType.Hoa:
                {
                    Vector2 muzzle = feet + new Vector2(dir * BodySize.x * 0.5f, s.shot.muzzleHeight);
                    ProjectilePool.Fire(s.shot, muzzle, dir, e, tuning.basicDamage * s.damage, s.armorScale, true, WorldMask, _onProjectileHit);
                    break;
                }
            }
            return true;
        }

        void OnSkillProjectileHit(Projectile p, CombatTarget t)
        {
            ElementMovesetSO set = Moveset(p.Element);
            if (set != null && set.skill.burn > 0f) t.ApplyBurn(set.skill.burn, set.skill.status);
        }

        void UpdateJet(float dt)
        {
            if (_jetTimer <= 0f) return;
            ElementMovesetSO set = Moveset(ElementType.Thuy);
            _jetTimer -= dt;
            _jetTick -= dt;
            if (set != null && _jetTick <= 0f)
            {
                ref AbilitySpec s = ref set.skill;
                _jetTick += s.interval;
                Vector2 feet = transform.position;
                float y = feet.y + s.vfxOffset.y;
                float x0 = feet.x + _jetDir * BodySize.x * 0.5f;
                var area = new Rect(_jetDir > 0 ? x0 : x0 - s.range, y - s.height * 0.5f, s.range, s.height);
                LastAttackArea = area;
                int n = Strike(area, ElementType.Thuy, s.damage, s.armorScale, 0f, s.knockback, _jetDir, out _);
                for (int i = 0; i < n; i++) _hits[i].Extinguish();
                if (n > 0 && !_jetChained)
                {
                    _jetChained = true;
                    RegisterSynergy(ElementType.Thuy, n);
                }
            }
            if (_jetTimer <= 0f) EndChannels();
        }

        // ---------- Tuyệt kỹ Lõi ----------

        /// <summary>Tung Tuyệt kỹ Lõi của hệ đang cầm, tiêu 100% Nộ Hoa.</summary>
        public bool CastUltimate()
        {
            ElementType e = Stance.Current;
            ElementMovesetSO set = Moveset(e);
            if (set == null) return false;
            if (!Vitals.SpendBloom()) { Feed(FeedKind.Denied, Vitals.Bloom, NoBloom); return false; }

            ref AbilitySpec u = ref set.ultimate;
            AttackCooldown = Mathf.Max(AttackCooldown, tuning.castLockout);
            Feed(FeedKind.Ability, 0f, u.displayName);
            int dir = Facing;
            Vector2 feet = transform.position;
            float now = Time.time;

            switch (e)
            {
                case ElementType.Kim:
                    _bladeTimer = u.duration;
                    _bladeTick = 0f;
                    _bladeVfxTimer = 0f;
                    break;
                case ElementType.Moc:
                {
                    Vector2 ground = new Vector2(feet.x, GroundY(feet.x, feet.y));
                    VfxPool.Play(u.vfxExtra, ground);
                    VfxPool.Play(u.vfx, ground);
                    Schedule(PendingKind.Bloom, now + u.delay, ground, dir, 0);
                    break;
                }
                case ElementType.Tho:
                    for (int i = 0; i < u.hits; i++)
                    {
                        float x = feet.x + dir * u.range * (i + 1);
                        Schedule(PendingKind.PillarDrop, now + i * u.interval, new Vector2(x, GroundY(x, feet.y + 2f)), dir, i);
                    }
                    break;
                case ElementType.Thuy:
                {
                    float cx = feet.x + dir * u.range * 0.5f;
                    Vector2 ground = new Vector2(cx, GroundY(cx, feet.y + 1f));
                    VfxPool.Play(u.vfx, ground + u.vfxOffset, dir < 0);
                    Schedule(PendingKind.Wave, now + u.delay, ground, dir, 0);
                    break;
                }
                case ElementType.Hoa:
                    // trăng che mặt trời quanh SON, rồi nổ
                    PlayVfx(u.vfx, u.vfxOffset, dir, u.delay, true);
                    Schedule(PendingKind.Nova, now + u.delay, feet, dir, 0);
                    break;
            }
            return true;
        }

        void UpdateBladeStorm(float dt)
        {
            if (_bladeTimer <= 0f) return;
            ElementMovesetSO set = Moveset(ElementType.Kim);
            if (set == null) { _bladeTimer = 0f; return; }
            ref AbilitySpec u = ref set.ultimate;
            _bladeTimer -= dt;
            _bladeTick -= dt;
            _bladeVfxTimer -= dt;
            if (_bladeVfxTimer <= 0f)
            {
                _bladeVfxTimer = u.vfx != null ? u.vfx.Duration : 0.5f;
                PlayVfx(u.vfx, u.vfxOffset, Facing, 0f, true);
            }
            if (_bladeTick > 0f) return;
            _bladeTick += u.interval;
            Vector2 c = (Vector2)transform.position + Vector2.up * (BodySize.y * 0.5f);
            var area = new Rect(c.x - u.radius, c.y - u.height * 0.5f, u.radius * 2f, u.height);
            LastAttackArea = area;
            int n = Strike(area, ElementType.Kim, u.damage, u.armorScale, 0f, 0f, 0, out _);
            if (n > 0) RegisterSynergy(ElementType.Kim, n);
        }

        // ---------- Hàng đợi nhát trễ ----------

        void Schedule(PendingKind kind, float at, Vector2 position, int dir, int index)
        {
            if (_pendingCount >= MaxPending) return;
            _pending[_pendingCount++] = new Pending { At = at, Kind = kind, Position = position, Direction = dir, Index = index };
        }

        void UpdatePending()
        {
            float now = Time.time;
            for (int i = 0; i < _pendingCount;)
            {
                if (_pending[i].At > now) { i++; continue; }
                Pending p = _pending[i];
                _pending[i] = _pending[--_pendingCount];
                Execute(p);
            }
        }

        void Execute(in Pending p)
        {
            int dir = p.Direction;
            switch (p.Kind)
            {
                case PendingKind.KimCut:
                {
                    ElementMovesetSO set = Moveset(ElementType.Kim);
                    if (set == null) return;
                    ref AbilitySpec s = ref set.skill;
                    int n = 0, shatters = 0;
                    for (int i = 0; i < _cutCount; i++)
                    {
                        CombatTarget t = _cutTargets[i];
                        if (t == null || !t.IsAlive) continue;
                        if (p.Index == 0) VfxPool.Play(s.vfx, (Vector2)t.transform.position + new Vector2(-dir * s.vfxOffset.x, s.vfxOffset.y), dir < 0);
                        shatters += HitTarget(t, ElementType.Kim, s.damage, s.armorScale, 0f, 0f, dir) ? 1 : 0;
                        _hits[n++] = t;
                    }
                    if (n == 0) return;
                    if (shatters == 0) HitstopService.Light();
                    Vitals.GainBloom(tuning.bloomPerHit + shatters * tuning.bloomPerShatter);
                    if (p.Index == 0) RegisterSynergy(ElementType.Kim, n);
                    break;
                }
                case PendingKind.RootErupt:
                {
                    ElementMovesetSO set = Moveset(ElementType.Moc);
                    if (set == null) return;
                    ref AbilitySpec s = ref set.skill;
                    float x0 = p.Position.x + dir * 0.4f;
                    var area = new Rect(dir > 0 ? x0 : x0 - s.range, p.Position.y - 0.3f, s.range, s.height + 0.3f);
                    LastAttackArea = area;
                    int n = Strike(area, ElementType.Moc, s.damage, s.armorScale, 0f, 0f, dir, out _);
                    for (int i = 0; i < n; i++) _hits[i].ApplyRoot(s.status);
                    if (n > 0) RegisterSynergy(ElementType.Moc, n);
                    break;
                }
                case PendingKind.Quake:
                {
                    ElementMovesetSO set = Moveset(ElementType.Tho);
                    if (set == null) return;
                    ref AbilitySpec s = ref set.skill;
                    var area = GroundArea(p.Position, s.range * 2f, s.height);
                    LastAttackArea = area;
                    _groundWave = true;
                    int n = Strike(area, ElementType.Tho, s.damage, s.armorScale, 0f, 0f, 0, out _);
                    _groundWave = false;
                    for (int i = 0; i < n; i++) _hits[i].ApplyStun(s.status);
                    float shield = Vitals.MaxHp * s.percent;
                    Vitals.AddShield(shield, s.duration);
                    Feed(FeedKind.Shield, shield);
                    ShowShield(s.duration);
                    if (n > 0) RegisterSynergy(ElementType.Tho, n);
                    break;
                }
                case PendingKind.PillarDrop:
                {
                    ElementMovesetSO set = Moveset(ElementType.Tho);
                    if (set == null) return;
                    VfxPool.Play(set.ultimate.vfx, p.Position + set.ultimate.vfxOffset, dir < 0);
                    Schedule(PendingKind.PillarImpact, Time.time + set.ultimate.delay, p.Position, dir, p.Index);
                    break;
                }
                case PendingKind.PillarImpact:
                {
                    ElementMovesetSO set = Moveset(ElementType.Tho);
                    if (set == null) return;
                    ref AbilitySpec u = ref set.ultimate;
                    var area = GroundArea(p.Position, u.radius * 2f, u.height);
                    LastAttackArea = area;
                    _groundWave = true;
                    int n = Strike(area, ElementType.Tho, u.damage, u.armorScale, 0f, 0f, 0, out _);
                    _groundWave = false;
                    for (int i = 0; i < n; i++) _hits[i].ApplyStun(u.status);
                    if (n > 0)
                    {
                        HitstopService.Heavy();
                        RegisterSynergy(ElementType.Tho, n);
                    }
                    break;
                }
                case PendingKind.Bloom:
                {
                    ElementMovesetSO set = Moveset(ElementType.Moc);
                    if (set == null) return;
                    ref AbilitySpec u = ref set.ultimate;
                    var area = GroundArea(p.Position, u.radius * 2f, u.height);
                    LastAttackArea = area;
                    int n = Strike(area, ElementType.Moc, u.damage, u.armorScale, 0f, 0f, 0, out _);
                    for (int i = 0; i < n; i++) _hits[i].ApplyRoot(u.status);
                    float heal = Vitals.MaxHp * u.percent;
                    Vitals.Heal(heal);
                    Feed(FeedKind.Heal, heal);
                    if (n > 0) RegisterSynergy(ElementType.Moc, n);
                    break;
                }
                case PendingKind.Wave:
                {
                    ElementMovesetSO set = Moveset(ElementType.Thuy);
                    if (set == null) return;
                    ref AbilitySpec u = ref set.ultimate;
                    var area = GroundArea(p.Position, u.range + u.radius, u.height);
                    LastAttackArea = area;
                    // Tịnh Hóa: giáp Hỏa vỡ ngay (spec §5.4). Xoá đạn quái làm khi có đạn quái (P2-11).
                    int n = CombatTarget.Overlap(area, _hits);
                    for (int i = 0; i < n; i++)
                        if (_hits[i].Element == ElementType.Hoa) _hits[i].ForceShatter(ElementType.Thuy);
                    n = Strike(area, ElementType.Thuy, u.damage, u.armorScale, 0f, u.knockback, dir, out _);
                    for (int i = 0; i < n; i++) _hits[i].Extinguish();
                    if (n > 0)
                    {
                        HitstopService.Heavy();
                        RegisterSynergy(ElementType.Thuy, n);
                    }
                    break;
                }
                case PendingKind.Nova:
                {
                    ElementMovesetSO set = Moveset(ElementType.Hoa);
                    if (set == null) return;
                    ref AbilitySpec u = ref set.ultimate;
                    Vector2 c = (Vector2)transform.position + Vector2.up * (BodySize.y * 0.5f);
                    VfxPool.Play(u.vfxExtra, c, dir < 0);
                    var area = new Rect(c.x - u.radius, c.y - u.height * 0.5f, u.radius * 2f, u.height);
                    LastAttackArea = area;
                    int n = Strike(area, ElementType.Hoa, u.damage, u.armorScale, 0f, u.knockback, 0, out _);
                    for (int i = 0; i < n; i++) _hits[i].ApplyBurn(u.burn, u.status);
                    HitstopService.Heavy();
                    if (n > 0) RegisterSynergy(ElementType.Hoa, n);
                    break;
                }
            }
        }

        // ---------- Tiện ích ----------

        /// <summary>Mặt đất dưới (x, fromY): bắn tia xuống; không thấy thì trả về fromY.</summary>
        float GroundY(float x, float fromY)
        {
            if (WorldMask == 0) return fromY;
            return Physics.Raycast(new Vector3(x, fromY + 0.5f, 0f), Vector3.down, out RaycastHit hit, 8f, WorldMask, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : fromY;
        }

        /// <summary>Vùng đứng trên mặt đất, canh giữa tại <paramref name="foot"/>.</summary>
        static Rect GroundArea(Vector2 foot, float width, float height) =>
            new Rect(foot.x - width * 0.5f, foot.y - 0.3f, width, height + 0.3f);

        void ShowShield(float duration)
        {
            if (vfx == null) return;
            _shieldVfx.Stop(true);
            _shieldVfx = VfxPool.Play(vfx.magmaShield, (Vector2)transform.position + Vector2.up * 0.2f, false, duration, transform);
        }
    }
}
