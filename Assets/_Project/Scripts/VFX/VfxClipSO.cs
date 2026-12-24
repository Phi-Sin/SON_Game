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
        [Tooltip("Mỗi khung 6 số: tay gần x, y, góc vũ khí; tay xa x, y, góc (u và độ, gốc ở chân). Trống = clip không có tay cầm.")]
        public float[] hands;

        public bool HasHands => hands != null && frames != null && hands.Length == frames.Length * 6 && hands.Length > 0;

        /// <summary>Chỗ tay cầm ở thời điểm <paramref name="time"/> (giây), nội suy giữa hai khung nên vũ khí đi mượt hơn hình thân.</summary>
        public void Hand(float time, bool far, out Vector2 at, out float angle)
        {
            int n = frames.Length, o = far ? 3 : 0;
            float f = time * fps;
            if (loop) f = Mathf.Repeat(f, n); else f = Mathf.Clamp(f, 0f, n - 1);
            int a = Mathf.Min((int)f, n - 1), b = loop ? (a + 1) % n : Mathf.Min(a + 1, n - 1);
            float k = f - a;
            int i = a * 6 + o, j = b * 6 + o;
            at = new Vector2(Mathf.Lerp(hands[i], hands[j], k), Mathf.Lerp(hands[i + 1], hands[j + 1], k));
            // không đi đường tắt: góc trong clip được phép vượt 360 để xoay trọn vòng
            angle = loop ? Mathf.LerpAngle(hands[i + 2], hands[j + 2], k) : Mathf.Lerp(hands[i + 2], hands[j + 2], k);
        }

        public float Duration => frames == null || frames.Length == 0 ? 0f : frames.Length / fps;
    }
}
