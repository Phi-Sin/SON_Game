using System.Collections;
using SON.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>
    /// Cutscene dạng tranh pixel nhiều lớp chuyển động (uGUI, dựng bằng code): mỗi cảnh là một hàm theo thời gian.
    /// Bấm để sang câu tiếp, giữ Esc để bỏ qua. Lời dẫn lấy từ <c>chapter1.json</c>.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        [Tooltip("Lớp nền theo thứ tự sky, far, mid, near của: Than, DatHoang, DatHoang1, ThanhPho, ThanhPho_R.")]
        [SerializeField] Texture2D[] backdrops;
        [SerializeField, Min(1f)] float shotTime = 7f;

        const int Pool = 40;
        const float W = 1920f, H = 1080f;
        Canvas _canvas;
        RectTransform _stage;
        readonly RawImage[] _a = new RawImage[4], _b = new RawImage[4];
        readonly Image[] _img = new Image[Pool];
        Image _shade, _barTop, _barBottom, _black, _skipBar;
        Text _text, _skip;
        int _used;
        float _hold;

        public void Configure(Texture2D[] b) => backdrops = b;
        public bool Playing { get; private set; }

        void Build()
        {
            if (_canvas != null) return;
            var go = new GameObject("CutsceneCanvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 110;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(W, H);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Image back = New<Image>(go.transform, "Back");
            Full(back.rectTransform);
            back.color = Color.black;
            var st = new GameObject("Stage", typeof(RectTransform));
            st.transform.SetParent(go.transform, false);
            _stage = (RectTransform)st.transform;
            Full(_stage);
            for (int i = 0; i < 4; i++) { _a[i] = New<RawImage>(_stage, "A" + i); Full(_a[i].rectTransform); _b[i] = New<RawImage>(_stage, "B" + i); Full(_b[i].rectTransform); }
            _shade = New<Image>(_stage, "Shade");
            Full(_shade.rectTransform);
            for (int i = 0; i < Pool; i++) { _img[i] = New<Image>(_stage, "S" + i); _img[i].rectTransform.anchorMin = _img[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f); }
            _barTop = New<Image>(go.transform, "BarTop"); _barBottom = New<Image>(go.transform, "BarBottom");
            _barTop.color = _barBottom.color = Color.black;
            Edge(_barTop.rectTransform, 1f, 110f); Edge(_barBottom.rectTransform, 0f, 210f);
            _black = New<Image>(go.transform, "Black");
            Full(_black.rectTransform);
            _text = New<Text>(go.transform, "Text");
            _text.font = Font.CreateDynamicFontFromOSFont(new[] { "Constantia", "Cambria", "Georgia", "Times New Roman" }, 40);
            _text.fontSize = 38; _text.alignment = TextAnchor.MiddleCenter; _text.color = new Color(0.95f, 0.91f, 0.84f); _text.lineSpacing = 1.15f;
            Edge(_text.rectTransform, 0f, 200f);
            _text.rectTransform.offsetMin = new Vector2(220f, 14f); _text.rectTransform.offsetMax = new Vector2(-220f, 200f);
            _skip = New<Text>(go.transform, "Skip");
            _skip.font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 24);
            _skip.fontSize = 22; _skip.alignment = TextAnchor.UpperRight; _skip.color = new Color(1f, 1f, 1f, 0.5f);
            _skip.text = Story.Keys("Giữ {ESC} để bỏ qua");
            Edge(_skip.rectTransform, 1f, 60f);
            _skip.rectTransform.offsetMax = new Vector2(-40f, -30f);
            _skipBar = New<Image>(go.transform, "SkipBar");
            _skipBar.color = new Color(1f, 0.83f, 0.42f);
            _skipBar.rectTransform.anchorMin = _skipBar.rectTransform.anchorMax = _skipBar.rectTransform.pivot = Vector2.one;
            _skipBar.rectTransform.anchoredPosition = new Vector2(-40f, -66f);
        }

        static T New<T>(Transform p, string n) where T : Graphic
        {
            var g = new GameObject(n, typeof(RectTransform));
            g.transform.SetParent(p, false);
            T t = g.AddComponent<T>();
            t.raycastTarget = false;
            return t;
        }

        static void Full(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static void Edge(RectTransform r, float y, float h)
        {
            r.anchorMin = new Vector2(0f, y); r.anchorMax = new Vector2(1f, y); r.pivot = new Vector2(0.5f, y);
            r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(0f, h);
        }

        public IEnumerator Play(StoryShot[] shots)
        {
            if (shots == null || shots.Length == 0) yield break;
            Build();
            Playing = true;
            _canvas.enabled = true;
            _hold = 0f;
            bool skip = false;
            for (int i = 0; i < shots.Length && !skip; i++)
            {
                float t = 0f, leave = -1f;
                string s = Lang.T(shots[i].text);
                StoryNpc teller = Story.Npc("ke");
                int shown = 0, spoken = 0;
                while (true)
                {
                    float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                    t += dt;
                    Draw(shots[i].shot, t);
                    int n = Mathf.Min(s.Length, (int)(Mathf.Max(0f, t - 0.6f) * 34f));
                    if (_text.text.Length != n || n == 0) _text.text = s.Substring(0, n);
                    for (; shown < n; shown++) if (char.IsLetterOrDigit(s[shown]) && spoken++ % teller.beat == 0) AudioDirector.Beep(teller.id, spoken / teller.beat, StoryTuningSO.Current.blipVolume);
                    float black = 1f - Mathf.Clamp01(t / 0.7f);
                    if (leave >= 0f) { leave += dt; black = Mathf.Clamp01(leave / 0.5f); }
                    _black.color = new Color(0f, 0f, 0f, black);
                    if (leave < 0f)
                    {
                        if (GameInput.Submit && t > 0.4f)
                        {
                            if (n < s.Length) t = 0.6f + s.Length / 34f + 0.05f;
                            else leave = 0f;
                        }
                        else if (t > Mathf.Max(shotTime, s.Length / 34f + 3.2f)) leave = 0f;
                    }
                    _hold = GameInput.SkipHeld ? _hold + dt : 0f;
                    _skipBar.rectTransform.sizeDelta = new Vector2(180f * Mathf.Clamp01(_hold / 0.8f), 4f);
                    if (_hold > 0.8f) { skip = true; break; }
                    if (leave > 0.5f) break;
                    yield return null;
                }
            }
            _black.color = Color.black;
            _text.text = "";
            // che màn hình tới khi khu mới nạp xong: ChapterUI đang giữ màn mờ ở dưới
            _canvas.enabled = false;
            Playing = false;
        }

        // ---------- vẽ ----------

        const int Than = 0, Barren = 1, Alive = 2, CityDead = 3, CityAlive = 4;
        /// <summary>Vùng sau vùng Kim: bốn bộ nền liền nhau, gồm nơi gay go nhất (tàn, hồi sinh) rồi nơi mở đầu (tàn, hồi sinh). Cảnh của chúng mang đuôi tên vùng: "light_moc", "valley_moc".</summary>
        static readonly string[] Regions = { "_moc", "_tho", "_thuy", "_hoa" };
        static int Region(string shot) { for (int i = 0; i < Regions.Length; i++) if (shot.EndsWith(Regions[i], System.StringComparison.Ordinal)) return i; return -1; }
        static readonly string[] Cores = { "prop_core_moc", "prop_core_tho", "prop_core_thuy", "prop_core_hoa" };

        void Set(RawImage[] layers, int set, float scroll, float alpha, float rise = 0f)
        {
            for (int i = 0; i < 4; i++)
            {
                int k = set * 4 + i;
                Texture2D tex = backdrops != null && k < backdrops.Length ? backdrops[k] : null;
                layers[i].enabled = tex != null && alpha > 0f;
                if (tex == null) continue;
                layers[i].texture = tex;
                float par = i * 0.45f + 0.1f;
                // lớp nền cao 42 u, khung hình 60×33,75 u: cắt đúng tỉ lệ
                layers[i].uvRect = new Rect(scroll * par * 0.6f, 0.1f, 60f / (42f * tex.width / tex.height), 33.75f / 42f);
                layers[i].color = new Color(1f, 1f, 1f, alpha);
                layers[i].rectTransform.anchoredPosition = new Vector2(0f, i == 0 ? 0f : rise * par);
            }
        }

        Image Put(Sprite s, float x, float y, float z, Color c, float rot = 0f, bool flip = false)
        {
            if (s == null || _used >= Pool) return null;
            Image i = _img[_used++];
            i.enabled = true;
            i.sprite = s;
            i.color = c;
            RectTransform r = i.rectTransform;
            r.sizeDelta = s.rect.size * (z * 16f / s.pixelsPerUnit); // cỡ tính theo hình 16 px mỗi đơn vị, hình vẽ dày pixel hơn không được phình ra
            r.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
            r.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
            r.localRotation = Quaternion.Euler(0f, 0f, rot);
            r.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
            return i;
        }

        static Sprite Anim(string clip, float t)
        {
            VfxClipSO c = SpriteBankSO.Get(clip);
            if (c == null || c.frames.Length == 0) return null;
            int f = (int)(t * c.fps);
            return c.frames[c.loop ? f % c.frames.Length : Mathf.Min(f, c.frames.Length - 1)];
        }

        static float R(int i, float k) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.547f, 1f);
        static readonly string[] Petals = { "prop_ui_petal_kim", "prop_ui_petal_moc", "prop_ui_petal_tho", "prop_ui_petal_thuy", "prop_ui_petal_hoa" };

        void Draw(string shot, float t)
        {
            _used = 0;
            _shade.color = new Color(0f, 0f, 0f, 0f);
            _stage.anchoredPosition = Vector2.zero;
            _stage.localScale = Vector3.one;
            Set(_b, 0, 0f, 0f);
            float slow = t * 0.02f;
            Sprite glow = SpriteBankSO.Frame("fx_glow");
            int region = Region(shot), first = 5 + region * 4;
            if (region >= 0) shot = shot.StartsWith("light", System.StringComparison.Ordinal) ? "light" : "valley";
            switch (shot)
            {
                case "petals":
                    Set(_a, Alive, slow, 1f);
                    _shade.color = new Color(0.03f, 0.02f, 0.08f, 0.62f);
                    Put(glow, 0f, 90f, 8f + Mathf.Sin(t * 1.3f) * 0.4f, new Color(1f, 0.8f, 0.45f, 0.55f));
                    for (int i = 0; i < 30; i++)
                    {
                        float a = t * (0.5f + R(i, 1f) * 0.4f) + i * 0.7f, r = 190f + R(i, 2f) * 300f;
                        Put(SpriteBankSO.Frame("fx_dot"), Mathf.Cos(a) * r, 90f + Mathf.Sin(a) * r * 0.55f, 4f, new Color(1f, 0.9f, 0.65f, 0.3f + 0.5f * R(i, 3f)));
                    }
                    Put(Anim("prop_core_bud", t), 0f, -230f, 3f, Color.white);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = t * 0.55f + i * Mathf.PI * 0.4f;
                        Put(SpriteBankSO.Frame(Petals[i]), Mathf.Cos(a) * 420f, 100f + Mathf.Sin(a) * 220f, 6f, Color.white, a * Mathf.Rad2Deg - 90f);
                    }
                    break;
                case "fall":
                    Set(_a, CityDead, slow, 1f);
                    _shade.color = new Color(0.2f, 0.02f, 0.14f, 0.28f + 0.1f * Mathf.Sin(t * 9f));
                    _stage.anchoredPosition = new Vector2(Mathf.Round(Mathf.Sin(t * 47f) * 5f), Mathf.Round(Mathf.Cos(t * 39f) * 5f));
                    for (int i = 0; i < 18; i++)
                    {
                        float k = Mathf.Repeat(t * (0.35f + R(i, 1f) * 0.35f) + R(i, 2f), 1f);
                        float x = Mathf.Lerp(-1100f, 900f, R(i, 3f)) + k * 420f, y = 640f - k * 1250f, z = 3f + R(i, 4f) * 5f;
                        Put(glow, x, y, z * 0.35f, new Color(0.75f, 0.25f, 0.9f, 0.7f));
                        Put(Anim("fx_bolt", t + R(i, 5f)), x, y, z, new Color(0.9f, 0.5f, 1f), -71f);
                    }
                    break;
                case "ash":
                    Set(_a, Barren, slow * 1.5f, 1f);
                    _shade.color = new Color(0f, 0f, 0f, 0.12f);
                    for (int i = 0; i < 5; i++)
                    {
                        float k = Mathf.Clamp01((t - i * 0.5f) / 8f);
                        float x = -620f + i * 310f + Mathf.Sin(t * 0.8f + i) * 60f;
                        Sprite s = SpriteBankSO.Frame(Petals[i]);
                        Put(s, x, 420f - k * 760f, 6f, Color.Lerp(Color.white, new Color(0.35f, 0.34f, 0.4f), k * 1.4f), Mathf.Sin(t * 1.1f + i * 2f) * 50f);
                    }
                    for (int i = 0; i < 26; i++)
                    {
                        float k = Mathf.Repeat(t * (0.05f + R(i, 1f) * 0.06f) + R(i, 2f), 1f);
                        Put(SpriteBankSO.Frame("fx_dot"), (R(i, 3f) - 0.5f) * 2000f + Mathf.Sin(t + i) * 30f, 560f - k * 1150f, 3f + R(i, 4f) * 3f, new Color(0.7f, 0.68f, 0.74f, 0.55f));
                    }
                    break;
                case "ember":
                {
                    Set(_a, Than, slow, 1f);
                    _shade.color = new Color(0f, 0f, 0f, 0.45f);
                    float p = 0.75f + 0.25f * Mathf.Sin(t * 2.2f);
                    float zoom = 1f + t * 0.012f;
                    _stage.localScale = new Vector3(zoom, zoom, 1f);
                    Put(glow, 0f, 10f, 9f, new Color(1f, 0.45f, 0.15f, 0.65f * p));
                    Put(Anim("prop_core_bud", t), 0f, -290f, 4f, new Color(1f, 0.86f, 0.78f));
                    Embers(t, 26);
                    break;
                }
                case "wake":
                {
                    Set(_a, Than, slow, 1f);
                    _shade.color = new Color(0f, 0f, 0f, 0.35f);
                    float w = Mathf.Clamp01((t - 2.4f) / 1.2f);
                    Put(glow, 0f, 20f, 7f + w * 3f, new Color(1f, 0.55f, 0.25f, 0.35f + 0.35f * w));
                    Put(Anim(t < 2.8f ? "son_rest" : "son_idle", t), 0f, -300f, 8f, Color.Lerp(new Color(0.35f, 0.28f, 0.34f), Color.white, w));
                    Embers(t, 24);
                    break;
                }
                case "light":
                {
                    float k = Mathf.Clamp01((t - 1.6f) / 3f);
                    Set(_a, region < 0 ? CityDead : first, slow, 1f);
                    Set(_b, region < 0 ? CityAlive : first + 1, slow, k);
                    float up = Mathf.Clamp01(t / 2f);
                    Put(glow, 0f, -200f + up * 380f, 4f + up * 12f, new Color(0.85f, 0.95f, 1f, 0.8f * (1f - k * 0.7f)));
                    Put(Anim(region < 0 ? "prop_core_kim" : Cores[region], t), 0f, -260f + up * 380f, 5f, new Color(1f, 1f, 1f, 1f - k));
                    for (int i = 0; i < 24; i++)
                    {
                        float q = Mathf.Repeat(t * (0.15f + R(i, 1f) * 0.2f) + R(i, 2f), 1f);
                        Put(SpriteBankSO.Frame("fx_dot"), (R(i, 3f) - 0.5f) * 1900f, -500f + q * 1050f, 4f, new Color(0.9f, 0.97f, 1f, (1f - q) * k));
                    }
                    break;
                }
                default: // valley
                {
                    float k = Mathf.Clamp01((t - 1f) / 3f);
                    Set(_a, region < 0 ? Barren : first + 2, slow, 1f);
                    Set(_b, region < 0 ? Alive : first + 3, slow, k);
                    Put(Anim("fx_tree_alive", t), 520f, -330f, 3f, new Color(1f, 1f, 1f, k));
                    Put(Anim("son_idle", t), -180f, -330f, 4f, Color.white);
                    for (int i = 0; i < 12; i++) Put(Anim("fx_flower_big", t + i * 0.3f), -900f + i * 160f, -330f - R(i, 1f) * 20f, 2f + R(i, 2f), new Color(1f, 1f, 1f, Mathf.Clamp01(k * 3f - R(i, 3f) * 2f)));
                    for (int i = 0; i < 20; i++)
                    {
                        float q = Mathf.Repeat(t * (0.06f + R(i, 1f) * 0.06f) + R(i, 2f), 1f);
                        Put(Anim("fx_petal", t + i), -1000f + q * 2000f, 420f - R(i, 3f) * 700f + Mathf.Sin(t * 1.4f + i) * 40f, 4f, new Color(1f, 1f, 1f, k));
                    }
                    break;
                }
            }
            for (int i = _used; i < Pool; i++) if (_img[i].enabled) _img[i].enabled = false;
        }

        void Embers(float t, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Repeat(t * (0.08f + R(i, 1f) * 0.1f) + R(i, 2f), 1f);
                Put(SpriteBankSO.Frame("fx_dot"), (R(i, 3f) - 0.5f) * 1700f + Mathf.Sin(t * 1.5f + i) * 26f, -520f + k * 1050f, 3f + R(i, 4f) * 3f, new Color(1f, 0.6f, 0.25f, (1f - k) * 0.9f));
            }
        }
    }
}
