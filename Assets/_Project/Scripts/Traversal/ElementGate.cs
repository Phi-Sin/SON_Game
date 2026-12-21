using System;
using System.Collections.Generic;
using SON.Core;
using SON.Combat;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>Thứ mở được cổng (ma trận khóa–chìa §3.3).</summary>
    public enum GateKey
    {
        /// <summary>Đánh trúng bằng đúng hệ: Hỏa nung chốt thép, Kim cắt dây leo, Mộc đâm rễ phá đá, Thủy dập dung nham.</summary>
        ElementStrike,
        /// <summary>Đập Đất Địa Chấn phá sàn đá nứt.</summary>
        SeismicSlam,
    }

    /// <summary>
    /// P3-01: cổng nguyên tố chặn đường (chốt thép, rào dây leo, tảng đá, sàn nứt...). Mọi đòn của SON gọi
    /// <see cref="Strike"/> trên vùng đánh; Đập Đất gọi <see cref="Slam"/>. Sai hệ / chưa có kỹ năng thì cổng đứng yên và
    /// hiện "Cần ...". Mở thì tắt va chạm, phát hiệu ứng, thu nhỏ rồi ẩn hình. Hình giữ chỗ do builder dựng.
    /// Không cấp phát bộ nhớ khi chạy (chữ dựng sẵn lúc Awake).
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class ElementGate : MonoBehaviour
    {
        static readonly List<ElementGate> s_all = new List<ElementGate>(32);
        public static IReadOnlyList<ElementGate> All => s_all;

        [SerializeField] GateKey key = GateKey.ElementStrike;
        [Tooltip("Hệ phải đánh trúng (với ElementStrike).")]
        [SerializeField] ElementType element = ElementType.Hoa;
        [Tooltip("Thông báo khi mở, ví dụ \"Nung chảy chốt thép!\".")]
        [SerializeField] string openNotice = "Cổng đã mở!";
        [Tooltip("Để trống: tự ghi \"Cần hệ X\" / \"Cần Đập Đất Địa Chấn\".")]
        [SerializeField] string deniedLabel = "";
        [SerializeField] VfxClipSO openVfx;
        [SerializeField] VfxClipSO deniedVfx;
        [Tooltip("Thời gian thu nhỏ hình trước khi ẩn.")]
        [SerializeField, Min(0.01f)] float openTime = 0.3f;

        Collider[] _colliders;
        Renderer[] _renderers;
        Vector3[] _scales;
        Rect _bounds;
        string _denied;
        float _nextDenyTime;
        float _openTimer;

        public GateKey Key => key;
        public ElementType Element => element;
        public bool IsOpen { get; private set; }
        public Rect Bounds => _bounds;
        public event Action<ElementGate> Opened;

        /// <summary>Gán khi dựng bằng code (builder, test).</summary>
        public void Configure(GateKey gateKey, ElementType gateElement, string notice, VfxClipSO open, VfxClipSO denied)
        {
            key = gateKey;
            element = gateElement;
            openNotice = notice;
            openVfx = open;
            deniedVfx = denied;
            Cache();
        }

        void Awake() => Cache();

        void Cache()
        {
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _scales = new Vector3[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++) _scales[i] = _renderers[i].transform.localScale;
            _denied = !string.IsNullOrEmpty(deniedLabel) ? deniedLabel
                : key == GateKey.SeismicSlam ? "Cần Đập Đất Địa Chấn (Thổ)"
                : "Cần hệ " + Elements.DisplayName(element);
            RecomputeBounds();
        }

        void RecomputeBounds()
        {
            bool any = false;
            Bounds b = default;
            foreach (var c in _colliders)
            {
                if (c == null) continue;
                Bounds cb = c.enabled && c.gameObject.activeInHierarchy ? c.bounds : new Bounds(c.transform.position, Vector3.zero);
                if (cb.size == Vector3.zero) continue;
                if (!any) { b = cb; any = true; }
                else b.Encapsulate(cb);
            }
            if (!any) b = new Bounds(transform.position, Vector3.one);
            _bounds = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        /// <summary>Một đòn hệ <paramref name="e"/> quét vùng <paramref name="area"/>. Trả về số cổng vừa mở.</summary>
        public static int Strike(Rect area, ElementType e)
        {
            int opened = 0;
            for (int i = 0; i < s_all.Count; i++)
            {
                ElementGate g = s_all[i];
                if (!g.IsOpen && g._bounds.Overlaps(area) && g.TryOpen(GateKey.ElementStrike, e)) opened++;
            }
            LavaPool.Strike(area, e); // P3-04: đòn Thủy làm nguội dung nham
            return opened;
        }

        /// <summary>Sóng chấn Đập Đất ở vùng <paramref name="area"/>. Trả về số cổng vừa mở.</summary>
        public static int Slam(Rect area)
        {
            int opened = 0;
            for (int i = 0; i < s_all.Count; i++)
            {
                ElementGate g = s_all[i];
                if (!g.IsOpen && g.key == GateKey.SeismicSlam && g._bounds.Overlaps(area) && g.TryOpen(GateKey.SeismicSlam, ElementType.Tho)) opened++;
            }
            return opened;
        }

        /// <summary>Đạn hệ <paramref name="e"/> trúng va chạm <paramref name="c"/> (nếu là cổng thì thử mở).</summary>
        public static bool StrikeCollider(Collider c, ElementType e)
        {
            if (c == null) return false;
            var g = c.GetComponentInParent<ElementGate>();
            return g != null && !g.IsOpen && g.TryOpen(GateKey.ElementStrike, e);
        }

        /// <summary>Thử mở bằng chìa <paramref name="k"/> hệ <paramref name="e"/>; sai thì hiện "Cần ...".</summary>
        public bool TryOpen(GateKey k, ElementType e)
        {
            if (IsOpen) return false;
            if (k != key || (key == GateKey.ElementStrike && e != element))
            {
                Deny();
                return false;
            }
            Open();
            return true;
        }

        void Deny()
        {
            if (Time.time < _nextDenyTime) return;
            _nextDenyTime = Time.time + 0.8f;
            Vector2 c = _bounds.center;
            CombatFeed.Push(new FeedEntry { Position = c + Vector2.up * 1.5f, Kind = FeedKind.Blocked, Label = _denied, Element = element, Time = Time.time });
            if (deniedVfx != null) VfxPool.Play(deniedVfx, c);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            foreach (var c in _colliders) if (c != null) c.enabled = false;
            _openTimer = openTime;
            Vector2 center = _bounds.center;
            if (openVfx != null) VfxPool.Play(openVfx, center, false, 0f, null, Elements.Color(element), 0);
            CombatFeed.Push(new FeedEntry { Position = center + Vector2.up * 2f, Kind = FeedKind.Notice, Label = openNotice, Element = element, Time = Time.time });
            HitstopService.Light();
            Opened?.Invoke(this);
        }

        void Update()
        {
            if (_openTimer <= 0f) return;
            _openTimer -= Time.deltaTime;
            float k = Mathf.Clamp01(_openTimer / openTime);
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].transform.localScale = _scales[i] * k;
                if (_openTimer <= 0f) _renderers[i].enabled = false;
            }
        }

        /// <summary>Đóng lại như lúc đầu (F5 trong phòng thử, test).</summary>
        public void ResetGate()
        {
            IsOpen = false;
            _openTimer = 0f;
            foreach (var c in _colliders) if (c != null) c.enabled = true;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].transform.localScale = _scales[i];
                _renderers[i].enabled = true;
            }
        }

        public static void ResetAll()
        {
            for (int i = 0; i < s_all.Count; i++) s_all[i].ResetGate();
        }

        void OnDrawGizmos()
        {
            Gizmos.color = IsOpen ? Color.gray : Elements.Color(key == GateKey.SeismicSlam ? ElementType.Tho : element);
            Gizmos.DrawWireCube(new Vector3(_bounds.center.x, _bounds.center.y, 0f), new Vector3(_bounds.width, _bounds.height, 0.2f));
        }
    }
}
