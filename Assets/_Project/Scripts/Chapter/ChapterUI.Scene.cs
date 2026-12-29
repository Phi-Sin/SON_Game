using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>Phần giao diện của phân cảnh: hai dải đen, nút bấm nhanh, bỏ qua; và lời thì thầm của Lép.</summary>
    public partial class ChapterUI
    {
        const float BarHeight = 104f;
        RectTransform _barTop, _barBottom;
        float _bars, _barsTarget;
        CanvasGroup _skipGroup; Image _skipFill; float _skipShow;

        CanvasGroup _qteGroup; Image _qteDisc, _qteRing, _qteFill; RectTransform _qteRoot; TextMeshProUGUI _qteKey, _qteLabel;
        float _qteFlash; bool _qteGood;

        CanvasGroup _whisper; Portrait _whisperFace; TextMeshProUGUI _whisperText; Coroutine _whisperRun; float _whisperHold;

        void BuildScene()
        {
            Image Bar(string n, float y)
            {
                Image i = Img(_hud.parent, n, _white, Color.black);
                i.rectTransform.anchorMin = new Vector2(0f, y); i.rectTransform.anchorMax = new Vector2(1f, y); i.rectTransform.pivot = new Vector2(0.5f, y);
                i.rectTransform.sizeDelta = new Vector2(0f, 0f);
                i.transform.SetSiblingIndex(_modalLayer.GetSiblingIndex());
                return i;
            }
            _barTop = Bar("BarTop", 1f).rectTransform;
            _barBottom = Bar("BarBottom", 0f).rectTransform;

            var br = new Vector2(1f, 0f);
            TMP_FontAsset font = _tmpSans = TmpFont("Segoe UI", "Arial");
            _skipGroup = Group(_topLayer, "Skip");
            TextMeshProUGUI st = Tmp(_skipGroup.transform, "Text", font, 22f, TextAlignmentOptions.Right, Dim);
            Place(st, br, br, new Vector2(-48f, 38f), new Vector2(420f, 30f));
            Live(st, "Giữ {ESC} để bỏ qua");
            _skipFill = Img(_skipGroup.transform, "Fill", _white, Gold);
            Place(_skipFill, br, br, new Vector2(-48f, 30f), new Vector2(0f, 3f));

            Sprite disc = Disc(128);
            _qteGroup = Group(_topLayer, "Qte");
            _qteRoot = Place(_qteGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(200f, 200f));
            _qteRing = Img(_qteRoot, "Ring", Hoop(160, 0.07f), Gold);
            _qteFill = Img(_qteRoot, "Fill", Hoop(160, 0.12f), Color.white);
            _qteFill.type = Image.Type.Filled; _qteFill.fillMethod = Image.FillMethod.Radial360; _qteFill.fillOrigin = (int)Image.Origin360.Top;
            _qteDisc = Img(_qteRoot, "Disc", disc, new Color(0.08f, 0.06f, 0.14f, 0.92f));
            foreach (Image i in new[] { _qteRing, _qteFill }) Place(i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176f, 176f));
            Place(_qteDisc, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f));
            _qteKey = Tmp(_qteRoot, "Key", font, 46f, TextAlignmentOptions.Center, Paper);
            _qteKey.fontStyle = FontStyles.Bold;
            Place(_qteKey, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 70f));
            _qteLabel = Tmp(_qteRoot, "Label", font, 34f, TextAlignmentOptions.Center, Paper);
            _qteLabel.fontStyle = FontStyles.Bold;
            Place(_qteLabel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -238f), new Vector2(900f, 50f));

            _whisper = Group(_hud, "Whisper");
            var left = new Vector2(0f, 0f);
            Image wp = Panel(_whisper.transform, "Panel");
            Place(wp, left, left, new Vector2(150f, 296f), new Vector2(620f, 118f));
            _whisperText = Tmp(wp.transform, "Text", font, 25f, TextAlignmentOptions.MidlineLeft, Paper);
            Stretch(_whisperText.rectTransform);
            _whisperText.rectTransform.offsetMin = new Vector2(52f, 10f); _whisperText.rectTransform.offsetMax = new Vector2(-24f, -10f);
            _whisperFace = new Portrait { Frame = Panel(_whisper.transform, "Face") };
            _whisperFace.Root = Place(_whisperFace.Frame, left, left, new Vector2(48f, 286f), new Vector2(138f, 138f));
            var mask = new GameObject("Mask", typeof(RectTransform)).AddComponent<RectMask2D>();
            mask.transform.SetParent(_whisperFace.Root, false);
            Stretch((RectTransform)mask.transform);
            ((RectTransform)mask.transform).offsetMin = new Vector2(8f, 8f); ((RectTransform)mask.transform).offsetMax = new Vector2(-8f, -8f);
            _whisperFace.Face = Img(mask.transform, "Img", null, Color.white);
            _whisperFace.Img = _whisperFace.Face.rectTransform;
            SetFace(_whisperFace, "lep", false);
            _whisperFace.Img.sizeDelta = new Vector2(126f, 126f);
        }

        /// <summary>Vòng tròn rỗng, nét dày <paramref name="k"/> lần bán kính.</summary>
        static Sprite Hoop(int n, float k)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            float c = (n - 1) * 0.5f, w = c * k;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(c - d + 0.5f) * Mathf.Clamp01(d - (c - w) + 0.5f)));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Hai dải đen trên dưới lúc đang diễn phân cảnh.</summary>
        public static void Letterbox(bool on) { if (s_ui == null) return; s_ui._barsTarget = on ? 1f : 0f; s_ui._skipShow = on ? 3f : 0f; }

        /// <summary>Tên hiện giữa phân cảnh (HUD đang ẩn nên vẽ riêng ở lớp trên).</summary>
        public static void SceneTitle(string title, string sub)
        {
            if (s_ui == null) return;
            s_ui._titleGroup.transform.SetParent(s_ui._topLayer, false);
            AreaTitle(title, sub);
        }

        public static void SkipProgress(float k)
        {
            if (s_ui == null || s_ui._skipFill == null) return;
            if (k > 0f) s_ui._skipShow = 1f;
            s_ui._skipFill.rectTransform.sizeDelta = new Vector2(200f * Mathf.Clamp01(k), 3f);
        }

        public static void QteResult(bool ok) { if (s_ui == null) return; s_ui._qteFlash = 1f; s_ui._qteGood = ok; }

        /// <summary>Lép nói nhỏ bên góc màn hình, không khóa điều khiển.</summary>
        public static void Whisper(string text, string voice = null)
        {
            ChapterUI u = s_ui;
            if (u == null || string.IsNullOrEmpty(text)) return;
            if (u._whisperRun != null) u.StopCoroutine(u._whisperRun);
            u._whisperRun = u.StartCoroutine(u.WhisperRoutine(Story.Keys(text), voice));
        }

        public static bool Whispering => s_ui != null && s_ui._whisperRun != null;
        public static void HushWhisper() { if (s_ui == null) return; if (s_ui._whisperRun != null) { s_ui.StopCoroutine(s_ui._whisperRun); AudioDirector.Hush(); } s_ui._whisperRun = null; s_ui._whisperHold = 0f; }

        System.Collections.IEnumerator WhisperRoutine(string text, string voice)
        {
            _whisperHold = 1f;
            StoryNpc lep = Story.Npc("lep");
            yield return Type(_whisperText, text, _whisperFace, lep != null ? lep.voice : 1.6f, AudioDirector.Speak(voice) > 0f ? 0.2f : 0.6f);
            while (AudioDirector.Speaking) yield return null;
            yield return new WaitForSecondsRealtime(StoryTuningSO.Current.whisperHold);
            _whisperHold = 0f;
            _whisperRun = null;
        }

        void UpdateScene()
        {
            float dt = Time.unscaledDeltaTime;
            _bars = Mathf.MoveTowards(_bars, _barsTarget, dt * 2.6f);
            float h = BarHeight * Mathf.SmoothStep(0f, 1f, _bars);
            if (_barTop.sizeDelta.y != h) { _barTop.sizeDelta = new Vector2(0f, h); _barBottom.sizeDelta = new Vector2(0f, h); }
            _skipShow -= dt;
            _skipGroup.alpha = Mathf.MoveTowards(_skipGroup.alpha, _barsTarget > 0f && _skipShow > 0f && _dialog == null && Qte.Current == null ? 1f : 0f, dt * 3f);

            Qte q = Qte.Current;
            _qteFlash = Mathf.MoveTowards(_qteFlash, 0f, dt * 3.2f);
            _qteGroup.alpha = q != null ? Mathf.MoveTowards(_qteGroup.alpha, 1f, dt * 12f) : _qteFlash;
            if (q != null)
            {
                string key = KeyMap.Name(q.Key == "SPACE" ? GameAct.Jump : q.Key == "SHIFT" ? GameAct.Dash : GameAct.Attack);
                if (_qteKey.text != key) { _qteKey.text = key; _qteKey.fontSize = key.Length > 1 ? 32f : 56f; }
                string say = Lang.T(q.Label);
                if (_qteLabel.text != say) _qteLabel.text = say;
                float left = q.Remaining, pulse = q.Mash ? 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 34f) : 1f;
                _qteRing.enabled = !q.Mash;
                _qteRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.86f, 2.5f, left);
                _qteRing.color = Color.Lerp(new Color(1f, 0.35f, 0.25f), Gold, left);
                _qteFill.fillAmount = q.Mash ? q.Filled : left;
                _qteFill.color = q.Mash ? Gold : new Color(1f, 1f, 1f, 0.55f);
                _qteDisc.color = q.Mash && left < 0.35f ? new Color(0.4f, 0.08f, 0.1f, 0.92f) : new Color(0.08f, 0.06f, 0.14f, 0.92f);
                _qteRoot.localScale = Vector3.one * pulse;
            }
            else if (_qteFlash > 0f)
            {
                _qteRing.enabled = true;
                _qteRing.rectTransform.localScale = Vector3.one * (1f + (1f - _qteFlash) * 1.4f);
                _qteRing.color = _qteFill.color = _qteGood ? new Color(0.65f, 1f, 0.6f) : new Color(1f, 0.3f, 0.3f);
                _qteFill.fillAmount = 1f;
            }

            bool quiet = _dialog == null && !_reading && _bannerTime < 0f && !_menuOpen;
            _whisper.alpha = Mathf.MoveTowards(_whisper.alpha, _whisperHold > 0f && quiet ? 1f : 0f, dt * 5f);
            if (_whisper.alpha > 0f)
            {
                Portrait f = _whisperFace;
                f.Blink -= dt;
                if (f.Blink < -0.12f) f.Blink = 2.6f;
                if (f.Clip != null) { Sprite s = f.Clip.frames[Mathf.Min(f.Clip.frames.Length - 1, f.Open ? 1 : f.Blink < 0f ? 2 : 0)]; if (f.Face.sprite != s) f.Face.sprite = s; }
            }
        }
    }
}
