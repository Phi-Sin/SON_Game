using System;
using SON.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    public partial class ChapterUI
    {
        CanvasGroup _talkGroup; Text _talkName, _talkText, _talkNext; Image _talkFace; RectTransform _talkFaceRt;
        StoryDialog _dialog; int _line; float _typed; string _full = ""; Action _talkDone; int _talkFrame;

        CanvasGroup _readGroup; Text _readText; Action _readDone; bool _reading;
        CanvasGroup _bannerGroup; Text _bannerTitle, _bannerDesc; Image _bannerIcon; float _bannerTime = -1f;

        public static bool Talking => s_ui != null && (s_ui._dialog != null || s_ui._reading || s_ui._bannerTime >= 0f);

        void BuildDialogue()
        {
            var bottom = new Vector2(0.5f, 0f);
            _talkGroup = Group(_modalLayer, "Talk");
            Image p = Panel(_talkGroup.transform, "Panel");
            Place(p, bottom, bottom, new Vector2(0f, 56f), new Vector2(1320f, 250f));
            Image frame = Panel(p.transform, "Face");
            Place(frame, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(200f, 200f));
            var mask = new GameObject("Mask", typeof(RectTransform)).AddComponent<RectMask2D>();
            mask.transform.SetParent(frame.transform, false);
            Stretch((RectTransform)mask.transform);
            ((RectTransform)mask.transform).offsetMin = new Vector2(10f, 10f); ((RectTransform)mask.transform).offsetMax = new Vector2(-10f, -10f);
            _talkFace = Img(mask.transform, "Img", null, Color.white);
            _talkFaceRt = _talkFace.rectTransform;
            _talkName = Txt(p.transform, "Name", _serif, 34, TextAnchor.UpperLeft, Gold);
            Place(_talkName, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(256f, -22f), new Vector2(900f, 44f));
            _talkText = Txt(p.transform, "Text", _sans, 31, TextAnchor.UpperLeft, Paper);
            _talkText.lineSpacing = 1.1f;
            Place(_talkText, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(256f, -76f), new Vector2(1010f, 150f));
            _talkNext = Txt(p.transform, "Next", _sans, 24, TextAnchor.LowerRight, Gold);
            Place(_talkNext, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 16f), new Vector2(200f, 30f));
            _talkNext.text = "[F]";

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
            rn.text = "[F] Đóng";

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
            bn.text = "[F] Tiếp tục";
        }

        /// <summary>Hội thoại từng câu; xong thì gọi <paramref name="done"/>.</summary>
        public static void Talk(StoryDialog d, Action done)
        {
            if (s_ui == null || d == null || d.lines == null || d.lines.Length == 0) { done?.Invoke(); return; }
            s_ui._dialog = d;
            s_ui._talkDone = done;
            s_ui._line = -1;
            PlayerControl.Set(ControlLock.Dialogue, true);
            AudioDirector.Duck(true);
            HudVisible(false);
            s_ui.NextLine();
        }

        void NextLine()
        {
            _line++;
            _talkFrame = Time.frameCount;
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
            _full = l.text;
            _typed = 0f;
            _talkName.text = l.who;
            _talkText.text = "";
            Face(l.who);
            AudioDirector.Play("ui_talk", 0.7f);
        }

        void Face(string who)
        {
            string clip = who == "SON" ? "son_idle" : who == "Kiem" ? "npc_kiem_idle" : who == "Goblin Thép" ? "goblin_roar" : "npc_oru_talk";
            Sprite s = SpriteBankSO.Frame(clip);
            _talkFace.sprite = s;
            if (s == null) return;
            bool boss = clip == "goblin_roar";
            float d = s.pixelsPerUnit / 16f, z = (boss ? 1f : 5f) / d; // mốc dưới đây tính theo hình 16 px mỗi đơn vị
            // đưa phần đầu nhân vật vào giữa khung
            Vector2 head = boss ? new Vector2(330f, 270f) * d : who == "SON" ? new Vector2(s.pivot.x, s.pivot.y + 44f * d) : new Vector2(s.pivot.x, s.pivot.y + (who == "Kiem" ? 44f : 42f) * d);
            _talkFaceRt.sizeDelta = s.rect.size * z;
            _talkFaceRt.pivot = new Vector2(head.x / s.rect.width, head.y / s.rect.height);
            _talkFaceRt.anchorMin = _talkFaceRt.anchorMax = new Vector2(0.5f, 0.5f);
            _talkFaceRt.anchoredPosition = Vector2.zero;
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
            HudVisible(true);
        }

        void UpdateDialogue()
        {
            float dt = Time.unscaledDeltaTime;
            bool menu = _menuOpen;
            _talkGroup.alpha = Mathf.MoveTowards(_talkGroup.alpha, _dialog != null ? 1f : 0f, dt * 6f);
            _readGroup.alpha = Mathf.MoveTowards(_readGroup.alpha, _reading ? 1f : 0f, dt * 6f);
            _bannerGroup.alpha = Mathf.MoveTowards(_bannerGroup.alpha, _bannerTime >= 0f ? 1f : 0f, dt * 4f);
            if (menu) return;
            bool press = GameInput.Submit && Time.frameCount > _talkFrame + 1;

            if (_dialog != null)
            {
                int before = (int)_typed;
                _typed = Mathf.Min(_full.Length, _typed + dt * 52f);
                if ((int)_typed != before || _talkText.text.Length == 0) _talkText.text = _full.Substring(0, (int)_typed);
                _talkNext.enabled = _typed >= _full.Length && Mathf.Repeat(Time.unscaledTime, 0.9f) < 0.6f;
                if (!press) return;
                if (_typed < _full.Length) { _typed = _full.Length; _talkText.text = _full; }
                else NextLine();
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
