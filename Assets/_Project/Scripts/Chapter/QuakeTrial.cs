using SON.Combat;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Chinh phục Thổ = trụ vững: đứng trong vòng quanh bệ ấn, sóng địa chấn dội tới từ hai phía mỗi lúc một dày, nhảy qua từng đợt.
    /// Trúng <see cref="lives"/> đợt hoặc rời vòng thì làm lại, không mất máu.
    /// </summary>
    public class QuakeTrial : ElementTrial
    {
        [SerializeField] Rect ring;
        [SerializeField, Min(1)] int waves = 9, lives = 3;
        [Tooltip("Khoảng cách giữa hai đợt lúc đầu và lúc cuối (giây).")]
        [SerializeField] Vector2 gap = new Vector2(1.9f, 0.95f);
        [SerializeField] float speed = 13f, height = 2f;
        struct Wave { public float x; public int dir; public bool live, hit; }
        readonly Wave[] _w = new Wave[16];
        readonly GroundWave[] _view = new GroundWave[16];
        int _sent, _passed, _missed;
        float _t;
        bool _on;

        public void Configure(Rect r) => ring = r;
        public override bool Perfect => _on;
        public int Passed => _passed;
        /// <summary>Khoảng cách tới đợt sóng gần nhất đang lao về phía x (máy chơi thử dùng để canh nhịp nhảy).</summary>
        public float Incoming(float x)
        {
            float d = 999f;
            foreach (Wave w in _w) if (w.live && (x - w.x) * w.dir > 0f) d = Mathf.Min(d, (x - w.x) * w.dir);
            return d;
        }

        protected override void OnBegin()
        {
            PlayerControl.Set(ControlLock.Cutscene, false);
            _sent = _passed = _missed = 0;
            _t = -0.8f;
            _on = true;
            for (int i = 0; i < _w.Length; i++) { _w[i].live = false; if (_view[i] == null) _view[i] = GroundWave.Create(transform); }
            AudioDirector.Play("trial_start");
            Tell();
        }

        protected override void OnEnd() { _on = false; foreach (GroundWave v in _view) if (v != null) v.Stop(); }

        void Tell() => ChapterUI.Hint(this, $"Đứng vững trước sóng địa chấn  {_passed}/{waves}      Trượt <color=#ffd36a>{_missed}/{lives}</color>      <color=#ffd36a>Esc</color>  để sau");

        void Update()
        {
            if (!_on) return;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            if (GameInput.Cancel || p.IsDead) { Finish(false); return; }
            if (!ring.Contains(p.Center)) { ChapterUI.Toast("Rời vòng rồi. Đứng lại vào giữa nhé"); Finish(false); return; }
            float dt = Time.deltaTime;
            _t += dt;
            if (_sent < waves && _t >= Mathf.Lerp(gap.x, gap.y, _sent / (float)waves))
            {
                _t = 0f;
                int dir = _sent % 3 == 1 ? -1 : 1, i = _sent % _w.Length;
                _w[i] = new Wave { x = dir > 0 ? ring.xMin : ring.xMax, dir = dir, live = true };
                _view[i].Launch(new Vector2(_w[i].x, ring.yMin + 1f), dir, speed, 0f, ring.xMin - 1f, ring.xMax + 1f);
                AudioDirector.Play("quake", 0.7f);
                ScreenShake.Kick(0.25f);
                _sent++;
            }
            for (int i = 0; i < _w.Length; i++)
            {
                if (!_w[i].live) continue;
                _w[i].x += _w[i].dir * speed * dt;
                if (!_w[i].hit && new Rect(_w[i].x - 0.7f, ring.yMin + 1f, 1.4f, height).Overlaps(p.Hurtbox))
                {
                    _w[i].hit = true;
                    _missed++;
                    p.Motor.ApplyKnockback(new Vector2(_w[i].dir * 7f, 9f), 0.2f);
                    AudioDirector.Play("qte_miss", 0.7f);
                    Tell();
                    if (_missed >= lives) { ChapterUI.Toast("Đất hất ngã rồi. Thử lại nhé"); Finish(false); return; }
                }
                if (_w[i].dir > 0 ? _w[i].x < ring.xMax : _w[i].x > ring.xMin) continue;
                _w[i].live = false;
                _passed++;
                Tell();
                if (_passed >= waves) { Finish(true); return; }
            }
        }
    }
}
