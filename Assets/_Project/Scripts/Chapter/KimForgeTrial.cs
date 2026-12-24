using SON.Combat;
using SON.Core;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Chinh phục Kim = rèn. Tàn Hỏa nung Lõi Kim, một vòng lửa khép dần vào vòng bạc: nện búa đúng lúc hai vòng chạm nhau.
    /// Đủ số nhát thì Lõi Kim thành hình; nện hụt thì nguội đi một nhát. Không mất máu, làm lại bao nhiêu lần cũng được.
    /// </summary>
    public class KimForgeTrial : ElementTrial
    {
        [SerializeField, Min(1)] int blows = 5;
        [Tooltip("Vòng lửa khép lại trong bao lâu ở nhát đầu và nhát cuối (giây).")]
        [SerializeField] Vector2 closing = new Vector2(1.5f, 0.85f);
        [Tooltip("Lệch tối đa mà vẫn tính là đúng nhịp (giây).")]
        [SerializeField] float window = 0.15f;
        [SerializeField] float ringRadius = 1.7f, startRadius = 6.5f, height = 2.2f;
        [SerializeField] float rest = 0.35f;
        const int Points = 49;

        LineRenderer _target, _fire;
        float _time, _wait, _flash;
        int _done;
        bool _hot;

        float Length => Mathf.Lerp(closing.x, closing.y, blows > 1 ? _done / (blows - 1f) : 1f);
        public int Done => _done;
        public override bool Perfect => _hot && _wait <= 0f && Mathf.Abs(_time - Length) <= window * 0.5f;

        protected override void OnBegin()
        {
            if (_target == null) { _target = Ring("Ring_Silver", 0.16f); _fire = Ring("Ring_Fire", 0.26f); }
            _done = 0;
            _hot = true;
            Next();
            AudioDirector.Play("forge");
        }

        protected override void OnEnd()
        {
            _hot = false;
            if (_target != null) _target.enabled = _fire.enabled = false;
        }

        LineRenderer Ring(string name, float width)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, height, -0.3f);
            var l = g.AddComponent<LineRenderer>();
            l.useWorldSpace = false;
            l.positionCount = Points;
            l.widthMultiplier = width;
            l.sharedMaterial = SpriteBankSO.Current != null ? SpriteBankSO.Current.additive : null;
            l.sortingOrder = SortOrder.Player + 6;
            l.numCornerVertices = 2;
            return l;
        }

        void Next()
        {
            _time = 0f;
            _wait = rest;
            ChapterUI.Hint(this, $"Rèn Lõi Kim  {_done}/{blows}      <color=#ffd36a>J</color>  nện khi vòng lửa chạm vòng bạc      <color=#ffd36a>Esc</color>  để sau");
        }

        void Update()
        {
            if (!_hot) return;
            float dt = Time.deltaTime;
            _flash = Mathf.Max(0f, _flash - dt * 3f);
            Color silver = Color.Lerp(new Color(0.8f, 0.92f, 1f, 0.9f), Color.white, _flash);
            Draw(_target, ringRadius * (1f + _flash * 0.35f), silver, true);
            if (GameInput.Cancel) { Finish(false); return; }
            if (_wait > 0f) { _wait -= dt; Draw(_fire, startRadius, new Color(1f, 0.5f, 0.2f, 0f), false); return; }
            _time += dt;
            float k = _time / Length;
            Draw(_fire, Mathf.Max(0.05f, Mathf.LerpUnclamped(startRadius, ringRadius, k)), Color.Lerp(new Color(1f, 0.32f, 0.1f, 0.35f), new Color(1f, 0.85f, 0.4f, 1f), k), true);
            if (GameInput.Strike) Blow();
            else if (_time > Length + window) Strike(false);
        }

        /// <summary>Nện một nhát ngay lúc này.</summary>
        public void Blow() { if (_hot && _wait <= 0f) Strike(Mathf.Abs(_time - Length) <= window); }

        void Strike(bool good)
        {
            Vector3 at = transform.position + Vector3.up * height;
            if (!good)
            {
                _done = Mathf.Max(0, _done - 1);
                VfxPool.Play(SpriteBankSO.Fx("guard_block"), at);
                AudioDirector.Play("crate_hit", 0.7f);
                Next();
                return;
            }
            _done++;
            _flash = 1f;
            if (PlayerHealth.Current != null) PlayerHealth.Current.GetComponent<PlayerCombat>().Attack();
            VfxPool.Play(SpriteBankSO.Fx("react_tempered"), at);
            HitstopService.Light();
            ScreenShake.Kick(0.12f + 0.06f * _done);
            AudioDirector.Play("forge_upgrade", 0.8f);
            if (_done >= blows) Finish(true); else Next();
        }

        static void Draw(LineRenderer l, float radius, Color c, bool on)
        {
            l.enabled = on;
            if (!on) return;
            l.startColor = l.endColor = c;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / (Points - 1);
                l.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
            }
        }
    }
}
