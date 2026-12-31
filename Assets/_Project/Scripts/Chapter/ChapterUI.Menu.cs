using System;
using System.Text;
using SON.Core;
using SON.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    public partial class ChapterUI
    {
        const int MaxItems = 14;
        CanvasGroup _menuGroup, _titleLogo;
        Image _menuShade, _menuPanel, _mark;
        Text _menuTitle, _menuBody, _menuFoot;
        readonly Text[] _items = new Text[MaxItems];
        int _count, _sel;
        bool _menuOpen;
        float _mouseX, _mouseY;
        Func<int, string> _label;
        Action<int> _pick;
        Action<int, int> _adjust;
        Action _cancel;
        int _menuFrame;
        float _markTime;
        bool _left;

        public static bool MenuOpen => s_ui != null && (s_ui._menuOpen || s_ui._craftOpen || s_ui._mapOpen);
        /// <summary>Bản đồ vừa đóng trong khung này: phím đóng không được mở lại bản đồ hay menu tạm dừng.</summary>
        public static bool MapJustClosed => s_ui != null && s_ui._mapClosed == Time.frameCount;

        void BuildMenu()
        {
            _menuGroup = Group(_modalLayer, "Menu");
            _menuShade = Img(_menuGroup.transform, "Shade", _white, new Color(0.03f, 0.02f, 0.06f, 0.66f));
            Stretch(_menuShade.rectTransform);
            _menuPanel = Panel(_menuGroup.transform, "Panel");
            _menuTitle = Txt(_menuGroup.transform, "Title", _serif, 58, TextAnchor.MiddleCenter, Gold);
            _menuBody = Txt(_menuGroup.transform, "Body", _sans, 27, TextAnchor.UpperLeft, Paper);
            _menuBody.lineSpacing = 1.15f;
            _menuFoot = Txt(_menuGroup.transform, "Foot", _sans, 23, TextAnchor.MiddleCenter, Dim);
            Place(_menuFoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1600f, 34f));
            for (int i = 0; i < MaxItems; i++) { _items[i] = Txt(_menuGroup.transform, "Item" + i, _serif, 38, TextAnchor.MiddleLeft, Paper); Rim(_items[i]); }
            _mark = Img(_menuGroup.transform, "Mark", SpriteBankSO.Frame("fx_ui_mark"), Color.white);

            _titleLogo = Group(_modalLayer, "Logo");
            // dải tối bên trái để chữ luôn dễ đọc trên mọi khung cảnh
            var shade = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int x = 0; x < 64; x++) { float k = 1f - x / 63f; shade.SetPixel(x, 0, new Color(0.03f, 0.025f, 0.06f, 0.86f * k * k * (3f - 2f * k))); }
            shade.Apply();
            Image veil = Img(_titleLogo.transform, "Veil", Sprite.Create(shade, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f)), Color.white);
            veil.rectTransform.anchorMin = Vector2.zero; veil.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            veil.rectTransform.offsetMin = veil.rectTransform.offsetMax = Vector2.zero;
            Text logo = Txt(_titleLogo.transform, "SON", _serif, 250, TextAnchor.MiddleLeft, Paper);
            Place(logo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -90f), new Vector2(1000f, 280f));
            logo.text = "SON";
            var glow = logo.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(0.96f, 0.5f, 0.2f, 0.55f); glow.effectDistance = new Vector2(4f, 4f);
            Text sub = Txt(_titleLogo.transform, "Sub", _sans, 32, TextAnchor.MiddleLeft, Gold);
            Place(sub, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(166f, -366f), new Vector2(1000f, 44f));
            Realm here = Realms.Of(WorldState.HasSave ? WorldState.Data.area : "");
            sub.text = here.Subtitle + " · " + here.Title;
            _titleLogo.transform.SetAsFirstSibling(); // dải tối nằm dưới các dòng menu, không đè lên chữ
        }

        void Open(string title, string body, int count, Func<int, string> label, Action<int> pick, Action cancel, Action<int, int> adjust = null, bool left = false, int start = 0, float width = 900f)
        {
            _menuOpen = true;
            _left = left;
            _count = Mathf.Min(count, MaxItems);
            _label = label; _pick = pick; _cancel = cancel; _adjust = adjust;
            _sel = Mathf.Clamp(start, 0, _count - 1);
            _menuFrame = Time.frameCount;
            _menuTitle.text = title;
            _menuBody.text = body ?? "";
            _menuPanel.enabled = !left;
            _menuShade.enabled = !left;
            float lineH = _count > 9 ? 50f : 62f;
            var c = new Vector2(0.5f, 0.5f);
            if (left)
            {
                var a = new Vector2(0f, 1f);
                for (int i = 0; i < _count; i++) Place(_items[i], a, new Vector2(0f, 0.5f), new Vector2(210f, -500f - i * 70f), new Vector2(820f, 60f));
                _menuFoot.text = "";
            }
            else
            {
                Place(_menuBody, c, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(width - 140f, 10f));
                float bodyH = string.IsNullOrEmpty(body) ? 0f : _menuBody.preferredHeight + 26f;
                float h = 170f + bodyH + _count * lineH + 20f, top = h * 0.5f;
                Place(_menuPanel, c, c, Vector2.zero, new Vector2(width, h));
                Place(_menuTitle, c, new Vector2(0.5f, 1f), new Vector2(0f, top - 34f), new Vector2(width - 80f, 74f));
                Place(_menuBody, c, new Vector2(0.5f, 1f), new Vector2(0f, top - 124f), new Vector2(width - 140f, bodyH));
                for (int i = 0; i < _count; i++) Place(_items[i], c, new Vector2(0.5f, 0.5f), new Vector2(40f, top - 150f - bodyH - i * lineH), new Vector2(width - 220f, lineH));
                _menuFoot.text = "{MOVE} hoặc chuột để chọn   ·   {OK} để xác nhận   ·   {ESC} để quay lại";
            }
            _menuTitle.enabled = !left;
            _menuBody.enabled = !left && !string.IsNullOrEmpty(body);
            for (int i = 0; i < MaxItems; i++) { _items[i].enabled = i < _count; _items[i].fontSize = _count > 9 ? 31 : 38; }
            RefreshItems();
        }

        void Close() { _menuOpen = false; _menuFrame = Time.frameCount; }

        void RefreshItems()
        {
            for (int i = 0; i < _count; i++)
            {
                _items[i].text = _label(i);
                _items[i].color = i == _sel ? Gold : Paper;
            }
            RectTransform r = _items[_sel].rectTransform;
            _mark.rectTransform.anchorMin = r.anchorMin; _mark.rectTransform.anchorMax = r.anchorMax; _mark.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            float x = _left ? r.anchoredPosition.x - 36f : r.anchoredPosition.x - r.sizeDelta.x * 0.5f - 34f;
            _mark.rectTransform.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
            _mark.rectTransform.sizeDelta = new Vector2(44f, 44f);
        }

        void UpdateMenu()
        {
            float dt = Time.unscaledDeltaTime;
            _menuGroup.alpha = Mathf.MoveTowards(_menuGroup.alpha, _menuOpen ? 1f : 0f, dt * 7f);
            if (!_menuOpen) return;
            if (KeyMap.Waiting) return;
            _markTime += dt;
            Sprite m = SpriteBankSO.Frame("fx_ui_mark", (int)(_markTime * 6f) % 4);
            if (m != null) _mark.sprite = m;
            if (Time.frameCount <= _menuFrame + 1) return;

            int s = _sel;
            if (GameInput.Up) s = (s + _count - 1) % _count;
            if (GameInput.Down) s = (s + 1) % _count;
            bool click = false;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                bool moved = Mathf.Abs(mp.x - _mouseX) + Mathf.Abs(mp.y - _mouseY) > 1f;
                _mouseX = mp.x; _mouseY = mp.y;
                for (int i = 0; i < _count; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(_items[i].rectTransform, mp)) { if (moved) s = i; click = GameInput.Click && s == i; }
            }
            if (s != _sel) { _sel = s; AudioDirector.Play("ui_move", 0.7f); RefreshItems(); }
            if (_adjust != null)
            {
                int d = (GameInput.Right ? 1 : 0) - (GameInput.Left ? 1 : 0);
                if (d != 0) { _adjust(_sel, d); AudioDirector.Play("ui_move", 0.7f); RefreshItems(); }
            }
            if (GameInput.MenuSubmit || click)
            {
                AudioDirector.Play("ui_confirm");
                Action<int> pick = _pick;
                pick?.Invoke(_sel);
                if (_menuOpen) RefreshItems();
            }
            else if (GameInput.Cancel && _cancel != null) { AudioDirector.Play("ui_close"); _cancel(); }
        }

        /// <summary>Hộp chọn chung (lò rèn, xác nhận). Hủy = lựa chọn cuối.</summary>
        public static void Choose(string title, string body, string[] options, Action<int> done, int start = 0)
        {
            ChapterUI u = s_ui;
            if (u == null) return;
            PlayerControl.Set(ControlLock.Menu, true);
            void End(int i) { u.Close(); PlayerControl.Set(ControlLock.Menu, false); done?.Invoke(i); }
            u.Open(title, body, options.Length, i => options[i], End, () => End(options.Length - 1), null, false, start);
        }

        // ---------- menu chờ ----------

        public static void ShowTitle()
        {
            ChapterUI u = s_ui;
            if (u == null) return;
            u._titleLogo.alpha = 1f;
            HudVisible(false, true);
            bool save = WorldState.HasSave;
            string[] o = save ? new[] { "Tiếp tục", "Chơi mới", "Chọn khu (bản thử)", "Cài đặt", "Thoát" } : new[] { "Chơi mới", "Chọn khu (bản thử)", "Cài đặt", "Thoát" };
            u.Open("", null, o.Length, i => o[i], i =>
            {
                int k = save ? i : i + 1;
                switch (k)
                {
                    case 0: HideTitle(); GameFlow.Continue(); break;
                    case 1:
                        if (!save) { HideTitle(); GameFlow.NewGame(); break; }
                        u._titleLogo.alpha = 0f;
                        u.Open("Chơi mới?", "Bản lưu hiện tại sẽ bị thay thế khi SON chạm Đài Hoa Nhụy đầu tiên.", 2, q => q == 0 ? "Bắt đầu lại từ đầu" : "Quay lại", q => { if (q == 0) { HideTitle(); GameFlow.NewGame(); } else ShowTitle(); }, ShowTitle, null, false, 1);
                        break;
                    case 2: u._titleLogo.alpha = 0f; u.AreaPick(ShowTitle); break;
                    case 3: u._titleLogo.alpha = 0f; u.Settings(ShowTitle); break;
                    case 4: GameFlow.Quit(); break;
                }
            }, null, null, true);
        }

        /// <summary>Đóng menu chờ (gọi thừa cũng không sao).</summary>
        public static void HideTitle() { if (s_ui == null) return; if (s_ui._menuOpen) s_ui.Close(); s_ui._titleLogo.alpha = 0f; }

        void AreaPick(Action back)
        {
            // danh sách dài hơn một trang nên chọn chương trước, rồi chọn khu trong chương
            Open("Chọn chương", "Dành cho lúc thử game: vào thẳng một khu với đủ kỹ năng của đoạn đó. Không đụng tới bản lưu cho tới khi chạm đài hoa.", Realms.All.Length + 1,
                i => i < Realms.All.Length ? Realms.All[i].Subtitle + "   " + Realms.All[i].Title : "Quay lại", i => { if (i < Realms.All.Length) StartPick(i, back); else back(); }, back, null, false, 0, 1000f);
        }

        void StartPick(int realm, Action back)
        {
            GameFlow.TestStart[] list = Array.FindAll(GameFlow.TestStarts, t => Realms.ChapterOf(t.Area, t.Flags) == realm + 1);
            Open(Realms.All[realm].Title, null, list.Length + 1, i => i < list.Length ? list[i].Label : "Quay lại",
                i => { if (i < list.Length) { HideTitle(); GameFlow.StartAt(list[i]); } else AreaPick(back); }, () => AreaPick(back));
        }

        // ---------- cài đặt ----------

        static string Meter(float v)
        {
            int n = Mathf.RoundToInt(v * 10f);
            var b = new StringBuilder(24);
            for (int i = 0; i < 10; i++) b.Append(i < n ? '■' : '□');
            return b.ToString();
        }

        int _beepDemo;
        void Settings(Action back, int start = 0)
        {
            Open("Cài đặt", null, 9, i => i switch
            {
                0 => "Âm lượng chung      " + Meter(AudioDirector.Master),
                1 => "Nhạc nền                 " + Meter(AudioDirector.MusicVolume),
                2 => "Hiệu ứng                 " + Meter(AudioDirector.SfxVolume),
                3 => "Tiếng tít lời thoại    " + Meter(AudioDirector.TalkVolume),
                4 => "Rung màn hình       " + (ScreenShake.Enabled ? "Bật" : "Tắt"),
                5 => "Toàn màn hình       " + (Screen.fullScreen ? "Bật" : "Tắt"),
                6 => "Phím điều khiển",
                7 => "Ngôn ngữ      " + (Lang.English ? "English" : "Tiếng Việt"),
                _ => "Quay lại",
            }, i =>
            {
                if (i == 4) ScreenShake.Enabled = !ScreenShake.Enabled;
                else if (i == 5) Screen.fullScreen = !Screen.fullScreen;
                else if (i == 6) Controls(() => Settings(back, 6));
                else if (i == 7) Lang.English = !Lang.English;
                else if (i == 8) { PlayerPrefs.Save(); back(); }
            }, () => { PlayerPrefs.Save(); back(); }, (i, d) =>
            {
                if (i == 0) AudioDirector.Master += d * 0.1f;
                else if (i == 1) AudioDirector.MusicVolume += d * 0.1f;
                else if (i == 2) AudioDirector.SfxVolume += d * 0.1f;
                else if (i == 3) { AudioDirector.TalkVolume += d * 0.1f; AudioDirector.RefreshVolumes(); AudioDirector.Beep("lep", _beepDemo++, StoryTuningSO.Current.blipVolume); }
                else if (i == 4) ScreenShake.Enabled = d > 0;
                else if (i == 7) Lang.English = !Lang.English;
                AudioDirector.RefreshVolumes();
            }, false, start, 1040f);
        }

        // ---------- đổi phím ----------

        static readonly GameAct[] s_moveActs = { GameAct.Left, GameAct.Right, GameAct.Up, GameAct.Down, GameAct.Jump, GameAct.Dash, GameAct.Grab, GameAct.Bash };
        static readonly GameAct[] s_fightActs = { GameAct.Attack, GameAct.Skill, GameAct.Ultimate, GameAct.Swap, GameAct.Flask, GameAct.Tool1, GameAct.Tool2, GameAct.Tool3, GameAct.Tool4, GameAct.Interact, GameAct.Map, GameAct.Ask };

        void Controls(Action back, int start = 0) => Open("Phím điều khiển",
            "Chọn một việc rồi bấm phím mới. Bấm {ESC} khi đang chờ thì giữ phím cũ. Hai việc trùng phím sẽ đổi chỗ cho nhau.\n" +
            "{S} + {SPACE}  tụt qua bệ mỏng          {PAUSE}  tạm dừng          Chuột trái cũng là đánh",
            4, i => i switch { 0 => "Di chuyển", 1 => "Chiến đấu và đồ nghề", 2 => "Về phím mặc định", _ => "Quay lại" }, i =>
            {
                if (i < 2) Rebind(i == 0 ? s_moveActs : s_fightActs, i == 0 ? "Di chuyển" : "Chiến đấu và đồ nghề", () => Controls(back, i));
                else if (i == 2) { KeyMap.ResetAll(); Toast("Đã trả mọi phím về mặc định"); }
                else back();
            }, back, null, false, start, 1240f);

        void Rebind(GameAct[] acts, string title, Action back, int start = 0)
        {
            bool pad = KeyMap.Pad;
            GameAct[] list = Array.FindAll(acts, a => KeyMap.CanRebind(a, pad));
            int wait = -1;
            Open(title + (pad ? "  ·  tay cầm" : "  ·  bàn phím"), null, list.Length + 1,
                i => i >= list.Length ? "Quay lại" : KeyLine(list[i], pad, wait == i),
                i =>
                {
                    if (i >= list.Length) { back(); return; }
                    wait = i;
                    KeyMap.Listen(list[i], pad, () => { wait = -1; _menuFrame = Time.frameCount; if (_menuOpen) RefreshItems(); });
                }, back, null, false, start, 1000f);
        }

        static string KeyLine(GameAct a, bool pad, bool wait)
        {
            string name = KeyMap.Name(a, out Color c, pad);
            return wait ? KeyMap.Label(a) + "      <color=#ffffff>bấm phím mới...</color>" : KeyMap.Label(a) + "      <color=#" + ColorUtility.ToHtmlStringRGB(c) + "><b>[" + name + "]</b></color>";
        }

        // ---------- tạm dừng ----------

        public static void Pause()
        {
            ChapterUI u = s_ui;
            if (u == null || u._menuOpen) return;
            TimeScaleService.Paused = true;
            PlayerControl.Set(ControlLock.Menu, true);
            AudioDirector.Duck(true);
            AudioDirector.Play("ui_open");
            u.PauseMenu();
        }

        void PauseMenu()
        {
            string[] o = { "Tiếp tục", "Trang bị và túi đồ", "Bản đồ", "Sổ tay", "Cài đặt", "Về đền gần nhất", "Về menu chờ" };
            Open("Tạm dừng", QuestLog(false), o.Length, i => o[i], i =>
            {
                switch (i)
                {
                    case 0: Unpause(); break;
                    case 1: Close(); OpenCraft(CraftMode.View, () => { PlayerControl.Set(ControlLock.Menu, true); PauseMenu(); }); break;
                    case 2: Close(); OpenMap(PauseMenu); break;
                    case 3: Journal(); break;
                    case 4: Settings(PauseMenu); break;
                    case 5: Unpause(); GameFlow.ReturnToSave(); break;
                    case 6: Unpause(); GameFlow.ToTitle(); break;
                }
            }, Unpause);
        }

        void Unpause()
        {
            Close();
            TimeScaleService.Paused = false;
            PlayerControl.Set(ControlLock.Menu, false);
            AudioDirector.Duck(false);
        }

        /// <summary>Sổ tay: việc đang làm ở trang đầu, việc đã xong và từng Mảnh Hồi Ức ở trang riêng để không tràn khung.</summary>
        void Journal()
        {
            int read = Story.MemoriesRead;
            string[] o = { "Việc đã xong", "Mảnh Hồi Ức  " + read + "/" + Story.Memories, "Quay lại" };
            Open("Sổ tay", QuestLog(true), 3, i => o[i], i =>
            {
                if (i == 0) Open("Việc đã xong", DoneLog(), 1, _ => "Quay lại", _ => Journal(), Journal, null, false, 0, 1240f);
                else if (i == 1) Memory(1, 0);
                else PauseMenu();
            }, PauseMenu, null, false, 0, 1240f);
        }

        void Memory(int at, int sel)
        {
            int n = Story.Memories;
            at = (at - 1 + n) % n + 1;
            string text = WorldState.Has("stele_" + at) ? "<color=#c8b8f0>" + Story.Text("stele" + at) + "</color>" : "<color=#9e94a8>Mảnh này còn nằm đâu đó. Mở bản đồ để xem khu nào còn thiếu bia.</color>";
            Open("Mảnh Hồi Ức  " + at + "/" + n, text, 3, i => i == 0 ? "Mảnh sau" : i == 1 ? "Mảnh trước" : "Quay lại", i => { if (i == 2) Journal(); else Memory(at + (i == 0 ? 1 : -1), i); }, Journal, null, false, sel, 1240f);
        }

        static string DoneLog()
        {
            var b = new StringBuilder(512);
            foreach (StoryQuest q in Story.File.quests)
                if (Story.Started(q) && Story.CurrentStep(q) < 0) b.Append(b.Length > 0 ? "   ·   " : "").Append(q.title);
            return b.Length == 0 ? "Chưa xong việc nào. Không sao, còn sớm." : "<color=#8fce7a>" + b + "</color>";
        }

        static readonly string[] s_titles = { "dew_kim", "dew_moc", "dew_tho", "dew_thuy", "dew_hoa", "den_done", "cancu_done" };
        /// <summary>Danh hiệu nhận được từ năm Thử Thách Đền.</summary>
        static string Titles()
        {
            var b = new StringBuilder(128);
            foreach (string f in s_titles) if (WorldState.Has(f)) b.Append(b.Length > 0 ? "  ·  " : "").Append(Story.Text("title." + f));
            return b.ToString();
        }

        static string QuestLog(bool full)
        {
            var b = new StringBuilder(512);
            StoryQuest[] qs = Story.File.quests;
            if (qs == null) return "";
            foreach (StoryQuest q in qs)
            {
                if (!Story.Started(q)) continue;
                int cur = Story.CurrentStep(q);
                if (cur < 0) continue;
                b.Append("<color=#ffd36a>◆ ").Append(q.title).Append("</color>");
                b.Append("   ").Append(q.steps[cur].text).Append(string.IsNullOrEmpty(q.giver) ? "" : "  <color=#9e94a8>(" + q.giver + ")</color>");
                b.Append('\n');
            }
            if (!full) return b.ToString();
            string titles = Titles();
            if (titles.Length > 0) b.Append("<color=#ffd36a>Danh hiệu:</color> ").Append(titles).Append('\n');
            b.Append('\n');
            int t = Mathf.RoundToInt(WorldState.Data.playTime);
            b.Append("Thời gian chơi: ").Append(t / 60).Append(" phút ").Append(t % 60).Append(" giây   ·   Ngã xuống: ").Append(WorldState.Data.deaths).Append(" lần   ·   Vũ khí: Bậc ").Append(WorldState.Data.Weapon(WorldState.Data.melee)?.tier ?? 1);
            return b.ToString();
        }

        // ---------- dịch chuyển giữa các đài, kết chương ----------

        public static void ShrineTravel(string[] labels, Action<int> go)
        {
            ChapterUI u = s_ui;
            PlayerControl.Set(ControlLock.Menu, true);
            void End() { u.Close(); PlayerControl.Set(ControlLock.Menu, false); }
            u.Open("Dịch chuyển", null, labels.Length + 1, i => i < labels.Length ? labels[i] : "Ở lại", i => { End(); if (i < labels.Length) go(i); }, End);
        }

        public static void ChapterEnd(Realm realm)
        {
            SaveData d = WorldState.Data;
            int t = Mathf.RoundToInt(d.playTime);
            string body = $"{realm.EndText}\n\nCánh hoa đã sáng: {Realms.Petals}/5\nThời gian: {t / 60} phút {t % 60} giây\nNgã xuống: {d.deaths} lần\nMảnh Hồi Ức: {Story.MemoriesRead}/{Story.Memories}\nBình Nhựa Hoa: {d.flaskMax}\nVũ khí: Bậc {d.Weapon(d.melee)?.tier ?? 1}";
            Choose("Hết " + realm.Subtitle, body, new[] { "Ở lại đi tiếp", "Về menu chờ" }, i => { if (i == 1) GameFlow.ToTitle(); });
        }
    }
}
