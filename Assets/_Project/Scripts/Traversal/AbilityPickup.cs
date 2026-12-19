using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Điểm nhận kỹ năng trong phòng thử (P3-01; bản thật là phần thưởng Boss / đền ở GĐ sau): SON chạm vào thì nhận
    /// kỹ năng + nguyên tố theo ma trận §3.3. Hình giữ chỗ: khối phát sáng màu hệ, nhấp nhô.
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class AbilityPickup : MonoBehaviour
    {
        static readonly List<AbilityPickup> s_all = new List<AbilityPickup>(8);

        [SerializeField] Ability abilities;
        [SerializeField] ElementType element = ElementType.None;
        [Tooltip("Hiện khi nhận, ví dụ \"Bám Tường Từ Tính + Nguyên Tố Kim\".")]
        [SerializeField] string displayName = "";
        [SerializeField, Min(0.2f)] float radius = 1.6f;
        [SerializeField] VfxClipSO pickupVfx;
        [SerializeField] Transform visual;

        string _label;
        Vector3 _visualHome;

        public bool Taken { get; private set; }
        public Ability Abilities => abilities;
        public ElementType Element => element;

        public void Configure(Ability a, ElementType e, string name, VfxClipSO vfx, Transform v)
        {
            abilities = a;
            element = e;
            displayName = name;
            pickupVfx = vfx;
            visual = v;
            Cache();
        }

        void Awake() => Cache();

        void Cache()
        {
            _label = "Nhận: " + displayName;
            if (visual != null) _visualHome = visual.localPosition;
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        void Update()
        {
            if (Taken) return;
            if (visual != null)
            {
                visual.localPosition = _visualHome + Vector3.up * (Mathf.Sin(Time.time * 2.4f) * 0.2f);
                visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
            }
            PlayerAbilities p = PlayerAbilities.Current;
            if (p == null) return;
            Vector2 c = (Vector2)p.transform.position + Vector2.up * 1.6f;
            if (((Vector2)transform.position - c).sqrMagnitude <= radius * radius) Take(p);
        }

        public void Take(PlayerAbilities p)
        {
            if (Taken) return;
            Taken = true;
            p.Grant(abilities, element);
            if (visual != null) visual.gameObject.SetActive(false);
            Color tint = element != ElementType.None ? Elements.Color(element) : Color.white;
            if (pickupVfx != null) VfxPool.Play(pickupVfx, transform.position, false, 0f, null, tint, 0);
            CombatFeed.Push(new FeedEntry { Position = transform.position + Vector3.up * 2.5f, Kind = FeedKind.Notice, Label = _label, Element = element, Time = Time.time });
            HitstopService.Light();
        }

        public void ResetPickup()
        {
            Taken = false;
            if (visual != null)
            {
                visual.gameObject.SetActive(true);
                visual.localPosition = _visualHome;
            }
        }

        public static void ResetAll()
        {
            for (int i = 0; i < s_all.Count; i++) s_all[i].ResetPickup();
        }
    }
}
