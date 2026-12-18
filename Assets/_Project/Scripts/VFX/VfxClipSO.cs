using UnityEngine;

namespace SON.VFX
{
    /// <summary>
    /// Một hiệu ứng dạng khung hình (sprite sheet xuất từ pixelfx, MIT): các khung, tốc độ, lặp hay một lần.
    /// Pivot của từng sprite là gốc của hiệu ứng (chân nhân vật, điểm va chạm, nòng...). Tạo bằng
    /// SON/VFX/Import Pixelfx Sheets; không sửa tay.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/VFX/Clip")]
    public class VfxClipSO : ScriptableObject
    {
        public Sprite[] frames;
        [Min(1f)] public float fps = 30f;
        public bool loop;
        [Tooltip("Hiệu ứng gốc trong pixelfx, vd. melee/sword-slash.")]
        public string source;

        public float Duration => frames == null || frames.Length == 0 ? 0f : frames.Length / fps;
    }
}
