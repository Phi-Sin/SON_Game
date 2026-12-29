using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Player;
using SON.Traversal;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Người chơi máy: chạy chương 1 thật trong Play Mode, đi theo <see cref="ChapterReach.Route"/>, đánh mọi quái trên đường bằng phím J,
    /// nói chuyện, mở cổng, hạ boss. Vùng Mộc trở đi còn đu dây, nhảy kép và làm thử thách ngộ ấn. Dùng để chứng minh chương đi hết được và đo thời gian. SON được hồi đầy máu liên tục (máy không né đòn),
    /// tổng sát thương nhận được vẫn ghi lại.
    /// </summary>
    public static class ChapterBot
    {
        sealed class Goal { public string Name; public Rect Box; public Func<bool> Done; public Action Act; public bool Fight; }

        sealed class Source : IMotorInputSource { public MotorInput ConsumeFixedInput() => Fixed(); }

        static readonly StringBuilder s_log = new StringBuilder();
        static ChapterReach.Route s_route;
        static readonly Queue<Goal> s_goals = new Queue<Goal>();
        static Goal s_goal;
        static string s_area;
        static ChapterReach.Macro s_macro;
        static int s_step, s_steps, s_side;
        static bool s_busy, s_left;
        static float s_areaStart, s_start, s_fight, s_talk, s_goalStart, s_hurt;
        static int s_kills, s_stuck, s_falls;
        static bool s_key, s_fighting;
        static Ability s_able;
        static Goal s_kept;
        static int s_stop = -1, s_hung;
        static CombatTarget s_enemy;
        static readonly Dictionary<CombatTarget, float> s_skip = new Dictionary<CombatTarget, float>();
        static readonly List<Rect> s_moving = new List<Rect>();
        static MovingPlatform[] s_plats;
        static CrumblePlatform[] s_crumbles;
        /// <summary>Lá của mầm cây và của thử thách Mộc: chỉ đứng được khi đang mọc.</summary>
        static Collider[] s_leaves;
        static InputSettings.EditorInputBehaviorInPlayMode s_oldInput;
        static InputSettings.BackgroundBehavior s_oldBack;

        public static bool Running { get; private set; }
        public static string Log => s_log.ToString();
        public static string Status => $"{(Running ? "đang chạy" : "dừng")} {s_area} đích={s_goal?.Name} còn {s_rest:0}s vị trí={(PlayerHealth.Current != null ? (Vector2)PlayerHealth.Current.transform.position : Vector2.zero)} t={Time.time - s_start:0} {GameFlow.State}";

        /// <summary>Bắt đầu từ trạng thái hiện tại (sau NewGame hoặc StartAt).</summary>
        public static void Run()
        {
            s_log.Clear();
            s_area = null;
            s_goals.Clear();
            s_goal = null;
            s_start = Time.time;
            s_fight = s_talk = s_hurt = 0f;
            s_kills = s_falls = 0;
            s_oldInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            s_oldBack = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // bàn phím riêng cho máy: bàn phím thật còn giữ mốc giờ của lần chơi trước nên bỏ qua các phím gửi vào
            s_board = InputSystem.AddDevice<Keyboard>("BotKeyboard");
            s_key = false;
            Time.captureDeltaTime = 1f / 60f;
            PlayerHealth p = PlayerHealth.Current;
            p.GetComponent<OriMovementController>().SetInputSource(new Source());
            p.Damaged += OnHurt;
            p.Fell += OnFell;
            Running = true;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        public static void Stop()
        {
            if (!Running) return;
            Running = false;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnMode;
            Time.captureDeltaTime = 0f;
            if (s_board != null && s_board.added) InputSystem.RemoveDevice(s_board);
            InputSystem.settings.editorInputBehaviorInPlayMode = s_oldInput;
            InputSystem.settings.backgroundBehavior = s_oldBack;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            p.Damaged -= OnHurt;
            p.Fell -= OnFell;
            p.GetComponent<OriMovementController>().SetInputSource(p.GetComponent<PlayerInputReader>());
        }

        static void OnMode(PlayModeStateChange c) { if (c == PlayModeStateChange.ExitingPlayMode) Stop(); }
        static void OnHurt(float a) => s_hurt += a;
        static Vector2 s_fellAt;
        static int s_same;
        /// <summary>Rơi rồi hồi sinh đúng một chỗ nhiều lần: cùng thế đứng thì cú nhảy sau cũng hỏng y như vậy, nên lùi lại lấy đà khác.</summary>
        static void OnFell()
        {
            Vector2 at = PlayerHealth.Current.transform.position;
            Say($"  rơi / bẫy ở {at}");
            s_falls++;
            s_busy = false;
            s_same = Vector2.Distance(at, s_fellAt) < 1f ? s_same + 1 : 0;
            s_fellAt = at;
            if (s_same < 3) return;
            s_roamDir = -PlayerHealth.Current.Motor.Facing;
            s_roam = 25 + s_falls % 4 * 12;
            s_same = 0;
        }

        static void Say(string s) => s_log.AppendLine($"[{Time.time - s_start,6:0.0}] {s}");

        static void Press(Key k)
        {
            s_key = !s_key;
            InputSystem.QueueStateEvent(s_board, s_key ? new KeyboardState(k) : new KeyboardState());
        }

        static Keyboard s_board;
        static int s_frame;
        static readonly System.Reflection.FieldInfo s_shield = typeof(PlayerHealth).GetField("_invulnerable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        static void Tick()
        {
            if (!Application.isPlaying || Time.frameCount == s_frame) return;
            s_frame = Time.frameCount;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.Vitals == null) return;
            if (!p.IsDead) p.Vitals.RestoreAll();
            if (!s_fighting || !InFight) s_shield.SetValue(p, 0.2f); // ngoài phòng khóa thì không để quái hất rơi khỏi bệ: máy không biết né
            if (ChapterUI.Talking || ChapterUI.MenuOpen) { s_talk += Time.unscaledDeltaTime; if (s_frame % 3 == 0) Press(Key.Enter); return; }
            if (Qte.Current != null) { if (s_frame % 6 == 0) Qte.Current.Press(); return; }
            if (StoryDirector.Playing) return;
            if (ElementTrial.Current is PathTrial path) { FollowTrial(path); return; }
            if (s_kept != null) { s_goal = s_kept; s_kept = null; s_stop = -1; s_busy = false; s_rest = 9999f; s_progress = Time.time; s_route?.SetGoal(s_goal.Box); }
            if (ElementTrial.Current is QuakeTrial) return;
            if (ElementTrial.Current != null) { if (ElementTrial.Current.Perfect) Press(Key.J); return; }
            if (GameFlow.State != GameFlow.Mode.Playing || Area.Current == null) return;
            if (Area.Current.areaName != s_area) Enter(Area.Current.areaName);
            if (s_fighting) { if (s_frame % 4 == 0) Press(Key.J); }
            else if (s_key) Press(Key.J);
            if (s_goal == null || PlayerControl.Blocked) return;
            // kỹ năng được trao sau câu thoại ở bệ ấn: có thêm thì dò lại đường
            if (s_frame % 30 == 0 && !s_busy && s_route != null && Able() != s_able) { Build(Able()); s_route.SetGoal(s_goal.Box); s_rest = 9999f; }
            if (s_goal.Done()) { Say($"  xong {s_goal.Name} ({Time.time - s_goalStart:0.0}s)"); Next(); return; }
            if (Time.time - s_progress > (InFight ? 240f : 300f)) { Say($"  KẸT ở {s_goal.Name}, vị trí {(Vector2)p.transform.position}"); Stop(); return; }
            if (s_goal.Act != null && s_goal.Box.Contains(p.transform.position) && !s_busy && s_frame % 12 == 0) s_goal.Act();
        }

        static void Next()
        {
            s_goal = s_goals.Count > 0 ? s_goals.Dequeue() : null;
            s_goalStart = s_progress = Time.time;
            s_rest = 9999f;
            s_busy = false;
            if (s_goal == null) { Say("HẾT MỤC TIÊU"); Report(); Stop(); return; }
            Ability now = Able();
            if (now != s_able || s_route == null) Build(now);
            if (!s_route.SetGoal(s_goal.Box)) Say($"  không có đường tới {s_goal.Name}");
        }

        static Ability Able()
        {
            Ability a = Ability.None;
            foreach (Ability x in Enum.GetValues(typeof(Ability))) if (x != Ability.None && PlayerAbilities.Current.Set.Has(x)) a |= x;
            return a;
        }

        /// <summary>Thử thách đi theo đường: mốc nào đang sáng thì đi tới mốc đó, xong trả lại mục tiêu cũ.</summary>
        static void FollowTrial(PathTrial path)
        {
            if (s_kept == null) { s_kept = s_goal; Say($"  thử thách {path.Count} mốc"); }
            if (path.Reached == s_stop || s_route == null) return;
            s_stop = path.Reached;
            Vector2 at = path.Next;
            s_goal = new Goal { Name = "mốc " + s_stop, Box = new Rect(at.x - 2.2f, at.y - 2.6f, 4.4f, 3.4f), Done = () => false };
            s_goalStart = s_progress = Time.time;
            s_rest = 9999f;
            s_busy = false;
            if (!s_route.SetGoal(s_goal.Box)) Say($"  không có đường tới mốc {s_stop}");
        }

        static void Build(Ability able)
        {
            s_able = able;
            s_route = new ChapterReach.Route(ChapterReach.Load(s_area), able).Flood(PlayerHealth.Current.transform.position);
        }

        static void Report() => Say($"{s_area}: {Time.time - s_areaStart:0}s, trong đó đánh {s_fight:0}s, thoại {s_talk:0}s; hạ {s_kills} quái, mất {s_hurt:0} máu, rơi {s_falls} lần");

        static void Enter(string area)
        {
            if (s_area != null) Report();
            s_area = area;
            s_areaStart = Time.time;
            s_fight = s_talk = s_hurt = 0f;
            s_kills = s_falls = 0;
            s_skip.Clear();
            s_spent.Clear();
            s_enemy = null;
            s_route = null;
            s_plats = UnityEngine.Object.FindObjectsByType<MovingPlatform>(FindObjectsInactive.Exclude);
            s_crumbles = UnityEngine.Object.FindObjectsByType<CrumblePlatform>(FindObjectsInactive.Exclude);
            s_leaves = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include).Where(c => c.name == "Leaf").ToArray();
            s_goals.Clear();
            LevelFile l = ChapterReach.Load(area);
            LevelEnt E(string id) => l.ents.First(e => e.id == id);
            Rect Box(LevelEnt e, float w = 3f) => new Rect(e.x - w * 0.5f, e.y - 0.6f, w, 3f);
            void Use(string id, string flag) { LevelEnt e = E(id); s_goals.Enqueue(new Goal { Name = id, Box = Box(e), Done = () => WorldState.Has(flag), Act = () => Interactable.All.Where(i => i.Available).OrderBy(i => Vector2.Distance(i.transform.position, new Vector2(e.x, e.y))).First().Interact() }); }
            void Get(string id) { s_goals.Enqueue(new Goal { Name = id, Box = Box(E(id), 2.4f), Done = () => WorldState.Has(id) }); }
            void Zone(string id, string flag) { LevelEnt e = E(id); s_goals.Enqueue(new Goal { Name = id, Box = new Rect(e.x - 3f, e.y - 0.6f, 6f, 3f), Done = () => WorldState.Has(flag), Fight = true }); }
            void Open(string id, ElementType el)
            {
                LevelEnt e = E(id);
                float side = 0f;
                s_goals.Enqueue(new Goal { Name = id, Box = new Rect(e.x - 5f, e.y - 0.6f, 10f, 3f), Done = () => WorldState.Has(id), Act = () =>
                {
                    PlayerCombat c = PlayerHealth.Current.GetComponent<PlayerCombat>();
                    if (c.Held.element != el && c.Slot(1 - c.HeldIndex).element == el) { c.Swap(); return; }
                    if (c.Held.element != el)
                    {
                        // người chơi ra đền khảm lại; máy đổi thẳng trong dữ liệu
                        Say($"  khảm {el} vào vũ khí xa");
                        WorldState.Data.Weapon(WorldState.Data.ranged).element = (int)el;
                        GameFlow.ApplyWeapon();
                        return;
                    }
                    side = e.x - c.transform.position.x;
                    if (c.Facing != (int)Mathf.Sign(side)) s_turn = (int)Mathf.Sign(side); else s_swing = 8;
                } });
            }
            void Exit(string to = null) { LevelEnt e = l.ents.Last(x => x.t == "exit" && (to == null || x.to == to)); s_goals.Enqueue(new Goal { Name = "lối ra", Box = new Rect(e.x - 2f, e.y - 0.6f, 4f, 4f), Done = () => false }); }
            LevelEnt big = l.ents.FirstOrDefault(e => e.t == "boss");
            s_arena = big != null ? big.x - 114f : 0f;
            void Arena(Realm r) => s_goals.Enqueue(new Goal { Name = "boss", Box = new Rect(big.x + 6f, big.y - 1f, 12f, 4f), Done = () => WorldState.Has(r.BossFlag) && UnityEngine.Object.FindAnyObjectByType<ColossusBoss>().StateName == "Gone", Fight = true });
            // nền nứt: nhảy lên rồi dậm xuống
            void Crack(string id) { LevelEnt e = E(id); s_goals.Enqueue(new Goal { Name = id, Box = new Rect(e.x - 9f, e.y - 0.6f, 18f, 3f), Done = () => WorldState.Has(id), Act = () => { if (s_moves.Count > 0) return; float d = e.x - PlayerHealth.Current.transform.position.x; if (Mathf.Abs(d) > 0.8f) { Push(new MotorInput { MoveX = Mathf.Sign(d) }, Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(d) * 4f), 3, 30)); return; } Push(new MotorInput { JumpPressed = true, JumpHeld = true }, 1); Push(new MotorInput { JumpHeld = true }, 22); Push(new MotorInput { MoveY = -1f, DashPressed = true }, 1); Push(new MotorInput { MoveY = -1f }, 40); } }); }
            // trận giữ thung lũng: đánh chuông rồi hạ hết ba đợt
            void Siege(string id) { LevelEnt e = E(id); s_goals.Enqueue(new Goal { Name = id, Box = Box(e), Done = () => WorldState.Has(id) && !StoryDirector.Playing, Fight = true, Act = () => { if (!SiegeCore.Running) Interactable.All.OfType<SiegeCore>().FirstOrDefault(s => s.Available)?.Interact(); } }); }
            s_sockets = l.ents.Where(e => e.t == "socket").Select(e => new Vector2(e.x, e.y)).ToArray();
            s_drops = l.ents.Where(e => e.t == "drop").Select(e => new Vector2(e.x, e.y)).OrderBy(e => e.y).ToArray();
            s_moves.Clear();
            s_socketAt = -99f;
            LevelEnt two = l.ents.FirstOrDefault(e => e.t == "zone" && !string.IsNullOrEmpty(e.need) && !WorldState.Has(e.done) && Story.Match(e.need, null));
            if (two != null) Zone(two.id, two.done);
            else switch (area)
            {
                case "HemNui":
                    if (WorldState.Has(Realms.Tho.RestoredFlag)) { Use("thach", "thach_thoend"); Open("gate_thuy", ElementType.Tho); Exit("BoSuoi"); break; }
                    Zone("zone_rua", "zone_HemNui_zone_rua"); Use("ab_slam", "ab_slam"); Crack("gate_nut"); Exit("SaMac"); break;
                case "SaMac": Zone("zone_giun", "zone_SaMac_zone_giun"); Use("ab_pillar", "ab_pillar"); Exit("MoQuang"); break;
                case "MoQuang": Use("ab_tho", "ab_tho"); Open("gate_mo", ElementType.Tho); Zone("zone_da", "zone_MoQuang_zone_da"); Exit("LongNui"); break;
                case "LongNui": Arena(Realms.Tho); Get(Realms.Tho.CoreFlag); Exit("HemNui"); break;
                case "BoSuoi":
                    if (WorldState.Has(Realms.Thuy.RestoredFlag)) { Use("luu", "luu_thuyend"); Open("gate_hoa", ElementType.Thuy); Exit("RungChay"); break; }
                    Use("ab_dive", "ab_dive"); Zone("zone_suoi", "zone_BoSuoi_zone_suoi"); Exit("ThacNuoc"); break;
                case "ThacNuoc": Use("ab_bash", "ab_bash"); Zone("zone_thac", "zone_ThacNuoc_zone_thac"); Exit("DaySau"); break;
                case "DaySau": Zone("zone_den", "zone_DaySau_zone_den"); Use("ab_thuy", "ab_thuy"); Open("gate_ngoc", ElementType.Thuy); Exit("ThanhPhoChim"); break;
                case "ThanhPhoChim": Zone("zone_giao", "zone_ThanhPhoChim_zone_giao"); Arena(Realms.Thuy); Get(Realms.Thuy.CoreFlag); Exit("BoSuoi"); break;
                case "RungChay":
                    if (WorldState.Has(Realms.Hoa.RestoredFlag)) { Use("nhat", "nhat_hoaend"); Exit("HanhLang"); break; }
                    Zone("zone_rong", "zone_RungChay_zone_rong"); Use("ab_glide", "ab_glide"); Exit("DongTro"); break;
                case "DongTro": Get("relic_ember"); Zone("zone_te", "zone_DongTro_zone_te"); Exit("SuonLua"); break;
                case "SuonLua": Zone("zone_dao", "zone_SuonLua_zone_dao"); Use("ab_hoa", "ab_hoa"); Open("gate_lua", ElementType.Hoa); Exit("MiengLua"); break;
                case "MiengLua": Arena(Realms.Hoa); Get(Realms.Hoa.CoreFlag); Exit("RungChay"); break;
                case "HanhLang": Crack("gate_loi"); Zone("zone_loi", "zone_HanhLang_zone_loi"); Exit("TamLoi"); break;
                case "TamLoi": Arena(Realms.Loi); Get(Realms.Loi.CoreFlag); Exit("DatHoang"); break;
                case "LongThan": Use("stele_0", "stele_0"); Exit(); break;
                case "DatHoang":
                    if (WorldState.Has("mien_mocend") && !WorldState.Has("siege_1")) { Siege("siege_1"); Use("oru", "mutant_ask"); break; }
                    if (WorldState.Has("luu_thuyend") && !WorldState.Has("siege_2")) { Siege("siege_2"); break; }
                    if (WorldState.Has(Realms.Loi.RestoredFlag)) { Use("lep", "lep_loiend"); if (WorldState.Has("memory_all")) Use("lep", "true_end"); break; }
                    if (WorldState.Has(WorldState.Restored)) { if (!WorldState.Has("oru_end")) Use("oru", "oru_end"); Exit("DongCo"); }
                    else { Use("oru", "oru_met"); Open("gate_city", ElementType.Hoa); Exit("NgoaiO"); }
                    break;
                case "NgoaiO": Use("stele_1", "stele_1"); Zone("zone_ngoaio", "zone_NgoaiO_zone_ngoaio"); Exit(); break;
                case "XuongGiaKim":
                    if (WorldState.Has("hammer")) { Use("kiem", "sq01_done"); break; }
                    Use("stele_2", "stele_2"); Zone("zone_kiem", "kiem_free"); Use("kiem", "kiem_talk"); Open("gate_xuong", ElementType.Hoa); Exit(); break;
                case "ThuVien": Use("ab_wall", "ab_wall"); Zone("zone_tv", "zone_ThuVien_zone_tv"); Exit(); break;
                case "KhoVuKhi": Get("hammer"); Zone("zone_elite", "elite_down"); Use("ab_kim", "ab_kim"); Use("stele_3", "stele_3"); Open("gate_kho1", ElementType.Kim); Open("gate_kho2", ElementType.Kim); Exit(); break;
                case "DenKim": Get("dew_kim"); Exit(); break;
                case "DenMoc": Get("dew_moc"); Exit(); break;
                case "DenTho": Get("dew_tho"); Exit(); break;
                case "DenThuy": Get("dew_thuy"); Exit(); break;
                case "DenHoa": Get("dew_hoa"); Exit(); break;
                case "DaiTanTich": Get("dew_trial"); Open("gate_boss", ElementType.Kim); Exit(); break;
                case "DongCo":
                    if (WorldState.Has(Realms.Moc.RestoredFlag)) { Open("gate_tho", ElementType.Moc); Exit("HemNui"); break; }
                    Zone("zone_heo", "zone_DongCo_zone_heo"); Open("gate_gai", ElementType.Kim); Use("stele_4", "stele_4"); Exit("BiaRung"); break;
                case "BiaRung": Zone("zone_bia", "zone_BiaRung_zone_bia"); Use("stele_5", "stele_5"); Use("ab_vine", "ab_vine"); Get("ut_lantern"); Exit("RungGia"); break;
                case "RungGia": Zone("zone_gia", "zone_RungGia_zone_gia"); Use("ab_bloom", "ab_bloom"); Get("dew_gia"); Use("stele_6", "stele_6"); Exit("ReCo"); break;
                case "ReCo": Use("ab_moc", "ab_moc"); Get("dew_moc"); Open("gate_re", ElementType.Moc); Zone("zone_buom", "zone_ReCo_zone_buom"); Use("seed_1", "seed_1"); Use("seed_2", "seed_2"); Use("stele_7", "stele_7"); Exit("LongCay"); break;
                case "LongCay": s_goals.Enqueue(new Goal { Name = "boss", Box = new Rect(120f, 13f, 12f, 4f), Done = () => WorldState.Has(Realms.Moc.BossFlag) && UnityEngine.Object.FindAnyObjectByType<ColossusBoss>().StateName == "Gone", Fight = true }); Get("core_moc"); Exit("DongCo"); break;
                case "LoPhanUng": s_goals.Enqueue(new Goal { Name = "boss", Box = new Rect(120f, 13f, 12f, 4f), Done = () => WorldState.Has(Realms.Kim.BossFlag) && UnityEngine.Object.FindAnyObjectByType<ColossusBoss>().StateName == "Gone", Fight = true }); Get("core_kim"); Exit(); break;
            }
            Prepare(area);
            Say($"== {area}");
            Next();
        }

        /// <summary>Người chơi biết tương khắc sẽ khảm hệ khắc vùng đang tới vào vũ khí gần (cần đã mở khảm và đã có hệ đó).</summary>
        static void Prepare(string area)
        {
            if (!WorldState.Has(WorldState.Inlay)) return;
            foreach (Realm r in Realms.All)
            {
                if (Array.IndexOf(r.Areas, area) < 0) continue;
                foreach (ElementType e in Enum.GetValues(typeof(ElementType)))
                {
                    if (e == ElementType.None || Elements.Evaluate(e, r.Element) != ElementRelation.Counter || !PlayerAbilities.Current.Set.HasElement(e)) continue;
                    WorldState.Data.Weapon(WorldState.Data.melee).element = (int)e;
                    GameFlow.ApplyWeapon();
                }
            }
        }

        static float s_arena, s_socketAt;
        static Vector2[] s_sockets = Array.Empty<Vector2>(), s_drops = Array.Empty<Vector2>();
        static readonly Queue<(MotorInput input, int steps)> s_moves = new Queue<(MotorInput, int)>();
        static int s_moved, s_hops;
        static float s_hopped, s_bashed;
        static void Push(MotorInput m, int steps) => s_moves.Enqueue((m, steps));

        /// <summary>Dựng cột ở bệ hổ phách và bật qua các giọt nước: bản đồ đường đi chỉ coi chúng là bệ đứng, phần bấm nút nằm ở đây.</summary>
        static bool Gear(PlayerHealth p, PlayerMotor motor, OriMovementController ctl, Vector2 at, out MotorInput m)
        {
            m = default;
            if (s_moves.Count > 0)
            {
                (MotorInput input, int steps) = s_moves.Peek();
                m = input;
                if (++s_moved >= steps) { s_moves.Dequeue(); s_moved = 0; }
                s_busy = false;
                return true;
            }
            if (motor.Grounded && (s_able & Ability.AmberPillar) != 0 && Time.time > s_socketAt + 9f)
                foreach (Vector2 k in s_sockets)
                {
                    float d = k.x - at.x;
                    if (Mathf.Abs(d) > 5f || Mathf.Abs(k.y - at.y) > 0.8f) continue;
                    s_busy = false;
                    if (Mathf.Abs(d) > 0.5f) { m.MoveX = Mathf.Sign(d) * Mathf.Clamp(Mathf.Abs(d), 0.35f, 1f); return true; }
                    s_socketAt = Time.time;
                    Push(MotorInput.None, 12);
                    Push(new MotorInput { MoveY = -1f, DashPressed = true }, 1);
                    Push(MotorInput.None, 45);
                    return true;
                }
            // đích nằm bên kia cột giọt nước thì phải leo hết cột, dù đích thấp hơn đỉnh thác
            if (s_drops.Length > 0 && s_goal.Box.center.x > s_drops[0].x + 14f && at.y < s_drops[s_drops.Length - 1].y + 4f && (s_able & Ability.TidalBash) != 0)
            {
                if (ctl.Bash.IsAiming)
                {
                    Vector2 t = ctl.Bash.Target.Position, next = t + new Vector2(6f, 10f);
                    foreach (Vector2 q in s_drops) if (q.y > t.y + 3f) { next = q + Vector2.up * 2f; break; }
                    Vector2 aim = (next - p.Center).normalized;
                    s_busy = false;
                    m.MoveX = aim.x; m.MoveY = aim.y;
                    s_hops = 0;
                    s_bashed = t.y;
                    m.BashHeld = ++s_moved < 10;
                    if (!m.BashHeld) s_moved = 0;
                    return true;
                }
                if (ctl.Bash.Candidate != null && !motor.Grounded && motor.Velocity.y < 9f && (s_hops >= motor.AirJumpLimit || ctl.Bash.Candidate.Position.y > s_bashed + 3f)) { s_moved = 0; m.BashPressed = m.BashHeld = true; s_busy = false; return true; }
                // giữa cột nước: canh dưới giọt kế tiếp mà nhảy, hết đà thì nhảy thêm trên không
                if (at.x > s_drops[0].x - 16f && at.x < s_drops[0].x + 8f && at.y > s_drops[0].y - 10f && at.y < s_drops[s_drops.Length - 1].y + 3f)
                {
                    Vector2 q = s_drops[s_drops.Length - 1] + new Vector2(0f, 8f);
                    foreach (Vector2 k in s_drops) if (k.y > at.y + 3f) { q = k; break; }
                    float d = q.x - at.x;
                    s_busy = false;
                    m.MoveX = Mathf.Abs(d) > 0.8f ? Mathf.Sign(d) : 0f;
                    m.JumpHeld = true;
                    if (motor.Grounded) { s_hops = 0; s_bashed = at.y; }
                    m.JumpPressed = motor.Grounded ? Mathf.Abs(d) < 2.5f && s_frame % 12 == 0 : motor.Velocity.y < 1.5f && s_hops < motor.AirJumpLimit && Time.time > s_hopped + 0.12f;
                    if (m.JumpPressed && !motor.Grounded) { s_hops++; s_hopped = Time.time; }
                    return true;
                }
            }
            return false;
        }

        static int s_turn, s_swing;
        /// <summary>Đang đứng trong phòng khóa hoặc sân boss (không bỏ qua quái nào).</summary>
        static bool InFight => s_goal != null && s_goal.Fight && Vector2.Distance(s_goal.Box.center, PlayerHealth.Current.Center) < (s_goal.Name == "boss" ? 60f : 17f);

        static bool Hostile(CombatTarget t) => t != null && t.IsAlive && t.isActiveAndEnabled && !(s_skip.TryGetValue(t, out float until) && Time.time < until) && (t.GetComponent<EnemyController>() != null || t.GetComponentInParent<ColossusBoss>() != null);

        static CombatTarget Find(Vector2 c)
        {
            CombatTarget best = null;
            float min = InFight ? 60f : 11f;
            foreach (CombatTarget t in CombatTarget.Active)
            {
                if (!Hostile(t)) continue;
                Vector2 d = t.Center - c;
                float high = t.GetComponentInParent<ColossusBoss>() != null || InFight ? 14f : 6f;
                if (Mathf.Abs(d.y) > high || Mathf.Abs(d.x) > min || !InFight && !Clear(c, t.Center)) continue;
                min = Mathf.Abs(d.x);
                best = t;
            }
            return best;
        }

        /// <summary>Không có gạch đặc chắn giữa hai điểm.</summary>
        static bool Clear(Vector2 a, Vector2 b)
        {
            for (int i = 1; i < 12; i++) { Vector2 q = Vector2.Lerp(a, b, i / 12f); if (s_route.Level.Solid(Mathf.FloorToInt(q.x / 2f), Mathf.FloorToInt(q.y / 2f))) return false; }
            return true;
        }

        static ColossusBoss s_boss;
        static float s_aimed;
        static ColossusBoss Boss() { if (s_boss == null) s_boss = UnityEngine.Object.FindAnyObjectByType<ColossusBoss>(); return s_boss; }

        /// <summary>
        /// Boss khổng lồ: điểm yếu nào đang trong tầm nhảy chém thì đánh, không thì tìm đường tới bệ gần nó nhất rồi chờ.
        /// Điểm yếu di chuyển theo tay và đầu nên cứ một lúc lại chọn lại.
        /// </summary>
        static CombatTarget WeakSpot(ColossusBoss boss, PlayerHealth p, Vector2 at)
        {
            CombatTarget near = null;
            float min = 9999f;
            foreach (ColossusWeakPoint w in boss.WeakPoints)
            {
                if (!w.Alive) continue;
                Vector2 d = w.Target.Center - p.Center;
                if (Mathf.Abs(d.x) < 4.5f && d.y > -2.5f && d.y < 6f && d.magnitude < min) { min = d.magnitude; near = w.Target; }
            }
            if (near != null) return near;
            if (Time.time < s_aimed) return null;
            s_aimed = Time.time + 1.5f;
            foreach (ColossusWeakPoint w in boss.WeakPoints.Where(q => q.Alive).OrderBy(q => Vector2.Distance(q.Target.Center, p.Center)))
            {
                Vector2 c = w.Target.Center;
                var box = new Rect(c.x - 4f, c.y - 6.5f, 8f, 7f);
                if (box.yMin < 14f) box.yMin = 13f;
                if (!s_route.SetGoal(box)) continue;
                s_goal.Box = box;
                s_rest = 9999f;
                return null;
            }
            // mọi điểm còn lại đang ở quá tầm: đứng bệ giữa chờ nó cúi đầu
            s_goal.Box = new Rect(s_arena + 109f, 21.5f, 10f, 3f);
            s_route.SetGoal(s_goal.Box);
            return null;
        }

        static readonly Dictionary<CombatTarget, float> s_spent = new Dictionary<CombatTarget, float>();

        static MotorInput Fixed()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (StoryDirector.Playing) { s_busy = false; s_wait = 6; s_fighting = false; return PlayerControl.ConsumeScript(); }
            if (!Running || p == null || PlayerControl.Blocked || s_goal == null || s_route == null) { s_fighting = false; return MotorInput.None; }
            var ctl = p.GetComponent<OriMovementController>();
            PlayerMotor motor = ctl.Motor;
            Vector2 at = p.transform.position;
            float dt = Time.fixedDeltaTime;
            // game đang khóa điều khiển (vừa rơi, hội thoại): không bấm gì, kẻo cú nhảy sau bị cụt nửa đầu
            if (PlayerControl.Blocked) { s_busy = false; s_wait = 6 + s_falls % 5; return MotorInput.None; }
            if (ElementTrial.Current is QuakeTrial quake) { s_busy = false; bool hop = motor.Grounded && quake.Incoming(p.Center.x) < 3.2f; return new MotorInput { JumpPressed = hop, JumpHeld = !motor.Grounded || hop }; }
            if (s_wait > 0) { s_wait--; return MotorInput.None; }
            if (s_turn != 0) { int d = s_turn; s_turn = 0; return new MotorInput { MoveX = d }; }
            if (s_swing > 0) { s_swing--; s_fighting = true; return MotorInput.None; }

            // lặp mãi một chỗ (bám trúng điểm ngoài lưới dò đường): bỏ ra xa một đoạn rồi tìm đường lại
            if (s_roam > 0) { s_roam--; s_busy = false; return new MotorInput { MoveX = s_roamDir }; }
            if (s_fighting || s_goal.Fight || Vector2.Distance(at, s_spot) > 2f) { s_spot = at; s_spotTime = Time.time; }
            else if (Time.time - s_spotTime > 14f && !s_goal.Box.Contains(at))
            {
                s_roamDir = motor.WallSide != 0 ? -motor.WallSide : -s_roamDir;
                s_roam = 70;
                s_spotTime = Time.time;
                Say($"  lặp một chỗ ở {at}, đi ra tìm đường lại");
            }

            if (Gear(p, motor, ctl, at, out MotorInput gear)) return gear;

            if (s_busy)
            {
                bool cling = motor.IsWallClinging;
                if (!motor.Grounded && !cling) s_left = true;
                bool end = s_step >= s_steps ? motor.Grounded || cling || motor.IsSwimming : s_step > 3 && s_left && (motor.Grounded || cling && s_macro.Climb == 0);
                if (!end && s_step < s_macro.Steps) return Hang(ChapterReach.Route.InputAt(s_macro, s_step++, s_side), ctl);
                if (!end && !motor.Grounded && !cling && !motor.IsSwimming) return new MotorInput { GrabHeld = s_macro.Grab };
                s_busy = false;
            }

            // đánh quái gần đó trước khi đi tiếp
            ColossusBoss boss = s_goal.Name == "boss" ? Boss() : null;
            s_enemy = boss != null && !boss.CoreOpen && boss.WeakLeft > 0 ? WeakSpot(boss, p, at) : s_kept != null ? null : Find(p.Center); // đang làm thử thách thì kệ quái
            if (boss != null && boss.CoreOpen && at.y > 15f && motor.Grounded)
            {
                // lõi mở mà còn đứng trên bệ: xuống sàn đã
                s_enemy = null;
                var low = new Rect(boss.Core.Center.x - 5f, 13f, 10f, 3f);
                if (s_goal.Box != low && s_route.SetGoal(low)) { s_goal.Box = low; s_rest = 9999f; }
            }
            s_fighting = s_enemy != null;
            if (s_enemy != null && !motor.IsWallClinging)
            {
                s_fight += dt;
                if (motor.Grounded) s_ground = at;
                var hands = p.GetComponent<PlayerCombat>();
                if (hands.HeldIndex == 1) hands.Swap(); // vũ khí gần: vùng Kim mang Hỏa, vùng sau được đổi sang hệ khắc (Prepare)
                s_spent.TryGetValue(s_enemy, out float spent);
                s_spent[s_enemy] = spent + dt;
                if (spent > (InFight ? 200f : 12f)) { s_skip[s_enemy] = Time.time + 6f; s_spent[s_enemy] = 6f; Say($"  bỏ qua {s_enemy.name} ở {s_enemy.Center}, SON {at}"); }
                Vector2 d = s_enemy.Center - p.Center;
                int dir = d.x >= 0f ? 1 : -1;
                float reach = 1.6f + s_enemy.Size.x * 0.5f;
                MotorInput m = default;
                if (Mathf.Abs(d.x) > reach) { if (motor.Grounded ? s_route.SafeWalk(at, dir, Moving()) : InFight || (at.x - s_ground.x) * dir < 0.6f) m.MoveX = dir; else if (!InFight && d.y < 2.6f) s_skip[s_enemy] = Time.time + 5f; }
                else if (motor.Facing != dir) m.MoveX = dir;
                if (d.y > 2.6f && Mathf.Abs(d.x) < 5f) { m.JumpPressed = motor.Grounded; m.JumpHeld = true; }
                s_last = s_enemy;
                return m;
            }
            if (s_last != null) { if (!s_last.IsAlive) s_kills++; s_last = null; }

            if (motor.Grounded && s_goal.Box.Contains(at)) return MotorInput.None;
            if (!motor.Grounded && !motor.IsWallClinging && !motor.IsSwimming) return MotorInput.None;
            s_side = motor.IsWallClinging ? motor.WallSide : motor.IsSwimming ? ChapterReach.Wet : 0;
            if (!s_route.Best(at, s_side, Moving(), out s_macro, out s_steps, out float rest))
            {
                // ngoài bản đồ đã dò: buông tường, hoặc nhích qua lại cho tới chỗ có đường
                if (++s_stuck % 1200 == 0) Say($"  chờ đường ở {at} tới {s_goal.Name}");
                if (motor.IsWallClinging) return MotorInput.None;
                return new MotorInput { MoveX = s_stuck % 240 < 40 ? (s_stuck / 240 % 2 == 0 ? 1 : -1) : 0 };
            }
            if (rest < s_rest - 0.5f) { s_rest = rest; s_progress = Time.time; }
            s_busy = true;
            s_left = false;
            s_hung = 0;
            s_step = 1;
            return ChapterReach.Route.InputAt(s_macro, 0, s_side);
        }

        /// <summary>Cú nhảy có đu dây: tới nhịp móc thì giữ nút L khi có nụ hoa trong tầm, đu đủ nhịp thì thả.</summary>
        static MotorInput Hang(MotorInput m, OriMovementController ctl)
        {
            if (s_macro.Latch <= 0) return m;
            if (s_hung == 0 && s_step > s_macro.Latch && ctl.Grapple.Candidate != null) { s_hung = s_step; m.BashPressed = true; }
            if (s_hung > 0 && s_step < s_hung + s_macro.Let) m.BashHeld = true;
            return m;
        }

        static CombatTarget s_last;
        static float s_rest, s_progress;
        static Vector2 s_ground;
        static int s_wait, s_roam, s_roamDir = 1;
        static Vector2 s_spot;
        static float s_spotTime;

        static List<Rect> Moving()
        {
            s_moving.Clear();
            foreach (MovingPlatform m in s_plats) { Bounds b = m.GetComponentInChildren<Collider>().bounds; s_moving.Add(new Rect(b.min.x, b.max.y - 0.4f, b.size.x, 0.4f)); }
            foreach (CrumblePlatform m in s_crumbles) { Collider c = m.GetComponentInChildren<Collider>(); if (c == null || !c.enabled) continue; Bounds b = c.bounds; s_moving.Add(new Rect(b.min.x, b.max.y - 0.4f, b.size.x, 0.4f)); }
            foreach (Collider c in s_leaves) if (c != null && c.enabled && c.gameObject.activeInHierarchy && c.transform.lossyScale.x > 0.8f) { Bounds b = c.bounds; s_moving.Add(new Rect(b.min.x, b.max.y - 0.4f, b.size.x, 0.4f)); }
            return s_moving;
        }
    }
}
