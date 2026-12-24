using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    public enum WildlifeKind { Hopper, Wader, Fish }

    /// <summary>
    /// Thú lành: không bao giờ đánh SON, thấy SON là chạy. Thỏ chạy men theo đất và quay đầu khi hết đường, cò vỗ cánh bay lên
    /// rồi đậu lại, cá chỉ nhảy khỏi mặt nước từng lúc. Hạ được thì rơi một món, và hết cho tới lần vào game sau.
    /// </summary>
    public class Wildlife : MonoBehaviour, IStrikeReceiver
    {
        [SerializeField] WildlifeKind kind;
        [SerializeField] ResourceSO resource;
        [SerializeField] string key;
        [SerializeField] SpriteActor body;
        [SerializeField] VfxClipSO idle, move;
        [SerializeField] Vector2 size = new Vector2(1.6f, 1.4f);
        [Tooltip("Thấy SON trong khoảng này (u) thì chạy.")]
        [SerializeField] float scare = 9f;
        [SerializeField] float runSpeed = 9f;
        [SerializeField] float walkSpeed = 1.6f;
        [Tooltip("Cá: nhảy cao bao nhiêu (u) và mấy giây một lần.")]
        [SerializeField] float leap = 5f;
        [SerializeField] float period = 4.2f;
        [SerializeField] float phase;

        const float Gravity = 42f, MaxDrop = 4.6f, LeapTime = 1.25f, ActiveRange = 48f;
        Vector2 _home, _pos, _from, _to;
        float _vy, _timer, _air;
        int _dir = 1;
        bool _grounded, _flying;

        public bool Fleeing { get; private set; }
        public WildlifeKind Kind => kind;
        public ResourceSO Resource => resource;
        public string Key => key;
        public Vector2 Size => size;
        public Rect StrikeBounds => kind == WildlifeKind.Fish && !body.Renderer.enabled
            ? new Rect(-9999f, -9999f, 0f, 0f)
            : new Rect(_pos - new Vector2(size.x * 0.5f, kind == WildlifeKind.Fish ? size.y * 0.5f : 0f), size);

        public void Configure(WildlifeKind k, ResourceSO r, string id, SpriteActor b, VfxClipSO rest, VfxClipSO run, Vector2 s, float p)
        { kind = k; resource = r; key = id; body = b; idle = rest; move = run; size = s; phase = p; }

        void Awake() { _home = _pos = transform.position; _timer = phase; }
        void OnEnable() => StrikeReceivers.Add(this);
        void OnDisable() => StrikeReceivers.Remove(this);

        void Start()
        {
            if (WorldState.Taken(key)) { gameObject.SetActive(false); return; }
            if (kind == WildlifeKind.Fish) body.Renderer.enabled = false;
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            Vector2 son = p != null && !p.IsDead ? p.Center : new Vector2(-9999f, -9999f);
            if ((son - _pos).sqrMagnitude > ActiveRange * ActiveRange) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            switch (kind)
            {
                case WildlifeKind.Hopper: Hop(son, dt); break;
                case WildlifeKind.Wader: Wade(son, dt); break;
                default: Swim(dt); break;
            }
            transform.position = new Vector3(_pos.x, _pos.y, transform.position.z);
        }

        // ---------- thỏ ----------

        void Hop(Vector2 son, float dt)
        {
            Vector2 d = _pos - son;
            bool near = Mathf.Abs(d.x) < (Fleeing ? scare * 1.8f : scare) && Mathf.Abs(d.y) < 6f;
            _timer -= dt;
            if (near && !Fleeing) { Fleeing = true; _timer = 0f; _dir = d.x >= 0f ? 1 : -1; if (_grounded) _vy = 9f; }
            else if (!near && Fleeing) { Fleeing = false; _timer = 1.2f; }
            // hết đường thì giữ hướng một lúc rồi mới tính lại: không đứng rung tại chỗ
            if (Fleeing && _timer <= 0f) _dir = d.x >= 0f ? 1 : -1;
            float speed = Fleeing ? runSpeed : _timer > 0f && _timer < 1.1f ? walkSpeed : 0f;
            if (!Fleeing && _timer <= 0f) { _timer = 2.4f + Mathf.Repeat(_pos.x * 0.37f, 1.6f); _dir = _pos.x > _home.x ? -1 : 1; }

            if (speed > 0f && _grounded)
            {
                float ahead = size.x * 0.5f + 0.7f;
                bool wall = Cast(_pos + Vector2.up * 0.6f, new Vector2(_dir, 0f), ahead, out _);
                bool step = wall && !Cast(_pos + Vector2.up * 2.9f, new Vector2(_dir, 0f), ahead + 0.6f, out _);
                bool ground = Cast(_pos + new Vector2(_dir * (ahead + 0.4f), 0.8f), Vector2.down, MaxDrop + 0.8f, out _);
                if (step) _vy = 15f;
                else if (wall || !ground)
                {
                    _dir = -_dir;
                    _timer = Fleeing ? 0.9f : _timer;
                    if (Fleeing) _vy = 13f; // dồn vào góc: nhảy vọt qua đầu SON
                }
            }
            Fall(speed, dt);
            body.Play(speed > 0f || !_grounded ? move : idle);
            body.Renderer.flipX = _dir < 0;
        }

        void Fall(float speed, float dt)
        {
            _vy = Mathf.Max(_vy - Gravity * dt, -30f);
            float dx = _dir * speed * dt, dy = _vy * dt;
            if (dx != 0f && Cast(_pos + Vector2.up * 0.6f, new Vector2(_dir, 0f), size.x * 0.4f + Mathf.Abs(dx), out _)) dx = 0f;
            _pos.x += dx;
            _grounded = false;
            if (dy <= 0f && Cast(_pos + Vector2.up * 0.6f, Vector2.down, 0.62f - dy, out RaycastHit h)) { _pos.y = h.point.y; _vy = 0f; _grounded = true; }
            else if (dy > 0f && Cast(_pos + Vector2.up * size.y, Vector2.up, dy + 0.1f, out _)) _vy = 0f;
            else _pos.y += dy;
        }

        static bool Cast(Vector2 from, Vector2 dir, float length, out RaycastHit hit) =>
            Physics.Raycast(new Vector3(from.x, from.y, 0f), dir, out hit, length, dir.y < 0f ? 1 << WorldLayers.World | 1 << WorldLayers.OneWay : 1 << WorldLayers.World, QueryTriggerInteraction.Ignore);

        // ---------- cò ----------

        void Wade(Vector2 son, float dt)
        {
            Vector2 d = _pos - son;
            _timer -= dt;
            if (!_flying)
            {
                bool near = d.magnitude < scare;
                Fleeing = near;
                if (near) TakeOff(d.x >= 0f ? 1 : -1);
                body.Play(idle);
                return;
            }
            _air += dt;
            float length = Mathf.Max(0.6f, (_to - _from).magnitude / runSpeed), k = Mathf.Clamp01(_air / length);
            Vector2 last = _pos;
            _pos = Vector2.Lerp(_from, _to, Mathf.SmoothStep(0f, 1f, k));
            body.Play(move);
            if (Mathf.Abs(_pos.x - last.x) > 0.001f) body.Renderer.flipX = _pos.x < last.x;
            if (k < 1f) return;
            if (_to == _home) { _flying = false; Fleeing = false; return; }
            // lượn trên cao, đợi SON đi xa rồi mới về chỗ cũ
            _pos.y += Mathf.Sin(Time.time * 2.2f) * 0.4f;
            if (_timer <= 0f && (son - _home).magnitude > scare * 1.7f) { _from = _pos; _to = _home; _air = 0f; }
        }

        void TakeOff(int dir)
        {
            Vector2 c = _pos + Vector2.up * 2f;
            float up = Cast(c, Vector2.up, 11f, out RaycastHit h) ? h.distance - 2.5f : 9f;
            up = Mathf.Max(1f, up);
            Vector2 high = c + Vector2.up * up;
            float side = Cast(high, new Vector2(dir, 0f), 12f, out h) ? h.distance - 2f : 10f;
            _from = _pos; _to = high + new Vector2(dir * Mathf.Max(0f, side), -2f);
            _air = 0f; _timer = 6f; _flying = true;
            AudioDirector.PlayAt("prop_birds", transform.position);
        }

        // ---------- cá ----------

        void Swim(float dt)
        {
            _timer += dt;
            float t = Mathf.Repeat(_timer, period);
            bool up = t < LeapTime;
            body.Renderer.enabled = up;
            if (!up) { _dir = Mathf.FloorToInt(_timer / period) % 2 == 0 ? -1 : 1; _pos = _home; return; }
            float k = t / LeapTime;
            Vector2 last = _pos;
            _pos = _home + new Vector2((k - 0.5f) * 3f * _dir, 4f * k * (1f - k) * leap);
            body.Play(move);
            body.Renderer.flipX = _dir < 0;
            body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp((_pos.y - last.y) / Mathf.Max(0.001f, dt) * 5f, -60f, 60f) * _dir);
        }

        public void Struck(ElementType e, Rect area)
        {
            if (WorldState.Taken(key)) return;
            WorldState.Take(key);
            Vector2 c = StrikeBounds.center;
            VfxPool.Play(SpriteBankSO.Fx("enemy_poof"), c);
            AudioDirector.Play("crate_hit");
            HitstopService.Light();
            // cá trúng đòn giữa không trung thì vào thẳng túi, khỏi rơi lại xuống nước độc
            if (kind == WildlifeKind.Fish)
            {
                PlayerInventory.Current?.Add(resource, 1);
                VfxPool.Play(SpriteBankSO.Fx("collect"), c);
            }
            else ResourcePickup.Spawn(resource, c, 1, WorldLayers.WorldMask);
            gameObject.SetActive(false);
        }
    }
}
