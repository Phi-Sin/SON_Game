using SON.Player;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Điểm xuất phát của SON trong một scene nội dung. Khi scene được mở cùng PersistentCore,
    /// SON được đưa tới đây lúc bắt đầu chơi.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class PlayerSpawnPoint : MonoBehaviour
    {
        /// <summary>Điểm xuất phát của scene vừa mở (SON hồi sinh ở đây khi chưa chạm Đài Hoa Nhụy nào).</summary>
        public static PlayerSpawnPoint Last { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Last = null;

        void OnDestroy() { if (Last == this) Last = null; }

        void Start()
        {
            Last = this;
            var player = FindAnyObjectByType<OriMovementController>();
            if (player != null) player.Teleport(transform.position);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.83f, 0.42f, 0.9f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 1.75f, new Vector3(2.5f, 3.5f, 0.1f));
        }
    }
}
