using SON.Combat;
using SON.Core;
using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Phần "thế giới" của kỹ năng di chuyển (P3-02..03), chạy sau bộ điều khiển SON trong cùng bước vật lý:
    /// Đập Đất chạm đất thì phát sóng chấn (phá sàn nứt rồi lao tiếp xuống, đánh + choáng quái, vỡ vỏ chắn);
    /// dựng Cột Hổ Phách khi motor yêu cầu; hoa nở dưới chân khi nhảy trên không; vẽ dây leo khi đu.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(OriMovementController))]
    public class TraversalAbilities : MonoBehaviour
    {
        [SerializeField] TraversalAbilitySO settings;

        OriMovementController _c;
        PlayerCombat _combat;
        PlayerAbilities _abilities;
        AmberPillar _pillar;
        LineRenderer _rope;
        float _pillarCooldown;

        public AmberPillar Pillar => _pillar;
        public TraversalAbilitySO Settings => settings;
        public int SlamCount { get; private set; }
        public int LastSlamBroke { get; private set; }
        public int LastSlamHits { get; private set; }
        public int SolarCount { get; private set; }
        public int LastSolarOpened { get; private set; }
        public int LastSolarHits { get; private set; }

        public void Configure(TraversalAbilitySO s)
        {
            settings = s;
            Init();
        }

        void Awake()
        {
            _c = GetComponent<OriMovementController>();
            _combat = GetComponent<PlayerCombat>();
            _abilities = GetComponent<PlayerAbilities>();
            if (settings != null) Init();
        }

        void Init()
        {
            if (_pillar != null) return;
            if (_c == null) _c = GetComponent<OriMovementController>();
            int mask = _c.CollisionMask.value;
            int layer = 0;
            for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) { layer = i; break; }
            _pillar = AmberPillar.Create(settings, layer);

            var ropeGo = new GameObject("VineRope");
            ropeGo.transform.SetParent(transform, false);
            _rope = ropeGo.AddComponent<LineRenderer>();
            _rope.positionCount = 2;
            _rope.useWorldSpace = true;
            _rope.startWidth = _rope.endWidth = settings.ropeWidth;
            _rope.numCapVertices = 2;
            _rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (settings.ropeMaterial != null) _rope.sharedMaterial = settings.ropeMaterial;
            _rope.enabled = false;
        }

        void OnDestroy()
        {
            if (_pillar != null) Destroy(_pillar.gameObject);
        }

        void FixedUpdate()
        {
            PlayerMotor m = _c != null ? _c.Motor : null;
            if (m == null || settings == null) return;
            _pillarCooldown -= Time.fixedDeltaTime;
            m.PillarReady = _pillarCooldown <= 0f;

            if (m.SlamLandedThisStep) OnSlamLanded(m);
            if (m.PillarRequestedThisStep) RaisePillar(m);
            Vector2 feet = transform.position;
            if (m.AirJumpedThisStep && settings.bloomJumpVfx != null) VfxPool.Play(settings.bloomJumpVfx, feet);
            VineGrapple g = _c.Grapple;
            if (g != null && g.LatchedThisStep && settings.latchVfx != null)
                VfxPool.Play(settings.latchVfx, m.GrappleAnchor, false, 0f, null, Elements.Color(ElementType.Moc), 0);

            // Thủy: bọt nước khi xuống nước, vệt nước khi lướt
            if (m.EnteredWaterThisStep && settings.splashVfx != null)
                VfxPool.Play(settings.splashVfx, new Vector2(feet.x, m.Environment.WaterSurfaceY));
            if (m.HydroDashedThisStep && settings.hydroDashVfx != null)
                VfxPool.Play(settings.hydroDashVfx, feet + Vector2.up * (m.Tuning.colliderSize.y * 0.5f), m.HydroDashDirection.x < 0f, m.Tuning.hydroDashDuration + 0.1f, transform);
            // Hỏa: xòe cánh hoa, Chân Hỏa bùng nắng
            if (m.GlideStartedThisStep && settings.glideVfx != null)
                VfxPool.Play(settings.glideVfx, feet + Vector2.up * (m.Tuning.colliderSize.y * 0.8f), false, 0f, transform);
            if (m.SolarBurstThisStep) OnSolarBurst(m);
        }

        void OnSolarBurst(PlayerMotor m)
        {
            SolarCount++;
            Vector2 c = (Vector2)transform.position + Vector2.up * (m.Tuning.colliderSize.y * 0.5f);
            float r = settings.solarRadius;
            var area = new Rect(c.x - r, c.y - r, r * 2f, r * 2f);
            LastSolarOpened = ElementGate.Strike(area, ElementType.Hoa);
            LastSolarHits = _combat != null ? _combat.ElementShock(area, ElementType.Hoa, settings.solarDamage, settings.solarArmorScale, 0f) : 0;
            if (settings.solarVfx != null) VfxPool.Play(settings.solarVfx, c);
            HitstopService.Light();
        }

        void LateUpdate()
        {
            if (_rope == null || _c == null || _c.Motor == null) return;
            PlayerMotor m = _c.Motor;
            _rope.enabled = m.IsGrappling;
            if (!m.IsGrappling) return;
            Transform v = _c.Visual != null ? _c.Visual : transform;
            Vector3 hand = v.position + Vector3.up * (m.Tuning.colliderSize.y * 0.6f);
            hand.z = -0.3f;
            Vector3 a = m.GrappleAnchor;
            a.z = -0.3f;
            _rope.SetPosition(0, hand);
            _rope.SetPosition(1, a);
        }

        void OnSlamLanded(PlayerMotor m)
        {
            SlamCount++;
            Vector2 feet = transform.position;
            var area = new Rect(feet.x - settings.slamWidth * 0.5f, feet.y - 1.2f, settings.slamWidth, settings.slamHeight + 1.2f);
            int broke = ElementGate.Slam(area);
            int hits = _combat != null ? _combat.GroundShock(area, settings.slamDamage, settings.slamArmorScale, settings.slamStun) : 0;
            LastSlamBroke = broke;
            LastSlamHits = hits;
            if (settings.slamVfx != null) VfxPool.Play(settings.slamVfx, feet);
            if (broke > 0)
            {
                if (settings.breakVfx != null) VfxPool.Play(settings.breakVfx, feet + Vector2.down * 0.5f);
                HitstopService.Heavy();
                m.ContinueSlam(); // sàn vỡ: lao tiếp xuống tầng dưới
            }
            else if (hits == 0)
            {
                HitstopService.Light();
            }
        }

        void RaisePillar(PlayerMotor m)
        {
            Vector2 feet = transform.position;
            float body = m.Tuning.colliderSize.y;
            float h = settings.pillarHeight;
            if (_pillar.IsOnTop(feet))
            {
                Deny(feet, "Không dựng cột trên cột");
                return;
            }
            if (Physics.Raycast(new Vector3(feet.x, feet.y + 0.1f, 0f), Vector3.up, out RaycastHit hit, h + body + 1f,
                    _c.CollisionMask, QueryTriggerInteraction.Ignore))
                h = Mathf.Min(h, hit.distance + 0.1f - body - 0.5f);
            if (h < 1f)
            {
                Deny(feet, "Trần quá thấp");
                return;
            }
            _pillar.Raise(feet, h);
            m.LaunchUp(m.Tuning.LaunchVelocityFor(h + settings.pillarLaunchExtra));
            _pillarCooldown = settings.pillarCooldown;
            if (settings.pillarVfx != null) VfxPool.Play(settings.pillarVfx, feet);
            HitstopService.Light();
        }

        static void Deny(Vector2 at, string label) =>
            CombatFeed.Push(new FeedEntry { Position = at + Vector2.up * 4f, Kind = FeedKind.Blocked, Label = label, Time = Time.time });

        /// <summary>Hạ cột ngay (F5, dịch chuyển).</summary>
        public void ClearPillar()
        {
            if (_pillar != null) _pillar.Clear();
            _pillarCooldown = 0f;
        }
    }
}
