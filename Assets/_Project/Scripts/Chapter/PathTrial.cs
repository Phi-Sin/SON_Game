using System;
using SON.Combat;
using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    public enum PathKind { Grow, Flow, Flame }

    /// <summary>
    /// Thử thách đi theo đường: chạm lần lượt các mốc sáng, mỗi mốc có hạn giờ; lỡ một mốc thì về lại bệ ấn làm lại, không mất máu.
    /// Mộc (<see cref="PathKind.Grow"/>): gieo hạt rồi leo lên khi mầm đang lớn, lá mới mọc trên đầu còn lá dưới chân héo dần.
    /// Thủy (<see cref="PathKind.Flow"/>): trôi theo dòng, chạm các bong bóng. Hỏa (<see cref="PathKind.Flame"/>): mang lửa lên núi trong khi lửa đốt máu.
    /// </summary>
    public class PathTrial : ElementTrial
    {
        [Serializable] public struct Stop { public Vector2 at; [Tooltip("Bệ hiện ra khi mốc này sáng (rỗng nếu không có).")] public GameObject pad; public SpriteRenderer mark; }

        [SerializeField] PathKind kind;
        [SerializeField] Stop[] stops = Array.Empty<Stop>();
        [Tooltip("Hạn cho mỗi mốc (giây).")]
        [SerializeField] float limit = 5f;
        [SerializeField] float reach = 2.6f;
        [Tooltip("Lá héo sau khi mốc của nó đã qua bấy nhiêu giây (chỉ Mộc).")]
        [SerializeField] float wither = 4f;
        [Tooltip("Phần máu tối đa mất mỗi giây khi mang lửa (chỉ Hỏa).")]
        [SerializeField, Range(0f, 0.2f)] float burn = 0.035f;
        [SerializeField] string title = "", sound = "seed_grow", solvedFlag = "";
        int _next;
        float _left;
        bool _on;
        float[] _age = Array.Empty<float>();

        public void Configure(PathKind k, Stop[] s, float seconds, string name, string sfx, string flag) { kind = k; stops = s; limit = seconds; title = name; sound = sfx; solvedFlag = flag; }

        /// <summary>Mốc kế tiếp (test và máy chơi thử dùng).</summary>
        public Vector2 Next => stops[Mathf.Min(_next, stops.Length - 1)].at;
        public int Reached => _next;
        public int Count => stops.Length;
        public override bool Perfect => _on && Near();

        void Start()
        {
            _age = new float[stops.Length];
            bool done = WorldState.Has(solvedFlag);
            for (int i = 0; i < stops.Length; i++) Show(i, done, false);
        }

        void Show(int i, bool pad, bool mark)
        {
            if (stops[i].pad != null) stops[i].pad.SetActive(pad);
            if (stops[i].mark != null) stops[i].mark.enabled = mark;
        }

        protected override void OnBegin()
        {
            PlayerControl.Set(ControlLock.Cutscene, false); // thử thách này chơi bằng đôi chân, không khóa điều khiển
            _next = 0;
            _on = true;
            for (int i = 0; i < stops.Length; i++) { Show(i, false, false); _age[i] = 0f; }
            Raise(0);
            if (kind == PathKind.Grow) Raise(1);
            _left = limit + 2f;
            AudioDirector.Play("trial_start");
            Tell();
        }

        void Raise(int i)
        {
            if (i >= stops.Length) return;
            Show(i, true, i == _next);
            if (stops[i].pad == null) return;
            stops[i].pad.transform.localScale = new Vector3(0.05f, 0.05f, 1f);
            _age[i] = 0f;
        }

        protected override void OnEnd()
        {
            _on = false;
            bool won = _next >= stops.Length;
            for (int i = 0; i < stops.Length; i++) { Show(i, won, false); if (stops[i].pad != null) stops[i].pad.transform.localScale = Vector3.one; }
        }

        void Tell() => ChapterUI.Hint(this, $"{title}  {_next}/{stops.Length}      <color=#ffd36a>{Mathf.CeilToInt(Mathf.Max(0f, _left))}</color> giây      <color=#ffd36a>Esc</color>  để sau");

        bool Near()
        {
            PlayerHealth p = PlayerHealth.Current;
            return p != null && _next < stops.Length && (p.Center - stops[_next].at).sqrMagnitude < reach * reach;
        }

        void Update()
        {
            if (!_on) return;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            float dt = Time.deltaTime;
            if (GameInput.Cancel || p.IsDead) { Finish(false); return; }
            int before = Mathf.CeilToInt(_left);
            _left -= dt;
            if (Mathf.CeilToInt(_left) != before) Tell();
            for (int i = 0; i < stops.Length; i++)
            {
                GameObject pad = stops[i].pad;
                if (pad == null || !pad.activeSelf) continue;
                _age[i] += dt;
                float grow = Mathf.Clamp01(_age[i] / 0.45f);
                float dying = kind == PathKind.Grow && i < _next - 1 ? Mathf.Clamp01((_age[i] - wither) / 0.7f) : 0f;
                float s = Mathf.SmoothStep(0.05f, 1f, grow) * (1f - dying);
                pad.transform.localScale = new Vector3(s, s, 1f);
                if (dying >= 1f) pad.SetActive(false);
            }
            SpriteRenderer m = _next < stops.Length ? stops[_next].mark : null;
            if (m != null) { Color c = m.color; c.a = 0.65f + 0.3f * Mathf.Sin(Time.time * 7f); m.color = c; }
            if (kind == PathKind.Flame && p.Vitals.Hp > p.Vitals.MaxHp * 0.12f) p.Vitals.TakeDamage(p.Vitals.MaxHp * burn * dt);
            if (Near()) { Step(p); return; }
            if (_left > 0f && !(kind == PathKind.Grow && p.Center.y < transform.position.y - 6f)) return;
            // lỡ nhịp: về bệ ấn, thử lại
            AudioDirector.Play("qte_miss", 0.7f);
            ChapterUI.Toast(kind == PathKind.Grow ? "Mầm héo rồi. Gieo lại nhé" : kind == PathKind.Flow ? "Lạc dòng rồi. Thử lại nhé" : "Lửa tắt rồi. Thắp lại nhé");
            p.Vitals.RestoreAll();
            Vector2 back = (Vector2)transform.position + new Vector2(-3f, 0.05f);
            p.GetComponent<OriMovementController>().Teleport(back);
            Finish(false);
        }

        void Step(PlayerHealth p)
        {
            Vector2 at = stops[_next].at;
            if (stops[_next].mark != null) stops[_next].mark.enabled = false;
            VfxPool.Play(SpriteBankSO.Fx(kind == PathKind.Grow ? "react_bloom" : kind == PathKind.Flow ? "thuy_splash" : "hoa_impact"), at);
            AudioDirector.Play(sound, 0.8f);
            _next++;
            if (_next >= stops.Length) { p.Vitals.RestoreAll(); Finish(true); return; }
            _left = limit;
            Raise(_next + (kind == PathKind.Grow ? 1 : 0));
            if (stops[_next].mark != null) stops[_next].mark.enabled = true;
            Tell();
        }
    }
}
