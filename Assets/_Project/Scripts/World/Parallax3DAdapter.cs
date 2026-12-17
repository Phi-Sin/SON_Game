using Unity.Cinemachine;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// P1-13: đặt các tầng backwall / midwall / nearwall theo bảng Z ở spec §8.2 và cho chúng trôi theo camera.
    /// Chạy sau khi Cinemachine cập nhật camera để không rung.
    /// </summary>
    public class Parallax3DAdapter : MonoBehaviour
    {
        public Vector2 ReferenceCameraPosition { get => referenceCameraPosition; set => referenceCameraPosition = value; }

        [SerializeField] ParallaxDepthTableSO depthTable;
        [Tooltip("Để trống thì dùng Camera.main.")]
        [SerializeField] Camera targetCamera;
        [Tooltip("Vị trí camera mà các tầng được dựng theo (thường là chỗ camera lúc bắt đầu màn). Tầng trôi theo độ lệch so với điểm này.")]
        [SerializeField] Vector2 referenceCameraPosition;

        ParallaxLayer[] _layers;

        void OnEnable()
        {
            _layers = GetComponentsInChildren<ParallaxLayer>(true);
            foreach (var layer in _layers)
            {
                Vector3 p = layer.transform.position;
                if (depthTable != null && depthTable.TryGet(layer.group, out var e)) p.z = e.z;
                layer.anchor = p;
                layer.transform.position = p;
            }
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
        }

        void OnDisable() => CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);

        void OnCameraUpdated(CinemachineBrain brain)
        {
            Camera cam = targetCamera != null ? targetCamera : brain.OutputCamera;
            if (cam == null || depthTable == null) return;
            Vector3 c = cam.transform.position;
            Vector2 delta = (Vector2)c - referenceCameraPosition;
            float dt = Time.deltaTime;

            for (int i = 0; i < _layers.Length; i++)
            {
                ParallaxLayer layer = _layers[i];
                if (!depthTable.TryGet(layer.group, out var e)) continue;
                layer.drift += e.driftSpeed * dt;
                if (layer.driftWrap > 0f && layer.drift > layer.driftWrap) layer.drift -= layer.driftWrap;
                Vector3 p = layer.anchor;
                p.x += delta.x * e.cameraFollow + layer.drift;
                p.y += delta.y * e.verticalFollow;
                p.z = e.z;
                layer.transform.position = p;
            }
        }
    }
}
