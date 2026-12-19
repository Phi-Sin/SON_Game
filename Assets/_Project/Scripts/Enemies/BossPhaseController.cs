using SON.Combat;
using SON.Core;
using SON.Player;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Enemies
{
    /// <summary>
    /// P2-14 khung Boss 3 phase (spec §5.5), gắn cùng <see cref="EnemyController"/>:
    /// <list type="bullet">
    /// <item>Máu không rơi qua ngưỡng phase trong một đòn (<see cref="SON.Combat.ElementalArmor.HpFloor"/>).</item>
    /// <item>Chạm ngưỡng: Boss gầm, đứng yên + miễn nhiễm <see cref="BossPhaseSO.transitionTime"/> giây, giáp mọc đầy.</item>
    /// <item>Phase 2: bục đá hạ xuống (<see cref="BossTerrainShift"/>), gai sàn trồi theo đợt (<see cref="BossArenaHazard"/>), mở đòn Đập.</item>
    /// <item>Phase 3: cuồng nộ (nhanh hơn, báo trước ngắn hơn); mỗi cú Đập xong thì kiệt sức, lõi lộ ra:
    /// Tidal Bash vào lõi để kết liễu (mất <see cref="BossPhaseSO.finisherPercent"/> máu tối đa).</item>
    /// </list>
    /// SON hồi sinh thì Boss về phase 1, địa hình về như cũ.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    [NoAutoStaticsCleanup] // Current tự dọn qua OnEnable/OnDisable
    public class BossPhaseController : MonoBehaviour
    {
        [SerializeField] BossPhaseSO phases;
        [SerializeField] BossArenaHazard[] hazards = System.Array.Empty<BossArenaHazard>();
        [SerializeField] BossTerrainShift[] terrain = System.Array.Empty<BossTerrainShift>();
        [Tooltip("Lõi lộ ra ở cửa sổ phản công (giọt Bash, tắt sẵn).")]
        [SerializeField] BashTarget core;
        [SerializeField] Vector3 coreOffset = new Vector3(0f, 5.7f, 0f);

        EnemyController _c;
        CombatTarget _t;
        float _transition;
        float _hazardTimer;
        int _hazardWave;
        float _counter;
        bool _defeated;
        string _defeatLabel;

        public static BossPhaseController Current { get; private set; }

        public BossPhaseSO Phases => phases;
        public CombatTarget Target => _t;
        public EnemyController Controller => _c;
        public int Phase => _c != null ? _c.Phase : 1;
        public bool InTransition => _transition > 0f;
        public bool CounterOpen => _counter > 0f;
        public float CounterRemaining => _counter;
        public bool Engaged { get; private set; }
        public bool Defeated => _defeated;

        public void Configure(BossPhaseSO data, BossArenaHazard[] floor, BossTerrainShift[] platforms, BashTarget bashCore)
        {
            phases = data;
            hazards = floor ?? System.Array.Empty<BossArenaHazard>();
            terrain = platforms ?? System.Array.Empty<BossTerrainShift>();
            if (_c != null && core != null) core.Bashed -= OnCoreBashed;
            core = bashCore;
            if (_c != null && core != null) core.Bashed += OnCoreBashed; // đã Awake (dựng bằng code lúc chạy)
        }

        void Awake()
        {
            _c = GetComponent<EnemyController>();
            _t = GetComponent<CombatTarget>();
            _c.SlamLanded += OnSlamLanded;
            _c.WasReset += OnReset;
            if (core != null) core.Bashed += OnCoreBashed;
        }

        void Start()
        {
            SetCore(false);
            ApplyFloor();
            _defeatLabel = phases != null ? "Đã hạ " + phases.displayName + "!" : "Đã hạ Boss!";
        }

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        void OnDestroy()
        {
            if (_c != null) { _c.SlamLanded -= OnSlamLanded; _c.WasReset -= OnReset; }
            if (core != null) core.Bashed -= OnCoreBashed;
        }

        void ApplyFloor()
        {
            if (phases == null || _t.Armor == null) return;
            float max = _t.Armor.MaxHp;
            _t.Armor.HpFloor = _c.Phase == 1 ? max * phases.phase2At : _c.Phase == 2 ? max * phases.phase3At : 0f;
        }

        void Update()
        {
            if (phases == null || _t.Armor == null) return;
            float dt = Time.deltaTime;
            if (!_t.IsAlive)
            {
                if (!_defeated) OnDefeated();
                return;
            }
            if (!Engaged && _c.State != EnemyState.Patrol && _c.State != EnemyState.Return) Engaged = true;

            if (_transition > 0f)
            {
                _transition -= dt;
                if (_transition <= 0f) _t.Invulnerable = false;
            }

            float hp = _t.Armor.Hp, max = _t.Armor.MaxHp;
            if (_transition <= 0f)
            {
                if (_c.Phase == 1 && hp <= max * phases.phase2At + 0.01f) BeginPhase(2);
                else if (_c.Phase == 2 && hp <= max * phases.phase3At + 0.01f) BeginPhase(3);
            }

            // gai sàn theo đợt, xen kẽ dải chẵn / lẻ
            if (_c.Phase >= 2 && _transition <= 0f && hazards.Length > 0)
            {
                _hazardTimer -= dt;
                if (_hazardTimer <= 0f)
                {
                    _hazardTimer = _c.Phase >= 3 ? phases.enrageHazardInterval : phases.hazardInterval;
                    for (int i = _hazardWave & 1; i < hazards.Length; i += 2)
                        if (hazards[i] != null) hazards[i].Trigger(phases.hazardWarn, phases.hazardActive, phases.hazardDamage, _t.Element, phases.hazardVfx);
                    _hazardWave++;
                }
            }

            if (_counter > 0f)
            {
                _counter -= dt;
                if (core != null && core.gameObject.activeSelf) core.Place(transform.position + coreOffset);
                if (_counter <= 0f || !_t.IsStunned) CloseCounter();
            }
        }

        void BeginPhase(int phase)
        {
            _c.Phase = phase;
            _c.Hold(phases.transitionTime);
            _transition = phases.transitionTime;
            _t.Invulnerable = true;
            _t.Armor.RefillArmor();
            CloseCounter();
            ApplyFloor();
            Vector2 c = _t.Center;
            if (phases.roar != null) VfxPool.Play(phases.roar, new Vector3(c.x, c.y, 0f), false, 0f, transform, Elements.Color(_t.Element), 0);
            HitstopService.Heavy();
            CombatFeed.Push(new FeedEntry
            {
                Position = c + Vector2.up * 2f, Kind = FeedKind.Notice, Element = _t.Element, Time = Time.time,
                Label = phase == 2 ? phases.phase2Notice : phases.phase3Notice,
            });
            if (phase == 2)
            {
                for (int i = 0; i < terrain.Length; i++) if (terrain[i] != null) terrain[i].Deploy();
                _hazardTimer = 1.2f;
                _hazardWave = 0;
            }
            else if (phase == 3)
            {
                _c.SpeedScale = phases.enrageSpeed;
                _c.TelegraphScale = phases.enrageTelegraph;
                _c.CooldownScale = phases.enrageCooldown;
            }
        }

        void OnSlamLanded(EnemyController c)
        {
            if (_c.Phase < 3 || !_t.IsAlive) return;
            // kiệt sức sau cú Đập: choáng, lõi lộ ra trên lưng
            _t.ApplyStun(phases.counterWindow);
            _counter = phases.counterWindow;
            SetCore(true);
            CombatFeed.Push(new FeedEntry
            {
                Position = (Vector2)(transform.position + coreOffset) + Vector2.up, Kind = FeedKind.Notice, Element = ElementType.Thuy,
                Label = "SƠ HỞ! Tidal Bash vào lõi", Time = Time.time,
            });
        }

        void OnCoreBashed(BashTarget b, Vector2 dir)
        {
            if (_counter <= 0f || !_t.IsAlive) return;
            float dmg = _t.Armor.MaxHp * phases.finisherPercent;
            Vector2 c = _t.Center;
            _t.TakeTrueDamage(dmg, FeedKind.Damage);
            if (phases.finisherVfx != null) VfxPool.Play(phases.finisherVfx, new Vector3(c.x, c.y, 0f));
            HitstopService.Heavy();
            CombatFeed.Push(new FeedEntry { Position = c + Vector2.up * 2.4f, Kind = FeedKind.Notice, Element = ElementType.Thuy, Label = "KẾT LIỄU!", Time = Time.time });
            CloseCounter();
        }

        void SetCore(bool on)
        {
            if (core == null) return;
            if (on) core.Place(transform.position + coreOffset);
            if (core.gameObject.activeSelf != on) core.gameObject.SetActive(on);
        }

        void CloseCounter()
        {
            _counter = 0f;
            SetCore(false);
        }

        void OnDefeated()
        {
            _defeated = true;
            CloseCounter();
            for (int i = 0; i < hazards.Length; i++) if (hazards[i] != null) hazards[i].Stop();
            CombatFeed.Push(new FeedEntry { Position = _t.Center + Vector2.up * 2f, Kind = FeedKind.Notice, Element = _t.Element, Label = _defeatLabel, Time = Time.time });
        }

        void OnReset(EnemyController c)
        {
            _defeated = false;
            Engaged = false;
            _transition = 0f;
            _t.Invulnerable = false;
            _hazardTimer = 0f;
            CloseCounter();
            for (int i = 0; i < hazards.Length; i++) if (hazards[i] != null) hazards[i].Stop();
            for (int i = 0; i < terrain.Length; i++) if (terrain[i] != null) terrain[i].Hide();
            ApplyFloor();
        }
    }
}
