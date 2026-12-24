using SON.Combat;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Đàn bướm đêm hoặc chim nhỏ: bướm lượn quanh vật sáng và dạt ra khi SON tới; chim đậu mổ đất, SON lại gần thì vỗ cánh bay lên rồi một lúc sau quay về.
    /// Chỉ để trang trí, không va chạm.
    /// </summary>
    public class PropCritters : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] bodies = System.Array.Empty<SpriteRenderer>();
        [SerializeField] Sprite[] frames = System.Array.Empty<Sprite>();
        [SerializeField] bool birds;
        [SerializeField] float range = 3f;
        [SerializeField] float scare = 6f;
        Vector2[] _p, _v, _home;
        float[] _t;
        bool _away;
        float _back;

        public bool Away => _away;
        public void Configure(SpriteRenderer[] b, Sprite[] f, bool isBird, float r) { bodies = b; frames = f; birds = isBird; range = r; }

        void Awake()
        {
            int n = bodies.Length;
            _p = new Vector2[n]; _v = new Vector2[n]; _home = new Vector2[n]; _t = new float[n];
            for (int i = 0; i < n; i++) { _home[i] = _p[i] = bodies[i].transform.position; _t[i] = i * 1.37f; }
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            Vector2 c = p != null ? p.Center : new Vector2(-999f, -999f), at = transform.position;
            float d = (c - at).magnitude;
            if (d > 60f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f), t = Time.time;
            if (birds) Birds(c, d, dt, t);
            else Moths(c, dt, t);
        }

        void Birds(Vector2 c, float d, float dt, float t)
        {
            if (!_away && d < scare)
            {
                _away = true;
                _back = 9f;
                AudioDirector.PlayAt("prop_birds", transform.position);
                for (int i = 0; i < _v.Length; i++) _v[i] = new Vector2((transform.position.x < c.x ? -1f : 1f) * (6f + i * 1.7f), 7f + i % 3 * 2f);
            }
            else if (_away && d > 26f && (_back -= dt) <= 0f)
            {
                _away = false;
                for (int i = 0; i < _p.Length; i++) _p[i] = _home[i];
            }
            for (int i = 0; i < bodies.Length; i++)
            {
                SpriteRenderer b = bodies[i];
                if (_away)
                {
                    _v[i].y += (3f + Mathf.Sin(t * 3f + i) * 4f) * dt;
                    _p[i] += _v[i] * dt;
                    b.sprite = frames[1 + (int)(t * 13f + i * 0.7f) % 3];
                    b.flipX = _v[i].x < 0f;
                    b.enabled = _p[i].y - _home[i].y < 40f;
                    b.transform.position = new Vector3(_p[i].x, _p[i].y, b.transform.position.z);
                }
                else
                {
                    float k = Mathf.Repeat(t * 0.6f + i * 0.41f, 1f);
                    b.enabled = true;
                    b.sprite = frames[0];
                    b.flipX = Mathf.Repeat(t * 0.13f + i * 0.37f, 1f) < 0.5f;
                    b.transform.position = new Vector3(_home[i].x, _home[i].y + (k < 0.12f ? Mathf.Sin(k / 0.12f * Mathf.PI) * 0.18f : 0f), b.transform.position.z);
                }
            }
        }

        void Moths(Vector2 c, float dt, float t)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                float a = t * (0.5f + i * 0.13f) + _t[i] * 3f;
                Vector2 goal = _home[i] + new Vector2(Mathf.Sin(a) * range, Mathf.Sin(a * 1.7f + i) * range * 0.45f + Mathf.Sin(t * 5f + i) * 0.2f), away = _p[i] - c;
                float d2 = away.sqrMagnitude;
                _v[i] += (goal - _p[i]) * (3f * dt);
                if (d2 < 9f) _v[i] += away.normalized * (34f * dt);
                _v[i] *= Mathf.Exp(-1.8f * dt);
                _p[i] += _v[i] * dt;
                int f = (int)(t * 12f + i * 1.3f) % 4;
                bodies[i].sprite = frames[f == 3 ? 1 : f];
                bodies[i].transform.SetPositionAndRotation(new Vector3(_p[i].x, _p[i].y, bodies[i].transform.position.z), Quaternion.Euler(0f, 0f, Mathf.Clamp(-_v[i].x * 9f, -40f, 40f)));
            }
        }
    }
}
