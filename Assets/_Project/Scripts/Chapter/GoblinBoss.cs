using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Progression;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Goblin Thép Khổng Lồ (spec §3, §7.4). Giáp thân đánh không thủng; sau mỗi cú nện búa lò trên ngực phải mở để xả nhiệt,
    /// nó quỵ xuống và lộ lõi: đánh vào đó. Ba phase, mỗi phase thêm đòn và rút ngắn thời gian mở lõi.
    /// Phase 1: quét, nện (sóng chạy dọc sàn). Phase 2: nện đôi, phun bi thép. Phase 3: gầm mưa than, nhanh hơn.
    /// </summary>
    [RequireComponent(typeof(SpriteActor))]
    public class GoblinBoss : MonoBehaviour, IStrikeReceiver
    {
        enum S { Sleep, Wake, Idle, Walk, SweepWind, Sweep, SlamWind, Slam, Open, Rise, Roar, Shoot, Dead, Gone }

        [SerializeField] CombatTarget core;
        [SerializeField] Transform[] gates;
        [SerializeField] float x0, x1;
        [SerializeField] GameObject coreGlow;
        [SerializeField] float hp = 1500f;
        [SerializeField] float[] openTime = { 5.2f, 4.6f, 4.2f };
        [SerializeField] float sweepDamage = 18f, slamDamage = 24f, waveDamage = 14f, shotDamage = 10f, contactDamage = 8f;

        public const string DefeatFlag = "boss_goblin";
        SpriteActor _a;
        VfxClipSO _idle, _walk, _slamWind, _slam, _sweepWind, _sweep, _stun, _roar, _hurt, _death, _bolt, _boltHit;
        S _s = S.Sleep;
        float _t;
        int _phase = 1;
        int _facing = -1;
        bool _hit;
        int _slams;
        int _step;
        float _rain;
        int _rainLeft;
        float _clang;
        float _homeX;
        float _gate = 1f;
        float[] _gateY;
        readonly GroundWave[] _waves = new GroundWave[4];

        public int Phase => _phase;
        public bool CoreOpen => _s == S.Open;
        public CombatTarget Core => core;
        public string StateName => _s.ToString();

        public void Configure(CombatTarget c, Transform[] g, float a, float b, GameObject glow) { core = c; gates = g; x0 = a; x1 = b; coreGlow = glow; }

        /// <summary>Thân dưới: nhận đòn nhưng chỉ kêu keng.</summary>
        public Rect StrikeBounds => new Rect(transform.position.x - 4.5f, transform.position.y, 9f, 12f);

        void Awake()
        {
            _a = GetComponent<SpriteActor>();
            _idle = SpriteBankSO.Get("goblin_idle"); _walk = SpriteBankSO.Get("goblin_walk");
            _slamWind = SpriteBankSO.Get("goblin_slam_wind"); _slam = SpriteBankSO.Get("goblin_slam");
            _sweepWind = SpriteBankSO.Get("goblin_sweep_wind"); _sweep = SpriteBankSO.Get("goblin_sweep");
            _stun = SpriteBankSO.Get("goblin_stunned"); _roar = SpriteBankSO.Get("goblin_roar");
            _hurt = SpriteBankSO.Get("goblin_hurt"); _death = SpriteBankSO.Get("goblin_death");
            _bolt = SpriteBankSO.Get("fx_bolt"); _boltHit = SpriteBankSO.Get("fx_bolt_hit");
            _homeX = transform.position.x;
            _gateY = new float[gates.Length];
            for (int i = 0; i < gates.Length; i++) { _gateY[i] = gates[i].position.y; SetGate(i, 1f); }
            for (int i = 0; i < _waves.Length; i++) _waves[i] = GroundWave.Create(transform.parent);
        }

        void Start()
        {
            core.Configure(PlayerTuning(), ElementType.Kim, 0f, hp);
            core.DriveKnockback = false;
            core.TrainingDummy = false;
            core.RootableFlag = false;
            core.enabled = false;
            core.Hit += OnCoreHit;
            coreGlow.SetActive(false);
            if (WorldState.Has(DefeatFlag)) { _s = S.Gone; _a.Renderer.enabled = false; return; }
            _a.Play(_stun, true);
            _a.Speed = 0f;
            _a.Renderer.color = new Color(0.55f, 0.52f, 0.62f);
        }

        static CombatTuningSO PlayerTuning()
        {
            PlayerHealth p = PlayerHealth.Current;
            return p != null ? p.GetComponent<PlayerCombat>().Tuning : null;
        }

        void OnEnable() => StrikeReceivers.Add(this);
        void OnDisable() { StrikeReceivers.Remove(this); ChapterUI.HideBoss(); }
        void OnDestroy() { if (core != null) core.Hit -= OnCoreHit; }

        void SetGate(int i, float lifted)
        {
            Vector3 p = gates[i].position;
            p.y = _gateY[i] + 14f * lifted;
            gates[i].position = p;
            gates[i].gameObject.SetActive(lifted < 0.99f);
        }

        public void Struck(ElementType e, Rect area)
        {
            if (_s == S.Open || _s == S.Dead || _s == S.Gone || _s == S.Sleep || Time.time < _clang) return;
            _clang = Time.time + 0.5f;
            Vector2 at = new Vector2(Mathf.Clamp(area.center.x, StrikeBounds.xMin + 1f, StrikeBounds.xMax - 1f), area.center.y);
            VfxPool.Play(SpriteBankSO.Fx("guard_block"), at, area.center.x < transform.position.x);
            AudioDirector.Play("boss_clang");
            CombatFeed.Push(new FeedEntry { Position = at + Vector2.up * 1.5f, Kind = FeedKind.Blocked, Label = "Giáp quá dày", Element = ElementType.Kim, Time = Time.time });
        }

        void OnCoreHit(CombatTarget t, HitReport r)
        {
            AudioDirector.Play("boss_core_hit");
            ScreenShake.Kick(0.12f);
        }

        void Go(S s)
        {
            _s = s;
            _t = 0f;
            _hit = false;
            _a.Speed = 1f;
        }

        void Face(PlayerHealth p)
        {
            _facing = p.Center.x >= transform.position.x ? 1 : -1;
            Vector3 k = transform.localScale;
            k.x = _facing;
            transform.localScale = k;
        }

        Rect Front(float from, float to, float y0, float y1)
        {
            float a = transform.position.x + from * _facing, b = transform.position.x + to * _facing, f = transform.position.y;
            return Rect.MinMaxRect(Mathf.Min(a, b), f + y0, Mathf.Max(a, b), f + y1);
        }

        void Strike(PlayerHealth p, Rect box, float damage, float knock)
        {
            if (_hit || p == null || !box.Overlaps(p.Hurtbox)) return;
            if (p.TakeHit(damage, ElementType.Kim, new Vector2(transform.position.x, p.Center.y), knock)) _hit = true;
        }

        float Pace => _phase == 1 ? 1f : _phase == 2 ? 0.88f : 0.76f;

        void Update()
        {
            float dt = Time.deltaTime;
            float gt = _s != S.Sleep && _s != S.Dead && _s != S.Gone ? 0f : 1f;
            if (_gate != gt)
            {
                _gate = Mathf.MoveTowards(_gate, gt, dt * (gt < 0.5f ? 4f : 0.8f));
                for (int i = 0; i < gates.Length; i++) SetGate(i, _gate);
            }
            if (dt <= 0f || _s == S.Gone) return;
            _t += dt;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            if (_s != S.Sleep && _s != S.Dead && p.IsDead) { _a.Play(_idle); return; }

            if (_s != S.Sleep && _s != S.Wake && _s != S.Dead) ChapterUI.ShowBoss("Goblin Thép Khổng Lồ", core.Armor.HpFraction, _phase, CoreOpen);
            float floor = transform.position.y;
            Vector3 pos = transform.position;

            switch (_s)
            {
                case S.Sleep:
                    if (p.Center.x > x0 + 9f && p.Center.x < x1 && !Player.PlayerControl.Blocked) { Go(S.Wake); AudioDirector.PlayMusic("music_boss_fight"); GameFlow.BossIntro(); }
                    return;
                case S.Wake:
                    _a.Renderer.color = Color.Lerp(new Color(0.55f, 0.52f, 0.62f), Color.white, _t);
                    if (_t < 1f) { _a.Play(_stun); return; }
                    Face(p);
                    _a.Play(_roar);
                    if (_t - dt < 1f) { AudioDirector.Play("boss_roar"); ScreenShake.Kick(0.9f); }
                    if (_t > 2.6f && !Player.PlayerControl.Blocked) Go(S.Idle);
                    return;
                case S.Idle:
                {
                    Face(p);
                    _a.Play(_idle);
                    if (_t < 0.55f * Pace) return;
                    float gap = Mathf.Abs(p.Center.x - pos.x);
                    _step++;
                    if (_phase >= 3 && _step % 5 == 0) Go(S.Roar);
                    else if (_phase >= 2 && gap > 12f && _step % 2 == 0) Go(S.Shoot);
                    else if (_step % 2 == 0 && gap < 22f) Go(S.SlamWind);
                    else if (gap < 13f) Go(S.SweepWind);
                    else Go(S.Walk);
                    return;
                }
                case S.Walk:
                {
                    Face(p);
                    _a.Play(_walk);
                    _a.Speed = 1f / Pace;
                    pos.x = Mathf.Clamp(pos.x + _facing * 4.6f / Pace * dt, x0 + 9f, x1 - 9f);
                    transform.position = pos;
                    Contact(p);
                    if (Mathf.Repeat(_t, 0.44f) < dt) { AudioDirector.Play("boss_step", 0.8f); ScreenShake.Kick(0.12f); }
                    if (Mathf.Abs(p.Center.x - pos.x) < 9f || _t > 2.4f) Go(S.Idle);
                    return;
                }
                case S.SweepWind:
                {
                    float d = 0.75f * Pace;
                    _a.Scrub(_sweepWind, _t / d);
                    Warn(Front(2f, 13.5f, 0f, 7f), _t / d);
                    if (_t >= d) { Go(S.Sweep); AudioDirector.Play("boss_sweep"); }
                    return;
                }
                case S.Sweep:
                    _a.Scrub(_sweep, _t / 0.45f);
                    if (_t > 0.08f && _t < 0.3f) Strike(p, Front(2f, 13.5f, 0.4f, 7f), sweepDamage, 1.6f);
                    if (_t >= 0.45f + 0.5f * Pace) Go(S.Idle);
                    return;
                case S.SlamWind:
                {
                    float d = (_slams > 0 ? 0.55f : 0.95f) * Pace;
                    if (_t - dt <= 0f && _slams == 0) Face(p);
                    _a.Scrub(_slamWind, _t / d);
                    Warn(Front(5f, 15.5f, 0f, 1f), _t / d);
                    if (_t >= d) Go(S.Slam);
                    return;
                }
                case S.Slam:
                    _a.Scrub(_slam, _t / 0.4f);
                    if (_t >= 0.12f && _t - dt < 0.12f)
                    {
                        Vector3 at = new Vector3(pos.x + 11.5f * _facing, floor, 0f);
                        VfxPool.Play(SpriteBankSO.Fx("boss_slam"), at);
                        ScreenShake.Kick(1f);
                        HitstopService.Heavy();
                        AudioDirector.Play("boss_slam");
                        Wave(at.x, 1);
                        Wave(at.x, -1);
                    }
                    if (_t > 0.1f && _t < 0.28f) Strike(p, Front(5f, 15f, 0f, 6.5f), slamDamage, 1.8f);
                    if (_t < 0.7f) return;
                    _slams++;
                    if (_slams < (_phase >= 2 ? 2 : 1)) { Go(S.SlamWind); return; }
                    _slams = 0;
                    Go(S.Open);
                    core.enabled = true;
                    coreGlow.SetActive(true);
                    AudioDirector.Play("boss_core_open");
                    if (_phase == 1) ChapterUI.Toast("Lõi lò đã mở! Đánh vào ngực nó");
                    return;
                case S.Open:
                    _a.Play(_stun);
                    if (!core.IsAlive) { Die(p); return; }
                    if (_phase < 3 && core.Armor.HpFraction <= (_phase == 1 ? 0.66f : 0.33f)) { _phase++; Close(); Go(S.Roar); return; }
                    if (_t >= openTime[_phase - 1]) { Close(); Go(S.Rise); }
                    return;
                case S.Rise:
                    _a.Play(_hurt, _t - dt <= 0f);
                    // vung người đứng dậy, hất SON ra xa để không bị đứng trong thân
                    if (_t - dt <= 0f && Mathf.Abs(p.Center.x - pos.x) < 9f) p.GetComponent<Player.OriMovementController>().Motor.ApplyKnockback(new Vector2((p.Center.x >= pos.x ? 1 : -1) * 16f, 8f), 0.25f);
                    if (_t > 0.5f) Go(S.Idle);
                    return;
                case S.Roar:
                    _a.Play(_roar);
                    if (_t - dt <= 0f) { AudioDirector.Play("boss_roar"); ScreenShake.Kick(0.9f); _rainLeft = 5 + _phase * 3; _rain = 0.7f; }
                    if ((_rain -= dt) <= 0f && _rainLeft > 0)
                    {
                        _rain = 0.16f;
                        _rainLeft--;
                        float rx = _rainLeft % 3 == 0 ? p.Center.x : Random.Range(x0 + 2f, x1 - 2f);
                        EnemyProjectile.Fire(new Vector2(rx, floor + 24f), -90f, 15f, shotDamage, ElementType.Hoa, 0.6f, _bolt, _boltHit, Player.WorldLayers.WorldMask);
                    }
                    if (_t > 2.6f) Go(S.Idle);
                    return;
                case S.Shoot:
                {
                    float d = 0.7f * Pace;
                    if (_t < d) { Face(p); _a.Play(_roar); return; }
                    if (!_hit)
                    {
                        _hit = true;
                        Vector2 m = new Vector2(pos.x + 6f * _facing, floor + 13f);
                        Vector2 dir = p.Center - m;
                        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        for (int i = -2; i <= 2; i++) EnemyProjectile.Fire(m, ang + i * 11f, 14f, shotDamage, ElementType.Kim, 0.7f, _bolt, _boltHit, Player.WorldLayers.WorldMask);
                        AudioDirector.Play("boss_shoot");
                    }
                    _a.Play(_idle);
                    if (_t > d + 0.6f) Go(S.Idle);
                    return;
                }
                case S.Dead:
                    _a.Scrub(_death, _t / 2.2f);
                    if (_t < 2.8f)
                    {
                        if (Mathf.Repeat(_t, 0.2f) < dt)
                        {
                            VfxPool.Play(SpriteBankSO.Fx("hoa_impact"), pos + new Vector3(Random.Range(-6f, 7f), Random.Range(1f, 13f), 0f));
                            ScreenShake.Kick(0.35f);
                        }
                        return;
                    }
                    Color c = _a.Renderer.color;
                    c = Color.Lerp(Color.white, new Color(0.35f, 0.35f, 0.42f), (_t - 2.8f) / 1.5f);
                    _a.Renderer.color = c;
                    if (_t > 4.4f) { _s = S.Gone; }
                    return;
            }
        }

        void Contact(PlayerHealth p)
        {
            if (p.Invulnerable) return;
            if (Front(-4f, 4.5f, 0f, 9f).Overlaps(p.Hurtbox)) p.TakeHit(contactDamage, ElementType.Kim, new Vector2(transform.position.x, p.Center.y), 1.4f);
        }

        void Warn(Rect r, float k) => ChapterUI.Danger(r, k);

        void Close()
        {
            core.enabled = false;
            coreGlow.SetActive(false);
        }

        void Wave(float x, int dir)
        {
            for (int i = 0; i < _waves.Length; i++)
                if (!_waves[i].Live) { _waves[i].Launch(new Vector2(x, transform.position.y), dir, 13f + _phase, waveDamage, x0, x1); return; }
        }

        void Die(PlayerHealth p)
        {
            Close();
            Go(S.Dead);
            EnemyProjectile.ClearAll();
            for (int i = 0; i < _waves.Length; i++) _waves[i].Stop();
            ChapterUI.HideBoss();
            HitstopService.Heavy();
            ScreenShake.Kick(1.2f);
            AudioDirector.Play("boss_death");
            AudioDirector.PlayMusic("");
            WorldState.Set(DefeatFlag);
            ChapterContentSO c = ChapterContentSO.Current;
            if (PlayerInventory.Current != null) PlayerInventory.Current.Add(c.goblinHeart, 1);
            ResourcePickup.Spawn(c.ore, transform.position + Vector3.up * 5f, 6, Player.WorldLayers.WorldMask);
            GameFlow.BossDefeated();
        }
    }
}
