using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>Góc dưới trái: hai vũ khí (món đang cầm ở trước, đổi thì hai ô trượt qua nhau), bốn kỹ năng, bốn phím đồ nghề.</summary>
    public partial class ChapterUI
    {
        class SkillDial
        {
            public RectTransform Root;
            public Image Ring, Icon, Cover;
            public Text Key;
            public WeaponSkillKind Shown = (WeaponSkillKind)(-1);
            public float Pulse, Last;
        }

        RectTransform _arms;
        readonly ItemTile[] _held = new ItemTile[2];
        readonly Image[] _pips = new Image[2];
        readonly SkillDial[] _dials = new SkillDial[4];
        readonly ItemTile[] _tools = new ItemTile[4];
        readonly Image[] _toolLeft = new Image[4];
        readonly WeaponSO[] _heldShown = new WeaponSO[2];
        readonly int[] _heldTier = new int[2], _toolShown = { -2, -2, -2, -2 }, _toolCount = { -1, -1, -1, -1 };
        Text _swapKey;
        float _swapSlide;
        Sprite _disc;

        static readonly string[] SkillIcons = { "dash", "spin", "guard", "line", "leap", "flurry", "blink", "shot", "rain" };
        static Sprite SkillIcon(WeaponSkillKind k) => SpriteBankSO.Frame("gear_skill_" + SkillIcons[(int)k]);

        void BuildArms()
        {
            _disc = Disc(64);
            _arms = new GameObject("Arms", typeof(RectTransform)).GetComponent<RectTransform>();
            _arms.SetParent(_hud, false);
            _arms.anchorMin = _arms.anchorMax = _arms.pivot = Vector2.zero;
            _arms.anchoredPosition = Vector2.zero;
            for (int i = 1; i >= 0; i--)
            {
                _held[i] = new ItemTile(_arms, "Held" + i, _white, _sans);
                _pips[i] = Img(_held[i].Root, "Element", null, Color.white);
                Place(_pips[i], new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -6f), new Vector2(30f, 40f));
            }
            for (int i = 0; i < 4; i++)
            {
                var d = _dials[i] = new SkillDial();
                d.Ring = Img(_arms, "Skill" + i, _disc, Color.white);
                d.Root = d.Ring.rectTransform;
                Image back = Img(d.Root, "Back", _disc, new Color(0.07f, 0.055f, 0.11f, 1f));
                Stretch(back.rectTransform); back.rectTransform.offsetMin = new Vector2(4f, 4f); back.rectTransform.offsetMax = new Vector2(-4f, -4f);
                d.Icon = Img(d.Root, "Icon", null, Color.white);
                Stretch(d.Icon.rectTransform); d.Icon.rectTransform.offsetMin = new Vector2(8f, 8f); d.Icon.rectTransform.offsetMax = new Vector2(-8f, -8f);
                d.Cover = Img(d.Root, "Cooldown", _disc, new Color(0.02f, 0.01f, 0.05f, 0.78f));
                Stretch(d.Cover.rectTransform);
                d.Cover.type = Image.Type.Filled; d.Cover.fillMethod = Image.FillMethod.Radial360; d.Cover.fillOrigin = (int)Image.Origin360.Top; d.Cover.fillClockwise = false;
                if (i < 2)
                {
                    d.Key = Txt(d.Root, "Key", _sans, 21, TextAnchor.MiddleCenter, Gold);
                    Place(d.Key, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(40f, 26f));
                    d.Key.fontStyle = FontStyle.Bold; d.Key.horizontalOverflow = HorizontalWrapMode.Overflow;
                    KeyBadge.Add(d.Root, i == 0 ? GameAct.Skill : GameAct.Ultimate, d.Key, 28f).Front();
                }
            }
            _swapKey = Txt(_arms, "SwapKey", _sans, 21, TextAnchor.MiddleCenter, Gold);
            Place(_swapKey, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(178f, 42f), new Vector2(40f, 26f));
            _swapKey.fontStyle = FontStyle.Bold; _swapKey.horizontalOverflow = HorizontalWrapMode.Overflow;
            KeyBadge.Add(new GameObject("SwapBadge", typeof(RectTransform)).GetComponent<RectTransform>(), GameAct.Swap, _swapKey, 28f).Join(_swapKey);
            for (int i = 0; i < 4; i++)
            {
                _tools[i] = new ItemTile(_arms, "Tool" + i, _white, _sans);
                _tools[i].Place(Vector2.zero, new Vector2(76f + i * 66f, 222f), 56f);
                _tools[i].Badge.fontSize = 20;
                _toolLeft[i] = Img(_tools[i].Root, "Buff", _white, Gold);
                _toolLeft[i].rectTransform.anchorMin = Vector2.zero; _toolLeft[i].rectTransform.anchorMax = new Vector2(1f, 0f);
                _toolLeft[i].rectTransform.offsetMin = new Vector2(0f, -8f); _toolLeft[i].rectTransform.offsetMax = new Vector2(0f, -3f);
                Text key = Txt(_tools[i].Root, "Key", _sans, 18, TextAnchor.UpperLeft, Gold);
                Stretch(key.rectTransform); key.rectTransform.offsetMin = new Vector2(7f, 0f); key.rectTransform.offsetMax = new Vector2(0f, -4f);
                key.text = (i + 1).ToString(); key.fontStyle = FontStyle.Bold; Rim(key);
            }
        }

        static Sprite Disc(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(c - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) + 0.5f)));
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        void Arms(float dt)
        {
            PlayerControlElement(); // nạp _combat
            bool on = _combat != null && _combat.Armed;
            if (_arms.gameObject.activeSelf != on) _arms.gameObject.SetActive(on);
            if (!on) return;
            int held = _combat.HeldIndex;
            _swapSlide = Mathf.MoveTowards(_swapSlide, held, dt * 5.5f);
            for (int i = 0; i < 2; i++)
            {
                WeaponSlot s = _combat.Slot(i);
                // k = 1: món đang cầm. Hai ô đi hai vòng cung ngược nhau khi đổi
                float k = Mathf.SmoothStep(0f, 1f, i == 0 ? 1f - _swapSlide : _swapSlide), bow = Mathf.Sin(k * Mathf.PI) * (i == held ? 34f : -34f);
                float size = Mathf.Lerp(70f, 118f, k);
                _held[i].Place(Vector2.zero, Vector2.Lerp(new Vector2(178f, 92f), new Vector2(92f, 104f), k) + new Vector2(0f, bow), size);
                _held[i].Frame.Set(s.tier, Mathf.Lerp(4f, 6f, k));
                _held[i].Icon.color = Color.Lerp(new Color(0.6f, 0.58f, 0.66f), Color.white, k);
                _held[i].Show(s.weapon, s.tier);
                Sprite pip = _petalOn[Mathf.Max(0, System.Array.IndexOf(Order, s.element))];
                if (_pips[i].sprite != pip) _pips[i].sprite = pip;
            }
            if (_swapSlide == held && _held[held].Root.GetSiblingIndex() < _held[1 - held].Root.GetSiblingIndex()) _held[held].Root.SetSiblingIndex(_held[1 - held].Root.GetSiblingIndex());

            PlayerVitals v = PlayerHealth.Current.Vitals;
            for (int i = 0; i < 4; i++)
            {
                SkillDial d = _dials[i];
                int slot = i < 2 ? held : 1 - held;
                bool burst = (i & 1) == 1, main = i < 2;
                WeaponSO w = _combat.Slot(slot).weapon;
                bool show = w != null;
                if (d.Root.gameObject.activeSelf != show) d.Root.gameObject.SetActive(show);
                if (!show) continue;
                ref WeaponSkill k = ref (burst ? ref w.burst : ref w.skill);
                if (d.Shown != k.kind) { d.Shown = k.kind; d.Icon.sprite = SkillIcon(k.kind); }
                float left = _combat.CooldownOf(slot, burst);
                bool pay = burst ? v.Bloom >= k.cost : v.Spirit >= k.cost, ready = left <= 0f && pay;
                if (ready && d.Last > 0f) d.Pulse = 1f;
                d.Last = ready ? 0f : 1f;
                if (d.Pulse > 0f) d.Pulse = Mathf.Max(0f, d.Pulse - dt * 2.5f);
                d.Cover.fillAmount = k.cooldown > 0f ? Mathf.Clamp01(left / k.cooldown) : 0f;
                Color e = Elements.Color(_combat.Slot(slot).element);
                d.Ring.color = ready ? Color.Lerp(burst ? Gold : new Color(0.45f, 0.82f, 0.95f), Color.white, d.Pulse) : new Color(0.34f, 0.31f, 0.4f);
                d.Icon.color = ready ? Color.Lerp(e, Color.white, 0.25f + d.Pulse * 0.6f) : new Color(0.48f, 0.45f, 0.54f);
                float size = (main ? 66f : 42f) * (1f + d.Pulse * 0.18f);
                Place(d.Ring, Vector2.zero, new Vector2(0.5f, 0.5f), main ? new Vector2(258f + (burst ? 80f : 0f), 104f) : new Vector2(402f + (burst ? 50f : 0f), 96f), new Vector2(size, size));
            }

            CraftingSO craft = CraftingSO.Current;
            for (int i = 0; i < 4; i++)
            {
                int tool = WorldState.Data.quick[i];
                bool have = craft != null && tool >= 0 && tool < craft.tools.Length;
                if (_tools[i].Root.gameObject.activeSelf != have) _tools[i].Root.gameObject.SetActive(have);
                if (!have) continue;
                int n = WorldState.Data.tools[tool];
                if (_toolShown[i] != tool || _toolCount[i] != n)
                {
                    _toolShown[i] = tool; _toolCount[i] = n;
                    _tools[i].Show(SpriteBankSO.Frame("gear_tool_" + craft.tools[tool].id));
                    _tools[i].Icon.color = n > 0 ? Color.white : new Color(0.35f, 0.33f, 0.4f, 0.7f);
                    _tools[i].Badge.text = n > 0 ? n.ToString() : "";
                    _tools[i].Frame.Set(1, 3f, n == 0);
                }
                float b = ToolBelt.Current != null ? ToolBelt.Current.Buff(craft.tools[tool].kind) : 0f;
                if (_toolLeft[i].enabled != b > 0f) _toolLeft[i].enabled = b > 0f;
                if (b > 0f) _toolLeft[i].rectTransform.anchorMax = new Vector2(b, 0f);
            }
        }
    }
}
