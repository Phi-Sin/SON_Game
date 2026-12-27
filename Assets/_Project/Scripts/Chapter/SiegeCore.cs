using SON.Combat;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Một trận Đột Kích Căn Cứ (spec §6.3): đánh chuông thì ba đợt Bacterian kéo xuống <see cref="EncounterZone"/>,
    /// chúng còn sống thì còn hút Đài Hoa Lõi, đứng gần đài thì hút nhanh hơn. Người đã được cứu giúp theo nhịp của mình.
    /// Đài tắt thì trận coi như thua: SON về đền gần nhất, đánh chuông làm lại được.
    /// </summary>
    public class SiegeCore : Interactable
    {
        [SerializeField] SiegeTuningSO tuning;
        [SerializeField] EncounterZone zone;
        [SerializeField] string need, doneFlag, endScene, title;
        [SerializeField] Transform core;
        [SerializeField] SpriteRenderer glow;

        /// <summary>Đang có trận giữ thung lũng: tạm khóa nói chuyện, đền và chuông.</summary>
        public static bool Running { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Running = false;

        readonly float[] _clock = new float[4];
        readonly bool[] _here = new bool[4];
        float _hp = 100f, _bite, _color;
        int _wave;
        bool _on, _lost;

        public float Health => _hp;
        public EncounterZone Zone => zone;
        public string DoneFlag => doneFlag;

        public void Configure(SiegeTuningSO t, EncounterZone z, string needFlags, string done, string end, string name, Transform shrine, SpriteRenderer g)
        {
            tuning = t; zone = z; need = needFlags; doneFlag = done; endScene = end; title = name; core = shrine; glow = g;
        }

        public override string Prompt => "Đánh chuông, giữ lấy thung lũng";
        public override bool Available => !Running && !_lost && !WorldState.Has(doneFlag) && Story.Match(need, null);

        public override void Interact()
        {
            if (!zone.Begin()) return;
            Running = _on = true;
            _hp = 100f;
            _wave = 0;
            _here[0] = WorldState.Has("kiem_talk");
            _here[1] = WorldState.Has("mien_mocend");
            _here[2] = WorldState.Has("thach_thoend");
            _here[3] = WorldState.Has("luu_thuyend");
            // so le nhau để không phải ai cũng ra tay cùng lúc
            for (int i = 0; i < 4; i++) _clock[i] = 3f + i * 2.2f;
            AudioDirector.Play("siege_horn");
            ScreenShake.Kick(0.5f);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_on) Stop();
        }

        void Stop()
        {
            _on = Running = false;
            ChapterUI.HideBoss();
        }

        void Update()
        {
            if (glow != null)
            {
                // chuông thở sáng khi đang chờ được đánh
                _color = Mathf.MoveTowards(_color, Available ? 0.45f + 0.25f * Mathf.Sin(Time.time * 3f) : 0f, Time.deltaTime * 2f);
                Color c = glow.color; c.a = _color; glow.color = c;
            }
            if (!_on) return;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.IsDead) { Stop(); return; }
            if (WorldState.Has(doneFlag)) { Win(p); return; }

            float dt = Time.deltaTime, before = _hp;
            if (zone.Turn > _wave) { _wave = zone.Turn; Mend(tuning.waveHeal); }
            Vector2 at = core.position;
            float bite = 0f;
            bool near = false;
            for (int i = 0; i < zone.Count; i++)
            {
                CombatTarget t = zone.Living(i);
                if (t == null) continue;
                bool close = (t.Center - at).sqrMagnitude < tuning.nearRange * tuning.nearRange;
                bite += close ? tuning.drainNear : tuning.drain;
                near |= close;
            }
            _hp = Mathf.Max(0f, _hp - bite * dt);
            if (near && (_bite -= dt) <= 0f)
            {
                _bite = 1.1f;
                VfxPool.Play(SpriteBankSO.Fx("enemy_poof"), at + Vector2.up * 3f);
                AudioDirector.PlayAt("enemy_absorb", at, 0.8f);
            }
            for (int i = 0; i < 4; i++) if (_here[i] && (_clock[i] -= dt) <= 0f) _clock[i] = Help(i, p, at);
            ChapterUI.ShowBoss(title, _hp / 100f, 0, false);
            if (before > 35f && _hp <= 35f) ChapterUI.Toast("Đài Hoa Lõi sắp tắt! Kéo chúng ra xa!");
            if (_hp <= 0f) Lose();
        }

        void Mend(float k) => _hp = Mathf.Min(100f, _hp + k);

        /// <summary>Phần giúp của Kiem, Mien, Thạch, Lưu. Trả về thời gian chờ lần sau.</summary>
        float Help(int who, PlayerHealth p, Vector2 at)
        {
            switch (who)
            {
                case 0:
                    for (int i = 0; i < zone.Count; i++)
                    {
                        CombatTarget t = zone.Living(i);
                        if (t == null || (t.Center - at).sqrMagnitude > tuning.kiemRange * tuning.kiemRange) continue;
                        t.ApplySlow(tuning.kiemSlow, tuning.kiemTime);
                        VfxPool.Play(SpriteBankSO.Fx("shatter_kim"), t.Center);
                    }
                    return tuning.kiemEvery;
                case 1:
                    p.Vitals.Heal(p.Vitals.MaxHp * tuning.mienHeal);
                    VfxPool.Play(SpriteBankSO.Fx("react_bloom"), p.Center);
                    return tuning.mienEvery;
                case 2:
                    p.Vitals.AddShield(tuning.thachShield, tuning.thachTime);
                    VfxPool.Play(SpriteBankSO.Fx("shatter_tho"), p.Center);
                    return tuning.thachEvery;
                default:
                    for (int i = 0; i < zone.Count; i++)
                    {
                        CombatTarget t = zone.Living(i);
                        if (t == null || (t.Center - at).sqrMagnitude > tuning.luuRange * tuning.luuRange) continue;
                        t.Knockback(tuning.luuPush, t.Center.x < at.x ? -1 : 1);
                    }
                    VfxPool.Play(SpriteBankSO.Fx("thuy_splash"), at);
                    return tuning.luuEvery;
            }
        }

        void Win(PlayerHealth p)
        {
            Stop();
            p.Vitals.RestoreAll();
            StoryDirector.Play(endScene, core, null);
        }

        void Lose()
        {
            Stop();
            _lost = true;
            ChapterUI.Toast("Đài Hoa Lõi đã tắt. Thở một nhịp, rồi đánh chuông lại.");
            GameFlow.ReturnToSave();
        }
    }
}
