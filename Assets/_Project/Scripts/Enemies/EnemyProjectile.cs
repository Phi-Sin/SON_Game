using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Enemies
{
    /// <summary>
    /// Đạn của quái (Máy Gác, sóng nện của Boss): bay thẳng, chạm SON thì gây sát thương, chạm tường thì vỡ.
    /// Có pool, không cấp phát sau khi khởi động.
    /// </summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class EnemyProjectile : MonoBehaviour
    {
        const int Prewarm = 16;
        const float Radius = 0.35f;
        const float Life = 5f;
        static readonly Stack<EnemyProjectile> s_free = new Stack<EnemyProjectile>(Prewarm);
        static readonly List<EnemyProjectile> s_live = new List<EnemyProjectile>(Prewarm);
        static Transform s_root;

        Vector2 _velocity;
        float _damage, _knockback, _age;
        ElementType _element;
        VfxClipSO _impact;
        VfxHandle _vfx;
        int _mask;

        public static int LiveCount => s_live.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_free.Clear();
            s_live.Clear();
            s_root = null;
        }

        public static void Fire(Vector2 from, float angle, float speed, float damage, ElementType element, float knockback, VfxClipSO flight, VfxClipSO impact, int worldMask)
        {
            if (s_root == null)
            {
                var root = new GameObject("[EnemyProjectiles]");
                DontDestroyOnLoad(root);
                s_root = root.transform;
                for (int i = 0; i < Prewarm; i++) s_free.Push(Create());
            }
            EnemyProjectile p = s_free.Count > 0 ? s_free.Pop() : Create();
            float a = angle * Mathf.Deg2Rad;
            p._velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed;
            p._damage = damage;
            p._knockback = knockback;
            p._element = element;
            p._impact = impact;
            p._mask = worldMask;
            p._age = 0f;
            p.transform.position = from;
            p.gameObject.SetActive(true);
            p._vfx = VfxPool.Play(flight, from, p._velocity.x < 0f, 0f, p.transform);
            s_live.Add(p);
        }

        /// <summary>Xóa mọi viên đang bay (SON hồi sinh, đổi khu).</summary>
        public static void ClearAll()
        {
            for (int i = s_live.Count - 1; i >= 0; i--) s_live[i].Release();
        }

        /// <summary>Chém vỡ mọi viên trong vùng. Trả về số viên.</summary>
        public static int Cut(Rect area)
        {
            int n = 0;
            for (int i = s_live.Count - 1; i >= 0; i--)
                if (area.Contains(s_live[i].transform.position)) { s_live[i].Break(s_live[i].transform.position); n++; }
            return n;
        }

        static EnemyProjectile Create()
        {
            var go = new GameObject("EnemyShot");
            go.SetActive(false);
            go.transform.SetParent(s_root, false);
            return go.AddComponent<EnemyProjectile>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            Vector2 pos = transform.position;
            Vector2 step = _velocity * dt;
            PlayerHealth player = PlayerHealth.Current;
            if (player != null && !player.IsDead)
            {
                Vector2 next = pos + step;
                Rect swept = Rect.MinMaxRect(Mathf.Min(pos.x, next.x) - Radius, Mathf.Min(pos.y, next.y) - Radius, Mathf.Max(pos.x, next.x) + Radius, Mathf.Max(pos.y, next.y) + Radius);
                if (swept.Overlaps(player.Hurtbox) && player.TakeHit(_damage, _element, pos, _knockback)) { Break(next); return; }
            }
            if (Physics.Raycast(pos, _velocity, out RaycastHit hit, step.magnitude + Radius, _mask, QueryTriggerInteraction.Ignore)) { Break(hit.point); return; }
            transform.position = pos + step;
            if (_age >= Life) Release();
        }

        void Break(Vector2 at)
        {
            if (_impact != null) VfxPool.Play(_impact, at, _velocity.x < 0f);
            Release();
        }

        void Release()
        {
            _vfx.Stop(true);
            _vfx = default;
            s_live.Remove(this);
            gameObject.SetActive(false);
            s_free.Push(this);
        }
    }
}
