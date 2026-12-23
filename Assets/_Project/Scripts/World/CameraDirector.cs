using SON.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Điều khiển camera theo SON:
    /// P1-11 — giới hạn camera trong phòng hiện tại bằng <see cref="CinemachineConfiner3D"/>
    /// (một BoxCollider dùng chung, đổi phòng thì trượt biên mượt chứ không giật);
    /// P1-12 — vào <see cref="VistaZoneTrigger"/> thì lùi camera về −Z, mở rộng tầm nhìn.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(CinemachineCamera))]
    public class CameraDirector : MonoBehaviour
    {
        [SerializeField] OriMovementController player;
        [Tooltip("Thời gian trượt biên camera khi sang phòng mới.")]
        [SerializeField, Min(0.01f)] float roomTransitionTime = 0.6f;
        [Tooltip("Thời gian lùi/tiến camera khi vào/ra điểm ngắm cảnh.")]
        [SerializeField, Min(0.01f)] float zoomSmoothTime = 0.8f;
        [Tooltip("Tâm SON cao hơn chân bao nhiêu (để chọn phòng/vùng).")]
        [SerializeField] float playerCenterHeight = 1.6f;

        CinemachineCamera _camera;
        CinemachinePositionComposer _composer;
        CinemachineConfiner3D _confiner;
        BoxCollider _volume;
        float _baseDistance, _homeDistance, _homeFov;
        float _zoomVelocity;
        CameraRoom _room;
        Rect _fromRoom, _toRoom;
        float _transition = 1f;

        public CameraRoom CurrentRoom => _room;
        public float BaseDistance => _baseDistance;
        public float CurrentDistance => _composer != null ? _composer.CameraDistance : 0f;

        void Awake()
        {
            _camera = GetComponent<CinemachineCamera>();
            _composer = GetComponent<CinemachinePositionComposer>();
            _confiner = GetComponent<CinemachineConfiner3D>();
            if (player == null) player = FindAnyObjectByType<OriMovementController>();
            _baseDistance = _composer != null ? _composer.CameraDistance : 63f;
            _homeDistance = _baseDistance;
            _homeFov = _camera.Lens.FieldOfView;

            var go = new GameObject("CameraRoomVolume") { layer = 2 }; // Ignore Raycast
            go.transform.SetParent(transform.parent, false);
            _volume = go.AddComponent<BoxCollider>();
            _volume.isTrigger = true;
            if (_confiner != null) _confiner.BoundingVolume = _volume;
        }

        /// <summary>Đổi ống kính cho một khu (góc rộng hơn, đứng gần hơn thì lớp gần xa trượt rõ hơn); khung hình ở Z = 0 do cặp số quyết định.</summary>
        public void SetView(float fieldOfView, float distance)
        {
            if (_camera == null || _composer == null) return;
            float k = _composer.CameraDistance / _baseDistance;
            _baseDistance = distance;
            _composer.CameraDistance = distance * k;
            LensSettings lens = _camera.Lens;
            lens.FieldOfView = fieldOfView;
            _camera.Lens = lens;
            _zoomVelocity = 0f;
        }

        public void ResetView() => SetView(_homeFov, _homeDistance);

        void OnEnable()
        {
            if (player != null) player.Teleported += OnTeleported;
        }

        void OnDisable()
        {
            if (player != null) player.Teleported -= OnTeleported;
        }

        void OnDestroy()
        {
            if (_volume != null) Destroy(_volume.gameObject);
        }

        Vector2 PlayerPoint => (Vector2)player.transform.position + Vector2.up * playerCenterHeight;

        void OnTeleported(Vector3 delta)
        {
            _room = null;
            UpdateRoom(snap: true);
        }

        void LateUpdate()
        {
            if (player == null) return;
            float dt = Time.unscaledDeltaTime;

            // P1-12: điểm ngắm cảnh
            if (_composer != null)
            {
                float target = _baseDistance * (1f + VistaZoneTrigger.ZoomAt(PlayerPoint));
                _composer.CameraDistance = Mathf.SmoothDamp(_composer.CameraDistance, target, ref _zoomVelocity,
                    zoomSmoothTime, Mathf.Infinity, dt);
            }

            // P1-11: phòng
            UpdateRoom(snap: false);
            if (_transition < 1f) _transition = Mathf.Min(1f, _transition + dt / roomTransitionTime);
            ApplyVolume();
        }

        void UpdateRoom(bool snap)
        {
            Vector2 p = PlayerPoint;
            if (_room != null && _room.isActiveAndEnabled && _room.Bounds.Contains(p)) return;

            CameraRoom next = null;
            var rooms = CameraRoom.Active;
            for (int i = 0; i < rooms.Count; i++)
                if (rooms[i].Bounds.Contains(p)) { next = rooms[i]; break; }
            if (next == null || next == _room) return;

            _fromRoom = _room != null && !snap ? CurrentRect() : next.Bounds;
            _toRoom = next.Bounds;
            _transition = snap || _room == null ? 1f : 0f;
            _room = next;
        }

        Rect CurrentRect()
        {
            float t = Mathf.SmoothStep(0f, 1f, _transition);
            return CameraFraming.Lerp(_fromRoom, _toRoom, t);
        }

        void ApplyVolume()
        {
            if (_room == null || _volume == null) return;
            float distance = _composer != null ? _composer.CameraDistance : _baseDistance;
            var lens = _camera.Lens;
            Vector2 half = CameraFraming.HalfExtents(distance, lens.FieldOfView, lens.Aspect > 0f ? lens.Aspect : 16f / 9f);
            Rect allowed = CameraFraming.ConfineRect(CurrentRect(), half);
            // Hộp mỏng quanh độ sâu camera; cộng chút bề dày để ClosestPoint luôn hợp lệ
            _volume.center = new Vector3(allowed.center.x, allowed.center.y, -distance);
            _volume.size = new Vector3(Mathf.Max(0.01f, allowed.width), Mathf.Max(0.01f, allowed.height), 4f);
        }
    }
}
