using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Nền xa 4 lớp cuộn vô tận: mỗi lớp là một tấm che kín khung hình đi theo camera, chỉ trượt ảnh bên trong.
    /// Mọi lớp cao 42 u. Ngoài trời: lặp ngang, dọc chỉ nhích nhẹ quanh đường chân trời. Nội thất: lặp cả hai chiều.
    /// Có <see cref="zones"/> thì chỉ hiện (mờ dần) khi SON ở trong các phòng đó, đè lên nền ngoài trời.
    /// </summary>
    [DefaultExecutionOrder(600)] // sau CinemachineBrain
    public class AreaBackdrop : MonoBehaviour
    {
        [SerializeField] Renderer[] layers;
        [Tooltip("Tốc độ trượt của từng lớp so với camera.")]
        [SerializeField] float[] factors = { 0.02f, 0.1f, 0.22f, 0.4f };
        [Tooltip("Độ cao camera mà đường chân trời nằm đúng chỗ.")]
        [SerializeField] float horizonY = 16f;
        [SerializeField] float depth = 40f;
        [Tooltip("Tốc độ mây trôi của lớp trời (u/s).")]
        [SerializeField] float drift = 0.25f;
        [SerializeField] bool endless;
        [SerializeField] Rect[] zones = System.Array.Empty<Rect>();

        const float Height = 42f, Slack = 4.05f;
        static readonly int StId = Shader.PropertyToID("_BaseMap_ST"), TintId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _block;
        Camera _cam;
        float _shown = -1f;

        public void Configure(Renderer[] l, float horizon, bool tiled, Rect[] rooms) { layers = l; horizonY = horizon; endless = tiled; zones = rooms; }

        void OnEnable() => _shown = -1f;

        bool Inside(Vector2 p)
        {
            if (zones.Length == 0) return true;
            foreach (Rect r in zones) if (r.Contains(p)) return true;
            return false;
        }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || layers == null) return;
            _block ??= new MaterialPropertyBlock();
            Vector3 c = _cam.transform.position;
            float goal = Inside(c) ? 1f : 0f;
            _shown = _shown < 0f ? goal : Mathf.MoveTowards(_shown, goal, Time.unscaledDeltaTime * 1.4f);
            float dist = depth - c.z;
            float h = 2f * dist * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad), w = h * _cam.aspect;
            // cỡ khung ở mặt chơi z = 0; lùi máy ngắm cảnh thì nền xa gần như không thu nhỏ
            float viewH = h * (-c.z / dist);
            viewH = 33.8f * Mathf.Pow(viewH / 33.8f, 0.3f);
            float viewW = viewH * _cam.aspect;
            AreaStage s = AreaStage.Current;
            Color tint = s == null || s.Barren == null ? Color.white : Color.Lerp(s.Barren.backdrop, s.Alive.backdrop, s.Restoring);
            tint.a = Mathf.SmoothStep(0f, 1f, _shown);
            for (int i = 0; i < layers.Length; i++)
            {
                Renderer r = layers[i];
                if (r == null) continue;
                r.enabled = _shown > 0f;
                if (!r.enabled) continue;
                Transform t = r.transform;
                t.position = new Vector3(c.x, c.y, depth);
                t.localScale = new Vector3(w * 1.02f, h * 1.02f, 1f);
                Texture tex = r.sharedMaterial.mainTexture;
                float width = Height * tex.width / tex.height, f = factors[Mathf.Min(i, factors.Length - 1)];
                float tx = viewW * 1.02f / width, ty = viewH * 1.02f / Height;
                float ox = (c.x * f + (i == 0 && !endless ? Time.time * drift : 0f)) / width - tx * 0.5f;
                float up = (c.y - horizonY) * f;
                if (!endless) up = Slack * (float)System.Math.Tanh(up * 1.2f / Slack);
                float oy = 0.5f - ty * 0.5f + up / Height;
                _block.SetVector(StId, new Vector4(tx, ty, Mathf.Repeat(ox, 1f), endless ? Mathf.Repeat(oy, 1f) : oy));
                _block.SetColor(TintId, tint);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
