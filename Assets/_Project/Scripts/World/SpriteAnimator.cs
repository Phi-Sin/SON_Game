using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Chạy ảnh dải khung ngang (frames nằm cạnh nhau) trên một quad bằng cách đổi <c>_BaseMap_ST</c> qua
    /// MaterialPropertyBlock (spec §9.4: tự gắn theo <c>frames</c>, <c>fps</c>). Không cấp phát bộ nhớ khi chạy.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class SpriteAnimator : MonoBehaviour
    {
        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        [Min(1)] public int frames = 1;
        [Min(0f)] public float fps = 6f;
        [Tooltip("Lệch pha (giây) để nhiều bản sao không chạy cùng nhịp.")]
        public float timeOffset;
        [Tooltip("Dùng thời gian thực (không chậm theo hitstop / slow motion). Hợp với cảnh nền.")]
        public bool unscaledTime = true;

        Renderer _renderer;
        MaterialPropertyBlock _block;
        int _frame = -1;

        public int CurrentFrame => _frame;

        void OnEnable()
        {
            _renderer = GetComponent<Renderer>();
            _block ??= new MaterialPropertyBlock();
            _frame = -1;
            Show(FrameAt(Now));
        }

        void Update() => Show(FrameAt(Now));

        float Now => (unscaledTime ? Time.unscaledTime : Time.time) + timeOffset;

        public int FrameAt(float t) => frames <= 1 || fps <= 0f ? 0 : (int)Mathf.Repeat(Mathf.Floor(t * fps), frames);

        public void Show(int frame)
        {
            if (frame == _frame) return;
            _frame = frame;
            float w = 1f / Mathf.Max(1, frames);
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(BaseMapSt, new Vector4(w, 1f, w * frame, 0f));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
