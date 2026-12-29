using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>Icon một nút bấm: phím vuông cho bàn phím, nút tròn cho bốn nút mặt của tay cầm. Tự đổi theo thiết bị đang dùng.</summary>
    [NoAutoStaticsCleanup] // hai hình vẽ một lần, dùng chung
    public class KeyBadge : MonoBehaviour
    {
        static Sprite s_cap, s_disc;
        Image _back;
        Text _text;
        GameAct _act;
        float _size;
        public float Width { get; private set; }

        public static KeyBadge Add(RectTransform parent, GameAct act, Text label, float size)
        {
            var b = parent.gameObject.AddComponent<KeyBadge>();
            b._act = act; b._size = size; b._text = label;
            b._back = new GameObject("Cap", typeof(RectTransform)).AddComponent<Image>();
            b._back.transform.SetParent(parent, false);
            b._back.transform.SetAsFirstSibling();
            b._back.raycastTarget = false;
            KeyMap.Changed += b.Refresh;
            b.Refresh();
            return b;
        }

        public void Slide(Vector2 at) { _text.rectTransform.anchoredPosition = at; _back.rectTransform.anchoredPosition = at; }

        /// <summary>Đặt icon ngay dưới chữ, trên mọi hình khác của ô.</summary>
        public KeyBadge Front() { _back.transform.SetSiblingIndex(_text.transform.GetSiblingIndex() - 1); _text.transform.SetAsLastSibling(); return this; }

        /// <summary>Chữ nằm chung cha với nhiều thứ khác: đưa icon về cùng cha, ngay dưới chữ.</summary>
        public void Join(Text t) { transform.SetParent(t.transform.parent, false); _back.transform.SetParent(t.transform.parent, false); _back.transform.SetSiblingIndex(t.transform.GetSiblingIndex()); Refresh(); }

        void OnDestroy() => KeyMap.Changed -= Refresh;

        public void Refresh()
        {
            string name = KeyMap.Name(_act, out Color c);
            bool face = KeyMap.Pad && name.Length == 1;
            _text.text = name;
            _text.color = c;
            Width = face ? _size : Mathf.Max(_size, _text.preferredWidth + _size * 0.5f);
            if (s_cap == null) { s_cap = Draw(10f, 3f); s_disc = Draw(24f, 0f); }
            _back.sprite = face ? s_disc : s_cap;
            _back.type = face ? Image.Type.Simple : Image.Type.Sliced;
            _back.pixelsPerUnitMultiplier = 48f / _size;
            var r = _back.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = _text.rectTransform.anchoredPosition;
            r.anchorMin = _text.rectTransform.anchorMin; r.anchorMax = _text.rectTransform.anchorMax; r.pivot = _text.rectTransform.pivot;
            r.sizeDelta = new Vector2(Width, _size);
        }

        /// <summary>Mặt phím 48 px: thân tối, viền sáng, cạnh dưới dày hơn cho có bề nổi.</summary>
        static Sprite Draw(float radius, float lip)
        {
            const int n = 48;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float Box(float cy, float hy)
                    {
                        float qx = Mathf.Abs(x + 0.5f - n * 0.5f) - (n * 0.5f - 1f) + radius, qy = Mathf.Abs(y + 0.5f - cy) - hy + radius;
                        return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    }
                    float outer = Box(n * 0.5f, n * 0.5f - 1f), inner = Box(n * 0.5f + lip * 0.5f, n * 0.5f - 1f - lip * 0.5f) + 2.6f;
                    float a = Mathf.Clamp01(0.5f - outer), face = Mathf.Clamp01(0.5f - inner);
                    Color c = Color.Lerp(new Color(0.78f, 0.7f, 0.58f), Color.Lerp(new Color(0.1f, 0.08f, 0.15f), new Color(0.2f, 0.17f, 0.27f), y / (float)n), face);
                    c.a = a * 0.95f;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(15f, 15f, 15f, 15f));
        }
    }
}
