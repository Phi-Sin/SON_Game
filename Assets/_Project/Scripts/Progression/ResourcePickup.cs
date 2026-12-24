using System.Collections.Generic;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Progression
{
    /// <summary>
    /// Tài nguyên rơi từ quái (P2-12): bật ra theo vòng cung, nảy trên đất, sau một nhịp thì tự bay về SON khi SON ở gần
    /// rồi cộng vào <see cref="PlayerInventory"/>. Có pool, không cấp phát sau khi khởi động. Hình: sprite pixelfx lặp.
    /// </summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class ResourcePickup : MonoBehaviour
    {
        public const int Prewarm = 16;
        const float Gravity = 30f;
        const float Bounce = 0.35f;
        const float MagnetDelay = 0.55f;
        const float MagnetRadius = 6f;
        const float MagnetAccel = 60f;
        const float CollectRadius = 0.7f;
        const float Lifetime = 90f;
        const float Radius = 0.3f;

        static readonly Stack<ResourcePickup> s_free = new Stack<ResourcePickup>(Prewarm);
        static readonly List<ResourcePickup> s_live = new List<ResourcePickup>(Prewarm);
        static Transform s_root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_free.Clear();
            s_live.Clear();
            s_root = null;
        }

        public static int LiveCount => s_live.Count;

        ResourceSO _resource;
        Vector2 _velocity;
        float _age;
        int _worldMask;
        bool _grounded;
        VfxHandle _idle;
        SpriteRenderer _icon;

        public ResourceSO Resource => _resource;

        /// <summary>
        /// Rơi <paramref name="count"/> viên <paramref name="resource"/> tại <paramref name="position"/>, xòe đều hai bên
        /// (không ngẫu nhiên). <paramref name="worldMask"/>: layer địa hình để nảy.
        /// </summary>
        public static void Spawn(ResourceSO resource, Vector3 position, int count, int worldMask)
        {
            if (resource == null || count <= 0) return;
            for (int i = 0; i < count; i++)
            {
                float spread = count == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (float)(count - 1));
                Get().Launch(resource, position, new Vector2(spread * 2.5f, 9f + (i % 2) * 1.5f), worldMask);
            }
        }

        /// <summary>Thu hồi mọi viên đang nằm (đổi scene, test).</summary>
        public static void ClearAll()
        {
            for (int i = s_live.Count - 1; i >= 0; i--) s_live[i].Release();
        }

        static ResourcePickup Get()
        {
            if (s_root == null)
            {
                var root = new GameObject("[ResourcePickups]");
                DontDestroyOnLoad(root);
                s_root = root.transform;
                for (int i = 0; i < Prewarm; i++) s_free.Push(Create());
            }
            return s_free.Count > 0 ? s_free.Pop() : Create();
        }

        static ResourcePickup Create()
        {
            var go = new GameObject("Pickup");
            go.SetActive(false);
            go.transform.SetParent(s_root, false);
            var p = go.AddComponent<ResourcePickup>();
            var icon = new GameObject("Icon").transform;
            icon.SetParent(go.transform, false);
            p._icon = icon.gameObject.AddComponent<SpriteRenderer>();
            if (Chapter.SpriteBankSO.Current != null) p._icon.sharedMaterial = Chapter.SpriteBankSO.Current.sprite;
            p._icon.sortingOrder = Chapter.SortOrder.Player + 1;
            return p;
        }

        void Launch(ResourceSO resource, Vector3 position, Vector2 velocity, int worldMask)
        {
            _resource = resource;
            _velocity = velocity;
            _worldMask = worldMask;
            _age = 0f;
            _grounded = false;
            transform.position = new Vector3(position.x, position.y, 0f);
            gameObject.SetActive(true);
            s_live.Add(this);
            // sprite gốc ở giữa, nhích lên để viên quặng nằm trên đất
            _icon.sprite = resource.icon;
            _idle = resource.icon == null && resource.idle != null ? VfxPool.Play(resource.idle, transform.position + Vector3.up * 0.4f, false, 0f, transform, resource.idleTint, 0) : default;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            Transform player = PlayerInventory.Current != null ? PlayerInventory.Current.transform : null;
            Vector3 p = transform.position;
            if (_icon.sprite != null) _icon.transform.localPosition = new Vector3(0f, _grounded ? 0.2f + Mathf.Sin(_age * 3f) * 0.12f : 0f, 0f);

            if (player != null && _age >= MagnetDelay)
            {
                Vector2 target = (Vector2)player.position + Vector2.up * 1.6f;
                Vector2 to = target - (Vector2)p;
                float d = to.magnitude;
                if (d <= CollectRadius) { Collect(); return; }
                if (d <= MagnetRadius)
                {
                    // hút về SON, xuyên địa hình
                    _velocity = Vector2.MoveTowards(_velocity, to / d * 18f, MagnetAccel * dt);
                    transform.position = p + (Vector3)(_velocity * dt);
                    return;
                }
            }

            if (_age >= Lifetime) { Release(); return; }
            if (_grounded) return;

            _velocity.y -= Gravity * dt;
            Vector3 next = p + (Vector3)(_velocity * dt);
            if (_velocity.y < 0f && Physics.Raycast(new Vector3(p.x, p.y + Radius, 0f), Vector3.down, out RaycastHit hit,
                    Radius - _velocity.y * dt + 0.01f, _worldMask, QueryTriggerInteraction.Ignore))
            {
                next.y = hit.point.y;
                if (-_velocity.y > 3f) _velocity = new Vector2(_velocity.x * 0.5f, -_velocity.y * Bounce);
                else { _velocity = Vector2.zero; _grounded = true; }
            }
            if (_velocity.x != 0f && Physics.Raycast(new Vector3(p.x, next.y + Radius, 0f), new Vector3(Mathf.Sign(_velocity.x), 0f, 0f),
                    Radius + Mathf.Abs(_velocity.x * dt), _worldMask, QueryTriggerInteraction.Ignore))
            {
                next.x = p.x;
                _velocity.x = -_velocity.x * 0.3f;
            }
            transform.position = next;
        }

        void Collect()
        {
            if (PlayerInventory.Current != null) PlayerInventory.Current.Add(_resource, 1);
            if (_resource.collect != null) VfxPool.Play(_resource.collect, transform.position);
            Release();
        }

        void Release()
        {
            _idle.Stop(true);
            _idle = default;
            s_live.Remove(this);
            gameObject.SetActive(false);
            s_free.Push(this);
        }
    }
}
