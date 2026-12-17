using SON.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Camera theo SON: khi SON dịch chuyển tức thời (hồi sinh, cửa dịch chuyển),
    /// báo Cinemachine để camera nhảy theo ngay thay vì lướt qua cả bản đồ.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class FollowCameraWarp : MonoBehaviour
    {
        [SerializeField] OriMovementController player;

        CinemachineCamera _camera;

        void Awake()
        {
            _camera = GetComponent<CinemachineCamera>();
            if (player == null) player = FindAnyObjectByType<OriMovementController>();
        }

        void OnEnable()
        {
            if (player != null) player.Teleported += OnTeleported;
        }

        void OnDisable()
        {
            if (player != null) player.Teleported -= OnTeleported;
        }

        void OnTeleported(Vector3 delta)
        {
            if (_camera.Follow != null) _camera.OnTargetObjectWarped(_camera.Follow, delta);
        }
    }
}
