using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Nền xa 4 lớp cuộn vô tận: mỗi lớp là một tấm che kín khung hình đi theo camera, chỉ trượt ảnh bên trong (lặp ngang,
    /// kéo dài mép dọc). 1 pixel ảnh luôn = 1/16 u nên không bao giờ hở mép hay lộ chỗ hết ảnh.
    /// </summary>
    [DefaultExecutionOrder(600)] // sau CinemachineBrain
    public class AreaBackdrop : MonoBehaviour
    {
        [SerializeField] Renderer[] layers;
        [Tooltip("Tốc độ trượt của từng lớp so với camera.")]
        [SerializeField] float[] factors = { 0.02f, 0.12f, 0.26f, 0.44f };
        [Tooltip("Độ cao camera mà đường chân trời nằm đúng chỗ.")]
        [SerializeField] float horizonY = 16f;
        [SerializeField] float depth = 40f;
        [Tooltip("Tốc độ mây trôi của lớp trời (u/s).")]
        [SerializeField] float drift = 0.25f;

        static readonly int StId = Shader.PropertyToID("_BaseMap_ST");
        const float Ppu = 16f, TexW = 1024f, TexH = 540f;
        MaterialPropertyBlock _block;
        Camera _cam;

        public void Configure(Renderer[] l, float horizon) { layers = l; horizonY = horizon; }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || layers == null) return;
            _block ??= new MaterialPropertyBlock();
            Vector3 c = _cam.transform.position;
            float dist = depth - c.z;
            float h = 2f * dist * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad), w = h * _cam.aspect;
            // cỡ khung ở mặt chơi z = 0: pixel nền to bằng pixel vật ở mặt chơi
            float k = -c.z / dist, viewW = w * k, viewH = h * k;
            for (int i = 0; i < layers.Length; i++)
            {
                Renderer r = layers[i];
                if (r == null) continue;
                Transform t = r.transform;
                t.position = new Vector3(c.x, c.y, depth);
                t.localScale = new Vector3(w * 1.02f, h * 1.02f, 1f);
                float f = factors[Mathf.Min(i, factors.Length - 1)];
                float tx = viewW * 1.02f * Ppu / TexW, ty = viewH * 1.02f * Ppu / TexH;
                float ox = (c.x * f + (i == 0 ? Time.time * drift : 0f)) * Ppu / TexW;
                float up = Mathf.Clamp((c.y - horizonY) * f * 1.2f, -7f, 9f);
                float oy = 0.5f - ty * 0.5f + up * Ppu / TexH;
                ox = Mathf.Floor(ox * TexW * 2f) / (TexW * 2f);
                oy = Mathf.Floor(oy * TexH * 2f) / (TexH * 2f);
                _block.SetVector(StId, new Vector4(tx, ty, Mathf.Repeat(ox, 1f), oy));
                r.SetPropertyBlock(_block);
            }
        }
    }
}
