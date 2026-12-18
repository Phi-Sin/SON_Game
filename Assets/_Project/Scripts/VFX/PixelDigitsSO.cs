using UnityEngine;

namespace SON.VFX
{
    /// <summary>
    /// Chữ số pixel (font 5×7 của pixelfx, MIT) cho số sát thương: <c>0123456789+-!</c>, pivot góc dưới-trái.
    /// Tạo bằng SON/VFX/Import Pixelfx Sheets.
    /// </summary>
    public class PixelDigitsSO : ScriptableObject
    {
        public const string Chars = "0123456789+-!";
        public Sprite[] glyphs = new Sprite[Chars.Length];
        [Tooltip("Khoảng cách giữa hai chữ (texel).")]
        public int gap;

        public Sprite Digit(int d) => glyphs[d];
        public Sprite Plus => glyphs[10];
        public Sprite Minus => glyphs[11];
        public Sprite Bang => glyphs[12];
    }
}
