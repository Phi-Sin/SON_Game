using System;
using System.Collections;
using SON.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>
    /// Hộp thoại: chân dung TĨNH nửa người của người đang nói đứng trên mép tấm nền, bảng tên vàng ở chân hình,
    /// chữ TextMeshPro hiện từng ký tự bằng coroutine kèm tiếng tít riêng của từng nhân vật.
    /// Đếm theo thời gian thật nên vẫn chạy khi phân cảnh làm chậm game.
    /// </summary>
    public partial class ChapterUI
    {
        /// <summary>Chỗ hiện chân dung và đồng hồ gõ chữ của nó. Hình đứng yên, chỉ đổi khi đổi người nói.</summary>
        class Portrait
        {
            // mỗi chỗ gõ chữ có đồng hồ chờ riêng: dùng chung thì hai đoạn chữ chạy cùng lúc sẽ giữ chân nhau
            public readonly WaitForSecondsRealtime Char = new WaitForSecondsRealtime(0.03f), Pause = new WaitForSecondsRealtime(0.2f);
            public RectTransform Img;
            public Image Face;
            public string Id;
        }

        /// <summary>Tấm nền rộng, cao; mép trái của mọi thứ trong hộp thoại; chân chân dung thấp hơn mép trên tấm nền chừng nào.</summary>
        const float TalkWidth = 1560f, TalkHeight = 236f, TalkLeft = -780f, TalkBottom = 44f, FaceSink = 26f, FaceHeight = 480f, NameHeight = 62f;
        static readonly Color s_talkFill = new Color(0.055f, 0.1f, 0.23f, 0.93f), s_talkEdge = new Color(0.47f, 0.76f, 0.98f, 1f), s_nameFill = new Color(0.98f, 0.77f, 0.27f, 1f), s_nameEdge = new Color(0.36f, 0.19f, 0.08f, 1f), s_nameInk = new Color(0.17f, 0.09f, 0.07f, 1f);

        CanvasGroup _talkGroup; TextMeshProUGUI _talkName, _talkText, _talkNext;
        readonly Portrait _face = new Portrait();
        CanvasGroup _nextGroup;
        RectTransform _namePlate;
        StoryDialog _dialog; int _line; Action _talkDone; int _talkFrame;
        Coroutine _typing;
        bool _typed;
        TMP_FontAsset _tmpSerif, _tmpSans;

        CanvasGroup _readGroup; Text _readText; Action _readDone; bool _reading;
        CanvasGroup _bannerGroup; Text _bannerTitle, _bannerDesc; Image _bannerIcon; float _bannerTime = -1f;

        public static bool Talking => s_ui != null && (s_ui._dialog != null || s_ui._reading || s_ui._bannerTime >= 0f);
        /// <summary>Câu đang nói đã hiện hết chữ.</summary>
        public static bool LineShown => s_ui != null && s_ui._typed;
        /// <summary>Số ký tự đang hiện của câu đang nói (test dùng).</summary>
        public static int ShownCharacters => s_ui != null && s_ui._dialog != null ? s_ui._talkText.maxVisibleCharacters : 0;

        /// <summary>Phông hệ thống có đủ dấu tiếng Việt; máy không có thì lùi dần, cuối cùng là phông mặc định của TextMeshPro.</summary>
        static TMP_FontAsset TmpFont(params string[] families)
        {
            foreach (string f in families)
            {
                TMP_FontAsset a = TMP_FontAsset.CreateFontAsset(f, "Regular");
                if (a == null) continue;
                a.hideFlags = HideFlags.HideAndDontSave;
                return a;
            }
            return TMP_Settings.defaultFontAsset;
        }

        readonly System.Collections.Generic.List<(TextMeshProUGUI label, string raw)> _liveTmp = new System.Collections.Generic.List<(TextMeshProUGUI, string)>(4);
        /// <summary>Dòng TMP cố định có tên phím: viết lại khi đổi thiết bị, đổi phím, đổi ngôn ngữ.</summary>
        void Live(TextMeshProUGUI t, string raw) { _liveTmp.Add((t, raw)); t.text = Story.Keys(raw); }

        TextMeshProUGUI Tmp(Transform parent, string n, TMP_FontAsset f, float size, TextAlignmentOptions align, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = f; t.fontSize = size; t.alignment = align; t.color = c; t.raycastTarget = false;
            t.richText = true; t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        static TalkPlate Plate(Transform parent, string n, Color fill)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<TalkPlate>();
            p.color = fill; p.raycastTarget = false;
            return p;
        }

        void BuildDialogue()
        {
            _tmpSerif = TmpFont("Constantia", "Cambria", "Georgia", "Times New Roman");
            var bottom = new Vector2(0.5f, 0f);
            _talkGroup = Group(_modalLayer, "Talk");
            // chân dung vẽ trước nên chân hình chìm sau tấm nền
            _face.Face = Img(_talkGroup.transform, "Face", null, Color.white);
            _face.Img = _face.Face.rectTransform;
            TalkPlate p = Plate(_talkGroup.transform, "Panel", s_talkFill);
            p.Shape(0f, 74f, 3f, s_talkEdge);
            Place(p, bottom, new Vector2(0f, 0f), new Vector2(TalkLeft, TalkBottom), new Vector2(TalkWidth, TalkHeight));
            TalkPlate plate = Plate(_talkGroup.transform, "NamePlate", s_nameFill);
            plate.Shape(0f, 26f, 3f, s_nameEdge);
            _namePlate = Place(plate, bottom, new Vector2(0f, 0.5f), new Vector2(TalkLeft + 22f, TalkBottom + TalkHeight), new Vector2(300f, NameHeight));
            _talkName = Tmp(plate.transform, "Name", _tmpSans, 35f, TextAlignmentOptions.MidlineLeft, s_nameInk);
            _talkName.fontStyle = FontStyles.Bold;
            Stretch(_talkName.rectTransform);
            _talkName.rectTransform.offsetMin = new Vector2(26f, 0f);
            _talkText = Tmp(p.transform, "Text", _tmpSans, 35f, TextAlignmentOptions.TopLeft, Color.white);
            _talkText.lineSpacing = 6f;
            Stretch(_talkText.rectTransform);
            _talkText.rectTransform.offsetMin = new Vector2(48f, 24f); _talkText.rectTransform.offsetMax = new Vector2(-170f, -50f);
            // nút tròn ở góc dưới, sáng lên khi câu đã hiện hết
            _nextGroup = Group(p.transform, "Next");
            Place(_nextGroup, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-128f, 46f), new Vector2(64f, 64f));
            Image ring = Img(_nextGroup.transform, "Ring", Disc(96), s_talkEdge), core = Img(_nextGroup.transform, "Core", Disc(96), new Color(0.05f, 0.08f, 0.18f, 1f));
            Place(ring, bottom, bottom, Vector2.zero, new Vector2(64f, 64f)); Place(core, bottom, bottom, new Vector2(0f, 4f), new Vector2(56f, 56f));
            _talkNext = Tmp(_nextGroup.transform, "Key", _tmpSans, 30f, TextAlignmentOptions.Center, Color.white);
            _talkNext.fontStyle = FontStyles.Bold; _talkNext.enableAutoSizing = true; _talkNext.fontSizeMin = 14f; _talkNext.fontSizeMax = 30f; _talkNext.textWrappingMode = TextWrappingModes.NoWrap;
            Place(_talkNext, bottom, bottom, new Vector2(0f, 10f), new Vector2(50f, 44f));

            var c = new Vector2(0.5f, 0.5f);
            _readGroup = Group(_modalLayer, "Read");
            Image shade = Img(_readGroup.transform, "Shade", _white, new Color(0f, 0f, 0f, 0.45f));
            Stretch(shade.rectTransform);
            Image rp = Panel(_readGroup.transform, "Panel");
            Place(rp, c, c, new Vector2(0f, 40f), new Vector2(1120f, 380f));
            _readText = Txt(rp.transform, "Text", _serif, 36, TextAnchor.MiddleCenter, Paper);
            _readText.lineSpacing = 1.2f;
            Stretch(_readText.rectTransform);
            _readText.rectTransform.offsetMin = new Vector2(70f, 50f); _readText.rectTransform.offsetMax = new Vector2(-70f, -40f);
            Text rn = Txt(rp.transform, "Next", _sans, 24, TextAnchor.LowerRight, Gold);
            Place(rn, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 16f), new Vector2(260f, 30f));
            rn.text = "{F} Đóng";

            _bannerGroup = Group(_modalLayer, "Banner");
            Image bs = Img(_bannerGroup.transform, "Shade", _white, new Color(0.03f, 0.02f, 0.06f, 0.72f));
            bs.rectTransform.anchorMin = new Vector2(0f, 0.28f); bs.rectTransform.anchorMax = new Vector2(1f, 0.76f); bs.rectTransform.offsetMin = bs.rectTransform.offsetMax = Vector2.zero;
            _bannerIcon = Img(_bannerGroup.transform, "Icon", null, Color.white);
            Place(_bannerIcon, c, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(160f, 160f));
            _bannerIcon.preserveAspect = true;
            _bannerTitle = Txt(_bannerGroup.transform, "Title", _serif, 64, TextAnchor.MiddleCenter, Gold);
            Place(_bannerTitle, c, c, new Vector2(0f, 20f), new Vector2(1500f, 90f));
            _bannerDesc = Txt(_bannerGroup.transform, "Desc", _sans, 31, TextAnchor.UpperCenter, Paper);
            _bannerDesc.lineSpacing = 1.15f;
            Place(_bannerDesc, c, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1200f, 130f));
            Text bn = Txt(_bannerGroup.transform, "Next", _sans, 24, TextAnchor.MiddleCenter, Dim);
            Place(bn, c, c, new Vector2(0f, -196f), new Vector2(400f, 30f));
            bn.text = "{F} Tiếp tục";
        }

        /// <summary>Hội thoại từng câu; xong thì gọi <paramref name="done"/>.</summary>
        public static void Talk(StoryDialog d, Action done)
        {
            if (s_ui == null || d == null || d.lines == null || d.lines.Length == 0) { done?.Invoke(); return; }
            s_ui._dialog = d;
            s_ui._talkDone = done;
            s_ui._line = -1;
            HushWhisper();
            s_ui._face.Id = null;
            PlayerControl.Set(ControlLock.Dialogue, true);
            AudioDirector.Duck(true);
            HudVisible(false);
            s_ui.NextLine();
        }

        void NextLine()
        {
            _line++;
            _talkFrame = Time.frameCount;
            if (_typing != null) { StopCoroutine(_typing); _typing = null; }
            if (_line >= _dialog.lines.Length)
            {
                Action done = _talkDone;
                _dialog = null;
                _talkDone = null;
                Release();
                done?.Invoke();
                return;
            }
            StoryLine l = _dialog.lines[_line];
            StoryNpc npc = Story.Speaker(l);
            string id = npc != null ? npc.id : "goblin";
            if (_face.Id != id) { SetFace(_face, id); _face.Id = id; }
            _talkName.text = Lang.T(l.who);
            _namePlate.sizeDelta = new Vector2(Mathf.Max(190f, _talkName.GetPreferredValues(_talkName.text).x + 84f), NameHeight);
            _typing = StartCoroutine(Type(_talkText, Story.Keys(l.text), _face, npc, 1f));
        }

        /// <summary>
        /// Gõ từng ký tự: tăng maxVisibleCharacters, cứ vài chữ lại kêu một nốt trong giai điệu của người nói rồi chờ.
        /// Khoảng trắng và dấu câu không kêu; sau dấu câu nghỉ lâu hơn cho ra nhịp nói.
        /// </summary>
        IEnumerator Type(TextMeshProUGUI label, string text, Portrait face, StoryNpc who, float volume)
        {
            StoryTuningSO t = StoryTuningSO.Current;
            bool main = label == _talkText;
            if (main) _typed = false;
            label.text = text;
            label.maxVisibleCharacters = 0;
            label.ForceMeshUpdate();
            int n = label.textInfo.characterCount, spoken = 0, beat = who != null ? Mathf.Max(1, who.beat) : 2;
            string beep = who != null ? who.id : "goblin";
            for (int i = 0; i < n; i++)
            {
                char c = label.textInfo.characterInfo[i].character;
                label.maxVisibleCharacters = i + 1;
                if (char.IsLetterOrDigit(c)) { if (spoken % beat == 0) AudioDirector.Beep(beep, spoken / beat, t.blipVolume * volume); spoken++; }
                bool last = i == n - 1, stop = c == '.' || c == '!' || c == '?' || c == '…', comma = c == ',' || c == ':' || c == ';';
                if (!last && (stop || comma) && label.textInfo.characterInfo[i + 1].character != '.') { face.Pause.waitTime = stop ? t.stopPause : t.commaPause; yield return face.Pause; }
                else { face.Char.waitTime = t.charDelay; yield return face.Char; }
            }
            if (main) { _typed = true; _typing = null; }
        }

        /// <summary>Hiện hết câu ngay.</summary>
        void FinishLine()
        {
            if (_typing != null) { StopCoroutine(_typing); _typing = null; }
            _talkText.maxVisibleCharacters = int.MaxValue;
            _typed = true;
        }

        /// <summary>Đặt hình tĩnh, chân hình nằm sau mép trên tấm nền.</summary>
        static void SetFace(Portrait f, string id)
        {
            f.Img.anchorMin = f.Img.anchorMax = new Vector2(0.5f, 0f);
            f.Img.pivot = Vector2.zero;
            f.Img.anchoredPosition = new Vector2(TalkLeft + 8f, TalkBottom + TalkHeight - FaceSink);
            Sprite s = SpriteBankSO.Frame("face_" + id);
            f.Face.sprite = s;
            f.Face.enabled = s != null;
            if (s != null) f.Img.sizeDelta = s.rect.size * (FaceHeight / s.rect.height);
        }

        /// <summary>Đọc bảng / bia: một khung chữ, bấm F để đóng.</summary>
        public static void Read(string text, Action done)
        {
            if (s_ui == null) { done?.Invoke(); return; }
            s_ui._readText.text = text;
            s_ui._readDone = done;
            s_ui._reading = true;
            s_ui._talkFrame = Time.frameCount;
            PlayerControl.Set(ControlLock.Dialogue, true);
            HudVisible(false);
        }

        /// <summary>Bảng lớn khi nhận kỹ năng, vật phẩm quan trọng.</summary>
        public static void Banner(string title, string desc, string icon)
        {
            if (s_ui == null) return;
            s_ui._bannerTitle.text = title;
            s_ui._bannerDesc.text = desc;
            Sprite s = SpriteBankSO.Frame("prop_" + icon);
            s_ui._bannerIcon.sprite = s;
            s_ui._bannerIcon.enabled = s != null;
            s_ui._bannerTime = 0f;
            s_ui._talkFrame = Time.frameCount;
            PlayerControl.Set(ControlLock.Dialogue, true);
            HudVisible(false);
        }

        void Release()
        {
            if (_dialog != null || _reading || _bannerTime >= 0f) return;
            PlayerControl.Set(ControlLock.Dialogue, false);
            AudioDirector.Duck(false);
            if (!StoryDirector.Playing) HudVisible(true);
        }

        static bool s_press;
        /// <summary>Như bấm phím tiếp tục (test và máy chơi thử dùng).</summary>
        public static void Advance() => s_press = true;

        void UpdateDialogue()
        {
            float dt = Time.unscaledDeltaTime;
            bool menu = _menuOpen;
            _talkGroup.alpha = Mathf.MoveTowards(_talkGroup.alpha, _dialog != null ? 1f : 0f, dt * 6f);
            _readGroup.alpha = Mathf.MoveTowards(_readGroup.alpha, _reading ? 1f : 0f, dt * 6f);
            _bannerGroup.alpha = Mathf.MoveTowards(_bannerGroup.alpha, _bannerTime >= 0f ? 1f : 0f, dt * 4f);
            if (menu) return;
            bool press = (GameInput.Submit || s_press) && Time.frameCount > _talkFrame + 1;
            s_press = false;

            if (_dialog != null)
            {
                _nextGroup.alpha = _typed ? 1f : 0.35f;
                string key = KeyMap.Name(GameAct.Interact);
                if (_talkNext.text != key) _talkNext.text = key;
                if (!press) return;
                if (!_typed) FinishLine();
                else { AudioDirector.Play("ui_move", 0.5f); NextLine(); }
                return;
            }
            if (_reading)
            {
                if (!press) return;
                _reading = false;
                Action done = _readDone;
                _readDone = null;
                AudioDirector.Play("ui_close");
                Release();
                done?.Invoke();
                return;
            }
            if (_bannerTime >= 0f)
            {
                _bannerTime += dt;
                if (_bannerTime < 0.7f || !press) return;
                _bannerTime = -1f;
                Release();
            }
        }
    }
}
