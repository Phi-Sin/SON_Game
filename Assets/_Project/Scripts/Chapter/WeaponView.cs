using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Vũ khí trong tay SON, vẽ rời khỏi thân: bám quỹ đạo bàn tay của từng clip (nội suy mỗi khung hình nên mượt hơn hình thân),
    /// chuyển động tác thì trôi nốt phần lệch thay vì giật sang chỗ mới. Hình đổi theo bậc, phần nguyên tố nhuộm màu viên khảm,
    /// bậc 7 có vòng cánh hoa bay quanh và màu cầu vồng. Kèm vệt chém, dây cung, côn xích.
    /// </summary>
    [DefaultExecutionOrder(25)] // sau SonAnimator
    [RequireComponent(typeof(SonAnimator))]
    public class WeaponView : MonoBehaviour
    {
        const int Samples = 160, SubSteps = 10;
        const float TrailLife = 0.17f, Settle = 20f;

        class Hand
        {
            public SpriteRenderer Body, Glow;
            public Vector2 Pos, PosOff;
            public float Angle, AngleOff;
            public bool Fresh = true;
        }

        SonAnimator _anim;
        PlayerCombat _combat;
        OriMovementController _controller;
        PlayerHealth _health;
        readonly Hand _near = new Hand(), _far = new Hand();
        Hand _flail;
        SpriteRenderer _myth, _nock;
        // dây cung là lưới nhỏ có gốc trùng gốc cây cung: shader dời mọi hình theo gốc của nó nên hai thứ luôn dính nhau
        Transform _string;
        MeshRenderer _stringRenderer;
        Mesh _stringMesh;
        readonly Vector3[] _sv = new Vector3[8];
        WeaponSO _shown;
        WeaponSlot _showing;
        int _shownTier;
        VfxClipSO _clip;
        bool _acting, _trailOn;
        float _clipTime, _flash, _swapAt, _flailVel, _shot;
        WeaponSO _pending;

        // vệt chém
        readonly Vector3[] _tip = new Vector3[Samples], _root = new Vector3[Samples];
        readonly float[] _born = new float[Samples];
        readonly Color[] _hue = new Color[Samples]; // mỗi khúc giữ màu của món đã vẽ ra nó
        int _head, _count;
        Mesh _mesh;
        MeshRenderer _ribbon;
        readonly Vector3[] _v = new Vector3[Samples * 2];
        readonly Color[] _c = new Color[Samples * 2];
        readonly Vector2[] _uv = new Vector2[Samples * 2];
        int[] _tri;

        void Awake()
        {
            _anim = GetComponent<SonAnimator>();
            _combat = GetComponentInParent<PlayerCombat>();
            _controller = GetComponentInParent<OriMovementController>();
            _health = GetComponentInParent<PlayerHealth>();
            SpriteBankSO bank = SpriteBankSO.Current;
            Material mat = bank.sprite, add = bank.additive;
            ProjectilePool.Configure(mat, add);
            Build(_near, "WeaponNear", SortOrder.Player + 2, mat, add);
            Build(_far, "WeaponFar", SortOrder.Player - 3, mat, add);
            _flail = new Hand();
            Build(_flail, "WeaponFlail", SortOrder.Player + 2, mat, add);
            _myth = Renderer("Myth", SortOrder.Player + 4, add);
            _nock = Renderer("Nock", SortOrder.Player - 1, mat);
            var s = new GameObject("BowString");
            s.transform.SetParent(transform, false);
            _string = s.transform;
            _stringMesh = new Mesh { name = "BowString" };
            _stringMesh.MarkDynamic();
            _stringMesh.SetVertices(_sv);
            var tint = new Color[8]; var mid = new Vector2[8];
            for (int i = 0; i < 8; i++) { tint[i] = new Color(0.94f, 0.9f, 0.82f); mid[i] = new Vector2(0.5f, 0.5f); }
            _stringMesh.SetColors(tint); _stringMesh.SetUVs(0, mid);
            _stringMesh.SetTriangles(new[] { 0, 1, 2, 1, 3, 2, 4, 5, 6, 5, 7, 6 }, 0);
            s.AddComponent<MeshFilter>().sharedMesh = _stringMesh;
            _stringRenderer = s.AddComponent<MeshRenderer>();
            _stringRenderer.sharedMaterial = mat;
            _stringRenderer.sortingOrder = SortOrder.Player - 2;
            _stringRenderer.enabled = false;

            var rib = new GameObject("[SlashRibbon]");
            DontDestroyOnLoad(rib);
            _mesh = new Mesh { name = "SlashRibbon" };
            _mesh.MarkDynamic();
            rib.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _ribbon = rib.AddComponent<MeshRenderer>();
            _ribbon.sharedMaterial = add;
            _ribbon.sortingOrder = SortOrder.Player + 1;
            _tri = new int[(Samples - 1) * 6];
            for (int i = 0; i < Samples - 1; i++)
            {
                int k = i * 6, a = i * 2;
                _tri[k] = a; _tri[k + 1] = a + 1; _tri[k + 2] = a + 2; _tri[k + 3] = a + 1; _tri[k + 4] = a + 3; _tri[k + 5] = a + 2;
            }
            for (int i = 0; i < _uv.Length; i++) _uv[i] = new Vector2(0.5f, 0.5f);
            _mesh.SetVertices(_v); _mesh.SetColors(_c); _mesh.SetUVs(0, _uv); _mesh.SetTriangles(_tri, 0);
        }

        void OnDestroy() { if (_ribbon != null) Destroy(_ribbon.gameObject); if (_mesh != null) Destroy(_mesh); if (_stringMesh != null) Destroy(_stringMesh); }

        void OnEnable() { _combat.MovePlayed += OnMove; _combat.Swapped += OnSwap; _combat.Fired += OnFired; }
        void OnDisable() { _combat.MovePlayed -= OnMove; _combat.Swapped -= OnSwap; _combat.Fired -= OnFired; if (_ribbon != null) _ribbon.enabled = false; }

        SpriteRenderer Renderer(string n, int order, Material m)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = m;
            r.sortingOrder = order;
            r.enabled = false;
            return r;
        }

        void Build(Hand h, string n, int order, Material mat, Material add) { h.Body = Renderer(n, order, mat); h.Glow = Renderer(n + "Glow", order + 1, add); }

        void OnMove(VfxClipSO c, float speed, bool trail) => _trailOn = trail;
        void OnFired(Vector2 at)
        {
            _shot = 1f;
            _flash = Mathf.Max(_flash, 0.5f);
            WeaponSlot s = _combat.Held;
            if (s.weapon == null || !s.weapon.muzzleFlash) return;
            int dir = _combat.Facing;
            VfxPool.Play(SpriteBankSO.Fx("hit_kim"), at + new Vector2(dir * 1.2f, s.weapon.shot.visualLift), dir < 0, 0f, null, Elements.Color(s.element), 0);
        }

        /// <summary>Món cũ vung vòng ra sau lưng rồi món mới lộn xuống tay: đổi hình ở giữa động tác.</summary>
        void OnSwap(int slot)
        {
            _pending = _shown;
            _swapAt = 0.11f;
        }

        /// <summary>Vừa nâng bậc hoặc khảm: vũ khí lóe sáng.</summary>
        public void Flash() => _flash = 1.6f;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            WeaponSlot slot = _combat.Held;
            WeaponSO w = slot.weapon;
            if (_swapAt > 0f && (_swapAt -= dt) > 0f && _pending != null) { w = _pending; slot = _combat.Slot(1 - _combat.HeldIndex); }
            else if (_pending != null) { _pending = null; _flash = 1f; _near.Fresh = _far.Fresh = true; }
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 4f);
            _shot = Mathf.MoveTowards(_shot, 0f, dt * 5f);

            _showing = slot;
            SpriteActor actor = _anim.Actor;
            VfxClipSO clip = actor.Clip;
            PlayerMotor m = _controller.Motor;
            bool show = w != null && clip != null && clip.HasHands && _anim.Override == null && (_health == null || !_health.IsDead) && (m == null || !m.IsWallClinging);
            if (!show) { Hide(); Ribbon(null, 0, dt); return; }

            if (w != _shown || slot.tier != _shownTier) Dress(w, slot.tier);
            bool acting = _anim.InMove;
            bool changed = clip != _clip || acting != _acting || actor.ClipTime < _clipTime;
            float from = changed ? 0f : _clipTime;
            _clip = clip; _acting = acting; _clipTime = actor.ClipTime;

            bool near = w.hand != WeaponHand.Far, far = w.hand != WeaponHand.Near;
            if (near) Track(_near, w, false, changed, dt);
            if (far) Track(_far, w, true, changed, dt);
            Show(_near, near); Show(_far, far);
            Paint(w, slot, dt);
            if (w.flail) Flail(w, dt); else Show(_flail, false);
            BowString(w, slot.tier, dt);

            bool cut = acting && _trailOn && !w.ranged;
            if (cut) for (int i = 1; i <= SubSteps; i++) Sample(w, slot.tier, Mathf.Lerp(from, _clipTime, i / (float)SubSteps), Time.time - dt * (1f - i / (float)SubSteps));
            Ribbon(w, slot.tier, dt);
        }

        void Hide()
        {
            Show(_near, false); Show(_far, false); Show(_flail, false);
            _myth.enabled = _nock.enabled = _stringRenderer.enabled = false;
            _near.Fresh = _far.Fresh = true;
            _clip = null;
        }

        static void Show(Hand h, bool on) { if (h.Body.enabled == on) return; h.Body.enabled = h.Glow.enabled = on; }

        void Dress(WeaponSO w, int tier)
        {
            _shown = w; _shownTier = tier;
            int f = Mathf.Clamp(tier - 1, 0, 6);
            foreach (Hand h in new[] { _near, _far, _flail }) { h.Body.sprite = w.body.frames[f]; h.Glow.sprite = w.glow.frames[f]; }
            _near.Body.sortingOrder = SortOrder.Player + (w.behind ? -2 : 2);
            _near.Glow.sortingOrder = _near.Body.sortingOrder + 1;
            if (w.shot.sprite != null) _nock.sprite = w.shot.sprite.frames[0];
            _near.Fresh = _far.Fresh = true;
        }

        void Aim(WeaponSO w, VfxClipSO clip, float time, bool far, bool acting, out Vector2 at, out float angle)
        {
            clip.Hand(time, far, out at, out angle);
            // đi, đứng, nhảy: vũ khí giữ góc nghỉ và chỉ đung đưa nhẹ theo tay
            if (!acting) angle = w.restAngle + Mathf.DeltaAngle(-80f, angle) * 0.22f;
            float r = angle * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            at += new Vector2(w.gripOffset.x * c - w.gripOffset.y * s, w.gripOffset.x * s + w.gripOffset.y * c);
        }

        void Track(Hand h, WeaponSO w, bool far, bool changed, float dt)
        {
            Aim(w, _clip, _clipTime, far, _acting, out Vector2 at, out float angle);
            if (h.Fresh) { h.PosOff = Vector2.zero; h.AngleOff = 0f; h.Fresh = false; }
            else if (changed) { h.PosOff = h.Pos - at; h.AngleOff = Mathf.DeltaAngle(angle, h.Angle); }
            float keep = Mathf.Exp(-Settle * dt);
            h.PosOff *= keep; h.AngleOff *= keep;
            h.Pos = at + h.PosOff; h.Angle = angle + h.AngleOff;
            h.Body.transform.localPosition = h.Glow.transform.localPosition = h.Pos;
            h.Body.transform.localRotation = h.Glow.transform.localRotation = Quaternion.Euler(0f, 0f, h.Angle);
        }

        void Paint(WeaponSO w, in WeaponSlot slot, float dt)
        {
            bool myth = slot.tier >= 7;
            Color e = Elements.Color(slot.element);
            Color glow = myth ? Color.Lerp(e, Tiers.Color(7), 0.55f + 0.35f * Mathf.Sin(Time.time * 2.3f)) : e;
            float a = 0.42f + slot.tier * 0.07f + 0.12f * Mathf.Sin(Time.time * 4f) + _flash * 0.5f;
            glow.a = Mathf.Clamp01(a);
            Color white = Color.Lerp(Color.white, glow, Mathf.Clamp01(_flash) * 0.6f);
            foreach (Hand h in Hands) { h.Glow.color = glow; h.Body.color = white; float z = w.scale * (1f + _flash * 0.12f); h.Body.transform.localScale = h.Glow.transform.localScale = new Vector3(z, z, 1f); }
            _myth.enabled = myth && w.myth != null;
            if (!_myth.enabled) return;
            Hand on = w.hand == WeaponHand.Far ? _far : _near;
            _myth.sprite = w.myth.frames[(int)(Time.time * w.myth.fps) % w.myth.frames.Length];
            _myth.color = Tiers.Color(7);
            _myth.transform.localPosition = on.Pos;
            _myth.transform.localRotation = Quaternion.Euler(0f, 0f, on.Angle);
        }

        Hand[] _hands;
        Hand[] Hands => _hands ??= new[] { _near, _far, _flail };

        /// <summary>Đốt côn ngoài: nối xích vào đầu đốt trong, kéo theo như lò xo nên quật trễ một nhịp.</summary>
        void Flail(WeaponSO w, float dt)
        {
            Show(_flail, true);
            float target = _acting ? _near.Angle : -84f;
            float d = Mathf.DeltaAngle(_flail.Angle, target);
            _flailVel += (d * 420f - _flailVel * 24f) * Mathf.Min(dt, 0.02f);
            _flail.Angle += _flailVel * Mathf.Min(dt, 0.02f);
            float r = _near.Angle * Mathf.Deg2Rad;
            _flail.Pos = _near.Pos + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * (_near.Body.sprite != null ? w.flailLink : 1f);
            _flail.Body.transform.localPosition = _flail.Glow.transform.localPosition = _flail.Pos;
            _flail.Body.transform.localRotation = _flail.Glow.transform.localRotation = Quaternion.Euler(0f, 0f, _flail.Angle);
        }

        void BowString(WeaponSO w, int tier, float dt)
        {
            bool bow = w.stringFar != Vector2.zero;
            if (_stringRenderer.enabled != bow) _stringRenderer.enabled = bow;
            if (!bow) { _nock.enabled = false; return; }
            float k = Mathf.Clamp01((tier - 1) / 6f);
            Vector2 tip = Vector2.Lerp(w.stringNear, w.stringFar, k);
            Quaternion q = Quaternion.Euler(0f, 0f, _far.Angle);
            Vector3 o = _far.Pos, a = o + q * new Vector3(tip.x, tip.y), b = o + q * new Vector3(tip.x, -tip.y), mid = (a + b) * 0.5f;
            // tay gần kéo dây trong lúc giương; thả ra thì dây rung về
            bool drawing = _acting && _combat.Drawing;
            if (drawing)
            {
                _clip.Hand(_clipTime, false, out Vector2 h, out _);
                Vector3 local = Quaternion.Inverse(q) * ((Vector3)h - o);
                mid = o + q * new Vector3(Mathf.Min(tip.x, local.x), 0f);
            }
            else if (_shot > 0f) mid += q * new Vector3(Mathf.Sin(_shot * 40f) * 0.16f * _shot, 0f);
            _string.localPosition = o;
            Strand(0, a - o, mid - o); Strand(4, mid - o, b - o);
            _stringMesh.SetVertices(_sv);
            _stringMesh.bounds = new Bounds(Vector3.zero, new Vector3(8f, 8f, 1f));
            _nock.enabled = drawing;
            if (!drawing) return;
            _nock.transform.localPosition = mid + q * new Vector3(0.75f, 0f);
            _nock.transform.localRotation = q;
        }

        void Strand(int i, Vector3 a, Vector3 b)
        {
            Vector3 d = (b - a).normalized * 0.028f, n = new Vector3(-d.y, d.x);
            _sv[i] = a + n; _sv[i + 1] = a - n; _sv[i + 2] = b + n; _sv[i + 3] = b - n;
        }

        void Sample(WeaponSO w, int tier, float time, float born)
        {
            float len = Mathf.Lerp(w.tip.x, w.tip.y, (tier - 1) / 6f) * w.scale;
            bool far = w.hand == WeaponHand.Far || (w.hand == WeaponHand.Both && _combat.ComboIndex == 2 && _combat.Chain > 0);
            Hand h = far ? _far : _near;
            Aim(w, _clip, time, far, true, out Vector2 at, out float angle);
            float r = (angle + h.AngleOff) * Mathf.Deg2Rad;
            var d = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
            at += h.PosOff;
            _head = (_head + 1) % Samples;
            _tip[_head] = transform.TransformPoint(at + d * len);
            _root[_head] = transform.TransformPoint(at + d * (len * w.trailFrom));
            _born[_head] = born;
            _hue[_head] = Elements.Color(_showing.element);
            if (_count < Samples) _count++;
        }

        void Ribbon(WeaponSO w, int tier, float dt)
        {
            float now = Time.time;
            int live = 0;
            Vector3 o = transform.position;
            float strength = 0.8f + tier * 0.03f;
            for (int i = 0; i < _count; i++)
            {
                int s = (_head - i + Samples) % Samples;
                float k = (now - _born[s]) / TrailLife;
                if (k >= 1f) { _count = i; break; }
                k = Mathf.Clamp01(k);
                // vệt thon dần về phía mũi lưỡi
                Vector3 tip = _tip[s] - o, root = Vector3.Lerp(_root[s], _tip[s], k * 0.85f) - o;
                _v[live * 2] = tip; _v[live * 2 + 1] = root;
                Color e = _hue[s];
                Color c = tier >= 7 ? Color.Lerp(e, Tiers.Hue(now * 0.6f + k * 0.5f), 0.6f) : e;
                c = Color.Lerp(Color.white, c, Mathf.Clamp01(0.55f + k * 4f));
                c.a = (1f - k * k) * strength;
                _c[live * 2] = c; c.a *= 0.1f; _c[live * 2 + 1] = c;
                live++;
            }
            bool on = live >= 2;
            if (_ribbon.enabled != on) _ribbon.enabled = on;
            if (!on) return;
            for (int i = live; i < Samples; i++) { _v[i * 2] = _v[live * 2 - 2]; _v[i * 2 + 1] = _v[live * 2 - 2]; _c[i * 2] = _c[i * 2 + 1] = Color.clear; }
            _ribbon.transform.position = o;
            _mesh.SetVertices(_v); _mesh.SetColors(_c);
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(24f, 24f, 4f));
        }
    }
}
