using SON.Combat;
using SON.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Traversal
{
    /// <summary>
    /// Đặt bộ kỹ năng bắt đầu cho một scene nội dung (phòng thử khóa–chìa P3-07): vào scene thì SON chỉ còn bộ này.
    /// Bản thử: F5 khóa lại kỹ năng + đóng mọi cổng + trả điểm nhận về chỗ cũ, F6 mở hết. Rời scene thì SON mở hết lại.
    /// </summary>
    public class SceneAbilityLoadout : MonoBehaviour
    {
        [SerializeField] AbilityLoadoutSO loadout;

        public AbilityLoadoutSO Loadout => loadout;

        public void Configure(AbilityLoadoutSO l) => loadout = l;

        void Start() => ResetRoom(false);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || (!Application.isEditor && !Debug.isDebugBuild)) return;
            if (kb.f5Key.wasPressedThisFrame) ResetRoom(true);
            if (kb.f6Key.wasPressedThisFrame && PlayerAbilities.Current != null)
            {
                PlayerAbilities.Current.UnlockAll();
                Notice("Mở hết kỹ năng (F6) · F5 khóa lại");
            }
        }

        /// <summary>Về bộ kỹ năng bắt đầu, đóng cổng, trả điểm nhận.</summary>
        public void ResetRoom(bool notify)
        {
            ElementGate.ResetAll();
            AbilityPickup.ResetAll();
            LavaPool.ResetAll();
            PlayerAbilities p = PlayerAbilities.Current;
            if (p == null) return;
            p.ResetTo(loadout);
            var t = p.GetComponent<TraversalAbilities>();
            if (t != null) t.ClearPillar();
            if (notify) Notice("Khóa lại kỹ năng, đóng cổng (F5) · F6 mở hết");
        }

        void Notice(string s)
        {
            PlayerAbilities p = PlayerAbilities.Current;
            Vector3 at = p != null ? p.transform.position + Vector3.up * 4f : transform.position;
            CombatFeed.Push(new FeedEntry { Position = at, Kind = FeedKind.Notice, Label = s, Time = Time.time });
        }

        void OnDestroy()
        {
            if (PlayerAbilities.Current != null) PlayerAbilities.Current.UnlockAll();
        }
    }
}
