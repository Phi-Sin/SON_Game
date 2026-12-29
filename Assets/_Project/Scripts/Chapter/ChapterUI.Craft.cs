using System;
using System.Text;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>
    /// Màn chế tạo: lưới ô bên trái (vũ khí, giáp, đồ nghề, túi), chi tiết bên phải (bậc hiện tại → bậc kế, chỉ số, nguyên liệu còn thiếu
    /// và tìm ở đâu). Ba chế độ: xem ở menu tạm dừng, lò rèn của Kiem, đền phép (thêm khảm nguyên tố).
    /// </summary>
    public partial class ChapterUI
    {
        public enum CraftMode { View, Forge, Shrine }

        const int CraftTiles = 48, CraftCosts = 5;
        static readonly string[] CraftTabs = { "Vũ khí", "Giáp", "Thuốc và bẫy", "Túi đồ", "Ấn" };
        const int SealTab = 4;
        static readonly ElementType[] SealOrder = { ElementType.Kim, ElementType.Moc, ElementType.Tho, ElementType.Thuy, ElementType.Hoa };
        /// <summary>Màu khung của ba bậc ấn, mượn từ bảy màu bậc.</summary>
        static readonly int[] SealFrame = { 1, 2, 4, 6 };
        CanvasGroup _craftGroup;
        bool _craftOpen;
        CraftMode _craftMode;
        Action _craftDone;
        int _craftTab, _craftSel, _craftCount, _craftCols, _craftFrame;
        float _craftSize, _craftFlash, _craftPunch, _craftDenied;
        readonly ItemTile[] _craftTiles = new ItemTile[CraftTiles];
        readonly Text[] _craftTabText = new Text[5];
        readonly ItemTile[] _craftCost = new ItemTile[CraftCosts];
        readonly Text[] _craftCostText = new Text[CraftCosts];
        ItemTile _craftNow, _craftNext;
        Text _craftName, _craftTier, _craftBody, _craftArrow, _craftFoot, _craftMain;
        Image _craftMainBack, _craftShine, _craftCursor;

        public static bool CraftOpen => s_ui != null && s_ui._craftOpen;

        void BuildCraft()
        {
            _craftGroup = Group(_modalLayer, "Craft");
            Transform g = _craftGroup.transform;
            Image shade = Img(g, "Shade", _white, new Color(0.03f, 0.02f, 0.06f, 0.8f));
            Stretch(shade.rectTransform);
            var c = new Vector2(0.5f, 0.5f);
            Place(Panel(g, "Panel"), c, c, new Vector2(0f, 14f), new Vector2(1640f, 900f));
            for (int i = 0; i < CraftTabs.Length; i++)
            {
                _craftTabText[i] = Txt(g, "Tab" + i, _serif, 38, TextAnchor.MiddleCenter, Dim);
                Place(_craftTabText[i], c, c, new Vector2(-600f + i * 300f, 406f), new Vector2(290f, 60f));
                _craftTabText[i].text = CraftTabs[i];
                Rim(_craftTabText[i]);
            }
            Image rule = Img(g, "Rule", _white, new Color(1f, 0.83f, 0.42f, 0.28f));
            Place(rule, c, c, new Vector2(0f, 368f), new Vector2(1540f, 3f));
            _craftCursor = Img(g, "Cursor", _white, new Color(1f, 0.83f, 0.42f, 0.35f));
            for (int i = 0; i < CraftTiles; i++) _craftTiles[i] = new ItemTile(g, "Tile" + i, _white, _sans);

            _craftName = Txt(g, "Name", _serif, 46, TextAnchor.MiddleLeft, Paper);
            Place(_craftName, c, new Vector2(0f, 0.5f), new Vector2(90f, 318f), new Vector2(690f, 60f));
            _craftTier = Txt(g, "Tier", _sans, 25, TextAnchor.MiddleLeft, Dim);
            Place(_craftTier, c, new Vector2(0f, 0.5f), new Vector2(92f, 276f), new Vector2(690f, 34f));
            _craftNow = new ItemTile(g, "Now", _white, _sans);
            _craftNext = new ItemTile(g, "Next", _white, _sans);
            _craftArrow = Txt(g, "Arrow", _serif, 60, TextAnchor.MiddleCenter, Gold);
            Place(_craftArrow, c, c, new Vector2(290f, 170f), new Vector2(80f, 80f));
            _craftArrow.text = "»";
            _craftShine = Img(g, "Shine", _white, new Color(1f, 1f, 1f, 0f));
            _craftBody = Txt(g, "Body", _sans, 24, TextAnchor.UpperLeft, Paper);
            _craftBody.lineSpacing = 1.12f;
            // câu dài (nhất là tiếng Anh) thì chữ nhỏ lại, không tràn xuống danh sách nguyên liệu
            _craftBody.resizeTextForBestFit = true; _craftBody.resizeTextMinSize = 17; _craftBody.resizeTextMaxSize = 24; _craftBody.verticalOverflow = VerticalWrapMode.Truncate;
            Place(_craftBody, c, new Vector2(0f, 1f), new Vector2(92f, 72f), new Vector2(690f, 180f));
            for (int i = 0; i < CraftCosts; i++)
            {
                _craftCost[i] = new ItemTile(g, "Cost" + i, _white, _sans);
                _craftCostText[i] = Txt(g, "CostText" + i, _sans, 24, TextAnchor.MiddleLeft, Paper);
            }
            _craftMainBack = Panel(g, "Main");
            Place(_craftMainBack, c, c, new Vector2(435f, -372f), new Vector2(690f, 64f));
            _craftMain = Txt(_craftMainBack.transform, "Text", _sans, 28, TextAnchor.MiddleCenter, Gold);
            Stretch(_craftMain.rectTransform);
            _craftFoot = Txt(g, "Foot", _sans, 23, TextAnchor.MiddleCenter, Dim);
            Place(_craftFoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1800f, 34f));
        }

        /// <summary>Mở màn chế tạo; <paramref name="done"/> chạy khi đóng.</summary>
        public static void OpenCraft(CraftMode mode, Action done = null, int tab = 0)
        {
            ChapterUI u = s_ui;
            if (u == null) { done?.Invoke(); return; }
            PlayerControl.Set(ControlLock.Menu, true);
            HudVisible(false);
            u._craftOpen = true;
            u._craftMode = mode;
            u._craftDone = done;
            u._craftFlash = u._craftDenied = 0f;
            u.CraftTab(tab);
            AudioDirector.Play("ui_open");
        }

        public static void CloseCraftScreen() { if (CraftOpen) s_ui.CloseCraft(); }

        void CloseCraft()
        {
            _craftOpen = false;
            AudioDirector.Play("ui_close");
            PlayerControl.Set(ControlLock.Menu, false);
            HudVisible(true);
            if (_craftMode != CraftMode.View) GameFlow.SaveHere();
            Action d = _craftDone;
            _craftDone = null;
            d?.Invoke();
        }

        // ---------- lưới ô ----------

        void CraftTab(int tab, int sel = 0)
        {
            _craftTab = tab;
            _craftFrame = Time.frameCount;
            CraftingSO c = CraftingSO.Current;
            PlayerInventory bag = PlayerInventory.Current;
            _craftCount = tab == 0 ? c.weapons.Length : tab == 1 ? 6 : tab == 2 ? c.tools.Length : tab == SealTab ? SealOrder.Length : 0;
            if (tab == 3 && bag != null) for (int i = 0; i < bag.KindCount; i++) if (bag.CountAt(i) > 0 && _craftCount < CraftTiles) _craftCount++;
            _craftCols = tab == 3 ? 7 : tab == 1 || tab == SealTab ? 3 : 4;
            _craftSize = tab == 3 ? 86f : tab == 1 || tab == SealTab ? 180f : 150f;
            _craftSel = Mathf.Clamp(sel, 0, Mathf.Max(0, _craftCount - 1));
            float gap = _craftSize + (tab == 3 ? 14f : 24f), left = -430f - (_craftCols - 1) * 0.5f * gap;
            for (int i = 0; i < CraftTiles; i++)
            {
                bool on = i < _craftCount;
                _craftTiles[i].Root.gameObject.SetActive(on);
                if (!on) continue;
                int row = i / _craftCols;
                // vũ khí xa tách khỏi vũ khí gần một khoảng
                float y = 268f - row * gap - (_craftTab == 0 && row == 2 ? 34f : 0f);
                _craftTiles[i].Place(new Vector2(0.5f, 0.5f), new Vector2(left + i % _craftCols * gap, y - (_craftSize - 86f) * 0.5f), _craftSize);
            }
            for (int i = 0; i < CraftTabs.Length; i++) _craftTabText[i].color = i == tab ? Gold : Dim;
            RefreshCraft();
        }

        ResourceSO BagItem(int index, out int count)
        {
            PlayerInventory bag = PlayerInventory.Current;
            count = 0;
            for (int i = 0, n = 0; bag != null && i < bag.KindCount; i++)
            {
                if (bag.CountAt(i) <= 0 || n++ != index) continue;
                count = bag.CountAt(i);
                return bag.KindAt(i);
            }
            return null;
        }

        void RefreshCraft()
        {
            CraftingSO c = CraftingSO.Current;
            var night = new Color(0.16f, 0.14f, 0.22f);
            for (int i = 0; i < _craftCount; i++)
            {
                ItemTile t = _craftTiles[i];
                t.Icon.color = Color.white;
                t.Badge.text = "";
                t.Badge.color = Paper;
                switch (_craftTab)
                {
                    case 0:
                    {
                        WeaponSO w = c.weapons[i];
                        int tier = Loadout.WeaponTier(w.id);
                        t.Show(w, Mathf.Max(1, tier));
                        t.Icon.color = tier > 0 ? Color.white : night;
                        t.Frame.Set(Mathf.Max(1, tier), 6f, tier == 0);
                        if (Loadout.Equipped(w)) { t.Badge.text = "Đang mang"; t.Badge.color = Gold; }
                        else if (Loadout.CanPay(Loadout.WeaponCost(w))) { t.Badge.text = tier == 0 ? "Rèn được" : "Nâng được"; t.Badge.color = new Color(0.56f, 0.88f, 0.5f); }
                        break;
                    }
                    case 1:
                    {
                        var s = (GearSlot)i;
                        int tier = Loadout.GearTier(s);
                        t.Show(GearIcon(s, tier));
                        t.Frame.Set(tier, 7f);
                        if (Loadout.CanPay(Loadout.GearCost(s))) { t.Badge.text = "Nâng được"; t.Badge.color = new Color(0.56f, 0.88f, 0.5f); }
                        break;
                    }
                    case 2:
                    {
                        t.Show(SpriteBankSO.Frame("gear_tool_" + c.tools[i].id));
                        int n = WorldState.Data.tools[i], key = Array.IndexOf(WorldState.Data.quick, i);
                        t.Icon.color = n > 0 ? Color.white : new Color(0.5f, 0.48f, 0.56f);
                        t.Badge.text = (key >= 0 ? $"<color=#ffd36a>[{KeyMap.Name(GameAct.Tool1 + key)}]</color>  " : "") + n + "/" + c.toolMax;
                        t.Frame.Set(1, 5f, n == 0);
                        break;
                    }
                    case SealTab:
                    {
                        ElementType e = SealOrder[i];
                        int tier = Loadout.SealTier(e);
                        t.Show(SealIcon(e, tier));
                        t.Icon.color = tier > 0 ? Color.white : night;
                        t.Frame.Set(SealFrame[tier], 7f, tier == 0);
                        if (Loadout.SealReady(e) && Loadout.CanPay(Loadout.SealCost(e))) { t.Badge.text = "Nâng được"; t.Badge.color = new Color(0.56f, 0.88f, 0.5f); }
                        break;
                    }
                    default:
                    {
                        ResourceSO r = BagItem(i, out int n);
                        t.Show(r != null ? r.icon : null, 0.8f);
                        t.Badge.text = n.ToString();
                        t.Frame.Set(1, 3f);
                        break;
                    }
                }
            }
            CraftDetail();
        }

        static readonly string[] GearSheets = { "head", "body", "arms", "gloves", "legs", "boots" };
        static Sprite GearIcon(GearSlot s, int tier) => SpriteBankSO.Frame("gear_" + GearSheets[(int)s], Mathf.Clamp(tier, 1, Tiers.Max) - 1);
        static Sprite SealIcon(ElementType e, int tier) => SpriteBankSO.Frame("gear_seal_" + e.ToString().ToLowerInvariant(), Mathf.Clamp(tier, 1, CraftingSO.SealMax) - 1);
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static string ElementName(ElementType e) => e switch { ElementType.Kim => "Kim", ElementType.Moc => "Mộc", ElementType.Tho => "Thổ", ElementType.Thuy => "Thủy", ElementType.Hoa => "Hỏa", _ => "chưa có" };

        // ---------- chi tiết ----------

        void CraftDetail()
        {
            CraftingSO c = CraftingSO.Current;
            Recipe cost = default;
            string main = null, foot = "{TAB}  đổi trang     {MOVE}  chọn     ";
            var b = new StringBuilder(256);
            bool pair = false, can = false, open = _craftMode != CraftMode.View;
            if (_craftCount == 0) { _craftName.text = "Túi trống"; _craftTier.text = ""; b.Append("Đánh quái, hái hoa cỏ và đập đá để tìm nguyên liệu."); }
            else if (_craftTab == 0)
            {
                WeaponSO w = c.weapons[_craftSel];
                int tier = Loadout.WeaponTier(w.id);
                Header(w.displayName, tier, w.ranged ? "Vũ khí xa" : "Vũ khí gần");
                pair = Pair(tier);
                _craftNow.Show(w, Mathf.Max(1, tier));
                if (pair) _craftNext.Show(w, tier + 1);
                b.Append(w.description);
                if (tier > 0) b.Append("  <color=#").Append(Hex(Elements.Color((ElementType)WorldState.Data.Weapon(w.id).element))).Append(">Khảm: ").Append(ElementName((ElementType)WorldState.Data.Weapon(w.id).element)).Append("</color>");
                b.Append("\n<color=#74d2f2>{K}  ").Append(w.skill.displayName).Append("</color>  ").Append(w.skill.description);
                b.Append("\n<color=#ffd36a>{U}  ").Append(w.burst.displayName).Append("</color>  ").Append(w.burst.description);
                float now = tier > 0 ? c.weaponPower[tier - 1] : 0f;
                if (pair) b.Append("\nSát thương  ").Append(Percent(now)).Append("  <color=#8fe07f>»  ").Append(Percent(c.weaponPower[tier])).Append("</color>");
                else b.Append("\nSát thương  ").Append(Percent(now));
                cost = Loadout.WeaponCost(w);
                main = tier == 0 ? "Rèn món này" : "Nâng lên " + Tiers.Name(tier + 1);
                if (open && tier > 0 && !Loadout.Equipped(w)) foot += "{EQUIP}  mang món này     ";
                if (tier > 0 && WorldState.Has(WorldState.Inlay)) foot += _craftMode == CraftMode.Shrine ? "{E}  đổi nguyên tố khảm     " : "";
            }
            else if (_craftTab == 1)
            {
                var s = (GearSlot)_craftSel;
                GearLine g = c.Gear(s);
                int tier = Loadout.GearTier(s);
                Header(g.displayName, tier, "Trang bị");
                pair = Pair(tier);
                _craftNow.Show(GearIcon(s, tier));
                if (pair) _craftNext.Show(GearIcon(s, tier + 1));
                b.AppendFormat(g.stat, g.values[tier - 1]);
                if (pair) b.Append("\n<color=#8fe07f>»  ").AppendFormat(g.stat, g.values[tier]).Append("</color>");
                cost = Loadout.GearCost(s);
                main = "Nâng lên " + Tiers.Name(tier + 1);
            }
            else if (_craftTab == 2)
            {
                ToolItem t = c.tools[_craftSel];
                _craftName.text = t.displayName;
                _craftName.color = t.color;
                _craftTier.text = $"Đang mang {WorldState.Data.tools[_craftSel]}/{c.toolMax}";
                Pair(Tiers.Max);
                _craftNow.Show(SpriteBankSO.Frame("gear_tool_" + t.id));
                _craftNow.Frame.Set(1, 6f);
                b.Append(t.description);
                cost = t.recipe;
                main = WorldState.Data.tools[_craftSel] >= c.toolMax ? null : "Pha một phần";
                foot += "1 2 3 4  gán vào phím     ";
            }
            else if (_craftTab == SealTab)
            {
                ElementType e = SealOrder[_craftSel];
                SealLine s = c.Seal(e);
                int tier = Loadout.SealTier(e);
                _craftName.text = s.title;
                _craftName.color = tier > 0 ? Color.Lerp(Elements.Color(e), Color.white, 0.25f) : Dim;
                _craftTier.text = tier == 0 ? "Chưa chinh phục nguyên tố này" : "Bậc " + tier + "/" + CraftingSO.SealMax;
                Pair(tier);
                pair = tier > 0 && tier < CraftingSO.SealMax;
                _craftNow.Show(SealIcon(e, tier));
                _craftNow.Frame.Set(SealFrame[tier], 7f, tier == 0);
                if (pair) { _craftNext.Show(SealIcon(e, tier + 1)); _craftNext.Frame.Set(SealFrame[tier + 1], 7f); }
                string on = "<color=#8fe07f>", off = "<color=#9d94aa>";
                b.Append(tier >= 1 ? on : off).Append("Bậc 1").Append("</color>  ").Append("Khảm được vào vũ khí");
                b.Append("\n").Append(tier >= 2 ? on : off).Append("Bậc 2").Append("</color>  ").Append("Chiêu tốn ít Linh Lực hơn ").Append(Percent(c.sealThrift)).Append(", ").Append("tầm chiêu rộng thêm ").Append(Percent(c.sealReach));
                b.Append("\n").Append(tier >= 3 ? on : off).Append("Bậc 3").Append("</color>  ").Append(s.PerkText);
                if (tier == 2 && !Loadout.SealReady(e)) b.Append("\n<color=#ff9a86>").Append("Cần hạ Bacterian mang hai hệ ở ").Append(s.source).Append("</color>");
                cost = Loadout.SealCost(e);
                main = "Rèn ấn";
            }
            else
            {
                ResourceSO r = BagItem(_craftSel, out int n);
                _craftName.text = r.displayName;
                _craftName.color = Color.Lerp(r.color, Color.white, 0.3f);
                _craftTier.text = "Đang có " + n;
                Pair(Tiers.Max);
                _craftNow.Show(r.icon);
                _craftNow.Frame.Set(1, 6f);
                b.Append("Tìm ở: ").Append(r.source);
            }
            bool tile = _craftCount > 0;
            _craftNow.Root.gameObject.SetActive(tile);
            _craftNext.Root.gameObject.SetActive(pair);
            _craftArrow.enabled = pair;
            _craftBody.text = b.ToString();

            // nguyên liệu: đủ thì xanh, thiếu thì ghi rõ tìm ở đâu
            int rows = 0;
            if (cost.keep != null) Cost(rows++, cost.keep, 1, true);
            if (cost.costs != null) foreach (ItemCost x in cost.costs) if (rows < CraftCosts) Cost(rows++, x.item, x.count, false);
            for (int i = rows; i < CraftCosts; i++) { _craftCost[i].Root.gameObject.SetActive(false); _craftCostText[i].enabled = false; }
            can = open && main != null && Loadout.CanPay(cost) && (_craftTab != SealTab || Loadout.SealReady(SealOrder[_craftSel]));
            bool top = !cost.Exists && _craftTab < 2, seal = _craftTab == SealTab;
            int own = seal ? Loadout.SealTier(SealOrder[_craftSel]) : 0;
            _craftMain.text = seal && own == 0 ? "" : top || own == CraftingSO.SealMax ? "Đã đạt bậc cao nhất" : _craftTab == 3 ? "" : !open ? "Tới lò rèn của Kiem hoặc đền phép đã dựng lại để chế tạo"
                : main == null ? "Đã mang đủ" : can ? "{OK}  " + main : main + (seal && !Loadout.SealReady(SealOrder[_craftSel]) ? ": chưa hạ con hai màu" : ": còn thiếu nguyên liệu");
            _craftMain.color = can ? Gold : Dim;
            _craftMainBack.enabled = _craftMain.text.Length > 0;
            _craftFoot.text = foot + "{ESC}  đóng";
        }

        static string Percent(float power) => Mathf.RoundToInt(power * 100f) + "%";

        void Header(string name, int tier, string kind)
        {
            _craftName.text = name;
            _craftName.color = tier > 0 ? Color.Lerp(Tiers.Color(tier), Color.white, 0.25f) : Dim;
            _craftTier.text = kind + (tier > 0 ? $"   ·   Bậc {tier}: {Tiers.Name(tier)}" : "   ·   Chưa rèn");
        }

        /// <summary>Xếp ô lớn: hai ô (đang có » kế tiếp) hoặc một ô.</summary>
        bool Pair(int tier)
        {
            var c = new Vector2(0.5f, 0.5f);
            bool pair = tier < Tiers.Max;
            _craftNow.Place(c, new Vector2(170f, 170f), 150f);
            _craftNow.Frame.Set(Mathf.Max(1, tier), 7f, tier == 0);
            _craftNow.Icon.color = tier == 0 ? new Color(0.16f, 0.14f, 0.22f) : Color.white;
            _craftNext.Place(c, new Vector2(410f, 170f), 150f);
            _craftNext.Frame.Set(tier + 1, 7f);
            return pair;
        }

        void Cost(int row, ResourceSO r, int need, bool keep)
        {
            var c = new Vector2(0.5f, 0.5f);
            float y = -138f - row * 47f;
            ItemTile t = _craftCost[row];
            t.Root.gameObject.SetActive(true);
            t.Place(c, new Vector2(112f, y), 42f);
            t.Show(r.icon, 0.92f);
            int have = Loadout.Have(r);
            bool ok = keep ? Loadout.Owns(r) : have >= need;
            t.Frame.Set(ok ? 2 : 1, 2f, !ok);
            Text x = _craftCostText[row];
            x.enabled = true;
            Place(x, c, new Vector2(0f, 0.5f), new Vector2(148f, y), new Vector2(640f, 40f));
            x.text = keep ? $"{r.displayName}   {(ok ? "<color=#8fe07f>đã có, không mất đi</color>" : "<color=#ff9a86>chưa có</color>")}"
                : $"{r.displayName}   <color={(ok ? "#8fe07f" : "#ff9a86")}>{have}/{need}</color>" + (ok ? "" : $"   <size=20><color=#9d94aa>{r.source}</color></size>");
        }

        // ---------- mỗi khung ----------

        void UpdateCraft()
        {
            float dt = Time.unscaledDeltaTime;
            _craftGroup.alpha = Mathf.MoveTowards(_craftGroup.alpha, _craftOpen ? 1f : 0f, dt * 7f);
            if (!_craftOpen) return;
            CraftAnimate(dt);
            if (Time.frameCount <= _craftFrame + 1) return;

            if (GameInput.Cancel) { CloseCraft(); return; }
            int tab = _craftTab, s = _craftSel;
            if (GameInput.NextTab) tab = (tab + 1) % CraftTabs.Length;
            if (GameInput.PreviousTab) tab = (tab + CraftTabs.Length - 1) % CraftTabs.Length;
            if (GameInput.Left && s > 0) s--;
            if (GameInput.Right && s < _craftCount - 1) s++;
            if (GameInput.Up && s >= _craftCols) s -= _craftCols;
            if (GameInput.Down && s / _craftCols < (_craftCount - 1) / _craftCols) s = Mathf.Min(s + _craftCols, _craftCount - 1);
            bool click = GameInput.Click, press = GameInput.MenuSubmit;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && click)
            {
                Vector2 mp = mouse.position.ReadValue();
                for (int i = 0; i < CraftTabs.Length; i++) if (RectTransformUtility.RectangleContainsScreenPoint(_craftTabText[i].rectTransform, mp)) tab = i;
                for (int i = 0; i < _craftCount; i++) if (RectTransformUtility.RectangleContainsScreenPoint(_craftTiles[i].Root, mp)) s = i;
                if (_craftMainBack.enabled && RectTransformUtility.RectangleContainsScreenPoint(_craftMainBack.rectTransform, mp)) press = true;
            }
            if (tab != _craftTab) { AudioDirector.Play("ui_move"); CraftTab(tab); return; }
            if (s != _craftSel) { _craftSel = s; AudioDirector.Play("ui_move", 0.7f); CraftDetail(); return; }
            if (_craftTab == 2) for (int k = 0; k < 4; k++) if (GameInput.Quick(k)) { Loadout.Assign(k, _craftSel); AudioDirector.Play("ui_confirm"); RefreshCraft(); return; }
            if (_craftMode == CraftMode.View || _craftCount == 0) return;
            if (press) { CraftConfirm(); return; }
            if (_craftTab != 0) return;
            WeaponSO w = CraftingSO.Current.weapons[_craftSel];
            if (GameInput.EquipPick && Loadout.Equip(w)) { AudioDirector.Play("ui_confirm"); _craftPunch = 1f; RefreshCraft(); }
            else if (GameInput.InlayPick && _craftMode == CraftMode.Shrine && Loadout.NextInlay(w)) { AudioDirector.Play("shrine_bloom", 0.7f); _craftFlash = 1f; RefreshCraft(); }
        }

        /// <summary>Bấm chế tạo ở ô đang chọn. Trả về true nếu làm được.</summary>
        bool CraftConfirm()
        {
            bool ok = _craftTab switch
            {
                0 => Loadout.UpgradeWeapon(CraftingSO.Current.weapons[_craftSel]),
                1 => Loadout.UpgradeGear((GearSlot)_craftSel),
                2 => Loadout.Brew(_craftSel),
                SealTab => Loadout.UpgradeSeal(SealOrder[_craftSel]),
                _ => false,
            };
            if (!ok) { _craftDenied = 1f; AudioDirector.Play("ui_move", 0.5f); return false; }
            AudioDirector.Play(_craftTab == 2 ? "flask_drink" : "forge_upgrade");
            _craftFlash = _craftPunch = 1f;
            RefreshCraft();
            return true;
        }

        void CraftAnimate(float dt)
        {
            if (_craftFlash > 0f) _craftFlash = Mathf.Max(0f, _craftFlash - dt * 1.8f);
            if (_craftPunch > 0f) _craftPunch = Mathf.Max(0f, _craftPunch - dt * 2.4f);
            if (_craftDenied > 0f) _craftDenied = Mathf.Max(0f, _craftDenied - dt * 3f);
            float z = 1f + Mathf.Sin(_craftPunch * Mathf.PI) * 0.16f;
            _craftNow.Root.localScale = new Vector3(z, z, 1f);
            var c = new Vector2(0.5f, 0.5f);
            _craftShine.rectTransform.SetAsLastSibling();
            float spread = 150f + (1f - _craftFlash) * 60f;
            Place(_craftShine, c, c, new Vector2(170f, 170f), new Vector2(spread, spread));
            _craftShine.color = new Color(1f, 0.95f, 0.8f, _craftFlash * _craftFlash * 0.85f);
            _craftMainBack.rectTransform.anchoredPosition = new Vector2(435f + Mathf.Sin(_craftDenied * 28f) * _craftDenied * 9f, -372f);
            _craftArrow.rectTransform.anchoredPosition = new Vector2(290f + Mathf.Sin(Time.unscaledTime * 4f) * 5f, 170f);
            _craftCursor.enabled = _craftCount > 0;
            if (_craftCount == 0) return;
            RectTransform r = _craftTiles[_craftSel].Root;
            float pad = 14f + Mathf.Sin(Time.unscaledTime * 5f) * 3f;
            Vector2 to = Vector2.Lerp(_craftCursor.rectTransform.anchoredPosition, r.anchoredPosition, 1f - Mathf.Exp(-22f * dt));
            Place(_craftCursor, c, c, to, r.sizeDelta + new Vector2(pad, pad));
        }
    }
}
