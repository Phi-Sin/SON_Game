using System;
using System.Collections;
using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Player;
using SON.Progression;
using SON.Traversal;
using SON.VFX;
using SON.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SON.Chapter
{
    /// <summary>
    /// Nhạc trưởng của game: menu chờ → cutscene mở đầu → Lòng Than → Vùng Đất Hoang → các khu thành phố hoang → boss → kết chương.
    /// Nằm trong PersistentCore; nạp / bỏ từng scene khu chồng lên. Mở kèm một phòng test cũ thì tự tắt (chế độ sandbox);
    /// mở kèm một scene khu thì vào thẳng khu đó với bộ kỹ năng của đoạn ấy.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // s_flow tự dọn qua OnDestroy
    public class GameFlow : MonoBehaviour
    {
        public enum Mode { Boot, Title, Playing, Busy, Sandbox }

        /// <summary>Điểm vào thử nghiệm: khu và tiến trình tương ứng.</summary>
        public readonly struct TestStart
        {
            public readonly string Label, Area, Entry;
            public readonly Ability Abilities;
            public readonly int Elements, Flask, Ore;
            public readonly string Flags;
            /// <summary>Có sẵn cả 12 vũ khí (mỗi món một bậc khác nhau), đủ nguyên liệu và đồ nghề để thử hết.</summary>
            public readonly bool Arsenal;
            public TestStart(string label, string area, string entry, Ability a, int e, string flags, int flask = 3, int ore = 0, bool arsenal = false)
            { Label = label; Area = area; Entry = entry; Abilities = a; Elements = e; Flags = flags; Flask = flask; Ore = ore; Arsenal = arsenal; }
        }

        const int Hoa = 1 << (int)ElementType.Hoa, HoaKim = Hoa | 1 << (int)ElementType.Kim;
        const string City = "visit_LongThan|lep_met|scene_lep|visit_DatHoang|oru_met|gate_city|";
        const string Factory = City + "visit_NgoaiO|visit_XuongGiaKim|kiem_free|kiem_talk|kiem_met|gate_xuong|";
        const string Library = Factory + "visit_ThuVien|ab_wall|";
        const string Armory = Library + "visit_KhoVuKhi|elite_down|ab_kim|gate_kho1|gate_kho2|hammer|";
        const string Ruins = Armory + "visit_DaiTanTich|gate_boss|";

        const Ability Wall = Ability.Dash | Ability.WallCling, Vine = Wall | Ability.VineGrapple, Bloom = Vine | Ability.BloomJump;
        const int HoaKimMoc = HoaKim | 1 << (int)ElementType.Moc;
        const string West = Ruins + "visit_LoPhanUng|boss_goblin|core_kim|kim_restored|own_goblin_heart|oru_end|chapter1_done|" + WorldState.Inlay + "|";
        const string Forest = West + "visit_DongCo|mien_moc1|gate_gai|";
        const string OldWood = Forest + "visit_BiaRung|ab_vine|";
        const string Roots = OldWood + "visit_RungGia|ab_bloom|";
        const string Heartwood = Roots + "visit_ReCo|ab_moc|gate_re|seed_1|seed_2|";

        const Ability Slam = Bloom | Ability.SeismicSlam, Pillar = Slam | Ability.AmberPillar, Dive = Pillar | Ability.HydroDash, Bash = Dive | Ability.TidalBash, Glide = Bash | Ability.ThermalGlide, Solar = Glide | Ability.SolarAwakening;
        const int NoThuy = HoaKimMoc | 1 << (int)ElementType.Tho, AllFive = 0b111110;
        const string North = Heartwood + "visit_LongCay|bala_here|boss_vien|core_moc|moc_restored|own_tim_vien|mien_mocend|chapter2_done|gate_tho|";
        const string Desert = North + "visit_HemNui|ab_slam|gate_nut|", Mine = Desert + "visit_SaMac|ab_pillar|", Mountain = Mine + "visit_MoQuang|ab_tho|gate_mo|";
        const string River = Mountain + "visit_LongNui|boss_ret|core_tho|tho_restored|own_tim_ret|thach_thoend|chapter3_done|gate_thuy|";
        const string Falls = River + "visit_BoSuoi|ab_dive|", Deep = Falls + "visit_ThacNuoc|ab_bash|", Sunken = Deep + "visit_DaySau|ab_thuy|gate_ngoc|";
        const string Burnt = Sunken + "visit_ThanhPhoChim|boss_megalo|core_thuy|thuy_restored|own_tim_ca|luu_thuyend|chapter4_done|gate_hoa|";
        const string Ash = Burnt + "visit_RungChay|ab_glide|", Slope = Ash + "visit_DongTro|", Crater = Slope + "visit_SuonLua|ab_hoa|gate_lua|";
        const string Abyss = Crater + "visit_MiengLua|boss_phuong|core_hoa|hoa_restored|own_tim_phuong|nhat_hoaend|chapter5_done|";

        public static readonly TestStart[] TestStarts =
        {
            new TestStart("Lòng Than (mở đầu)", "LongThan", "start", Ability.Dash, Hoa, ""),
            new TestStart("Vùng Đất Hoang", "DatHoang", "start", Ability.Dash, Hoa, "visit_LongThan|lep_met|scene_lep"),
            new TestStart("Ngoại Ô Đổ Nát", "NgoaiO", "start", Ability.Dash, Hoa, City),
            new TestStart("Xưởng Giả Kim", "XuongGiaKim", "start", Ability.Dash, Hoa, City + "visit_NgoaiO", 3, 6),
            new TestStart("Thư Viện Công Thức", "ThuVien", "start", Ability.Dash, Hoa, Factory, 3, 9),
            new TestStart("Kho Vũ Khí", "KhoVuKhi", "start", Ability.Dash | Ability.WallCling, Hoa, Library, 3, 12),
            new TestStart("Đại Tàn Tích", "DaiTanTich", "start", Ability.Dash | Ability.WallCling, HoaKim, Armory, 4, 14),
            new TestStart("Boss Goblin Thép", "LoPhanUng", "start", Ability.Dash | Ability.WallCling, HoaKim, Ruins, 4, 16),
            new TestStart("Đất Hoang đã hồi sinh", "DatHoang", "from_boss", Ability.Dash | Ability.WallCling, HoaKim, Ruins + "visit_LoPhanUng|boss_goblin|core_kim|kim_restored|" + WorldState.Inlay, 4, 20),
            new TestStart("Thử hết vũ khí và chế tạo", "DatHoang", "from_boss", Ability.Dash | Ability.WallCling, 0b111110, Ruins + "visit_LoPhanUng|boss_goblin|core_kim|kim_restored|own_goblin_heart|" + WorldState.Inlay, 4, 20, true),
            new TestStart("Đồng Cỏ Lớn (chương 2)", "DongCo", "start", Wall, HoaKim, West, 5, 20),
            new TestStart("Bìa Rừng", "BiaRung", "start", Wall, HoaKim, Forest, 5, 20),
            new TestStart("Rừng Già", "RungGia", "start", Vine, HoaKim, OldWood, 5, 22),
            new TestStart("Rễ Cổ Thụ", "ReCo", "start", Bloom, HoaKim, Roots, 5, 24),
            new TestStart("Boss Cự Viên Cổ Thụ", "LongCay", "start", Bloom, HoaKimMoc, Heartwood, 6, 26),
            new TestStart("Đồng Cỏ đã hồi sinh", "DongCo", "from_boss", Bloom, HoaKimMoc, Heartwood + "visit_LongCay|bala_here|boss_vien|core_moc|moc_restored|own_tim_vien", 6, 30),
            new TestStart("Hẻm Núi (chương 3)", "HemNui", "start", Bloom, HoaKimMoc, North, 7, 30),
            new TestStart("Sa Mạc", "SaMac", "start", Slam, HoaKimMoc, Desert, 7, 30),
            new TestStart("Mỏ Quặng", "MoQuang", "start", Pillar, HoaKimMoc, Mine, 7, 32),
            new TestStart("Boss Cự Rết Lòng Núi", "LongNui", "start", Pillar, NoThuy, Mountain, 7, 34),
            new TestStart("Bờ Suối (chương 4)", "BoSuoi", "start", Pillar, NoThuy, River, 8, 34),
            new TestStart("Thác Nước", "ThacNuoc", "start", Dive, NoThuy, Falls, 8, 34),
            new TestStart("Đáy Sâu", "DaySau", "start", Bash, NoThuy, Deep, 8, 36),
            new TestStart("Boss Megalodon", "ThanhPhoChim", "start", Bash, AllFive, Sunken, 8, 38),
            new TestStart("Rừng Cháy (chương 5)", "RungChay", "start", Bash, AllFive, Burnt, 9, 38),
            new TestStart("Đồng Tro", "DongTro", "start", Glide, AllFive, Ash, 9, 38),
            new TestStart("Sườn Lửa", "SuonLua", "start", Glide, AllFive, Slope, 9, 40),
            new TestStart("Boss Hỏa Phượng", "MiengLua", "start", Solar, AllFive, Crater, 9, 42),
            new TestStart("Hành Lang Vực Sâu (chương cuối)", "HanhLang", "start", Solar, AllFive, Abyss, 10, 44),
            new TestStart("Thử Thách Đền Từ Trường", "DenKim", "start", Solar, AllFive, Abyss, 10, 44),
            new TestStart("Thử Thách Đền Gai", "DenMoc", "start", Solar, AllFive, Abyss, 10, 44),
            new TestStart("Thử Thách Đền Lở", "DenTho", "start", Solar, AllFive, Abyss, 10, 44),
            new TestStart("Thử Thách Đền Triều", "DenThuy", "start", Solar, AllFive, Abyss, 10, 44),
            new TestStart("Thử Thách Đền Dung Nham", "DenHoa", "start", Solar, AllFive, Abyss, 10, 44),
            new TestStart("Đột Kích Thung Lũng lần một", "DatHoang", "hub", Bloom, HoaKimMoc, North, 5, 26),
            new TestStart("Đột Kích Thung Lũng lần hai", "DatHoang", "hub", Bash, AllFive, Burnt + "scene_siege1_call|siege_1|mutant_ask|", 9, 38),
            new TestStart("Boss Hỗn Mang Lõi", "TamLoi", "start", Solar, AllFive, Abyss + "visit_HanhLang|", 10, 46),
        };

        static GameFlow s_flow;
        public static Mode State => s_flow != null ? s_flow._mode : Mode.Sandbox;
        /// <summary>Test tự động: bỏ qua menu và cutscene.</summary>
        public static bool SkipCutscenes { get; set; }

        [SerializeField] CutscenePlayer cutscene;
        [SerializeField] GameObject ui;
        [SerializeField] Behaviour[] debugViews = Array.Empty<Behaviour>();

        Mode _mode = Mode.Boot;
        PlayerHealth _player;
        SonAnimator _son;
        string _point = "start";
        string _scene;
        float _fellFade;
        bool _saveQueued;

        public void Configure(CutscenePlayer c, GameObject chapterUi, Behaviour[] debug) { cutscene = c; ui = chapterUi; debugViews = debug; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => SkipCutscenes = false;

        void Awake()
        {
            bool other = false;
            Area area = FindAnyObjectByType<Area>();
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i) != gameObject.scene) other = true;
            if (other && area == null) 
            {
                _mode = Mode.Sandbox;
                if (ui != null) ui.SetActive(false);
                enabled = false;
                return;
            }
            s_flow = this;
            foreach (Behaviour b in debugViews) if (b != null) b.enabled = false;
        }

        void OnDestroy() { if (s_flow == this) s_flow = null; }

        IEnumerator Start()
        {
            _player = PlayerHealth.Current != null ? PlayerHealth.Current : FindAnyObjectByType<PlayerHealth>();
            _son = _player.GetComponentInChildren<SonAnimator>();
            _player.CacheRenderers();
            foreach (var d in FindObjectsByType<CombatDebugView>(FindObjectsInactive.Include)) d.enabled = false;
            foreach (var d in FindObjectsByType<TraversalDebugHud>(FindObjectsInactive.Include)) d.enabled = false;
            _player.RespawnHandler = () => StartCoroutine(RespawnRoutine());
            _player.Died += OnDied;
            _player.Fell += OnFell;
            BloomShrine.Activated += OnShrine;
            WorldState.FlagSet += OnFlag;
            SceneManager.SetActiveScene(gameObject.scene);
            yield return null;

            Area open = Area.Current;
            if (open != null)
            {
                _scene = open.gameObject.scene.name;
                foreach (TestStart t in TestStarts)
                    if (t.Area == open.areaName) { ApplyStart(t); break; }
                Place(open, "start");
                Begin(open);
                yield break;
            }
            yield return TitleRoutine();
        }

        void OnDisable()
        {
            if (_player != null) { _player.Died -= OnDied; _player.Fell -= OnFell; }
            BloomShrine.Activated -= OnShrine;
            WorldState.FlagSet -= OnFlag;
        }

        void OnDied() { WorldState.Data.deaths++; AudioDirector.Play("son_death"); }
        void OnFell() { _fellFade = 1f; AudioDirector.Play("son_fall"); }

        void OnShrine(BloomShrine s)
        {
            if (_mode != Mode.Playing) return;
            FlaskBelt.Refill();
            _point = s.Id;
            _saveQueued = true;
            AudioDirector.Play("shrine_bloom");
        }

        void OnFlag(string f)
        {
            if (_mode == Mode.Playing || _mode == Mode.Busy) RefreshQuest();
            if (_mode == Mode.Playing) QuestNews(f);
        }

        /// <summary>Báo nhiệm vụ phụ vừa nhận hoặc vừa xong.</summary>
        static void QuestNews(string flag)
        {
            StoryQuest[] qs = Story.File.quests;
            if (qs == null) return;
            foreach (StoryQuest q in qs)
            {
                if (q.id.StartsWith("MQ") || !Story.Started(q)) continue;
                if (q.steps[q.steps.Length - 1].done == flag) { ChapterUI.Toast("<color=#8fce7a>✓ Xong nhiệm vụ: " + q.title + "</color>"); AudioDirector.Play("ability_get", 0.5f); }
                else if (q.start == flag) ChapterUI.Toast("<color=#ffd36a>◆ Nhiệm vụ mới: " + q.title + "</color>");
            }
        }

        static void RefreshQuest()
        {
            StoryQuest pick = null;
            StoryQuest[] qs = Story.File.quests;
            if (qs != null)
                foreach (StoryQuest q in qs)
                    if (q.id.StartsWith("MQ") && Story.Started(q) && Story.CurrentStep(q) >= 0) pick = q;
            ChapterUI.SetQuest(pick == null ? "" : "<color=#ffd36a>" + pick.title + "</color>\n<size=23>" + pick.steps[Story.CurrentStep(pick)].text + "</size>");
        }

        void Update()
        {
            if (_fellFade > 0f && _mode == Mode.Playing)
            {
                _fellFade = Mathf.Max(0f, _fellFade - Time.unscaledDeltaTime * 3f);
                ChapterUI.SetFade(_fellFade, Color.black);
            }
            if (_mode != Mode.Playing) return;
            if (!TimeScaleService.Paused) WorldState.Data.playTime += Time.unscaledDeltaTime;
            if (_saveQueued && !_player.IsDead) { _saveQueued = false; SaveHere(); }
            MapFog.Walk(_player.transform.position);
            if (GameInput.Map && !PlayerControl.Blocked && !_player.IsDead && !ChapterUI.MapJustClosed) { ChapterUI.OpenMap(); return; }
            if (GameInput.Pause && !ChapterUI.MapJustClosed && !PlayerControl.Blocked && !_player.IsDead) { ChapterUI.Pause(); return; }
            Interactable.Tick();
        }

        // ---------- lệnh từ giao diện và vật trong khu ----------

        public static void NewGame() { if (s_flow != null) s_flow.StartCoroutine(s_flow.NewGameRoutine()); }
        public static void Continue() { if (s_flow != null) s_flow.StartCoroutine(s_flow.ContinueRoutine()); }
        public static void StartAt(TestStart t) { if (s_flow != null) s_flow.StartCoroutine(s_flow.StartAtRoutine(t)); }
        /// <summary>Về menu chờ: ghi lại túi đồ trước, nếu không thì mất món vừa nhặt. Vào lại thì cây, đá, thú mọc lại.</summary>
        public static void ToTitle()
        {
            if (s_flow == null) return;
            SaveHere();
            s_flow.StartCoroutine(s_flow.TitleRoutine());
        }
        public static void Travel(string area, string entry, string kind) { if (s_flow != null && s_flow._mode == Mode.Playing) s_flow.StartCoroutine(s_flow.TravelRoutine(area, entry, kind)); }
        public static void ReturnToSave() { if (s_flow != null && s_flow._mode == Mode.Playing) s_flow.StartCoroutine(s_flow.RespawnRoutine()); }

        public static void SaveHere()
        {
            if (s_flow == null || s_flow._mode != Mode.Playing || Area.Current == null) return;
            if (WorldState.Save(Area.Current.areaName, s_flow._point)) ChapterUI.ShowSaved();
        }

        public static void ApplyWeapon()
        {
            PlayerCombat c = PlayerHealth.Current != null ? PlayerHealth.Current.GetComponent<PlayerCombat>() : null;
            if (c == null) return;
            WorldState.Data.Upgrade();
            // chưa mở khảm: vũ khí gần giữ Tàn Hỏa, vũ khí xa tự nhận nguyên tố vừa chinh phục
            if (!WorldState.Has(WorldState.Inlay))
            {
                bool kim = PlayerAbilities.Current != null && PlayerAbilities.Current.Set != null && (PlayerAbilities.Current.Set.ElementMask & Elements.Bit(ElementType.Kim)) != 0;
                WorldState.Data.Weapon(WorldState.Data.melee).element = (int)ElementType.Hoa;
                WorldState.Data.Weapon(WorldState.Data.ranged).element = (int)(kim ? ElementType.Kim : ElementType.Hoa);
            }
            c.SlamVfx = SpriteBankSO.Fx("slam_impact");
            c.GuardVfx = SpriteBankSO.Fx("guard_block");
            c.Equip(0, SlotOf(WorldState.Data.melee));
            c.Equip(1, SlotOf(WorldState.Data.ranged));
        }

        /// <summary>Số liệu lúc đánh của một vũ khí trong save.</summary>
        static WeaponSlot SlotOf(string id)
        {
            CraftingSO craft = CraftingSO.Current;
            WeaponSave s = WorldState.Data.Weapon(id);
            if (craft == null || s == null) return default;
            int t = Mathf.Clamp(s.tier, 1, Tiers.Max);
            return new WeaponSlot { weapon = craft.Weapon(id), tier = t, element = (ElementType)s.element, power = craft.weaponPower[t - 1], speed = craft.weaponSpeed[t - 1] };
        }

        public static void Quit()
        {
            SaveHere();
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public static int ShrineCount
        {
            get { int n = 0; foreach (string f in WorldState.Flags) if (f.StartsWith("rebuilt_")) n++; return n; }
        }

        public static void OpenShrineTravel(string here)
        {
            var ids = new List<string>();
            foreach (string f in WorldState.Flags) if (f.StartsWith("rebuilt_") && f != here) ids.Add(f);
            ids.Sort((a, b) => Order(a).CompareTo(Order(b)));
            var labels = new string[ids.Count];
            for (int i = 0; i < labels.Length; i++) labels[i] = Story.Text("shrine." + ids[i].Substring(ids[i].IndexOf('|') + 1));
            ChapterUI.ShrineTravel(labels, i =>
            {
                string id = ids[i].Substring(8);
                int cut = id.IndexOf('|');
                Travel(id.Substring(0, cut), id.Substring(cut + 1), "warp");
            });
        }

        static int Order(string flag)
        {
            int cut = flag.IndexOf('|');
            return cut < 9 ? 999 : Realms.Order(flag.Substring(8, cut - 8));
        }

        public static void OnTalkEnded(string npc, string dialog)
        {
            if (s_flow == null) return;
            if (dialog == "lep_true") { s_flow.StartCoroutine(s_flow.TrueEndRoutine()); return; }
            foreach (Realm r in Realms.All)
                if (dialog == r.EndDialog) { s_flow.StartCoroutine(s_flow.ChapterEndRoutine(r)); return; }
            SaveHere();
        }

        public static void BossIntro()
        {
            if (s_flow != null) s_flow.StartCoroutine(s_flow.BossIntroRoutine());
        }

        IEnumerator BossIntroRoutine()
        {
            PlayerControl.Set(ControlLock.Cutscene, true);
            yield return new WaitForSeconds(0.1f);
            PlayerControl.Set(ControlLock.Cutscene, false);
            ColossusBoss boss = ColossusBoss.Current;
            if (boss != null) StoryDirector.Play(boss.Id.scene + "_wake", boss.transform, null);
        }

        public static void BossDefeated(BossIdentity id) { if (s_flow != null) s_flow.StartCoroutine(s_flow.BossDefeatedRoutine(id)); }

        IEnumerator BossDefeatedRoutine(BossIdentity id)
        {
            TimeScaleService.SetSlowMotion(0.25f);
            yield return new WaitForSecondsRealtime(1.6f);
            TimeScaleService.ClearSlowMotion();
            yield return new WaitForSeconds(3.4f);
            AudioDirector.PlayMusic(id.afterMusic);
            ChapterUI.AreaTitle(id.downTitle, id.rewardTitle);
            if (!WorldState.Has(WorldState.Inlay))
            {
                WorldState.Set(WorldState.Inlay);
                ChapterUI.Toast("Đã mở Khảm Nguyên Tố: tới đền phép đã dựng lại để chọn nguyên tố cho từng vũ khí");
            }
            SaveHere();
        }

        // ---------- các luồng ----------

        IEnumerator Fade(float to, float seconds, Color c)
        {
            float from = 1f - to, t = 0f;
            while (t < seconds)
            {
                t += Mathf.Min(0.05f, Time.unscaledDeltaTime);
                ChapterUI.SetFade(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)), c);
                yield return null;
            }
            ChapterUI.SetFade(to, c);
        }

        void Leave()
        {
            _mode = Mode.Busy;
            _fellFade = 0f;
            _saveQueued = false;
            StoryDirector.Abort();
            PlayerControl.Set(ControlLock.Transition, true);
            ChapterUI.HidePrompt();
            ChapterUI.HideBoss();
        }

        IEnumerator LoadArea(string area)
        {
            string scene = Realms.SceneOf(area);
            EnemyProjectile.ClearAll();
            ResourcePickup.ClearAll();
            Trap.ClearAll();
            BloomShrine.SetCurrent(null);
            if (_scene != null)
            {
                Scene old = SceneManager.GetSceneByName(_scene);
                if (old.IsValid() && old.isLoaded) yield return SceneManager.UnloadSceneAsync(old);
            }
            AsyncOperation op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            if (op == null) { Debug.LogError($"[SON] Không nạp được khu {scene}. Chạy menu SON/Chapter 1/Build All."); yield break; }
            yield return op;
            _scene = scene;
            yield return null;
        }

        /// <summary>Đưa SON tới điểm vào / đài hoa của khu, đứng đúng mặt sàn.</summary>
        void Place(Area area, string point)
        {
            _point = point;
            Vector2 at = area.EntryPoint(point) + Vector2.up * 0.05f;
            if (_player.IsDead) _player.RespawnAt(at);
            else _player.GetComponent<OriMovementController>().Teleport(at);
            _player.GetComponent<PlayerFallRespawn>().SetSafe(at);
            BloomShrine s = area.Shrine(point);
            if (s != null) BloomShrine.SetCurrent(s);
        }

        void Begin(Area area, bool title = true)
        {
            Realm realm = Realms.Of(area.areaName);
            bool restored = WorldState.Has(Realms.LookFlag(area.areaName));
            AudioDirector.Restored = restored;
            AudioDirector.PlayMusic(restored && !string.IsNullOrEmpty(area.restoredMusic) ? area.restoredMusic : area.music);
            AudioDirector.PlayAmbience(restored && !string.IsNullOrEmpty(area.restoredAmbience) ? area.restoredAmbience : area.ambience);
            _mode = Mode.Playing;
            PlayerControl.Set(ControlLock.Transition, false);
            PlayerControl.Set(ControlLock.Cutscene, false);
            ChapterUI.HudVisible(true);
            WorldState.Set("visit_" + area.areaName);
            MapFog.Enter(area.areaName);
            Story.CheckMemories();
            RefreshQuest();
            if (title) ChapterUI.AreaTitle(area.title, area.areaName == "LongThan" ? "Mở đầu" : realm.Subtitle);
        }

        /// <summary>Đưa bộ kỹ năng, túi đồ, vũ khí của <see cref="WorldState.Data"/> vào nhân vật.</summary>
        void ApplyData()
        {
            SaveData d = WorldState.Data;
            PlayerAbilities a = _player.GetComponent<PlayerAbilities>();
            a.Set.Set((Ability)d.abilities, d.elements);
            a.Apply();
            PlayerInventory inv = PlayerInventory.Current;
            if (inv != null)
            {
                for (int i = 0; i < inv.KindCount; i++) if (inv.CountAt(i) > 0) inv.Spend(inv.KindAt(i), inv.CountAt(i));
                for (int i = 0; i < d.itemIds.Count && i < d.itemCounts.Count; i++) inv.Add(ChapterContentSO.Current.Resource(d.itemIds[i]), d.itemCounts[i]);
            }
            Loadout.Apply();
            if (ToolBelt.Current != null) ToolBelt.Current.Clear();
            FlaskBelt.Refill();
            _player.Vitals.RestoreAll();
        }

        void ApplyStart(TestStart t)
        {
            WorldState.NewGame();
            SaveData d = WorldState.Data;
            d.abilities = (int)t.Abilities;
            d.elements = t.Elements;
            d.flaskMax = t.Flask;
            if (t.Ore > 0) { d.itemIds.Add(ChapterContentSO.Current.ore.id); d.itemCounts.Add(t.Ore); }
            foreach (string f in t.Flags.Split('|')) WorldState.Set(f);
            if (t.Arsenal) FillArsenal(d);
            else if (WorldState.Has(WorldState.Inlay))
            {
                // như người chơi đi từ đầu: vũ khí xa vẫn mang Kim từ trước lúc mở khảm, hai món đã rèn lên theo số vùng đã qua
                d.Upgrade();
                int tier = Mathf.Clamp(1 + System.Array.FindAll(Realms.All, r => WorldState.Has(r.RestoredFlag)).Length, 1, Tiers.Max);
                d.Weapon(d.melee).tier = d.Weapon(d.ranged).tier = tier;
                d.Weapon(d.ranged).element = (int)ElementType.Kim;
            }
            ApplyData();
        }

        /// <summary>Bản thử: 12 vũ khí ở các bậc khác nhau, mỗi nguyên liệu 60 cái, đầy đồ nghề, đền ở hub đã dựng.</summary>
        static void FillArsenal(SaveData d)
        {
            CraftingSO c = CraftingSO.Current;
            for (int i = 0; i < c.weapons.Length; i++) d.weapons.Add(new WeaponSave { id = c.weapons[i].id, tier = 1 + i % Tiers.Max, element = 1 + i % 5 });
            for (int i = 0; i < d.gear.Length; i++) d.gear[i] = 1 + i;
            for (int i = 0; i < d.tools.Length; i++) d.tools[i] = c.toolMax;
            d.itemIds.Clear(); d.itemCounts.Clear();
            foreach (ResourceSO r in ChapterContentSO.Current.resources) { d.itemIds.Add(r.id); d.itemCounts.Add(60); }
            WorldState.Set("shrine_DatHoang|hub");
            WorldState.Set("rebuilt_DatHoang|hub");
        }

        IEnumerator TitleRoutine()
        {
            Leave();
            TimeScaleService.Paused = false;
            ChapterUI.HudVisible(false, true);
            if (_scene != null) yield return Fade(1f, 0.5f, Color.black);
            else ChapterUI.SetFade(1f, Color.black);
            if (!WorldState.Load()) WorldState.NewGame();
            yield return LoadArea("DatHoang");
            Area area = Area.Current;
            if (area == null) yield break;
            // khung cảnh sau menu: SON ngồi nghỉ bên đài hoa, không có quái
            foreach (EnemyController e in FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude)) e.gameObject.SetActive(false);
            BloomShrine hub = area.Shrine("hub");
            Vector2 at = hub != null ? (Vector2)hub.RespawnPosition : area.EntryPoint("start");
            Place(area, "start");
            _player.GetComponent<OriMovementController>().Teleport(at + new Vector2(5f, 0.05f));
            if (_son != null) _son.Override = _son.RestClip;
            AudioDirector.PlayMusic("music_title");
            AudioDirector.PlayAmbience(area.ambience);
            _mode = Mode.Title;
            yield return new WaitForSecondsRealtime(0.4f);
            ChapterUI.ShowTitle();
            yield return Fade(0f, 1.2f, Color.black);
        }

        IEnumerator NewGameRoutine()
        {
            Leave();
            ChapterUI.HideTitle();
            yield return Fade(1f, 0.7f, Color.black);
            WorldState.NewGame();
            ApplyData();
            ChapterUI.HudVisible(false, true);
            if (cutscene != null && !SkipCutscenes)
            {
                AudioDirector.PlayMusic("music_intro");
                yield return cutscene.Play(Story.File.intro);
            }
            yield return LoadArea("LongThan");
            Place(Area.Current, "start");
            // SON thức dậy trong Lòng Than
            if (_son != null) _son.Override = _son.RestClip;
            yield return Fade(0f, SkipCutscenes ? 0.05f : 1.6f, Color.black);
            if (!SkipCutscenes) yield return new WaitForSecondsRealtime(1.1f);
            if (_son != null) _son.Override = null;
            Begin(Area.Current);
        }

        IEnumerator ContinueRoutine()
        {
            Leave();
            yield return Fade(1f, 0.6f, Color.black);
            if (!WorldState.Load()) { yield return NewGameRoutine(); yield break; }
            ApplyData();
            yield return Enter(WorldState.Data.area, WorldState.Data.point, Color.black);
        }

        IEnumerator StartAtRoutine(TestStart t)
        {
            Leave();
            ChapterUI.HideTitle();
            yield return Fade(1f, 0.6f, Color.black);
            ApplyStart(t);
            yield return Enter(t.Area, t.Entry, Color.black);
        }

        IEnumerator Enter(string area, string point, Color c)
        {
            yield return LoadArea(area);
            if (Area.Current == null) yield break;
            if (_son != null) _son.Override = null;
            Place(Area.Current, point);
            Begin(Area.Current);
            yield return Fade(0f, 0.6f, c);
        }

        IEnumerator TravelRoutine(string area, string entry, string kind)
        {
            Leave();
            Realm realm = Realms.Of(Area.Current != null ? Area.Current.areaName : area);
            bool heal = kind == "heal" && !WorldState.Has(realm.RestoredFlag);
            bool bright = kind == "rise" || heal;
            Color c = bright ? new Color(1f, 0.96f, 0.88f) : Color.black;
            if (kind == "warp") VfxPool.Play(SpriteBankSO.Fx("shrine_bloom"), _player.transform.position);
            AudioDirector.Play(kind == "rise" ? "area_rise" : kind == "warp" ? "shrine_warp" : "area_exit");
            yield return Fade(1f, bright ? 1.1f : 0.4f, c);
            if (heal)
            {
                WorldState.Set(realm.RestoredFlag);
                ChapterUI.HudVisible(false, true);
                if (cutscene != null && !SkipCutscenes)
                {
                    AudioDirector.PlayMusic("music_ending");
                    yield return cutscene.Play(Story.Ending(realm.Id));
                }
            }
            yield return Enter(area, entry, c);
            SaveHere();
        }

        IEnumerator RespawnRoutine()
        {
            Leave();
            yield return Fade(1f, 0.5f, Color.black);
            string area = Area.Current != null ? Area.Current.areaName : WorldState.Data.area;
            FlaskBelt.Refill();
            string point = _point;
            yield return LoadArea(area);
            if (Area.Current == null) yield break;
            Place(Area.Current, point);
            _player.Vitals.RestoreAll();
            Begin(Area.Current, false);
            yield return Fade(0f, 0.5f, Color.black);
        }

        /// <summary>Kết thúc thật: đủ mười tám Mảnh Hồi Ức rồi đi với Lép.</summary>
        IEnumerator TrueEndRoutine()
        {
            SaveHere();
            yield return new WaitForSeconds(0.6f);
            string area = Area.Current.areaName, point = _point;
            Leave();
            yield return Fade(1f, 1.1f, new Color(1f, 0.96f, 0.88f));
            ChapterUI.HudVisible(false, true);
            if (cutscene != null && !SkipCutscenes)
            {
                AudioDirector.PlayMusic("music_ending");
                yield return cutscene.Play(Story.Ending("that"));
            }
            yield return Enter(area, point, new Color(1f, 0.96f, 0.88f));
            SaveHere();
        }

        IEnumerator ChapterEndRoutine(Realm realm)
        {
            SaveHere();
            yield return new WaitForSeconds(1.2f);
            WorldState.Set(realm.DoneFlag);
            AudioDirector.Play("chapter_end");
            ChapterUI.ChapterEnd(realm);
        }
    }
}
