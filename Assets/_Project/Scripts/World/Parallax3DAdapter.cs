using Unity.Cinemachine;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// P1-13: đặt các tầng backwall / midwall / nearwall theo bảng Z ở spec §8.2 và cho chúng trôi theo camera.
    /// Vị trí của chính object này là chỗ camera đứng khi tranh khớp khung (điểm tham chiếu).
    /// Chạy sau khi Cinemachine cập nhật camera để không rung. Không cấp phát bộ nhớ khi chạy.
    /// </summary>
    public class Parallax3DAdapter : MonoBehaviour
    {
        [SerializeField] ParallaxDepthTableSO depthTable;
        [Tooltip("Để trống thì dùng camera của CinemachineBrain.")]
        [SerializeField] Camera targetCamera;

        ParallaxLayer[] _layers;
        Vector2[] _follow;
        Vector2 _reference;

        public ParallaxDepthTableSO DepthTable { get => depthTable; set => depthTable = value; }

        void OnEnable()
        {
            _layers = GetComponentsInChildren<ParallaxLayer>(true);
            _follow = new Vector2[_layers.Length];
            _reference = transform.position;
            for (int i = 0; i < _layers.Length; i++)
            {
                ParallaxLayer layer = _layers[i];
                Vector3 p = layer.transform.position;
                if (depthTable != null && depthTable.TryGet(layer.group, out var e))
                {
                    p.z = e.z;
                    _follow[i] = depthTable.CameraFollow(e);
                }
                layer.anchor = p;
                layer.drift = 0f;
                layer.transform.position = p;
            }
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
        }

        void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
            if (_layers == null) return;
            foreach (var layer in _layers)
                if (layer != null) layer.transform.position = layer.anchor;
        }

        void OnCameraUpdated(CinemachineBrain brain)
        {
            Camera cam = targetCamera != null ? targetCamera : brain.OutputCamera;
            if (cam == null) return;
            Apply(cam.transform.position, Time.deltaTime);
        }

        /// <summary>Đặt các tầng theo vị trí camera (tách riêng để test).</summary>
        public void Apply(Vector3 cameraPosition, float dt)
        {
            Vector2 delta = (Vector2)cameraPosition - _reference;
            for (int i = 0; i < _layers.Length; i++)
            {
                ParallaxLayer layer = _layers[i];
                if (layer.driftSpeed != 0f)
                {
                    layer.drift += layer.driftSpeed * dt;
                    if (layer.driftWrap > 0f)
                    {
                        if (layer.drift > layer.driftWrap) layer.drift -= layer.driftWrap;
                        else if (layer.drift < -layer.driftWrap) layer.drift += layer.driftWrap;
                    }
                }
                Vector3 p = layer.anchor;
                p.x += delta.x * _follow[i].x + layer.drift;
                p.y += delta.y * _follow[i].y;
                layer.transform.position = p;
            }
        }
    }
}
