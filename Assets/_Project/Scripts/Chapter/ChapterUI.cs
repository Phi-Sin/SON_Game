using System;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using SON.Traversal;
using SON.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>
    /// Toàn bộ giao diện chương chơi, dựng bằng code (uGUI): HUD đóa hoa, lời nhắc, gợi ý, thông báo, thanh boss, tên khu, màn mờ.
    /// Hội thoại và menu ở <c>ChapterUI.Dialogue.cs</c>, <c>ChapterUI.Menu.cs</c>; cutscene ở <c>CutscenePlayer.cs</c>.
    /// </summary>
    [DefaultExecutionOrder(900)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // s_ui tự dọn qua OnDestroy
    public partial class ChapterUI : MonoBehaviour
    {
        static ChapterUI s_ui;
        public static bool Exists => s_ui != null;

        static readonly Color Ink = new Color(0.06f, 0.05f, 0.09f, 0.92f);
        static readonly Color Paper = new Color(0.95f, 0.91f, 0.84f);
        static readonly Color Gold = new Color(1f, 0.83f, 0.42f);
        static readonly Color Pink = new Color(0.96f, 0.55f, 0.75f);
        static readonly Color Dim = new Color(0.62f, 0.58f, 0.66f);

        Font _serif, _sans;
        Sprite _panel, _white;
        Canvas _canvas;
        RectTransform _root, _hud, _world, _modalLayer, _topLayer;
        Image _fade;

        // HUD
        readonly Image[] _petals = new Image[5];
        readonly Sprite[] _petalOn = new Sprite[5];
        Sprite _petalOff, _flaskOn, _flaskOff;
        Image _hp, _hpLag, _spirit, _bloom;
        readonly Image[] _flasks = new Image[8];
        Text _ore, _quest;
        float _lag = 1f, _orePulse;
        int _oreShown = -1;
        CanvasGroup _hudGroup;
        float _hudTarget = 1f;

        // lời nhắc, gợi ý, thông báo
        RectTransform _prompt; KeyBadge _promptKey; Text _promptText; string _promptShown; bool _promptOn; Vector3 _promptAt;
        CanvasGroup _hintGroup; Text _hintText; object _hintOwner; float _hintTarget;
        readonly Text[] _toasts = new Text[4]; readonly float[] _toastTime = new float[4]; int _toastNext;
        CanvasGroup _titleGroup; Text _titleText, _titleSub; float _titleTime = 99f;
        CanvasGroup _bossGroup; Image _bossFill, _bossLag; Text _bossName; float _bossTarget; bool _bossOpen; float _bossHp = 1f;
        readonly Text[] _labels = new Text[8]; readonly Vector3[] _labelPos = new Vector3[8]; readonly float[] _labelTime = new float[8]; int _labelNext; float _feedTime;
        readonly SpriteRenderer[] _danger = new SpriteRenderer[5]; readonly int[] _dangerFrame = { -9, -9, -9, -9, -9 };
        float _saved;
        Text _savedText;

        void Awake()
        {
            s_ui = this;
            KeyMap.Changed += OnKeys;
            _serif = Font.CreateDynamicFontFromOSFont(new[] { "Constantia", "Cambria", "Georgia", "Times New Roman" }, 48);
            _sans = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
            var tex = Texture2D.whiteTexture;
            _white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            Sprite ps = SpriteBankSO.Frame("fx_ui_panel");
            if (ps != null) _panel = Sprite.Create(ps.texture, ps.rect, new Vector2(0.5f, 0.5f), 33.3f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));

            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 1f;
            _root = (RectTransform)transform;
            _world = Layer("World");
            _hud = Layer("HUD");
            _hudGroup = _hud.gameObject.AddComponent<CanvasGroup>();
            _modalLayer = Layer("Modal");
            _topLayer = Layer("Top");
            BuildHud();
            BuildArms();
            BuildFloaters();
            BuildScene();
            BuildDialogue();
            BuildMenu();
            BuildCraft();
            BuildMap();
            _fade = Img(_topLayer, "Fade", _white, new Color(0f, 0f, 0f, 0f));
            Stretch(_fade.rectTransform);
            _fade.enabled = false;
        }

        void OnKeys() { LiveText.RefreshAll(); for (int i = 0; i < _liveTmp.Count; i++) _liveTmp[i].label.text = Story.Keys(_liveTmp[i].raw); if (_promptShown != null) LayPrompt(); }
        void OnDestroy() { KeyMap.Changed -= OnKeys; if (_bag != null) _bag.Changed -= OnBag; if (s_ui == this) s_ui = null; for (int i = 0; i < _danger.Length; i++) if (_danger[i] != null) Destroy(_danger[i].gameObject); }

        // ---------- dựng khối ----------

        RectTransform Layer(string n)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(_root, false);
            Stretch((RectTransform)go.transform);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        }

        static RectTransform Place(Component c, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        static Image Img(Transform parent, string n, Sprite s, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var i = go.AddComponent<Image>();
            i.sprite = s; i.color = c; i.raycastTarget = false;
            return i;
        }

        Image Panel(Transform parent, string n)
        {
            Image i = Img(parent, n, _panel != null ? _panel : _white, _panel != null ? Color.white : Ink);
            if (_panel != null) i.type = Image.Type.Sliced;
            return i;
        }

        Text Txt(Transform parent, string n, Font f, int size, TextAnchor align, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<LiveText>();
            t.font = f; t.fontSize = size; t.alignment = align; t.color = c; t.raycastTarget = false;
            t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = go.AddComponent<Shadow>();
            o.effectColor = new Color(0f, 0f, 0f, 0.75f); o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>Viền tối quanh chữ HUD, đọc được trên cả mây trắng của vùng đất đã hồi sinh.</summary>
        static void Rim(Text t)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.05f, 0.04f, 0.1f, 0.9f); o.effectDistance = new Vector2(2f, 2f);
        }

        Image Bar(Transform parent, Vector2 pos, Vector2 size, Color c, out Image lag)
        {
            Image back = Img(parent, "BarBack", _white, new Color(0.05f, 0.04f, 0.08f, 0.9f));
            Place(back, new Vector2(0f, 1f), new Vector2(0f, 0.5f), pos, size + new Vector2(8f, 8f));
            Image rim = Img(back.transform, "Rim", _white, new Color(0.42f, 0.38f, 0.46f, 0.9f));
            Stretch(rim.rectTransform); rim.rectTransform.offsetMin = new Vector2(2f, 2f); rim.rectTransform.offsetMax = new Vector2(-2f, -2f);
            Image inner = Img(back.transform, "Inner", _white, new Color(0.09f, 0.07f, 0.12f, 1f));
            Stretch(inner.rectTransform); inner.rectTransform.offsetMin = new Vector2(4f, 4f); inner.rectTransform.offsetMax = new Vector2(-4f, -4f);
            lag = Fill(inner.transform, new Color(1f, 0.95f, 0.85f, 0.85f));
            Image f = Fill(inner.transform, c);
            Image shine = Img(f.transform, "Shine", _white, new Color(1f, 1f, 1f, 0.22f));
            shine.rectTransform.anchorMin = new Vector2(0f, 0.6f); shine.rectTransform.anchorMax = new Vector2(1f, 0.9f);
            shine.rectTransform.offsetMin = shine.rectTransform.offsetMax = Vector2.zero;
            return f;
        }

        Image Fill(Transform parent, Color c)
        {
            Image i = Img(parent, "Fill", _white, c);
            i.rectTransform.anchorMin = Vector2.zero; i.rectTransform.anchorMax = Vector2.one;
            i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero;
            return i;
        }

        static void SetFill(Image i, float k) { var a = i.rectTransform.anchorMax; k = Mathf.Clamp01(k); if (a.x != k) i.rectTransform.anchorMax = new Vector2(k, 1f); }

        static readonly ElementType[] Order = { ElementType.Kim, ElementType.Moc, ElementType.Tho, ElementType.Thuy, ElementType.Hoa };

        void BuildHud()
        {
            var tl = new Vector2(0f, 1f);
            string[] names = { "kim", "moc", "tho", "thuy", "hoa" };
            _petalOff = SpriteBankSO.Frame("prop_ui_petal_off");
            for (int i = 0; i < 5; i++)
            {
                _petalOn[i] = SpriteBankSO.Frame("prop_ui_petal_" + names[i]);
                _petals[i] = Img(_hud, "Petal" + i, _petalOff, Color.white);
                Place(_petals[i], tl, new Vector2(0.5f, 0.08f), new Vector2(112f, -112f), new Vector2(56f, 76f));
                _petals[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f - i * 72f - 90f);
            }
            Place(Img(_hud, "Core", SpriteBankSO.Frame("prop_ui_core"), Color.white), tl, new Vector2(0.5f, 0.5f), new Vector2(112f, -112f), new Vector2(56f, 56f));
            _hp = Bar(_hud, new Vector2(206f, -76f), new Vector2(380f, 24f), new Color(0.93f, 0.36f, 0.42f), out _hpLag);
            _spirit = Bar(_hud, new Vector2(206f, -112f), new Vector2(300f, 12f), new Color(0.45f, 0.82f, 0.95f), out Image l1);
            _bloom = Bar(_hud, new Vector2(206f, -138f), new Vector2(230f, 7f), Gold, out Image l2);
            l1.enabled = l2.enabled = false;
            _flaskOn = SpriteBankSO.Frame("prop_ui_flask");
            _flaskOff = SpriteBankSO.Frame("prop_ui_flask_empty");
            for (int i = 0; i < _flasks.Length; i++)
            {
                _flasks[i] = Img(_hud, "Flask" + i, _flaskOn, Color.white);
                Place(_flasks[i], tl, new Vector2(0f, 1f), new Vector2(204f + i * 40f, -154f), new Vector2(36f, 48f));
            }
            Place(Img(_hud, "OreIcon", SpriteBankSO.Frame("prop_ui_ore"), Color.white), tl, new Vector2(0f, 1f), new Vector2(86f, -196f), new Vector2(36f, 36f));
            _ore = Txt(_hud, "Ore", _sans, 28, TextAnchor.MiddleLeft, Paper);
            Place(_ore, tl, new Vector2(0f, 1f), new Vector2(130f, -194f), new Vector2(120f, 40f));
            Rim(_ore);
            // nền mờ sau dòng nhiệm vụ: đọc được cả khi trời sáng
            var fade = new Texture2D(32, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 16; y++) for (int x = 0; x < 32; x++) fade.SetPixel(x, y, new Color(0.04f, 0.03f, 0.08f, 0.62f * Mathf.SmoothStep(0f, 1f, x / 20f) * Mathf.SmoothStep(0f, 1f, y / 9f)));
            fade.Apply();
            Image veil = Img(_hud, "QuestVeil", Sprite.Create(fade, new Rect(0, 0, 32, 16), new Vector2(0.5f, 0.5f)), Color.white);
            veil.rectTransform.anchorMin = veil.rectTransform.anchorMax = veil.rectTransform.pivot = Vector2.one;
            veil.rectTransform.anchoredPosition = Vector2.zero; veil.rectTransform.sizeDelta = new Vector2(860f, 210f);
            _quest = Txt(_hud, "Quest", _sans, 25, TextAnchor.UpperRight, Paper);
            Place(_quest, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -44f), new Vector2(560f, 120f));
            Rim(_quest);

            var mid = new Vector2(0.5f, 0f);
            _bossGroup = Group(_hud, "Boss");
            _bossName = Txt(_bossGroup.transform, "Name", _serif, 34, TextAnchor.LowerCenter, Paper);
            Place(_bossName, mid, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(900f, 44f));
            _bossFill = Bar(_bossGroup.transform, Vector2.zero, new Vector2(900f, 14f), new Color(0.96f, 0.5f, 0.2f), out _bossLag);
            Place(_bossFill.transform.parent.parent, mid, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(908f, 22f));
            foreach (float k in new[] { 0.33f, 0.66f })
            {
                Image tick = Img(_bossFill.transform.parent, "Tick", _white, new Color(0f, 0f, 0f, 0.7f));
                tick.rectTransform.anchorMin = new Vector2(k, 0f); tick.rectTransform.anchorMax = new Vector2(k, 1f); tick.rectTransform.sizeDelta = new Vector2(4f, 0f);
            }
        }

        CanvasGroup Group(Transform parent, string n)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            var g = go.AddComponent<CanvasGroup>();
            g.alpha = 0f; g.blocksRaycasts = false;
            return g;
        }

        void BuildFloaters()
        {
            Image p = Panel(_world, "Prompt");
            _prompt = Place(p, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(260f, 54f));
            _promptText = Txt(p.transform, "Text", _sans, 26, TextAnchor.MiddleCenter, Paper);
            Stretch(_promptText.rectTransform);
            Text pk = Txt(p.transform, "Key", _sans, 24, TextAnchor.MiddleCenter, Gold);
            pk.fontStyle = FontStyle.Bold; pk.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(pk, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(36f, 1f), new Vector2(40f, 38f));
            _promptKey = KeyBadge.Add(_prompt, GameAct.Interact, pk, 38f);
            _prompt.gameObject.SetActive(false);

            for (int i = 0; i < _labels.Length; i++)
            {
                _labels[i] = Txt(_world, "Label" + i, _sans, 26, TextAnchor.MiddleCenter, Paper);
                Place(_labels[i], Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 40f));
                _labels[i].fontStyle = FontStyle.Bold;
                _labels[i].enabled = false;
            }

            _hintGroup = Group(_hud, "Hint");
            Image hp = Panel(_hintGroup.transform, "Panel");
            Place(hp, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(980f, 88f));
            _hintText = Txt(hp.transform, "Text", _sans, 30, TextAnchor.MiddleCenter, Paper);
            Stretch(_hintText.rectTransform);
            _hintText.rectTransform.offsetMin = new Vector2(24f, 6f); _hintText.rectTransform.offsetMax = new Vector2(-24f, -6f);

            for (int i = 0; i < _toasts.Length; i++)
            {
                _toasts[i] = Txt(_hud, "Toast" + i, _sans, 27, TextAnchor.MiddleRight, Paper);
                Place(_toasts[i], new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 260f + i * 44f), new Vector2(900f, 40f));
                _toasts[i].enabled = false;
            }

            _titleGroup = Group(_hud, "AreaTitle");
            Image shade = Img(_titleGroup.transform, "Shade", SpriteBankSO.Frame("fx_glow"), new Color(0.02f, 0.01f, 0.04f, 0.85f));
            Place(shade, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -310f), new Vector2(1500f, 460f));
            _titleText = Txt(_titleGroup.transform, "Title", _serif, 86, TextAnchor.MiddleCenter, Paper);
            Place(_titleText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(1400f, 110f));
            _titleSub = Txt(_titleGroup.transform, "Sub", _sans, 34, TextAnchor.MiddleCenter, Gold);
            Place(_titleSub, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -344f), new Vector2(1400f, 48f));

            _savedText = Txt(_topLayer, "Saved", _sans, 24, TextAnchor.LowerRight, Pink);
            Place(_savedText, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 40f), new Vector2(400f, 40f));
            _savedText.text = "Đã lưu";
            _savedText.enabled = false;

            for (int i = 0; i < _danger.Length; i++)
            {
                var go = new GameObject("Danger");
                SpriteRenderer d = _danger[i] = go.AddComponent<SpriteRenderer>();
                d.sprite = SpriteBankSO.Frame("fx_dot");
                if (SpriteBankSO.Current != null) d.sharedMaterial = SpriteBankSO.Current.sprite;
                d.sortingOrder = SortOrder.Player + 2;
                d.enabled = false;
                DontDestroyOnLoad(go);
            }
        }

        // ---------- lệnh từ gameplay ----------

        public static void ShowPrompt(string text, Vector3 at)
        {
            if (s_ui == null) return;
            s_ui._promptOn = true;
            s_ui._promptAt = at;
            if (s_ui._promptShown == text) return;
            s_ui._promptShown = text;
            s_ui.LayPrompt();
        }

        void LayPrompt()
        {
            _promptText.text = _promptShown;
            _promptKey.Refresh();
            float key = _promptKey.Width;
            _promptKey.Slide(new Vector2(18f + key * 0.5f, 1f));
            _promptText.rectTransform.offsetMin = new Vector2(key + 14f, 0f);
            _prompt.sizeDelta = new Vector2(_promptText.preferredWidth + key + 52f, 54f);
        }

        public static void HidePrompt() { if (s_ui != null) s_ui._promptOn = false; }

        /// <summary>Gợi ý điều khiển do <paramref name="owner"/> giữ; text null = bỏ.</summary>
        public static void Hint(object owner, string text)
        {
            if (s_ui == null) return;
            if (text == null)
            {
                if (s_ui._hintOwner == owner) { s_ui._hintOwner = null; s_ui._hintTarget = 0f; }
                return;
            }
            s_ui._hintOwner = owner;
            s_ui._hintText.text = Story.Keys(text);
            s_ui._hintTarget = 1f;
        }

        public static void Toast(string text)
        {
            if (s_ui == null || string.IsNullOrEmpty(text)) return;
            int i = s_ui._toastNext;
            s_ui._toastNext = (i + 1) % s_ui._toasts.Length;
            s_ui._toasts[i].text = text;
            s_ui._toastTime[i] = 4.2f;
        }

        public static void AreaTitle(string title, string sub)
        {
            if (s_ui == null) return;
            s_ui._titleText.text = title;
            s_ui._titleSub.text = sub;
            s_ui._titleTime = 0f;
        }

        public static void ShowBoss(string name, float hp, int phase, bool open)
        {
            if (s_ui == null) return;
            s_ui._bossTarget = 1f;
            s_ui._bossHp = hp;
            s_ui._bossOpen = open;
            if (s_ui._bossName.text != name) s_ui._bossName.text = name;
        }

        public static void HideBoss() { if (s_ui != null) s_ui._bossTarget = 0f; }

        /// <summary>Vùng sắp bị đánh, sáng đỏ dần theo <paramref name="k"/> 0..1 (gọi mỗi khung khi đang báo; tối đa 5 vùng một khung).</summary>
        public static void Danger(Rect r, float k)
        {
            if (s_ui == null) return;
            int slot = 0;
            while (slot < s_ui._danger.Length - 1 && s_ui._dangerFrame[slot] == Time.frameCount) slot++;
            SpriteRenderer d = s_ui._danger[slot];
            s_ui._dangerFrame[slot] = Time.frameCount;
            d.enabled = true;
            d.transform.position = new Vector3(r.center.x, r.center.y, -0.2f);
            d.transform.localScale = new Vector3(r.width / 0.125f, r.height / 0.125f, 1f);
            d.color = new Color(1f, 0.25f, 0.1f, 0.05f + 0.2f * k * (0.6f + 0.4f * Mathf.Sin(Time.time * 30f)));
        }

        public static void ShowSaved() { if (s_ui != null) s_ui._saved = 2.2f; }
        public static void HudVisible(bool on, bool instant = false) { if (s_ui == null) return; s_ui._hudTarget = on ? 1f : 0f; if (instant) s_ui._hudGroup.alpha = s_ui._hudTarget; }

        /// <summary>Độ mờ màn hình 0..1 (GameFlow điều khiển).</summary>
        public static void SetFade(float a, Color c)
        {
            if (s_ui == null) return;
            c.a = a;
            s_ui._fade.color = c;
            s_ui._fade.enabled = a > 0.001f;
        }

        static string s_questText = "";
        public static void SetQuest(string text) { s_questText = text; if (s_ui != null) s_ui._quest.text = text; }

        // ---------- mỗi khung ----------

        void Update()
        {
            KeyMap.Tick();
            UpdateDialogue();
            UpdateScene();
            UpdateMenu();
            UpdateCraft();
            UpdateMap();
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _hudGroup.alpha = Mathf.MoveTowards(_hudGroup.alpha, _hudTarget, dt * 4f);
            PlayerHealth p = PlayerHealth.Current;
            if (p != null && p.Vitals != null) Hud(p, dt);

            if (_prompt.gameObject.activeSelf != _promptOn) _prompt.gameObject.SetActive(_promptOn);
            Camera cam = Camera.main;
            if (_promptOn && cam != null) _prompt.position = cam.WorldToScreenPoint(_promptAt) + new Vector3(0f, Mathf.Sin(Time.unscaledTime * 3f) * 4f, 0f);

            _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, _hintTarget, dt * 4f);
            for (int i = 0; i < _toasts.Length; i++)
            {
                if (_toastTime[i] <= 0f) continue;
                _toastTime[i] -= dt;
                Text t = _toasts[i];
                t.enabled = _toastTime[i] > 0f;
                Color c = t.color; c.a = Mathf.Clamp01(_toastTime[i] * 2f); t.color = c;
            }
            if (_titleTime < 5f)
            {
                _titleTime += dt;
                _titleGroup.alpha = Mathf.Clamp01(_titleTime * 1.3f) * Mathf.Clamp01((4.2f - _titleTime) * 1.2f);
                _titleText.rectTransform.anchoredPosition = new Vector2(0f, -230f + 14f * Mathf.Clamp01(1f - _titleTime));
            }
            else if (_titleGroup.alpha > 0f) _titleGroup.alpha = 0f;

            _bossGroup.alpha = Mathf.MoveTowards(_bossGroup.alpha, _bossTarget, dt * 2f);
            if (_bossGroup.alpha > 0f)
            {
                SetFill(_bossFill, _bossHp);
                SetFill(_bossLag, Mathf.MoveTowards(_bossLag.rectTransform.anchorMax.x, _bossHp, dt * 0.25f));
                _bossFill.color = _bossOpen ? Color.Lerp(new Color(1f, 0.62f, 0.25f), new Color(1f, 0.95f, 0.7f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f)) : new Color(0.62f, 0.5f, 0.46f);
            }
            for (int i = 0; i < _danger.Length; i++) if (_danger[i].enabled && _dangerFrame[i] < Time.frameCount - 1) _danger[i].enabled = false;

            if (_saved > 0f)
            {
                _saved -= dt;
                _savedText.enabled = _saved > 0f;
                Color c = _savedText.color; c.a = Mathf.Clamp01(_saved * 1.5f); _savedText.color = c;
            }
            Labels(cam);
        }

        PlayerInventory _bag;

        /// <summary>Nghe túi đồ để báo món vừa nhặt.</summary>
        void WatchBag()
        {
            if (_bag == PlayerInventory.Current) return;
            if (_bag != null) _bag.Changed -= OnBag;
            _bag = PlayerInventory.Current;
            if (_bag != null) _bag.Changed += OnBag;
        }

        static void OnBag(ResourceSO r, int gained, int total)
        {
            if (gained <= 0 || GameFlow.State != GameFlow.Mode.Playing) return;
            Toast($"<color=#{ColorUtility.ToHtmlStringRGB(r.color)}>+{gained} {r.displayName}</color>   <size=22>có {total}</size>");
        }

        void Hud(PlayerHealth p, float dt)
        {
            WatchBag();
            Arms(dt);
            PlayerVitals v = p.Vitals;
            float k = v.MaxHp > 0f ? v.Hp / v.MaxHp : 0f;
            SetFill(_hp, k);
            _lag = k > _lag ? k : Mathf.MoveTowards(_lag, k, dt * 0.35f);
            SetFill(_hpLag, _lag);
            _hp.color = k < 0.3f ? Color.Lerp(new Color(0.93f, 0.36f, 0.42f), new Color(1f, 0.75f, 0.7f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)) : new Color(0.93f, 0.36f, 0.42f);
            SetFill(_spirit, v.Spirit / Mathf.Max(1f, v.MaxSpirit));
            SetFill(_bloom, v.Bloom / Mathf.Max(1f, v.MaxBloom));
            _bloom.color = v.BloomFull ? Color.Lerp(Gold, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)) : Gold;

            AbilitySet set = PlayerAbilities.Current != null ? PlayerAbilities.Current.Set : null;
            ElementType cur = PlayerControlElement();
            for (int i = 0; i < 5; i++)
            {
                bool on = set != null && set.HasElement(Order[i]);
                Sprite s = on ? _petalOn[i] : _petalOff;
                if (_petals[i].sprite != s) _petals[i].sprite = s;
                float goal = on && Order[i] == cur ? 1.28f : 1f;
                float q = Mathf.MoveTowards(_petals[i].rectTransform.localScale.x, goal, dt * 3f);
                _petals[i].rectTransform.localScale = new Vector3(q, q, 1f);
                _petals[i].color = on && Order[i] != cur ? new Color(0.78f, 0.76f, 0.8f) : Color.white;
            }
            int max = WorldState.Data.flaskMax;
            for (int i = 0; i < _flasks.Length; i++)
            {
                bool show = i < max;
                if (_flasks[i].enabled != show) _flasks[i].enabled = show;
                Sprite s = i < FlaskBelt.Count ? _flaskOn : _flaskOff;
                if (_flasks[i].sprite != s) _flasks[i].sprite = s;
            }
            ChapterContentSO content = ChapterContentSO.Current;
            int ore = content != null && PlayerInventory.Current != null ? PlayerInventory.Current.Count(content.ore) : 0;
            if (ore != _oreShown)
            {
                if (_oreShown >= 0) _orePulse = 1f;
                _oreShown = ore;
                _ore.text = ore.ToString();
            }
            if (_orePulse > 0f) { _orePulse -= dt * 3f; float z = 1f + Mathf.Max(0f, _orePulse) * 0.35f; _ore.rectTransform.localScale = new Vector3(z, z, 1f); }
        }

        PlayerCombat _combat;
        ElementType PlayerControlElement()
        {
            if (_combat == null && PlayerHealth.Current != null) _combat = PlayerHealth.Current.GetComponent<PlayerCombat>();
            return _combat != null && _combat.Stance != null ? _combat.Stance.Current : ElementType.Hoa;
        }

        void Labels(Camera cam)
        {
            float newest = _feedTime;
            for (int i = 0; i < CombatFeed.Count; i++)
            {
                ref readonly FeedEntry e = ref CombatFeed.Get(i);
                if (e.Time <= _feedTime) break;
                newest = Mathf.Max(newest, e.Time);
                string text = e.Kind == FeedKind.Shatter ? "PHÁ GIÁP!" : e.Kind == FeedKind.Recoil ? null : e.Label;
                if (string.IsNullOrEmpty(text)) continue;
                int n = _labelNext;
                _labelNext = (n + 1) % _labels.Length;
                _labels[n].text = text;
                _labels[n].color = e.Kind == FeedKind.Shatter || e.Kind == FeedKind.Notice ? Gold : e.Kind == FeedKind.Blocked || e.Kind == FeedKind.Denied ? new Color(0.8f, 0.8f, 0.88f) : e.Element != ElementType.None ? Elements.Color(e.Element) : Paper;
                _labelPos[n] = e.Position;
                _labelTime[n] = 1.3f;
            }
            _feedTime = newest;
            for (int i = 0; i < _labels.Length; i++)
            {
                if (_labelTime[i] <= 0f) continue;
                _labelTime[i] -= Time.deltaTime;
                Text t = _labels[i];
                t.enabled = _labelTime[i] > 0f && _hudTarget > 0f && cam != null;
                if (!t.enabled) continue;
                t.rectTransform.position = cam.WorldToScreenPoint(_labelPos[i] + Vector3.up * (1.3f - _labelTime[i]) * 1.4f);
                Color c = t.color; c.a = Mathf.Clamp01(_labelTime[i] * 3f); t.color = c;
            }
        }
    }
}
