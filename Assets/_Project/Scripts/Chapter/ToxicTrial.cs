using SON.Combat;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Màn rượt đuổi: leo quá miệng giếng thì dịch độc dâng lên đuổi theo. Bị dịch chạm vào thì về đáy và dịch rút xuống.
    /// Lấy được phần thưởng ở đỉnh (cờ <see cref="doneFlag"/>) thì dịch rút hẳn.
    /// </summary>
    public class ToxicTrial : MonoBehaviour
    {
        [SerializeField] Rect shaft;
        [SerializeField] float speed = 3.1f;
        [SerializeField] Transform surface;
        [SerializeField] string doneFlag;
        [SerializeField] Vector2 startPoint;
        float _level;
        bool _running;

        public void Configure(Rect r, float s, Transform t, string flag, Vector2 start) { shaft = r; speed = s; surface = t; doneFlag = flag; startPoint = start; }

        void Start() => Drain();

        void Drain()
        {
            _running = false;
            _level = shaft.yMin - 6f;
            Place();
        }

        void Place()
        {
            surface.position = new Vector3(shaft.center.x, _level, surface.position.z);
            surface.gameObject.SetActive(_level > shaft.yMin - 5.9f);
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            if (WorldState.Has(doneFlag)) { if (_running || _level > shaft.yMin - 5f) { _level = Mathf.MoveTowards(_level, shaft.yMin - 6f, 14f * Time.deltaTime); Place(); if (_level <= shaft.yMin - 5.9f) _running = false; } return; }
            Vector2 c = p.Center;
            bool inside = c.x > shaft.xMin && c.x < shaft.xMax && c.y > shaft.yMin - 6f && c.y < shaft.yMax;
            if (!_running)
            {
                if (inside && c.y > shaft.yMin + 7f) { _running = true; AudioDirector.Play("trial_start"); ChapterUI.Toast("Dịch độc đang dâng. Leo nhanh lên!"); }
                return;
            }
            if (!inside || p.IsDead) { Drain(); return; }
            // không để SON chạy quá xa: dịch bám sát ít nhất 16 u phía dưới
            _level = Mathf.Max(_level + speed * Time.deltaTime, c.y - 20f);
            Place();
            if (p.Hurtbox.yMin < _level - 0.4f)
            {
                AudioDirector.Play("hazard_toxic");
                p.FallOut(startPoint);
                p.GetComponent<PlayerFallRespawn>()?.SetSafe(startPoint);
                Drain();
            }
        }
    }
}
