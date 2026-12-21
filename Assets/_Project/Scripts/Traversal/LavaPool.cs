using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Hồ dung nham (P3-04/05, Vùng Hỏa): SON chạm vào thì bỏng (mất máu như rơi vực) và về bờ.
    /// Đòn hệ Thủy đánh xuống mặt dung nham làm nguội thành một phiến đá tạm (spec §3.3 "dập dung nham"),
    /// đứng được <see cref="crustLifetime"/> giây rồi chìm lại. Không cấp phát bộ nhớ khi chơi (phiến đá dùng lại).
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class LavaPool : MonoBehaviour
    {
        static readonly List<LavaPool> s_all = new List<LavaPool>(8);
        const int CrustCount = 8;
        const float StrikeReach = 2.6f;
        const string CooledLabel = "Dung nham nguội thành đá!";
        const string BurnLabel = "Bỏng dung nham!";

        [Tooltip("Thân dung nham trên mặt chơi; mặt dung nham là cạnh trên.")]
        [SerializeField] Rect area = new Rect(-4f, -2f, 8f, 2f);
        [Tooltip("Bị bỏng thì về đây. Để (0, 0) thì về chỗ đứng vững gần nhất.")]
        [SerializeField] Vector2 respawnPoint;
        [SerializeField, Min(0.5f)] float crustWidth = 4.5f;
        [SerializeField, Min(0.5f)] float crustLifetime = 6f;
        [SerializeField, Min(0.05f)] float crustSinkTime = 0.5f;
        [SerializeField] int crustLayer;
        [SerializeField] Material crustMaterial;
        [SerializeField] VfxClipSO coolVfx;

        struct Crust
        {
            public Transform Root;
            public BoxCollider Collider;
            public float X;
            public float Remaining;
        }

        readonly Crust[] _crusts = new Crust[CrustCount];
        bool _built;

        public Rect Area => area;
        public float SurfaceY => area.yMax;
        public int ActiveCrusts { get; private set; }
        public int Burns { get; private set; }
        public static IReadOnlyList<LavaPool> All => s_all;

        public void Configure(Rect lava, Vector2 respawn, int layer, Material crust, VfxClipSO cool)
        {
            area = lava;
            respawnPoint = respawn;
            crustLayer = layer;
            crustMaterial = crust;
            coolVfx = cool;
            if (_built) ApplyLook();
        }

        // phiến đá chỉ tạo lúc chạy (không lưu vào scene)
        void Awake()
        {
            Build();
            ApplyLook();
        }
        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        void Build()
        {
            if (_built) return;
            _built = true;
            for (int i = 0; i < CrustCount; i++)
            {
                var go = new GameObject("LavaCrust_" + i);
                go.transform.SetParent(transform, false);
                var col = go.AddComponent<BoxCollider>();
                var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vis.name = "Crust_Placeholder";
                Destroy(vis.GetComponent<Collider>());
                vis.transform.SetParent(go.transform, false);
                go.SetActive(false);
                _crusts[i] = new Crust { Root = go.transform, Collider = col };
            }
        }

        void ApplyLook()
        {
            for (int i = 0; i < CrustCount; i++)
            {
                Transform root = _crusts[i].Root;
                if (root == null) continue;
                root.gameObject.layer = crustLayer;
                _crusts[i].Collider.size = new Vector3(crustWidth, 0.6f, 4f);
                Transform vis = root.GetChild(0);
                vis.localScale = new Vector3(crustWidth, 0.6f, 4.2f);
                if (crustMaterial != null) vis.GetComponent<MeshRenderer>().sharedMaterial = crustMaterial;
            }
        }

        /// <summary>Đòn hệ <paramref name="e"/> ở vùng <paramref name="hit"/>: Thủy thì làm nguội dung nham. Trả về số phiến đá tạo / làm mới.</summary>
        public static int Strike(Rect hit, ElementType e)
        {
            if (e != ElementType.Thuy) return 0;
            int n = 0;
            for (int i = 0; i < s_all.Count; i++) if (s_all[i].Cool(hit)) n++;
            return n;
        }

        bool Cool(Rect hit)
        {
            var reach = new Rect(area.xMin, area.yMin, area.width, area.height + StrikeReach);
            if (!reach.Overlaps(hit)) return false;
            float half = crustWidth * 0.5f;
            float x = Mathf.Clamp(hit.center.x, area.xMin + half, area.xMax - half);
            if (area.width < crustWidth) x = area.center.x;

            // đã có phiến gần đó thì chỉ làm mới
            int slot = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < CrustCount; i++)
            {
                if (_crusts[i].Remaining > 0f && Mathf.Abs(_crusts[i].X - x) < 1f)
                {
                    _crusts[i].Remaining = crustLifetime;
                    return true;
                }
                if (_crusts[i].Remaining <= 0f) { slot = i; oldest = -1f; break; }
                if (_crusts[i].Remaining < oldest) { oldest = _crusts[i].Remaining; slot = i; }
            }
            ref Crust c = ref _crusts[slot];
            c.X = x;
            c.Remaining = crustLifetime;
            c.Root.position = new Vector3(x, SurfaceY - 0.2f, 0f);
            c.Root.gameObject.SetActive(true);
            Physics.SyncTransforms();
            if (coolVfx != null) VfxPool.Play(coolVfx, new Vector2(x, SurfaceY), false, 0f, null, Elements.Color(ElementType.Thuy), 0);
            CombatFeed.Push(new FeedEntry { Position = new Vector2(x, SurfaceY + 3f), Kind = FeedKind.Notice, Label = CooledLabel, Element = ElementType.Thuy, Time = Time.time });
            return true;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            int active = 0;
            for (int i = 0; i < CrustCount; i++)
            {
                ref Crust c = ref _crusts[i];
                if (c.Remaining <= 0f) continue;
                c.Remaining -= dt;
                if (c.Remaining <= 0f)
                {
                    c.Root.gameObject.SetActive(false);
                    continue;
                }
                active++;
                // chìm dần ở cuối
                float sink = c.Remaining < crustSinkTime ? 1f - c.Remaining / crustSinkTime : 0f;
                c.Root.position = new Vector3(c.X, SurfaceY - 0.2f - sink * 1.2f, 0f);
            }
            ActiveCrusts = active;
            BurnPlayer();
        }

        void BurnPlayer()
        {
            PlayerHealth h = PlayerHealth.Current;
            OriMovementController c;
            Rect body;
            if (h != null)
            {
                if (h.IsDead) return;
                c = h.GetComponent<OriMovementController>();
                body = h.Hurtbox;
            }
            else
            {
                PlayerAbilities p = PlayerAbilities.Current;
                if (p == null) return;
                c = p.GetComponent<OriMovementController>();
                if (c == null || c.Tuning == null) return;
                Vector2 f = c.transform.position;
                Vector2 s = c.Tuning.colliderSize;
                body = new Rect(f.x - s.x * 0.5f, f.y, s.x, s.y);
            }
            var hot = new Rect(area.xMin, area.yMin, area.width, area.height - 0.05f);
            if (!hot.Overlaps(body)) return;

            Burns++;
            Vector2 to = respawnPoint;
            if (to == Vector2.zero)
            {
                var fr = c != null ? c.GetComponent<PlayerFallRespawn>() : null;
                to = fr != null ? fr.SafePosition : (Vector2)c.transform.position + Vector2.up * 6f;
            }
            CombatFeed.Push(new FeedEntry { Position = body.center + Vector2.up * 2f, Kind = FeedKind.Blocked, Label = BurnLabel, Element = ElementType.Hoa, Time = Time.time });
            if (h != null) h.FallOut(to);
            else c.Teleport(to);
        }

        /// <summary>Chìm hết phiến đá (F5).</summary>
        public void ResetPool()
        {
            for (int i = 0; i < CrustCount; i++)
            {
                _crusts[i].Remaining = 0f;
                if (_crusts[i].Root != null) _crusts[i].Root.gameObject.SetActive(false);
            }
            ActiveCrusts = 0;
        }

        public static void ResetAll()
        {
            for (int i = 0; i < s_all.Count; i++) s_all[i].ResetPool();
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.9f);
            Gizmos.DrawWireCube(area.center, new Vector3(area.width, area.height, 0.5f));
        }
    }
}
