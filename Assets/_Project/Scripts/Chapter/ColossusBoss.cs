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
    /// Boss khổng lồ, dùng chung cho mọi vùng (tên, nguyên tố, chiêu ở <see cref="ColossusTuningSO"/>): cao hơn chục lần SON, mọc lên từ sau sàn đấu, hai tay đánh phủ cả sân.
    /// Vòng lặp: né chuỗi chiêu → leo bệ, leo nắm đấm, chờ đầu cúi để phá các điểm yếu nhỏ → vỡ hết thì gục, mở lõi cho xả đòn → đứng dậy,
    /// điểm yếu mọc lại nhiều hơn. Ba phase; máu lõi chạm ngưỡng thì đứng dậy ngay sang phase kế.
    /// </summary>
    public class ColossusBoss : MonoBehaviour, IStrikeReceiver
    {
        enum S { Sleep, Wake, Fight, Fall, Open, Rise, Dead, Gone }
        enum H { Idle, Aim, Lock, Drop, Stay, SweepWind, Sweep, ClapWind, Clap, Limp }
        enum Hd { Idle, Lower, Fire, Tired }

        [SerializeField] ColossusTuningSO tuning;
        [SerializeField] CombatTarget core;
        [SerializeField] Transform[] gates;
        [SerializeField] float x0, x1;
        [SerializeField] Transform body, head, jaw, door;
        [SerializeField] ColossusArm[] arms;
        [SerializeField] ColossusWeakPoint[] weak;
        [SerializeField] SpriteRenderer coreGlow, beam, halo;
        [SerializeField] SpriteRenderer[] eyes;

        const float Sunk = -46f, Kneel = -12f, FistDrop = 10.06f, HeadUp = 23.1f;

        class Arm { public H s; public float t, x, from, to; public int dir; public bool hit; public Vector2 at; }
        readonly Arm[] _arm = { new Arm(), new Arm() };
        readonly GroundWave[] _waves = new GroundWave[8];
        readonly bool[] _was = new bool[16];
        S _s = S.Sleep;
        Hd _head = Hd.Idle;
        float _t, _ht, _hip = Sunk, _lean, _cx, _floor, _door, _jaw, _neck = HeadUp, _headX, _headTilt, _shake;
        int _phase = 1, _combo = -1, _beat, _side, _lead, _left;
        float _next, _rain, _bolt, _clang, _fireX, _burnTick, _gate = 1f;
        int _rainLeft, _boltLeft;
        float[] _gateY;
        struct Column { public float x, t; public bool live, burst, hit; }
        readonly Column[] _col = new Column[14];
        float _hop, _sink, _stomp = -1f, _dive = -1f, _diveTo;
        bool _diveHit;
        VfxClipSO _geyser;
        VfxClipSO _boltFx, _boltHit, _flame;
        string[] _names;

        public BossIdentity Id => tuning.id;
        public int Phase => _phase;
        public bool CoreOpen => _s == S.Open;
        public CombatTarget Core => core;
        public string StateName => _s.ToString();
        public int WeakLeft => _left;
        public ColossusWeakPoint[] WeakPoints => weak;

        public void Configure(ColossusTuningSO tune, CombatTarget c, Transform[] g, float a, float b, Transform bodyT, Transform headT, Transform jawT, Transform doorT, ColossusArm[] armList, ColossusWeakPoint[] w, SpriteRenderer glow, SpriteRenderer beamR, SpriteRenderer[] eyeR, SpriteRenderer haloR)
        { tuning = tune; core = c; gates = g; x0 = a; x1 = b; body = bodyT; head = headT; jaw = jawT; door = doorT; arms = armList; weak = w; coreGlow = glow; beam = beamR; eyes = eyeR; halo = haloR; }

        ColossusTuningSO.Phase P => tuning.phases[_phase - 1];

        /// <summary>Thân mình: nhận đòn nhưng chỉ kêu keng, nhắc SON tìm điểm yếu.</summary>
        public Rect StrikeBounds => new Rect(_cx + _lean - 8f, _floor + _hip, 16f, 26f);

        void Awake()
        {
            _boltFx = SpriteBankSO.Get(Id.boltClip); _boltHit = SpriteBankSO.Get(Id.boltClip + "_hit"); _flame = SpriteBankSO.Fx(Id.burnVfx); _geyser = SpriteBankSO.Fx(Id.geyserVfx);
            _cx = transform.position.x;
            _floor = transform.position.y;
            _gateY = new float[gates.Length];
            for (int i = 0; i < gates.Length; i++) { _gateY[i] = gates[i].position.y; SetGate(i, 1f); }
            for (int i = 0; i < _waves.Length; i++) _waves[i] = GroundWave.Create(transform.parent);
            for (int i = 0; i < 2; i++) _arm[i].at = Home(i);
            _names = new string[weak.Length + 1];
            for (int i = 0; i < _names.Length; i++) _names[i] = i == 0 ? Id.name : $"{Id.name}   ·   còn {i} điểm yếu";
        }

        void Start()
        {
            core.Configure(Tuning(), Id.element, 0f, tuning.hp);
            core.DriveKnockback = false;
            core.TrainingDummy = false;
            core.RootableFlag = false;
            core.enabled = false;
            core.Hit += OnCoreHit;
            beam.enabled = halo.enabled = false;
            if (WorldState.Has(Id.flag)) { _s = S.Gone; body.gameObject.SetActive(false); arms[0].gameObject.SetActive(false); arms[1].gameObject.SetActive(false); return; }
            // ngủ: chỉ nhô đầu và hai nắm đấm trên mặt sàn
            _hip = -24f;
            Pose(0f);
        }

        static CombatTuningSO Tuning()
        {
            PlayerHealth p = PlayerHealth.Current;
            return p != null ? p.GetComponent<PlayerCombat>().Tuning : null;
        }

        void OnEnable() { StrikeReceivers.Add(this); Current = this; }
        void OnDisable() { if (Current == this) Current = null; StrikeReceivers.Remove(this); ChapterUI.HideBoss(); }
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
            if (_s != S.Fight || Time.time < _clang) return;
            for (int i = 0; i < weak.Length; i++) if (weak[i].Alive && weak[i].Target.Bounds.Overlaps(area)) return;
            _clang = Time.time + 0.6f;
            VfxPool.Play(SpriteBankSO.Fx("guard_block"), area.center);
            AudioDirector.Play("boss_clang");
            CombatFeed.Push(new FeedEntry { Position = area.center + Vector2.up * 1.5f, Kind = FeedKind.Blocked, Label = Id.armorLabel, Element = Element, Time = Time.time });
        }

        void OnCoreHit(CombatTarget t, HitReport r)
        {
            AudioDirector.Play("boss_core_hit");
            ScreenShake.Kick(0.12f);
            _shake = 0.35f;
        }

        // ---------- phân cảnh ----------

        /// <summary>Boss của khu đang mở; mốc "head" và "core" cho máy quay phân cảnh.</summary>
        public static ColossusBoss Current { get; private set; }
        /// <summary>Hình cái đầu, làm chân dung trong hộp thoại.</summary>
        public Sprite HeadSprite => head != null && head.TryGetComponent(out SpriteRenderer r) ? r.sprite : null;
        public Vector2 HeadPoint => (Vector2)head.position + new Vector2(0f, 5f);
        public Vector2 CorePoint => new Vector2(_cx + _lean, _floor + _hip + 18f);
        enum Act { None, Raise, Drop }
        Act _act;
        int _actArm;
        float _actX, _actT;
        bool _finishing;

        /// <summary>Diễn trong phân cảnh: raise = giơ nắm đấm trên đầu SON, drop = nện xuống (chỉ là diễn, không gây sát thương), roar, rest.</summary>
        public void Perform(string what)
        {
            PlayerHealth p = PlayerHealth.Current;
            switch (what)
            {
                case "raise":
                    _act = Act.Raise; _actT = 0f;
                    _actX = Mathf.Clamp(p.Center.x, x0 + 6f, x1 - 6f);
                    _actArm = _actX < _cx ? 0 : 1;
                    AudioDirector.Play("boss_sweep_wind");
                    break;
                case "drop": _act = Act.Drop; _actT = 0f; break;
                case "roar": AudioDirector.Play("boss_roar"); ScreenShake.Kick(1f); _jaw = 1f; break;
                default: _act = Act.None; break;
            }
        }

        bool Acting(int i, float dt)
        {
            if (_act == Act.None || i != _actArm) return false;
            _actT += dt;
            float high = _floor + FistDrop + 17f;
            if (_act == Act.Raise)
            {
                _arm[i].at = Vector2.Lerp(_arm[i].at, new Vector2(_actX, high), 1f - Mathf.Exp(-7f * dt));
                ChapterUI.Danger(new Rect(_actX - 5f, _floor, 10f, 20f), Mathf.Clamp01(_actT));
                return true;
            }
            float k = Mathf.Clamp01(_actT / 0.16f);
            _arm[i].at = new Vector2(_actX, Mathf.Lerp(high, _floor + FistDrop - 0.3f, k * k));
            if (k >= 1f && _actT - dt < 0.16f)
            {
                VfxPool.Play(SpriteBankSO.Fx("boss_slam"), new Vector3(_actX, _floor, 0f));
                ScreenShake.Kick(1.2f);
                AudioDirector.Play("boss_slam");
                Dust(_actX, 10);
            }
            return true;
        }

        void Finish()
        {
            _finishing = true;
            core.enabled = false;
            StoryDirector.Play(Id.scene + "_finish", transform, Die);
        }

        // ---------- vòng lặp ----------

        void Go(S s) { _s = s; _t = 0f; }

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
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            _t += dt;
            // quầng sáng sau lưng SON: máy quay lùi xa vẫn thấy mình ở đâu
            halo.transform.position = new Vector3(p.Center.x, p.Center.y, 0.1f);
            halo.enabled = _s != S.Sleep && !p.IsDead;
            if (p.IsDead && _s != S.Dead) { Pose(dt); return; }
            if (_s != S.Sleep && _s != S.Wake && _s != S.Dead) ChapterUI.ShowBoss(_names[_s == S.Fight ? _left : 0], core.Armor.HpFraction, _phase, CoreOpen);

            switch (_s)
            {
                case S.Sleep:
                    if (p.Center.x > x0 + 9f && p.Center.x < x1 && !Player.PlayerControl.Blocked) { Go(S.Wake); AudioDirector.PlayMusic(Id.fightMusic); GameFlow.BossIntro(); }
                    break;
                case S.Wake:
                    _hip = Mathf.SmoothStep(-24f, 0f, (_t - 0.6f) / 2.6f);
                    if (_t > 0.5f && _t < 3f) { Rumble(dt, 0.3f); }
                    if (_t > 3f) Roar(dt, 3f);
                    if (_t > 4.4f && !Player.PlayerControl.Blocked) { Grow(); Go(S.Fight); _next = 0.4f; ChapterUI.Toast(Id.weakHint); }
                    break;
                case S.Fight: Fight(p, dt); break;
                case S.Fall:
                    _hip = Mathf.Lerp(0f, Kneel, Ease(_t / 0.9f));
                    if (_t >= 0.85f && _t - dt < 0.85f) { ScreenShake.Kick(1.2f); HitstopService.Heavy(); AudioDirector.Play("boss_slam"); Dust(_cx - 14f, 10); Dust(_cx + 14f, 10); }
                    if (_t < 1.25f) break;
                    Go(S.Open);
                    core.enabled = true;
                    AudioDirector.Play("boss_core_open");
                    ChapterUI.Toast(Id.openHint);
                    break;
                case S.Open:
                    if (_finishing) break;
                    if (!core.IsAlive) { Finish(); break; }
                    if (_phase < tuning.phases.Length && core.Armor.HpFraction <= tuning.thresholds[_phase - 1]) { _phase++; Stand(); StoryDirector.Play(Id.scene + "_phase" + _phase, transform, null); break; }
                    if (_t >= P.collapse) Stand();
                    break;
                case S.Rise:
                    _hip = Mathf.Lerp(Kneel, 0f, Ease((_t - 0.3f) / 1f));
                    if (_t < 1.3f) Rumble(dt, 0.25f); else Roar(dt, 1.3f);
                    if (_t > 2.4f && !Player.PlayerControl.Blocked) { Grow(); Go(S.Fight); _next = 0.3f; _combo = -1; }
                    break;
                case S.Dead:
                    if (_t < 4f && Mathf.Repeat(_t, 0.16f) < dt)
                    {
                        Vector3 at = new Vector3(_cx + Random.Range(-14f, 14f), _floor + Random.Range(1f, 26f), 0f);
                        VfxPool.Play(_flame, at);
                        if (PropFx.Current != null) { PropFx.Current.Shatter(at, new Vector2(4f, 2f), Random.value < 0.5f ? 2 : 3, 4, Vector2.zero); PropFx.Current.Spark(at, Id.spark, 14, 12f, 2f); }
                        ScreenShake.Kick(0.4f);
                    }
                    if (_t > 1.4f) _hip = Mathf.Lerp(Kneel, Sunk, (_t - 1.4f) * (_t - 1.4f) / 9f);
                    if (_t > 4.4f) { _s = S.Gone; halo.enabled = false; body.gameObject.SetActive(false); arms[0].gameObject.SetActive(false); arms[1].gameObject.SetActive(false); return; }
                    break;
            }
            Pose(dt);
            if (_s == S.Fight && _left <= 0) Collapse();
        }

        /// <summary>Hệ hiện tại của boss: cố định, trừ boss đổi hệ mỗi lần đứng dậy.</summary>
        public ElementType Element => _cycled ? _element : Id.element;
        ElementType _element;
        bool _cycled;

        void Grow()
        {
            if (Id.cycle)
            {
                // Kim, Mộc, Thổ, Thủy, Hỏa rồi quay lại: người chơi phải đổi hệ khắc theo
                _element = _cycled ? (ElementType)(1 + (int)_element % 5) : Id.element;
                _cycled = true;
                core.SetElement(_element);
                ChapterUI.Toast("Giáp Hỗn Mang chuyển sang hệ " + Elements.DisplayName(_element));
            }
            _left = Mathf.Min(P.weakPoints, weak.Length);
            for (int i = 0; i < weak.Length; i++) if (i < _left) weak[i].Grow(Tuning(), P.weakHp); else weak[i].Close(true);
            AudioDirector.Play("boss_weak_grow");
        }

        void Collapse()
        {
            StopAll();
            Go(S.Fall);
            HitstopService.Heavy();
            AudioDirector.Play("boss_collapse");
        }

        void Stand()
        {
            core.enabled = false;
            Go(S.Rise);
            AudioDirector.Play("boss_rise");
            // hơi lò phụt ra đẩy SON khỏi ngực nó, không mất máu
            PlayerHealth p = PlayerHealth.Current;
            if (Mathf.Abs(p.Center.x - _cx) < 11f && p.Center.y < _floor + 14f) p.Motor.ApplyKnockback(new Vector2(p.Center.x >= _cx ? 17f : -17f, 9f), 0.25f);
        }

        void StopAll()
        {
            EnemyProjectile.ClearAll();
            for (int i = 0; i < _waves.Length; i++) _waves[i].Stop();
            for (int i = 0; i < 2; i++) { Set(i, H.Limp); arms[i].Open(false); arms[i].Behind(false); }
            _head = Hd.Idle;
            for (int i = 0; i < _col.Length; i++) _col[i].live = false;
            _stomp = _dive = -1f;
            beam.enabled = false;
            _rainLeft = _boltLeft = 0;
        }

        void Die()
        {
            _act = Act.None;
            core.enabled = false;
            StopAll();
            Go(S.Dead);
            ChapterUI.HideBoss();
            HitstopService.Heavy();
            ScreenShake.Kick(1.2f);
            AudioDirector.Play("boss_death");
            AudioDirector.PlayMusic("");
            WorldState.Set(Id.flag);
            ChapterContentSO c = ChapterContentSO.Current;
            if (PlayerInventory.Current != null) PlayerInventory.Current.Add(c.Resource(Id.heart), 1);
            ResourcePickup.Spawn(c.Resource(Id.drop), new Vector3(_cx, _floor + 5f, 0f), 6, Player.WorldLayers.WorldMask);
            GameFlow.BossDefeated(Id);
        }

        // ---------- chiêu ----------

        void Fight(PlayerHealth p, float dt)
        {
            _lean = Mathf.MoveTowards(_lean, Mathf.Clamp((p.Center.x - _cx) * 0.3f, -9f, 9f), dt * 5f);
            if ((_next -= dt) <= 0f) NextBeat(p);
            for (int i = 0; i < 2; i++) TickArm(i, p, dt);
            TickHead(p, dt);
            TickBody(p, dt);
            TickColumns(p, dt);
            if (_rainLeft > 0 && (_rain -= dt) <= 0f)
            {
                _rain = tuning.rainGap * P.pace;
                _rainLeft--;
                float rx = _rainLeft % 3 == 0 ? p.Center.x : Random.Range(x0 + 3f, x1 - 3f);
                EnemyProjectile.Fire(new Vector2(rx, _floor + 42f), -90f, tuning.rainSpeed, tuning.shotDamage, Id.rainElement, 0.6f, _boltFx, _boltHit, Player.WorldLayers.WorldMask);
            }
            if (_boltLeft > 0 && (_bolt -= dt) <= 0f)
            {
                _boltLeft--;
                _bolt = 0.55f * P.pace;
                Vector2 m = (Vector2)head.position + new Vector2(0f, 5f), d = p.Center - m;
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (int i = -2; i <= 2; i++) EnemyProjectile.Fire(m, ang + i * 12f, tuning.boltSpeed, tuning.shotDamage, Element, 0.7f, _boltFx, _boltHit, Player.WorldLayers.WorldMask);
                AudioDirector.Play("boss_shoot");
            }
        }

        void NextBeat(PlayerHealth p)
        {
            ColossusTuningSO.Combo[] all = P.combos;
            if (_combo < 0 || _beat >= all[_combo].beats.Length)
            {
                int last = _combo;
                _combo = (_combo + 1 + (all.Length > 2 ? Random.Range(0, 2) : 0)) % all.Length;
                // còn ít điểm yếu mà trán vẫn chưa vỡ: cứ cách một chuỗi lại phun lửa, để SON có dịp với tới
                if (_left <= 2 && weak[Brow].Alive && !Breathes(all, last))
                    for (int i = 0; i < all.Length; i++) if (Breathes(all, i)) { _combo = i; break; }
                _beat = 0;
                _lead = p.Center.x < _cx + _lean ? 0 : 1;
            }
            ColossusTuningSO.Beat b = all[_combo].beats[_beat++];
            _next = b.next * P.pace;
            switch (b.move)
            {
                case ColossusMove.Slam: Slam(_lead); break;
                case ColossusMove.SlamOther: Slam(1 - _lead); break;
                case ColossusMove.Sweep: Sweep(_lead); break;
                case ColossusMove.SweepOther: Sweep(1 - _lead); break;
                case ColossusMove.Clap:
                    // đứng dưới sàn thì không có gì để kẹp: đập thẳng xuống
                    if (p.Center.y < _floor + 8f || !Free(0) || !Free(1)) { Slam(_lead); break; }
                    float cy = Mathf.Clamp(p.Center.y, _floor + 14f, _floor + 26f);
                    for (int i = 0; i < 2; i++) { Set(i, H.ClapWind); _arm[i].x = p.Center.x; _arm[i].to = cy; arms[i].Open(true); }
                    AudioDirector.Play("boss_sweep");
                    break;
                case ColossusMove.Breath:
                    if (_head != Hd.Idle) break;
                    _head = Hd.Lower; _ht = 0f; _side = p.Center.x < _cx ? -1 : 1;
                    AudioDirector.Play("boss_roar");
                    break;
                case ColossusMove.Rain:
                    _rainLeft = tuning.rainCount + _phase * 2; _rain = 0.5f;
                    AudioDirector.Play("boss_roar"); ScreenShake.Kick(0.7f);
                    break;
                case ColossusMove.Bolts: _boltLeft = tuning.boltFans + (_phase > 2 ? 1 : 0); _bolt = 0.7f * P.pace; break;
                case ColossusMove.Stomp:
                    if (_stomp >= 0f || _dive >= 0f) break;
                    _stomp = 0f;
                    AudioDirector.Play("boss_sweep_wind");
                    break;
                case ColossusMove.Geyser: Geysers(p); break;
                case ColossusMove.Dive:
                    if (_stomp >= 0f || _dive >= 0f || _head != Hd.Idle) break;
                    _dive = 0f; _diveHit = false;
                    AudioDirector.Play("boss_step");
                    ScreenShake.Kick(0.6f);
                    break;
            }
        }

        /// <summary>Một hàng cột trồi từ phía boss chạy về phía SON, mỗi cột báo trước rồi mới phụt.</summary>
        void Geysers(PlayerHealth p)
        {
            int n = Mathf.Min(_col.Length, tuning.geysers + _phase), dir = p.Center.x >= _cx ? 1 : -1;
            // cột giữa nhắm đúng chỗ SON đang đứng
            float start = p.Center.x - dir * (n / 2) * tuning.geyserStep;
            for (int i = 0; i < _col.Length; i++)
            {
                float x = start + dir * i * tuning.geyserStep;
                _col[i] = new Column { x = x, t = -i * tuning.geyserGap * P.pace, live = i < n && x > x0 + 2f && x < x1 - 2f };
            }
            AudioDirector.Play("quake");
        }

        void TickColumns(PlayerHealth p, float dt)
        {
            float warn = tuning.geyserWarn * P.pace;
            for (int i = 0; i < _col.Length; i++)
            {
                if (!_col[i].live) continue;
                _col[i].t += dt;
                float t = _col[i].t, x = _col[i].x;
                if (t < 0f) continue;
                if (t < warn) { ChapterUI.Danger(new Rect(x - 2f, _floor, 4f, tuning.geyserHeight), t / warn); continue; }
                if (!_col[i].burst)
                {
                    _col[i].burst = true;
                    VfxPool.Play(_geyser, new Vector3(x, _floor, 0f));
                    ScreenShake.Kick(0.3f);
                    AudioDirector.Play("boss_shoot", 0.8f);
                    Dust(x, 3);
                }
                if (!_col[i].hit && new Rect(x - 1.9f, _floor, 3.8f, tuning.geyserHeight).Overlaps(p.Hurtbox)) _col[i].hit = p.TakeHit(tuning.geyserDamage, Element, new Vector2(x, _floor), 1.4f);
                if (t > warn + 0.32f) _col[i].live = false;
            }
        }

        /// <summary>Cả thân mình: nhún nhảy rồi dậm xuống tạo sóng hai phía; hoặc lặn xuống dưới sàn rồi trồi lên ngay dưới chân SON.</summary>
        void TickBody(PlayerHealth p, float dt)
        {
            if (_stomp >= 0f)
            {
                float before = _stomp, wind = tuning.stompWind * P.pace;
                _stomp += dt;
                ChapterUI.Danger(new Rect(x0, _floor, x1 - x0, 2.2f), _stomp / (wind + 0.3f));
                if (_stomp < wind) _hop = _stomp < wind * 0.35f ? -2.4f * Ease(_stomp / (wind * 0.35f)) : Mathf.Lerp(-2.4f, tuning.stompHeight, Ease((_stomp - wind * 0.35f) / (wind * 0.65f)));
                else
                {
                    float k = Mathf.Clamp01((_stomp - wind) / 0.16f);
                    _hop = Mathf.Lerp(tuning.stompHeight, -0.8f, k * k);
                    if (k >= 1f && before - wind < 0.16f)
                    {
                        ScreenShake.Kick(1.2f);
                        HitstopService.Heavy();
                        AudioDirector.Play("boss_slam");
                        Dust(_cx - 10f, 9); Dust(_cx + 10f, 9);
                        Wave(_cx + 9f, 1);
                        Wave(_cx - 9f, -1);
                    }
                    if (_stomp > wind + 0.5f) _stomp = -1f;
                }
            }
            else if (_dive < 0f) _hop = Mathf.MoveTowards(_hop, 0f, dt * 8f);
            if (_dive < 0f) { _sink = Mathf.MoveTowards(_sink, 0f, dt * 40f); return; }
            float was = _dive, wait = tuning.diveWait * P.pace;
            _dive += dt;
            if (_dive < 0.8f) { _sink = -40f * Ease(_dive / 0.8f); if (Mathf.Repeat(_dive, 0.1f) < dt) Dust(_cx + Random.Range(-8f, 8f), 3); _diveTo = p.Center.x; return; }
            if (_dive < 0.8f + wait)
            {
                // bóng của nó đuổi theo SON dưới sàn, khựng lại một nhịp rồi mới trồi lên
                if (_dive < 0.8f + wait * 0.68f) _diveTo = Mathf.MoveTowards(_diveTo, Mathf.Clamp(p.Center.x, x0 + 16f, x1 - 16f), dt * 34f);
                _cx = _diveTo; _lean = 0f; _sink = -40f;
                ChapterUI.Danger(new Rect(_cx - 9f, _floor, 18f, 20f), (_dive - 0.8f) / wait);
                if (Mathf.Repeat(_dive, 0.12f) < dt) Dust(_cx + Random.Range(-7f, 7f), 2);
                return;
            }
            float up = Mathf.Clamp01((_dive - 0.8f - wait) / 0.28f);
            _sink = Mathf.Lerp(-40f, 0f, up * (2f - up));
            if (was < 0.8f + wait) { AudioDirector.Play("boss_roar"); ScreenShake.Kick(1.2f); Dust(_cx - 6f, 9); Dust(_cx + 6f, 9); VfxPool.Play(_geyser, new Vector3(_cx, _floor, 0f)); }
            if (!_diveHit && up < 1f && new Rect(_cx - 8f, _floor, 16f, 18f).Overlaps(p.Hurtbox)) _diveHit = p.TakeHit(tuning.diveDamage, Element, new Vector2(_cx, _floor), 1.8f);
            if (_dive > 0.8f + wait + 0.6f) _dive = -1f;
        }

        const int Brow = 4; // thứ tự gắn điểm yếu trong ChapterSceneBuilder.Boss
        static bool Breathes(ColossusTuningSO.Combo[] all, int i)
        {
            if (i < 0) return false;
            foreach (ColossusTuningSO.Beat b in all[i].beats) if (b.move == ColossusMove.Breath) return true;
            return false;
        }

        bool Free(int i) => _arm[i].s == H.Idle;
        void Set(int i, H s) { _arm[i].s = s; _arm[i].t = 0f; _arm[i].hit = false; arms[i].Ride(s == H.Stay); }

        void Slam(int i)
        {
            if (!Free(i)) i = 1 - i;
            if (!Free(i)) return;
            arms[i].Open(false);
            Set(i, H.Aim);
        }

        void Sweep(int i)
        {
            if (!Free(i)) i = 1 - i;
            if (!Free(i)) return;
            Arm a = _arm[i];
            int side = arms[i].Side;
            Set(i, H.SweepWind);
            a.dir = -side;
            a.from = Mathf.Clamp(_cx + _lean + side * 38f, x0 + 5f, x1 - 5f);
            a.to = _cx + _lean - side * 12f;
            arms[i].Open(true);
            arms[i].Behind(true);
            AudioDirector.Play("boss_sweep_wind");
        }

        Vector2 Home(int i) => new Vector2(_cx + _lean + (i == 0 ? -1f : 1f) * 20f, _floor + 15.5f + _hip + _hop + _sink + 0.6f * Mathf.Sin(Time.time * 1.3f + i * 2f));

        void Strike(PlayerHealth p, Arm a, Rect box, float damage, float knock, float fromX)
        {
            if (a.hit || !box.Overlaps(p.Hurtbox)) return;
            if (p.TakeHit(damage, Element, new Vector2(fromX, p.Center.y), knock)) a.hit = true;
        }

        void TickArm(int i, PlayerHealth p, float dt)
        {
            Arm a = _arm[i];
            ColossusArm arm = arms[i];
            a.t += dt;
            float pace = P.pace, tilt = 0f;
            Vector2 half = tuning.slamSize;
            switch (a.s)
            {
                case H.Idle: a.at = Vector2.Lerp(a.at, Home(i), 1f - Mathf.Exp(-3.5f * dt)); break;
                case H.Aim:
                {
                    // bám theo SON rồi khựng lại một nhịp: nhịp khựng là lúc phải lướt ra
                    a.x = Mathf.MoveTowards(a.t <= dt ? a.at.x : a.x, Mathf.Clamp(p.Center.x, x0 + 6f, x1 - 6f), dt * 46f);
                    a.at = Vector2.Lerp(a.at, new Vector2(a.x, _floor + FistDrop + 17f), 1f - Mathf.Exp(-9f * dt));
                    float w = tuning.slamAim * pace;
                    ChapterUI.Danger(new Rect(a.x - half.x * 0.5f, _floor, half.x, half.y + 14f), a.t / (w + tuning.slamLock) * 0.7f);
                    if (a.t >= w) Set(i, H.Lock);
                    break;
                }
                case H.Lock:
                    a.at = Vector2.Lerp(a.at, new Vector2(a.x, _floor + FistDrop + 20f), 1f - Mathf.Exp(-16f * dt));
                    ChapterUI.Danger(new Rect(a.x - half.x * 0.5f, _floor, half.x, half.y + 14f), 1f);
                    if (a.t >= tuning.slamLock) { Set(i, H.Drop); a.from = a.at.y; }
                    break;
                case H.Drop:
                {
                    float k = Mathf.Clamp01(a.t / tuning.slamFall);
                    a.at = new Vector2(a.x, Mathf.Lerp(a.from, _floor + FistDrop - 0.3f, k * k));
                    Strike(p, a, new Rect(a.x - half.x * 0.5f, a.at.y - FistDrop, half.x, half.y), tuning.slamDamage, 1.8f, a.x);
                    if (k < 1f) break;
                    Set(i, H.Stay);
                    VfxPool.Play(SpriteBankSO.Fx("boss_slam"), new Vector3(a.x, _floor, 0f));
                    ScreenShake.Kick(1f);
                    HitstopService.Heavy();
                    AudioDirector.Play("boss_slam");
                    Dust(a.x, 9);
                    Wave(a.x + 5f, 1);
                    Wave(a.x - 5f, -1);
                    break;
                }
                case H.Stay: if (a.t >= P.stay) Set(i, H.Idle); break;
                case H.SweepWind:
                {
                    float w = tuning.sweepWind * pace, l = Mathf.Min(a.from, a.to), r = Mathf.Max(a.from, a.to);
                    a.at = Vector2.Lerp(a.at, new Vector2(a.from, _floor + 10.5f), 1f - Mathf.Exp(-7f * dt));
                    tilt = arm.Side * 10f;
                    ChapterUI.Danger(new Rect(l - 5f, _floor, r - l + 10f, tuning.sweepHeight), a.t / w);
                    if (a.t < w) break;
                    Set(i, H.Sweep);
                    a.x = a.from;
                    AudioDirector.Play("boss_sweep");
                    break;
                }
                case H.Sweep:
                    a.x = Mathf.MoveTowards(a.x, a.to, tuning.sweepSpeed / pace * dt);
                    a.at = new Vector2(a.x, _floor + 10.2f);
                    tilt = arm.Side * -14f;
                    Strike(p, a, new Rect(a.x - tuning.sweepWidth * 0.5f, _floor, tuning.sweepWidth, tuning.sweepHeight), tuning.sweepDamage, 1.7f, a.x - a.dir * 4f);
                    if (Mathf.Repeat(a.t, 0.06f) < dt) Dust(a.x, 2);
                    if (a.x == a.to) { Set(i, H.Idle); arm.Open(false); arm.Behind(false); }
                    break;
                case H.ClapWind:
                {
                    float w = tuning.clapWind * pace;
                    a.at = Vector2.Lerp(a.at, new Vector2(a.x + arm.Side * 17f, a.to + 5f), 1f - Mathf.Exp(-7f * dt));
                    tilt = arm.Side * 24f;
                    if (i == 0) ChapterUI.Danger(new Rect(a.x - tuning.clapSize.x * 0.5f, a.to - tuning.clapSize.y * 0.5f, tuning.clapSize.x, tuning.clapSize.y), a.t / w);
                    if (a.t >= w) { Set(i, H.Clap); a.from = a.at.x; }
                    break;
                }
                case H.Clap:
                {
                    float k = Mathf.Clamp01(a.t / 0.14f);
                    a.at.x = Mathf.Lerp(a.from, a.x + arm.Side * 4f, k * k);
                    tilt = arm.Side * Mathf.Lerp(24f, -6f, k);
                    if (i == 0 && k > 0.5f && a.t < 0.3f) Strike(p, a, new Rect(a.x - tuning.clapSize.x * 0.5f, a.to - tuning.clapSize.y * 0.5f, tuning.clapSize.x, tuning.clapSize.y), tuning.clapDamage, 1.6f, a.x);
                    if (i == 0 && k >= 1f && a.t - dt < 0.14f) { ScreenShake.Kick(0.8f); AudioDirector.Play("boss_slam"); if (PropFx.Current != null) PropFx.Current.Spark(new Vector2(a.x, a.to), Id.spark, 30, 14f, 2f); }
                    if (a.t > 0.14f + P.stay * 0.6f) { Set(i, H.Idle); arm.Open(false); }
                    break;
                }
            }
            arm.HandTilt = Mathf.LerpAngle(arm.HandTilt, tilt, 1f - Mathf.Exp(-12f * dt));
        }

        void TickHead(PlayerHealth p, float dt)
        {
            _ht += dt;
            float nx = _lean * 0.25f, ny = HeadUp + 0.35f * Mathf.Sin(Time.time * 1.1f), tilt = Mathf.Clamp((_cx + _lean - p.Center.x) * 0.25f, -7f, 7f), open = _boltLeft > 0 || _rainLeft > 0 ? 1f : 0f;
            switch (_head)
            {
                case Hd.Lower:
                {
                    float w = tuning.breathWind * P.pace;
                    nx = _side * 6f; ny = 4f; tilt = _side * -8f; open = _ht / w;
                    float a = _cx, b = _side > 0 ? x1 : x0;
                    ChapterUI.Danger(new Rect(Mathf.Min(a, b), _floor, Mathf.Abs(b - a), tuning.breathHeight), _ht / w);
                    if (_ht < w) break;
                    _head = Hd.Fire; _ht = 0f; _fireX = _cx + _side * 3f; _burnTick = 0f;
                    beam.enabled = true;
                    AudioDirector.Play("boss_breath");
                    break;
                }
                case Hd.Fire:
                {
                    nx = _side * 6f; ny = 4f; tilt = _side * 10f; open = 1f;
                    _fireX += _side * tuning.breathSpeed / P.pace * dt;
                    Vector2 m = Mouth, to = new Vector2(_fireX, _floor), d = to - m;
                    beam.transform.SetPositionAndRotation(new Vector3((m.x + to.x) * 0.5f, (m.y + to.y) * 0.5f, -0.3f), Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f));
                    Vector2 bs = beam.sprite.bounds.size;
                    beam.transform.localScale = new Vector3((3.2f + 0.7f * Mathf.Sin(Time.time * 50f)) / bs.x, d.magnitude / bs.y, 1f);
                    if ((_burnTick -= dt) <= 0f) { _burnTick = 0.07f; VfxPool.Play(_flame, new Vector3(_fireX, _floor + 1.2f, 0f)); if (PropFx.Current != null) PropFx.Current.Spark(to, Id.spark, 5, 9f, 1f); ScreenShake.Kick(0.15f); }
                    float tail = Mathf.Min(8f, Mathf.Abs(_fireX - _cx));
                    if (new Rect(_side > 0 ? _fireX - tail : _fireX, _floor, tail, tuning.breathHeight).Overlaps(p.Hurtbox)) p.TakeHit(tuning.breathDamage, Id.rainElement, new Vector2(_fireX - _side * 3f, _floor), 1.2f);
                    if (_side > 0 ? _fireX < x1 - 1f : _fireX > x0 + 1f) break;
                    beam.enabled = false; _head = Hd.Tired; _ht = 0f;
                    break;
                }
                case Hd.Tired: // thở dốc, đầu còn cúi: lúc này với tới điểm yếu trên trán
                    nx = _side * 6f; ny = 1.5f + 0.4f * Mathf.Sin(_ht * 6f); tilt = _side * -12f; open = 0.4f;
                    if (_ht > tuning.breathTired * Mathf.Lerp(0.8f, 1f, P.pace)) _head = Hd.Idle;
                    break;
            }
            float q = 1f - Mathf.Exp(-5f * dt);
            _headX = Mathf.Lerp(_headX, nx, q); _neck = Mathf.Lerp(_neck, ny, q); _headTilt = Mathf.Lerp(_headTilt, tilt, q); _jaw = Mathf.Lerp(_jaw, open, q);
        }

        Vector2 Mouth => (Vector2)head.position + new Vector2(0f, 0.6f);

        // ---------- dáng ----------

        void Pose(float dt)
        {
            bool down = _s == S.Fall || _s == S.Open || _s == S.Dead, asleep = _s == S.Sleep;
            if (_s != S.Fight)
            {
                float q = 1f - Mathf.Exp(-5f * dt);
                _hop = Mathf.Lerp(_hop, 0f, q); _sink = Mathf.MoveTowards(_sink, 0f, dt * 40f);
                _lean = Mathf.Lerp(_lean, 0f, q);
                // gục: đầu ngoẹo sang một bên vai, để lộ lõi lò trên ngực
                _headX = Mathf.Lerp(_headX, down ? 9.5f : 0f, q);
                _neck = Mathf.Lerp(_neck, down ? HeadUp - 2.5f : HeadUp - (asleep ? 2f : 0f), dt <= 0f ? 1f : q);
                _headTilt = Mathf.Lerp(_headTilt, down ? -27f + 2f * Mathf.Sin(Time.time * 2f) : asleep ? 6f : 0f, dt <= 0f ? 1f : q);
                if (down || asleep) _jaw = Mathf.Lerp(_jaw, down ? 0.5f : 0f, q);
                for (int i = 0; i < 2; i++)
                {
                    if (Acting(i, dt)) continue;
                    bool limp = down || asleep;
                    // nằm sát sàn để leo lên được
                    Vector2 to = limp ? new Vector2(_cx + (i == 0 ? -23f : 23f), _floor + FistDrop - 0.4f + (_s == S.Dead ? Mathf.Min(0f, _hip - Kneel) : 0f)) : Home(i);
                    _arm[i].at = dt <= 0f ? to : Vector2.Lerp(_arm[i].at, to, q);
                    if (_s != S.Dead && _arm[i].s != H.Idle && !limp) Set(i, H.Idle);
                    arms[i].HandTilt = Mathf.LerpAngle(arms[i].HandTilt, 0f, q);
                }
            }
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 2f);
            float sx = _shake > 0f ? Mathf.Sin(Time.time * 70f) * _shake : 0f;
            body.position = new Vector3(_cx + _lean + sx, _floor + _hip + _hop + _sink, body.position.z);
            body.rotation = Quaternion.Euler(0f, 0f, -_lean * 0.35f);
            head.localPosition = new Vector3(_headX, _neck, head.localPosition.z);
            head.localRotation = Quaternion.Euler(0f, 0f, _headTilt);
            jaw.localPosition = new Vector3(0f, 1.9f - 2.3f * _jaw, jaw.localPosition.z);
            _door = Mathf.MoveTowards(_door, _s == S.Open || _s == S.Dead ? 1f : 0f, dt * 2.4f);
            door.localPosition = new Vector3(5.4f * Ease(_door), 15.9f - 1.6f * Ease(_door), door.localPosition.z);
            door.localRotation = Quaternion.Euler(0f, 0f, -80f * Ease(_door));
            coreGlow.color = new Color(Id.glow.r, Id.glow.g, Id.glow.b, _door * (0.85f + 0.15f * Mathf.Sin(Time.time * 7f)));
            float eye = asleep || down ? 0.12f : 0.75f + 0.15f * Mathf.Sin(Time.time * 9f);
            for (int i = 0; i < eyes.Length; i++) { Color c = eyes[i].color; c.a = Mathf.MoveTowards(c.a, eye, dt * 2f); eyes[i].color = c; }
            for (int i = 0; i < 2; i++) { arms[i].Wrist = _arm[i].at; arms[i].Pose(); }
            for (int i = 0; i < weak.Length; i++)
            {
                if (!weak[i].Tick(dt)) continue;
                _left--;
                HitstopService.Heavy();
                ScreenShake.Kick(0.6f);
                _shake = 0.6f;
                AudioDirector.Play("boss_weak_break");
            }
        }

        static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        void Rumble(float dt, float k)
        {
            if (Mathf.Repeat(_t, 0.18f) >= dt) return;
            ScreenShake.Kick(k);
            Dust(_cx + Random.Range(-16f, 16f), 3);
            AudioDirector.Play("boss_step", 0.8f);
        }

        void Roar(float dt, float at)
        {
            _jaw = Mathf.MoveTowards(_jaw, _t < at + 0.8f ? 1f : 0f, dt * 5f);
            if (_t - dt < at) { AudioDirector.Play("boss_roar"); ScreenShake.Kick(1f); }
        }

        void Dust(float x, int n)
        {
            if (PropFx.Current == null) return;
            PropFx.Current.Shatter(new Vector2(x, _floor), new Vector2(8f, 1f), 2, n, Vector2.up * 2f);
            PropFx.Current.Spark(new Vector2(x, _floor + 0.6f), Id.spark, n * 2, 9f, 3f);
        }

        void Wave(float x, int dir)
        {
            for (int i = 0; i < _waves.Length; i++)
                if (!_waves[i].Live) { _waves[i].Launch(new Vector2(x, _floor), dir, tuning.waveSpeed + _phase, tuning.waveDamage, x0, x1); return; }
        }
    }
}
