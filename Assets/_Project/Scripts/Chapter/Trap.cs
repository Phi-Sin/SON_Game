using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Bẫy đặt trên đất và lọ bào tử ném đi. Bẫy Gai bật lên khi quái giẫm, Bẫy Nhựa trói chân, Lọ Bào Tử vỡ thành vùng độc.
    /// Dùng lại từ hồ chứa; tự biến mất khi hết giờ hoặc khi khu bị gỡ.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class Trap : MonoBehaviour
    {
        enum State { Waiting, Snapped, Flying, Cloud }
        const float Gravity = 34f, Tick = 0.4f;

        static readonly List<Trap> s_pool = new List<Trap>(8);
        static readonly CombatTarget[] s_hits = new CombatTarget[16];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_pool.Clear();

        SpriteActor _actor;
        PlayerCombat _owner;
        ToolItem _tool;
        State _state;
        float _time, _tick;
        Vector2 _velocity;

        static Trap Get(in ToolItem t, Vector2 at, PlayerCombat owner)
        {
            Trap x = null;
            for (int i = s_pool.Count - 1; i >= 0; i--)
            {
                if (s_pool[i] == null) { s_pool.RemoveAt(i); continue; }
                if (!s_pool[i].gameObject.activeSelf) x = s_pool[i];
            }
            if (x == null)
            {
                var g = new GameObject("Trap");
                DontDestroyOnLoad(g);
                x = g.AddComponent<Trap>();
                var r = g.AddComponent<SpriteRenderer>();
                r.sharedMaterial = SpriteBankSO.Current != null ? SpriteBankSO.Current.sprite : null;
                r.sortingOrder = SortOrder.Actors + 1;
                x._actor = g.AddComponent<SpriteActor>();
                s_pool.Add(x);
            }
            x._tool = t;
            x._owner = owner;
            x._time = 0f;
            x._tick = 0f;
            x.transform.SetPositionAndRotation(new Vector3(at.x, at.y, -0.1f), Quaternion.identity);
            x._actor.Renderer.color = Color.white;
            x.gameObject.SetActive(true);
            return x;
        }

        public static void Place(in ToolItem t, Vector2 at, PlayerCombat owner)
        {
            // đặt đúng mặt đất ngay trước chân; hụt chân thì đặt tại chỗ SON đứng
            if (Physics.Raycast(new Vector3(at.x, at.y + 1.2f, 0f), Vector3.down, out RaycastHit h, 3f, WorldLayers.WorldMask, QueryTriggerInteraction.Ignore)) at.y = h.point.y;
            else at = owner.transform.position;
            Trap x = Get(t, at, owner);
            x._state = State.Waiting;
            x._actor.Play(SpriteBankSO.Get(t.kind == ToolKind.Spikes ? "gear_trap_gai" : "gear_trap_nhua"), true);
        }

        public static void Throw(in ToolItem t, Vector2 at, int dir, PlayerCombat owner)
        {
            Trap x = Get(t, at, owner);
            x._state = State.Flying;
            x._velocity = new Vector2(dir * 11f, 6f);
            x._actor.Play(SpriteBankSO.Get("gear_tool_baotu"), true);
        }

        /// <summary>Dọn mọi bẫy (chuyển khu, về menu).</summary>
        public static void ClearAll() { for (int i = 0; i < s_pool.Count; i++) if (s_pool[i] != null) s_pool[i].gameObject.SetActive(false); }

        void Update()
        {
            float dt = Time.deltaTime;
            _time += dt;
            Vector2 at = transform.position;
            switch (_state)
            {
                case State.Waiting:
                    if (_time > _tool.lifetime) { gameObject.SetActive(false); return; }
                    if (CombatTarget.Overlap(new Rect(at.x - 1.1f, at.y - 0.1f, 2.2f, 1f), s_hits) > 0) Snap(at);
                    break;
                case State.Snapped:
                    if (_actor.Done) gameObject.SetActive(false);
                    break;
                case State.Flying:
                    Vector2 step = _velocity * dt;
                    _velocity.y -= Gravity * dt;
                    bool wall = Physics.SphereCast(new Vector3(at.x, at.y, 0f), 0.25f, step.normalized, out RaycastHit h, step.magnitude + 0.1f, WorldLayers.WorldMask, QueryTriggerInteraction.Ignore);
                    if (wall || CombatTarget.Overlap(new Rect(at.x - 0.4f, at.y - 0.4f, 0.8f, 0.8f), s_hits) > 0) { Burst(wall ? (Vector2)h.point : at); return; }
                    transform.position += (Vector3)step;
                    transform.Rotate(0f, 0f, -540f * dt * Mathf.Sign(_velocity.x));
                    if (_time > 4f) gameObject.SetActive(false);
                    break;
                case State.Cloud:
                    // mây hiện nhanh, tan chậm
                    float a = Mathf.Min(_time * 5f, (_tool.duration - _time) * 1.5f);
                    _actor.Renderer.color = new Color(1f, 1f, 1f, 0.62f * Mathf.Clamp01(a));
                    if (_time > _tool.duration) { gameObject.SetActive(false); return; }
                    if ((_tick -= dt) > 0f) return;
                    _tick = Tick;
                    int n = CombatTarget.Overlap(new Rect(at.x - 3.2f, at.y, 6.4f, 3f), s_hits);
                    for (int i = 0; i < n; i++)
                    {
                        s_hits[i].TakeTrueDamage(Scaled(_tool.value * Tick), FeedKind.Damage);
                        s_hits[i].ApplySlow(0.4f, Tick * 2f);
                    }
                    break;
            }
        }

        /// <summary>Đồ nghề mạnh lên cùng vũ khí đang cầm nên không bị vô dụng ở các chương sau.</summary>
        float Scaled(float k) => _owner.Tuning.basicDamage * _owner.WeaponPower * k;

        void Snap(Vector2 at)
        {
            _state = State.Snapped;
            bool spikes = _tool.kind == ToolKind.Spikes;
            _actor.Play(SpriteBankSO.Get(spikes ? "gear_trap_gai_snap" : "gear_trap_nhua_snap"), true);
            var area = new Rect(at.x - 1.8f, at.y - 0.1f, 3.6f, 2.4f);
            int n = CombatTarget.Overlap(area, s_hits);
            for (int i = 0; i < n; i++)
            {
                if (spikes) { s_hits[i].TakeTrueDamage(Scaled(_tool.value), FeedKind.Damage); s_hits[i].ApplyStun(_tool.duration); }
                else { s_hits[i].ApplyRoot(_tool.duration); s_hits[i].ApplySlow(0.5f, _tool.duration); }
            }
            HitstopService.Light();
            AudioDirector.Play(spikes ? "crate_break" : "crate_hit");
        }

        void Burst(Vector2 at)
        {
            if (Physics.Raycast(new Vector3(at.x, at.y + 0.3f, 0f), Vector3.down, out RaycastHit h, 6f, WorldLayers.WorldMask, QueryTriggerInteraction.Ignore)) at.y = h.point.y;
            _state = State.Cloud;
            _time = 0f;
            _tick = 0f;
            transform.SetPositionAndRotation(new Vector3(at.x, at.y, -0.2f), Quaternion.identity);
            _actor.Renderer.color = new Color(1f, 1f, 1f, 0f);
            _actor.Play(SpriteBankSO.Get("gear_trap_baotu_cloud"), true);
            AudioDirector.Play("crate_break", 0.7f);
        }
    }
}
