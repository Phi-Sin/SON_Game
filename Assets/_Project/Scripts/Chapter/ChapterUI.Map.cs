using System;
using System.Text;
using SON.Combat;
using SON.Core;
using SON.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>
    /// Bản Đồ Đóa Hoa (P4-08): bên trái là năm cánh hoa quanh thung lũng, mỗi chấm một khu; bên phải là hình khu đang chọn,
    /// chỉ hiện phần đã đi qua, kèm đền, bia, cổng còn khóa và chỗ quái hai màu.
    /// </summary>
    public partial class ChapterUI
    {
        const int MapPins = 48;
        // thứ tự quanh vòng Tương Sinh, từ cánh trên cùng theo chiều kim đồng hồ
        static readonly Realm[] s_ring = { Realms.Kim, Realms.Thuy, Realms.Moc, Realms.Hoa, Realms.Tho };
        static readonly Color[] s_hue = { Color.white, new Color(0.88f, 0.93f, 1f), new Color(0.64f, 0.9f, 0.45f), new Color(1f, 0.78f, 0.3f), new Color(0.42f, 0.8f, 1f), new Color(1f, 0.5f, 0.27f) };
        static readonly Color s_rock = new Color(0.36f, 0.33f, 0.46f, 1f), s_edge = new Color(0.86f, 0.82f, 0.96f, 1f), s_hollow = new Color(0.13f, 0.11f, 0.2f, 0.95f);

        CanvasGroup _mapGroup;
        readonly Image[] _mapPetals = new Image[5];
        Image[] _mapDots, _mapPins;
        Image _mapPick, _mapHere, _mapSon;
        Text _mapName, _mapInfo, _mapFoot, _mapRealm;
        RawImage _mapView;
        Texture2D _mapTex;
        Color32[] _mapPix;
        MapArea[] _mapAreas;
        Vector2[] _mapAt;
        bool _mapOpen;
        int _mapClosed = -1;
        int _mapSel, _mapFrame;
        Action _mapDone;
        Vector2 _mapScale;

        public static bool MapOpen => s_ui != null && s_ui._mapOpen;
        public static string MapPicked => MapOpen ? s_ui._mapAreas[s_ui._mapSel].name : "";
        public static Color Hue(ElementType e) => s_hue[Mathf.Clamp((int)e, 0, 5)];

        void BuildMap()
        {
            WorldMapSO map = ChapterContentSO.Current != null ? ChapterContentSO.Current.map : null;
            _mapGroup = Group(_modalLayer, "Map");
            Transform g = _mapGroup.transform;
            var c = new Vector2(0.5f, 0.5f);
            Stretch(Img(g, "Shade", _white, new Color(0.02f, 0.015f, 0.04f, 0.985f)).rectTransform);
            var flower = new Vector2(-590f, 20f);
            for (int i = 0; i < 5; i++)
            {
                float turn = -72f * i;
                Vector2 dir = Quaternion.Euler(0f, 0f, turn) * Vector2.up;
                _mapPetals[i] = Img(g, "Petal" + i, _petalOff, Color.white);
                Place(_mapPetals[i], c, c, flower + dir * 205f, new Vector2(210f, 300f));
                _mapPetals[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
            }
            _mapAreas = map != null ? map.areas : Array.Empty<MapArea>();
            _mapAt = new Vector2[_mapAreas.Length];
            _mapDots = new Image[_mapAreas.Length];
            Sprite dot = SpriteBankSO.Frame("fx_dot");
            for (int i = 0; i < _mapAreas.Length; i++)
            {
                _mapAt[i] = flower + NodeOffset(_mapAreas[i].name);
                _mapDots[i] = Img(g, "Dot" + i, dot, Color.white);
                var rim = _mapDots[i].gameObject.AddComponent<Outline>();
                rim.effectColor = new Color(0.05f, 0.04f, 0.1f, 1f); rim.effectDistance = new Vector2(3f, 3f);
                Place(_mapDots[i], c, c, _mapAt[i], new Vector2(21f, 21f)).localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            _mapPick = Img(g, "Pick", SpriteBankSO.Frame("fx_ui_mark"), Color.white);
            Place(_mapPick, c, c, Vector2.zero, new Vector2(44f, 44f));
            _mapHere = Img(g, "Here", dot, Gold);
            Place(_mapHere, c, c, Vector2.zero, new Vector2(12f, 12f));
            _mapRealm = Txt(g, "Realm", _sans, 27, TextAnchor.MiddleCenter, Dim);
            Place(_mapRealm, c, c, new Vector2(flower.x, -432f), new Vector2(760f, 40f));
            _mapName = Txt(g, "Name", _serif, 52, TextAnchor.MiddleLeft, Gold);
            Place(_mapName, c, new Vector2(0f, 0.5f), new Vector2(-150f, 428f), new Vector2(1060f, 70f));
            _mapInfo = Txt(g, "Info", _sans, 26, TextAnchor.UpperLeft, Paper);
            _mapInfo.lineSpacing = 1.15f;
            Place(_mapInfo, c, new Vector2(0f, 1f), new Vector2(-150f, -268f), new Vector2(1060f, 160f));

            Place(Panel(g, "Frame"), c, c, new Vector2(375f, 70f), new Vector2(1110f, 640f));
            var view = new GameObject("View", typeof(RectTransform));
            view.transform.SetParent(g, false);
            _mapView = view.AddComponent<RawImage>();
            _mapView.raycastTarget = false;
            Place(_mapView, c, c, new Vector2(375f, 70f), new Vector2(1050f, 600f));
            _mapPins = new Image[MapPins];
            for (int i = 0; i < MapPins; i++) { _mapPins[i] = Img(view.transform, "Pin" + i, dot, Color.white); _mapPins[i].enabled = false; _mapPins[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f); }
            _mapSon = Img(view.transform, "Son", SpriteBankSO.Frame("fx_ui_mark"), Color.white);
            _mapFoot = Txt(g, "Foot", _sans, 23, TextAnchor.MiddleCenter, Dim);
            Place(_mapFoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1800f, 34f));
            _mapFoot.text = "A D đổi vùng   ·   W S đổi khu   ·   M hoặc Esc để đóng";
        }

        /// <summary>Chỗ của một khu trên đóa hoa: thung lũng ở giữa, Tâm Địa Cầu ngay dưới, còn lại xếp dọc theo cánh.</summary>
        static Vector2 NodeOffset(string area)
        {
            if (area == "DatHoang") return new Vector2(0f, 14f);
            Realm r = Realms.Of(area);
            int k = Array.IndexOf(r.Areas, area);
            if (r == Realms.Loi) return new Vector2(k == 0 ? -20f : 20f, -26f);
            int ring = Array.IndexOf(s_ring, r), n = r.Areas.Length;
            // vùng Kim có thung lũng nằm ở giữa hoa nên bớt một chấm
            if (r == Realms.Kim) { if (k > 1) k--; n--; }
            float along = Mathf.Lerp(96f, 318f, n == 1 ? 0.5f : k / (float)(n - 1)), side = (k % 2 == 0 ? -1f : 1f) * 26f;
            return Quaternion.Euler(0f, 0f, -72f * ring) * new Vector2(side, along);
        }

        public static void OpenMap(Action done = null)
        {
            ChapterUI u = s_ui;
            if (u == null || u._mapAreas.Length == 0 || u._mapOpen) { done?.Invoke(); return; }
            TimeScaleService.Paused = true;
            PlayerControl.Set(ControlLock.Menu, true);
            HudVisible(false);
            u._mapOpen = true;
            u._mapDone = done;
            u._mapFrame = Time.frameCount;
            int here = Area.Current != null ? Array.FindIndex(u._mapAreas, a => a.name == Area.Current.areaName) : 0;
            u.MapSelect(Mathf.Max(0, here));
            AudioDirector.Play("ui_open");
        }

        public static void CloseMap()
        {
            ChapterUI u = s_ui;
            if (u == null || !u._mapOpen) return;
            u._mapOpen = false;
            u._mapClosed = Time.frameCount;
            u._menuFrame = Time.frameCount;
            AudioDirector.Play("ui_close");
            HudVisible(true);
            Action d = u._mapDone;
            u._mapDone = null;
            if (d != null) { d(); return; }
            TimeScaleService.Paused = false;
            PlayerControl.Set(ControlLock.Menu, false);
        }

        static bool Visited(string area) => WorldState.Has("visit_" + area);

        void MapSelect(int sel)
        {
            _mapSel = sel;
            MapArea a = _mapAreas[sel];
            Realm realm = Realms.Of(a.name);
            bool been = Visited(a.name);
            string here = Area.Current != null ? Area.Current.areaName : "";
            for (int i = 0; i < 5; i++)
            {
                Realm r = s_ring[i];
                bool lit = WorldState.Has(r.RestoredFlag);
                Sprite on = _petalOn[(int)PetalIndex(r)];
                _mapPetals[i].sprite = lit ? on : _petalOff;
                _mapPetals[i].color = r == realm && a.name != "DatHoang" ? Color.white : new Color(0.66f, 0.64f, 0.74f, 0.85f);
            }
            for (int i = 0; i < _mapAreas.Length; i++)
            {
                bool v = Visited(_mapAreas[i].name);
                Color c = Hue(Realms.Of(_mapAreas[i].name).Element);
                _mapDots[i].color = v ? c : new Color(0.3f, 0.28f, 0.36f, 0.9f);
                if (_mapAreas[i].name == here) _mapHere.rectTransform.anchoredPosition = _mapAt[i] + new Vector2(0f, 24f);
            }
            _mapPick.rectTransform.anchoredPosition = _mapAt[sel] + new Vector2(-34f, 0f);
            _mapRealm.text = a.name == "DatHoang" ? "Thung Lũng Lõi" : realm.Subtitle + " · " + realm.Title;
            _mapName.text = been ? a.title : "Chưa tới";
            MapDraw(a, been, here);
        }

        static int PetalIndex(Realm r) => r == Realms.Kim ? 0 : r == Realms.Moc ? 1 : r == Realms.Tho ? 2 : r == Realms.Thuy ? 3 : 4;

        void MapDraw(MapArea a, bool been, string here)
        {
            _mapView.enabled = been;
            _mapSon.enabled = false;
            for (int i = 0; i < MapPins; i++) _mapPins[i].enabled = false;
            if (!been) { _mapInfo.text = "<color=#9e94a8>Có những chỗ chỉ hiện ra khi mình đặt chân tới.</color>"; return; }

            AreaFog fog = MapFog.Of(a.name);
            if (_mapTex == null || _mapTex.width != a.w || _mapTex.height != a.h)
            {
                if (_mapTex != null) Destroy(_mapTex);
                _mapTex = new Texture2D(a.w, a.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                _mapPix = new Color32[a.w * a.h];
            }
            Color32 rock = s_rock, edge = s_edge, hollow = s_hollow, none = new Color32(0, 0, 0, 0);
            for (int y = 0; y < a.h; y++)
                for (int x = 0; x < a.w; x++)
                {
                    Color32 p = none;
                    if (MapFog.Seen(a, fog, x, y))
                    {
                        if (!a.Solid(x, y)) p = hollow;
                        else
                        {
                            bool rim = (x > 0 && !a.Solid(x - 1, y)) || (x < a.w - 1 && !a.Solid(x + 1, y)) || (y > 0 && !a.Solid(x, y - 1)) || (y < a.h - 1 && !a.Solid(x, y + 1));
                            p = rim ? edge : rock;
                        }
                    }
                    _mapPix[y * a.w + x] = p;
                }
            _mapTex.SetPixels32(_mapPix);
            _mapTex.Apply(false);
            _mapView.texture = _mapTex;
            float k = Mathf.Min(1050f / a.w, 600f / a.h);
            _mapScale = new Vector2(k, k);
            _mapView.rectTransform.sizeDelta = new Vector2(a.w * k, a.h * k);

            int n = 0, shrines = 0, built = 0, steles = 0, read = 0, locks = 0, doors = 0;
            bool mutant = false, tower = Loadout.Perk(ElementType.Thuy) > 0f; // Tháp Hải Đồ: hiện cả thứ chưa thấy
            int dews = 0;
            foreach (MapPin p in a.pins)
            {
                bool got = p.kind == MapPinKind.Door ? Story.Match(p.flag, null) : WorldState.Has(p.flag);
                if (p.kind == MapPinKind.Shrine) { shrines++; if (got) built++; }
                else if (p.kind == MapPinKind.Stele) { steles++; if (got) read++; }
                if (!string.IsNullOrEmpty(p.need) && !Story.Match(p.need, null)) continue;
                if (p.kind == MapPinKind.Dew) { if (got || !tower) continue; dews++; }
                if (!(tower && p.kind != MapPinKind.Exit) && !MapFog.Seen(a, fog, Mathf.Clamp((int)p.at.x, 0, a.w - 1), Mathf.Clamp((int)p.at.y, 0, a.h - 1)) && p.kind != MapPinKind.Mutant) continue;
                if (p.kind == MapPinKind.Gate) { if (got) continue; locks++; }
                if (p.kind == MapPinKind.Door) doors++;
                if (p.kind == MapPinKind.Mutant) { if (got) continue; mutant = true; }
                if (n >= MapPins) break;
                Color c = p.kind switch
                {
                    MapPinKind.Shrine => got ? new Color(1f, 0.6f, 0.82f) : new Color(0.62f, 0.56f, 0.72f),
                    MapPinKind.Stele => got ? new Color(0.62f, 0.56f, 0.72f) : new Color(0.78f, 0.7f, 1f),
                    MapPinKind.Gate => Hue(p.element),
                    MapPinKind.Dew => new Color(0.45f, 0.95f, 1f),
                    MapPinKind.Mutant => new Color(1f, 0.24f, 0.3f),
                    MapPinKind.Door => Color.Lerp(Hue(p.element), got ? Color.white : new Color(0.3f, 0.28f, 0.36f), got ? 0.25f : 0.62f),
                    _ => new Color(1f, 1f, 1f, 0.75f),
                };
                MapPinAt(_mapPins[n++], p.at, k, p.kind == MapPinKind.Shrine ? 20f : p.kind == MapPinKind.Exit ? 11f : p.kind == MapPinKind.Door ? 22f : 16f, c);
            }
            PlayerHealth son = PlayerHealth.Current;
            if (a.name == here && son != null)
            {
                _mapSon.enabled = true;
                MapPinAt(_mapSon, son.Center / LevelFile.Tile, k, 40f, Color.white);
            }

            var b = new StringBuilder(256);
            b.Append("Đã khám phá ").Append(Mathf.RoundToInt(MapFog.Share(a, fog) * 100f)).Append("%");
            if (shrines > 0) b.Append("     <color=#ff9ad2>●</color> Đền dựng lại ").Append(built).Append('/').Append(shrines);
            if (steles > 0) b.Append("     <color=#c8b4ff>●</color> Mảnh Hồi Ức ").Append(read).Append('/').Append(steles);
            b.Append('\n');
            if (locks > 0) b.Append("Còn ").Append(locks).Append(" cổng khóa đã thấy, màu của ghim là hệ mở được nó.\n");
            if (doors > 0) b.Append("Ghim to là cổng đá: sáng thì bước qua được, tối thì còn thiếu điều gì đó.\n");
            if (dews > 0) b.Append("<color=#72f2ff>●</color> Hải đồ chỉ ra ").Append(dews).Append(" Hạt Sương Lõi chưa lấy.\n");
            if (mutant) b.Append("<color=#ff5c66>● Có Bacterian mang hai hệ đang chiếm chỗ này.</color>\n");
            _mapInfo.text = b.ToString();
        }

        static void MapPinAt(Image i, Vector2 tile, float k, float size, Color c)
        {
            i.enabled = true;
            i.color = c;
            Place(i, Vector2.zero, new Vector2(0.5f, 0.5f), tile * k, new Vector2(size, size));
        }

        /// <summary>Đổi vùng (dx) hoặc đổi khu trong vùng (dy) theo thứ tự hành trình.</summary>
        void MapMove(int dx, int dy)
        {
            Realm r = Realms.Of(_mapAreas[_mapSel].name);
            string to;
            if (dx != 0)
            {
                int n = Realms.All.Length;
                to = Realms.All[(Array.IndexOf(Realms.All, r) + dx + n) % n].Areas[0];
            }
            else
            {
                int n = r.Areas.Length;
                to = r.Areas[(Array.IndexOf(r.Areas, _mapAreas[_mapSel].name) + dy + n) % n];
            }
            int at = Array.FindIndex(_mapAreas, a => a.name == to);
            if (at < 0 || at == _mapSel) return;
            AudioDirector.Play("ui_move", 0.7f);
            MapSelect(at);
        }

        void UpdateMap()
        {
            float dt = Time.unscaledDeltaTime;
            _mapGroup.alpha = Mathf.MoveTowards(_mapGroup.alpha, _mapOpen ? 1f : 0f, dt * 7f);
            if (!_mapOpen) return;
            Sprite m = SpriteBankSO.Frame("fx_ui_mark", (int)(Time.unscaledTime * 6f) % 4);
            if (m != null) _mapPick.sprite = _mapSon.sprite = m;
            _mapHere.color = new Color(Gold.r, Gold.g, Gold.b, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f));
            if (Time.frameCount <= _mapFrame + 1) return;
            if (GameInput.Map || GameInput.Cancel) { CloseMap(); return; }
            int dx = (GameInput.Right ? 1 : 0) - (GameInput.Left ? 1 : 0), dy = (GameInput.Down ? 1 : 0) - (GameInput.Up ? 1 : 0);
            if (dx != 0 || dy != 0) MapMove(dx, dx != 0 ? 0 : dy);
        }
    }
}
