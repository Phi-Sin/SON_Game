using SON.Combat;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Sóng gai lửa chạy dọc sàn từ cú nện của boss: nhảy qua để né.</summary>
    [RequireComponent(typeof(SpriteActor))]
    public class GroundWave : MonoBehaviour
    {
        SpriteActor _a;
        int _dir;
        float _speed, _damage, _min, _max;
        bool _hit;
        public bool Live { get; private set; }

        public static GroundWave Create(Transform parent)
        {
            var go = new GameObject("GroundWave");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = SpriteBankSO.Current.sprite;
            r.sortingOrder = SortOrder.Player + 1;
            var w = go.AddComponent<GroundWave>();
            w._a = go.GetComponent<SpriteActor>();
            w._a.Configure(SpriteBankSO.Get("fx_wave"));
            go.SetActive(false);
            return w;
        }

        public void Launch(Vector2 at, int dir, float speed, float damage, float min, float max)
        {
            _dir = dir; _speed = speed; _damage = damage; _min = min; _max = max; _hit = false;
            transform.position = new Vector3(at.x, at.y, -0.4f);
            transform.localScale = new Vector3(dir, 1f, 1f);
            Live = true;
            gameObject.SetActive(true);
        }

        public void Stop() { Live = false; gameObject.SetActive(false); }

        void Update()
        {
            Vector3 p = transform.position;
            p.x += _dir * _speed * Time.deltaTime;
            transform.position = p;
            if (p.x < _min + 1f || p.x > _max - 1f) { Stop(); return; }
            PlayerHealth s = PlayerHealth.Current;
            if (_hit || _damage <= 0f || s == null || s.IsDead) return;
            if (new Rect(p.x - 1.3f, p.y, 2.6f, 2f).Overlaps(s.Hurtbox)) _hit = s.TakeHit(_damage, ElementType.Hoa, new Vector2(p.x - _dir, p.y), 1f);
        }
    }
}
