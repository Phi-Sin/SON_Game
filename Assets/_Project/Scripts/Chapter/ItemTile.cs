using System.Collections.Generic;
using SON.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>Một ô vật phẩm trong giao diện: nền tối, hình, khung màu bậc, số lượng ở góc. Dùng chung cho HUD và màn chế tạo.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class ItemTile
    {
        public readonly RectTransform Root;
        public readonly Image Back, Icon;
        public readonly TierFrame Frame;
        public readonly Text Badge;
        static readonly Dictionary<(string, int), Sprite> s_weaponIcons = new Dictionary<(string, int), Sprite>(32);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_weaponIcons.Clear();

        public ItemTile(Transform parent, string name, Sprite white, Font font)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            Root = (RectTransform)g.transform;
            Back = g.AddComponent<Image>();
            Back.sprite = white; Back.color = new Color(0.07f, 0.055f, 0.11f, 0.94f); Back.raycastTarget = false;
            var i = new GameObject("Icon", typeof(RectTransform));
            i.transform.SetParent(Root, false);
            Icon = i.AddComponent<Image>();
            Icon.raycastTarget = false;
            var f = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer));
            f.transform.SetParent(Root, false);
            Frame = f.AddComponent<TierFrame>();
            Frame.raycastTarget = false;
            var fr = Frame.rectTransform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
            var b = new GameObject("Badge", typeof(RectTransform));
            b.transform.SetParent(Root, false);
            Badge = b.AddComponent<LiveText>();
            Badge.font = font; Badge.fontSize = 22; Badge.fontStyle = FontStyle.Bold; Badge.alignment = TextAnchor.LowerRight; Badge.raycastTarget = false;
            Badge.horizontalOverflow = HorizontalWrapMode.Overflow; Badge.verticalOverflow = VerticalWrapMode.Overflow;
            var br = Badge.rectTransform;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = new Vector2(6f, 5f); br.offsetMax = new Vector2(-9f, -5f);
            var o = b.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.95f); o.effectDistance = new Vector2(2f, 2f);
        }

        public void Place(Vector2 anchor, Vector2 pos, float size)
        {
            Root.anchorMin = Root.anchorMax = anchor;
            Root.pivot = new Vector2(0.5f, 0.5f);
            Root.anchoredPosition = pos;
            Root.sizeDelta = new Vector2(size, size);
        }

        /// <summary>Hình thường (24 ô pixel), chiếm phần <paramref name="fill"/> của ô.</summary>
        public void Show(Sprite s, float fill = 0.84f)
        {
            if (Icon.sprite != s) Icon.sprite = s;
            Icon.enabled = s != null;
            RectTransform r = Icon.rectTransform;
            r.sizeDelta = Root.sizeDelta * fill;
            r.localRotation = Quaternion.identity;
        }

        /// <summary>Hình vũ khí: cắt sát, món dài nằm chéo để lấp đầy ô.</summary>
        public void Show(WeaponSO w, int tier)
        {
            Sprite s = WeaponIcon(w, tier);
            if (Icon.sprite != s) Icon.sprite = s;
            Icon.enabled = s != null;
            if (s == null) return;
            float size = Root.sizeDelta.x, a = s.rect.width / s.rect.height;
            bool slim = a > 1.5f || a < 0.67f;
            float longest = size * (slim ? 1.08f : 0.8f);
            Icon.rectTransform.sizeDelta = a >= 1f ? new Vector2(longest, longest / a) : new Vector2(longest * a, longest);
            Icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, !slim ? 0f : a > 1f ? 45f : -45f);
        }

        static Sprite WeaponIcon(WeaponSO w, int tier)
        {
            if (w == null || w.body == null || w.iconRects == null || w.iconRects.Length == 0) return null;
            int i = Mathf.Clamp(tier, 1, w.iconRects.Length) - 1;
            if (s_weaponIcons.TryGetValue((w.id, i), out Sprite s) && s != null) return s;
            RectInt r = w.iconRects[i];
            s = Sprite.Create(w.body.frames[i].texture, new Rect(r.x, r.y, r.width, r.height), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            s_weaponIcons[(w.id, i)] = s;
            return s;
        }
    }
}
