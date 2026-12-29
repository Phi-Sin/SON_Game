using System;
using System.Collections;
using SON.Player;
using SON.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>
    /// Hộp thoại: chân dung lớn (Image) hai bên, chữ TextMeshPro hiện từng ký tự bằng coroutine, mỗi ký tự một tiếng tít.
    /// Đếm theo thời gian thật nên vẫn chạy khi phân cảnh làm chậm game.
    /// </summary>
    public partial class ChapterUI
    {
        /// <summary>Một khung chân dung: 0 bên trái (người đối diện), 1 bên phải (SON, lật mặt vào trong).</summary>
        class Portrait
        {
            // mỗi chỗ gõ chữ có đồng hồ chờ riêng: dùng chung thì hai đoạn chữ chạy cùng lúc sẽ giữ chân nhau
            public readonly WaitForSecondsRealtime Char = new WaitForSecondsRealtime(0.03f), Pause = new WaitForSecondsRealtime(0.2f);
            public RectTransform Root, Img;
            public Image Face, Frame, Glow;
            public string Id;
            public VfxClipSO Clip;
            public bool Used, Open;
            public float Show, Lit, Blink, Hop;
        }

        CanvasGroup _talkGroup; TextMeshProUGUI _talkName, _talkText, _talkNext;
        readonly Portrait[] _faces = new Portrait[2];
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

        void BuildDialogue()
        {
            _tmpSerif = TmpFont("Constantia", "Cambria", "Georgia", "Times New Roman");
            var bottom = new Vector2(0.5f, 0f);
            _talkGroup = Group(_modalLayer, "Talk");
            Image p = Panel(_talkGroup.transform, "Panel");
            Place(p, bottom, bottom, new Vector2(0f, 48f), new Vector2(1200f, 246f));
            for (int i = 0; i < 2; i++)
            {
                var f = _faces[i] = new Portrait();
                float side = i == 0 ? -1f : 1f;
                f.Glow = Img(_talkGroup.transform, "FaceGlow" + i, SpriteBankSO.Frame("fx_glow"), new Color(1f, 0.8f, 0.5f, 0f));
                f.Frame = Panel(_talkGroup.transform, "Face" + i);
                f.Root = Place(f.Frame, bottom, bottom, new Vector2(side * 752f, 48f), new Vector2(284f, 284f));
                Place(f.Glow, bottom, new Vector2(0.5f, 0.5f), new Vector2(side * 752f, 190f), new Vector2(560f, 560f));
                var mask = new GameObject("Mask", typeof(RectTransform)).AddComponent<RectMask2D>();
                mask.transform.SetParent(f.Root, false);
                Stretch((RectTransform)mask.transform);
                ((RectTransform)mask.transform).offsetMin = new Vector2(11f, 11f); ((RectTransform)mask.transform).offsetMax = new Vector2(-11f, -11f);
                Image back = Img(mask.transform, "Back", SpriteBankSO.Frame("fx_glow"), new Color(0.5f, 0.42f, 0.75f, 0.55f));
                Place(back, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(430f, 430f));
                f.Face = Img(mask.transform, "Img", null, Color.white);
                f.Img = f.Face.rectTransform;
            }
            Image plate = Panel(_talkGroup.transform, "NamePlate");
            _namePlate = Place(plate, bottom, new Vector2(0f, 0.5f), new Vector2(-572f, 296f), new Vector2(300f, 62f));
            _talkName = Tmp(plate.transform, "Name", _tmpSerif, 33f, TextAlignmentOptions.Center, Gold);
            Stretch(_talkName.rectTransform);
            _talkText = Tmp(p.transform, "Text", _tmpSans, 33f, TextAlignmentOptions.TopLeft, Paper);
            _talkText.lineSpacing = 8f;
            Stretch(_talkText.rectTransform);
            _talkText.rectTransform.offsetMin = new Vector2(46f, 30f); _talkText.rectTransform.offsetMax = new Vector2(-46f, -48f);
            _talkNext = Tmp(p.transform, "Next", _tmpSans, 25f, TextAlignmentOptions.BottomRight, Gold);
            Place(_talkNext, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 14f), new Vector2(200f, 32f));
            Live(_talkNext, "{F}");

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
            foreach (Portrait f in s_ui._faces) { f.Used = false; f.Id = null; f.Show = 0f; }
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
                AudioDirector.Hush();
                _dialog = null;
                _talkDone = null;
                Release();
                done?.Invoke();
                return;
            }
            StoryLine l = _dialog.lines[_line];
            StoryNpc npc = string.IsNullOrEmpty(l.face) ? Story.Named(l.who) : Story.Npc(l.face);
            bool son = l.who == "SON";
            string id = son ? "son" : npc != null ? npc.id : "goblin";
            int slot = son ? 1 : 0;
            Portrait f = _faces[slot];
            if (f.Id != id) { SetFace(f, id, son); f.Id = id; f.Show = 0f; }
            f.Used = true;
            f.Hop = 1f;
            _faces[1 - slot].Open = false;
            _talkName.text = Lang.T(l.who);
            float w = Mathf.Max(200f, _talkName.GetPreferredValues(l.who).x + 64f);
            _namePlate.sizeDelta = new Vector2(w, 62f);
            _namePlate.anchoredPosition = new Vector2(son ? 572f - w : -572f, 296f);
            // có lồng tiếng thì tiếng tít lùi xuống làm nền
            float speech = AudioDirector.Speak(VoiceKey(_dialog.id, _line));
            _typing = StartCoroutine(Type(_talkText, Story.Keys(l.text), f, npc != null && npc.voice > 0f ? npc.voice : son ? 0.92f : 0.42f, speech > 0f ? 0.3f : 1f));
        }

        /// <summary>Tên file lồng tiếng của một câu trong đoạn thoại: <c>oru_1_l0</c>.</summary>
        public static string VoiceKey(string dialog, int line) => (dialog + "_l" + line).ToLowerInvariant();

        /// <summary>
        /// Gõ từng ký tự: tăng maxVisibleCharacters, kêu một tiếng tít bằng AudioSource.PlayOneShot rồi chờ.
        /// Khoảng trắng và dấu câu không kêu; sau dấu câu nghỉ lâu hơn cho ra nhịp nói.
        /// </summary>
        IEnumerator Type(TextMeshProUGUI label, string text, Portrait face, float pitch, float volume)
        {
            StoryTuningSO t = StoryTuningSO.Current;
            bool main = label == _talkText;
            if (main) _typed = false;
            label.text = text;
            label.maxVisibleCharacters = 0;
            label.ForceMeshUpdate();
            int n = label.textInfo.characterCount, spoken = 0;
            for (int i = 0; i < n; i++)
            {
                char c = label.textInfo.characterInfo[i].character;
                label.maxVisibleCharacters = i + 1;
                bool voice = char.IsLetterOrDigit(c);
                if (voice && spoken++ % t.blipEvery == 0) AudioDirector.Blip(pitch + UnityEngine.Random.Range(-t.blipJitter, t.blipJitter), t.blipVolume * volume);
                face.Open = voice && spoken % 6 < 3;
                bool last = i == n - 1, stop = c == '.' || c == '!' || c == '?' || c == '…', comma = c == ',' || c == ':' || c == ';';
                if (!last && (stop || comma) && label.textInfo.characterInfo[i + 1].character != '.') { face.Pause.waitTime = stop ? t.stopPause : t.commaPause; yield return face.Pause; }
                else { face.Char.waitTime = t.charDelay; yield return face.Char; }
            }
            face.Open = false;
            if (main) { _typed = true; _typing = null; }
        }

        /// <summary>Hiện hết câu ngay.</summary>
        void FinishLine()
        {
            if (_typing != null) { StopCoroutine(_typing); _typing = null; }
            _talkText.maxVisibleCharacters = int.MaxValue;
            foreach (Portrait f in _faces) f.Open = false;
            _typed = true;
        }

        static void SetFace(Portrait f, string id, bool flip)
        {
            f.Clip = SpriteBankSO.Get("face_" + id);
            f.Blink = 2f;
            f.Img.anchorMin = f.Img.anchorMax = new Vector2(0.5f, 0.5f);
            f.Img.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
            f.Img.anchoredPosition = Vector2.zero;
            if (f.Clip != null) { f.Face.sprite = f.Clip.frames[0]; f.Img.pivot = new Vector2(0.5f, 0.5f); f.Img.sizeDelta = new Vector2(262f, 262f); return; }
            Sprite giant = ColossusBoss.Current != null ? ColossusBoss.Current.HeadSprite : null;
            if (giant != null)
            {
                f.Face.sprite = giant;
                f.Img.pivot = new Vector2(0.5f, 0.42f);
                f.Img.sizeDelta = giant.rect.size * (460f / giant.rect.width);
                return;
            }
            // boss chỉ có hình toàn thân: cắt lấy phần đầu
            Sprite s = SpriteBankSO.Frame("goblin_roar");
            f.Face.sprite = s;
            if (s == null) return;
            float d = s.pixelsPerUnit / 16f;
            f.Img.sizeDelta = s.rect.size * (1.35f / d);
            f.Img.pivot = new Vector2(330f * d / s.rect.width, 270f * d / s.rect.height);
        }

        void TickFaces(float dt)
        {
            int speaking = _dialog != null && _line >= 0 && _line < _dialog.lines.Length && _dialog.lines[_line].who == "SON" ? 1 : 0;
            for (int i = 0; i < 2; i++)
            {
                Portrait f = _faces[i];
                f.Show = Mathf.MoveTowards(f.Show, f.Used ? 1f : 0f, dt * 5f);
                f.Lit = Mathf.MoveTowards(f.Lit, i == speaking ? 1f : 0f, dt * 5f);
                f.Hop = Mathf.MoveTowards(f.Hop, 0f, dt * 4f);
                float a = Mathf.SmoothStep(0f, 1f, f.Show), side = i == 0 ? -1f : 1f, tone = Mathf.Lerp(0.42f, 1f, f.Lit);
                if (f.Root.gameObject.activeSelf != a > 0f) f.Root.gameObject.SetActive(a > 0f);
                f.Root.anchoredPosition = new Vector2(side * (752f + 90f * (1f - a)), 48f + 12f * Mathf.Sin(f.Hop * Mathf.PI));
                f.Root.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, f.Lit);
                f.Frame.color = new Color(tone, tone, tone, a);
                f.Face.color = new Color(tone, tone, tone, a);
                f.Glow.color = new Color(1f, 0.78f, 0.5f, 0.28f * a * f.Lit);
                if (f.Clip == null) continue;
                f.Blink -= dt;
                if (f.Blink < -0.12f) f.Blink = 1.8f + Mathf.Repeat(Time.unscaledTime * 1.7f, 2.6f);
                bool open = f.Open || (_typed && i == speaking && AudioDirector.Speaking && Mathf.Repeat(Time.unscaledTime, 0.24f) < 0.12f);
                Sprite s = f.Clip.frames[Mathf.Min(f.Clip.frames.Length - 1, open ? 1 : f.Blink < 0f ? 2 : 0)];
                if (f.Face.sprite != s) f.Face.sprite = s;
            }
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
            if (_talkGroup.alpha > 0f) TickFaces(dt);
            if (menu) return;
            bool press = (GameInput.Submit || s_press) && Time.frameCount > _talkFrame + 1;
            s_press = false;

            if (_dialog != null)
            {
                _talkNext.enabled = _typed && Mathf.Repeat(Time.unscaledTime, 0.9f) < 0.6f;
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
