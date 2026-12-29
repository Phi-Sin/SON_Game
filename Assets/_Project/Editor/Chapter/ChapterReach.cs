using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SON.Chapter;
using SON.Core;
using SON.Player;
using SON.Traversal;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Kiểm tra bản đồ chơi được: cho <see cref="PlayerMotor"/> thật chạy trên lưới ô với hàng chục kiểu nhảy / lướt / leo,
    /// tìm đường nhanh nhất từ lối vào tới mọi vật thể. Trả về vật nào không tới được và thời gian di chuyển tối thiểu.
    /// Cổng khóa coi như đã mở, quái coi như không cản. Bệ di động coi như đứng ở ba điểm trên đường đi.
    /// </summary>
    public static class ChapterReach
    {
        const float Dt = 1f / 60f, W = 1.5f, H = 3.2f, Eps = 0.001f;

        sealed class GridBody : IMotorBody
        {
            public LevelFile L;
            public List<Rect> Thin = new List<Rect>();
            public Vector2 P;
            public float Drop;
            public bool Dead, OnThin;
            public Vector2 Position => P;

            bool Hit(float x, float y)
            {
                int x0 = Mathf.FloorToInt((x - W * 0.5f + Eps) / 2f), x1 = Mathf.FloorToInt((x + W * 0.5f - Eps) / 2f);
                int y0 = Mathf.FloorToInt((y + Eps) / 2f), y1 = Mathf.FloorToInt((y + H - Eps) / 2f);
                for (int j = y0; j <= y1; j++) for (int i = x0; i <= x1; i++) if (L.Solid(i, j)) return true;
                return false;
            }

            void Hazards()
            {
                int x0 = Mathf.FloorToInt((P.x - W * 0.5f + 0.35f) / 2f), x1 = Mathf.FloorToInt((P.x + W * 0.5f - 0.35f) / 2f);
                int y0 = Mathf.FloorToInt(P.y / 2f), y1 = Mathf.FloorToInt((P.y + H) / 2f);
                for (int j = y0; j <= y1; j++)
                    for (int i = x0; i <= x1; i++)
                    {
                        char c = L.At(i, j);
                        if (c == '^' && P.y < j * 2f + 1.1f || c == 'v' && P.y + H > j * 2f + 0.9f || c == '~' && P.y < j * 2f + 1.1f) Dead = true;
                    }
            }

            public MoveResult Move(Vector2 d)
            {
                var r = new MoveResult();
                float x = P.x + d.x;
                if (d.x != 0f && Hit(x, P.y))
                {
                    int s = d.x > 0f ? 1 : -1;
                    float edge = s > 0 ? Mathf.Floor((P.x + W * 0.5f + Eps) / 2f + 1f) * 2f - W * 0.5f : Mathf.Ceil((P.x - W * 0.5f - Eps) / 2f - 1f) * 2f + W * 0.5f;
                    x = s > 0 ? Mathf.Min(x, edge) : Mathf.Max(x, edge);
                    if (Hit(x, P.y)) x = P.x;
                    if (s > 0) r.HitWallRight = true; else r.HitWallLeft = true;
                }
                float y = P.y + d.y;
                OnThin = false;
                if (d.y > 0f && Hit(x, y))
                {
                    bool ok = false;
                    for (float q = 0.075f; q <= 0.376f && !ok; q += 0.075f)
                        foreach (int s in new[] { 1, -1 })
                            if (!Hit(x + q * s, y)) { r.LedgeCorrectionApplied = q * s; x += q * s; ok = true; break; }
                    if (!ok) { y = Mathf.Floor((P.y + H + Eps) / 2f + 1f) * 2f - H; if (Hit(x, y) || y > P.y + d.y) y = P.y; r.HitCeiling = true; }
                }
                else if (d.y <= 0f)
                {
                    float probe = Mathf.Min(y, P.y - 0.02f);
                    float land = float.NegativeInfinity;
                    if (Hit(x, probe)) { land = Mathf.Ceil((probe) / 2f) * 2f; if (land > P.y + 0.02f) land = P.y; }
                    if (Drop <= 0f)
                        for (int i = 0; i < Thin.Count; i++)
                        {
                            Rect t = Thin[i];
                            if (x + W * 0.5f <= t.xMin || x - W * 0.5f >= t.xMax) continue;
                            if (P.y >= t.yMax - 0.02f && probe <= t.yMax && t.yMax > land) { land = t.yMax; OnThin = true; }
                        }
                    if (!float.IsNegativeInfinity(land)) { y = land; r.Grounded = true; }
                }
                P = new Vector2(x, y);
                r.Position = P;
                if (Hit(x + 0.06f, y)) r.WallContact = 1; else if (Hit(x - 0.06f, y)) r.WallContact = -1;
                Drop -= Dt;
                Hazards();
                return r;
            }
        }

        internal struct Macro { public int D1, D2, Turn, Hold, Dash, Regrab, Climb, Again, Latch, Let; public bool Jump, Grab, DropThru, Walk, Glide; public int Steps; }

        static List<Macro> Macros(Ability ab, bool anchors)
        {
            bool wall = ab.HasFlag(Ability.WallCling), twice = ab.HasFlag(Ability.BloomJump), glide = ab.HasFlag(Ability.ThermalGlide), vine = anchors && ab.HasFlag(Ability.VineGrapple);
            var m = new List<Macro>();
            foreach (int d in new[] { -1, 1 })
            {
                m.Add(new Macro { Walk = true, D1 = d, D2 = d, Steps = 8, Dash = -1 });
                m.Add(new Macro { Walk = true, D1 = d, D2 = d, Steps = 30, Dash = -1 });
                foreach (int hold in new[] { 6, 40 })
                    foreach (int dash in new[] { -1, 12, 24, 38 })
                        m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = hold, Dash = dash, Steps = 260 });
                foreach (int turn in new[] { 10, 18, 26 })
                {
                    m.Add(new Macro { Jump = true, D1 = 0, D2 = d, Turn = turn, Hold = 40, Dash = -1, Steps = 260 });
                    m.Add(new Macro { Jump = true, D1 = d, D2 = -d, Turn = turn, Hold = 40, Dash = -1, Steps = 260 });
                    m.Add(new Macro { Jump = true, D1 = d, D2 = 0, Turn = turn, Hold = 40, Dash = -1, Steps = 260 });
                }
                m.Add(new Macro { Walk = true, D1 = d, D2 = -d, Turn = 14, Steps = 40, Dash = -1 });
                m.Add(new Macro { DropThru = true, D1 = 0, D2 = d, Turn = 12, Dash = -1, Steps = 260 });
                if (twice)
                {
                    // nhảy kép: nhịp hai ở gần đỉnh hoặc lúc đã rơi, có hoặc không lướt sau đó
                    foreach (int again in new[] { 16, 30, 44 })
                    {
                        m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = 300, Again = again, Dash = -1, Steps = 320 });
                        m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = 300, Again = again, Dash = again + 14, Steps = 320 });
                    }
                    foreach (int turn in new[] { 14, 30, 46 }) m.Add(new Macro { Jump = true, D1 = 0, D2 = d, Turn = turn, Hold = 300, Again = 24, Dash = -1, Steps = 320 });
                    m.Add(new Macro { Jump = true, D1 = d, D2 = -d, Turn = 24, Hold = 300, Again = 24, Dash = -1, Steps = 320 });
                }
                if (vine)
                    foreach (int latch in new[] { 6, 16, 28 })
                        foreach (int let in new[] { 26, 40, 56, 76 })
                            foreach (int dash in new[] { -1, 10 })
                                m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = 40, Latch = latch, Let = let, Dash = dash < 0 ? -1 : latch + let + dash, Steps = 420 });
                if (glide)
                {
                    m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = 40, Glide = true, Again = twice ? 26 : 0, Dash = -1, Steps = 900 });
                    // buông cánh giữa chừng để rơi xuống mỏm đá nhỏ
                    foreach (int let in new[] { 70, 105, 140, 180, 230 }) m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = 40, Glide = true, Let = let, Dash = -1, Steps = 600 });
                    foreach (int turn in new[] { 60, 120, 200, 300 }) m.Add(new Macro { Jump = true, D1 = 0, D2 = d, Turn = turn, Hold = 40, Glide = true, Dash = -1, Steps = 900 });
                }
                if (!wall) continue;
                if (twice) foreach (int again in new[] { 16, 34 }) m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = 300, Again = again, Dash = -1, Grab = true, Steps = 320 });
                foreach (int dash in new[] { -1, 12, 24 }) m.Add(new Macro { Jump = true, D1 = d, D2 = d, Hold = 40, Dash = dash, Grab = true, Steps = 260 });
                m.Add(new Macro { Jump = true, D1 = d, D2 = -d, Turn = 14, Hold = 40, Dash = -1, Grab = true, Steps = 260 });
                m.Add(new Macro { Walk = true, D1 = d, D2 = d, Grab = true, Steps = 20, Dash = -1 });
                m.Add(new Macro { Walk = true, D1 = d, D2 = -d, Turn = 14, Grab = true, Steps = 60, Dash = -1 });
            }
            m.Add(new Macro { DropThru = true, D1 = 0, D2 = 0, Dash = -1, Steps = 260 });
            return m;
        }

        /// <summary>Hành động khi đang bám tường; D = −1 là rời tường, 1 là quay lại phía tường.</summary>
        static readonly Macro[] ClingMacros =
        {
            new Macro { Climb = 1, Steps = 70, Dash = -1 }, new Macro { Climb = -1, Steps = 24, Dash = -1 },
            new Macro { Jump = true, D1 = -1, D2 = -1, Hold = 40, Dash = -1, Steps = 260 }, new Macro { Jump = true, D1 = -1, D2 = -1, Hold = 40, Dash = 14, Steps = 260 },
            new Macro { Jump = true, D1 = -1, D2 = -1, Hold = 40, Dash = -1, Regrab = 8, Steps = 260 }, new Macro { Jump = true, D1 = -1, D2 = -1, Hold = 40, Dash = 14, Regrab = 8, Steps = 260 },
            new Macro { Jump = true, D1 = -1, D2 = 1, Turn = 12, Hold = 40, Dash = -1, Regrab = 14, Steps = 260 }, new Macro { Jump = true, D1 = -1, D2 = 1, Turn = 20, Hold = 40, Dash = -1, Steps = 260 },
            new Macro { D1 = -1, D2 = -1, Dash = -1, Steps = 260 },
        };

        /// <summary>Bơi: tám hướng, và lao từ dưới nước lên bờ.</summary>
        static readonly Macro[] SwimMacros =
        {
            new Macro { D1 = 1, D2 = 1, Climb = 0, Dash = -1, Steps = 40 }, new Macro { D1 = -1, D2 = -1, Dash = -1, Steps = 40 }, new Macro { Climb = 1, Dash = -1, Steps = 40, Glide = true }, new Macro { Climb = -1, Dash = -1, Steps = 40, Glide = true },
            new Macro { D1 = 1, D2 = 1, Climb = 1, Dash = 0, Steps = 40, Glide = true }, new Macro { D1 = -1, D2 = -1, Climb = 1, Dash = 0, Steps = 40, Glide = true }, new Macro { D1 = 1, D2 = 1, Climb = -1, Dash = 0, Steps = 40, Glide = true }, new Macro { D1 = -1, D2 = -1, Climb = -1, Dash = 0, Steps = 40, Glide = true },
        };

        internal struct NodeData { public Vector2 P; public float T; public int Side; }

        /// <summary>Thế "đang bơi": dưới nước chỗ nào cũng dừng được nên chỉ cần lưới thưa.</summary>
        internal const int Wet = 2;
        const float WetGrid = 2f;

        static long Key(Vector2 p, int side) => side == Wet ? ((long)(Wet + 1) << 48) | ((long)Mathf.RoundToInt(p.x / WetGrid) << 24) | (uint)Mathf.RoundToInt(p.y / WetGrid) : ((long)(side + 1) << 48) | ((long)Mathf.RoundToInt(p.x) << 24) | (uint)Mathf.RoundToInt(p.y * (side == 0 ? 2f : 1f));

        /// <summary>Bản đồ di chuyển của một khu: dò mọi chỗ đứng tới được, rồi chỉ ra hành động tốt nhất để tới một đích.</summary>
        /// <summary>Dò với nhân vật yếu hơn thật một chút, để tìm bước nhảy quá sát sao.</summary>
        public static bool Handicap;

        public sealed class Route
        {
            public readonly LevelFile Level;
            readonly GridBody _body = new GridBody();
            readonly List<Rect> _still = new List<Rect>(), _all = new List<Rect>();
            readonly PlayerMotor _motor;
            readonly List<Macro> _macros;
            readonly List<Vector2> _anchors = new List<Vector2>();
            readonly List<(Rect area, Vector2 flow, bool water)> _env = new List<(Rect, Vector2, bool)>();
            readonly MovementTuningSO _tune;
            internal readonly Dictionary<long, NodeData> Nodes = new Dictionary<long, NodeData>();
            readonly Dictionary<long, List<(long from, float cost)>> _into = new Dictionary<long, List<(long, float)>>();
            Dictionary<long, float> _value;
            readonly Dictionary<long, int> _visits = new Dictionary<long, int>();
            readonly Dictionary<long, long> _from = new Dictionary<long, long>();
            Action<Vector2, float, int, int> _reach;

            public Route(LevelFile l, bool wall) : this(l, wall ? Ability.Dash | Ability.WallCling : Ability.Dash) { }

            public Route(LevelFile l, Ability ab)
            {
                Level = l;
                _body.L = l;
                for (int y = 0; y < l.h; y++)
                    for (int x = 0; x < l.w; x++)
                    {
                        if (l.At(x, y) != '-') continue;
                        int n = 1;
                        while (l.At(x + n, y) == '-') n++;
                        _still.Add(new Rect(x * 2f, y * 2f + 1.6f, n * 2f, 0.4f));
                        x += n;
                    }
                _all.AddRange(_still);
                foreach (LevelEnt e in l.ents)
                {
                    if (e.t == "anchor") _anchors.Add(new Vector2(e.x, e.y));
                    else if (e.t == "water") _env.Add((new Rect(e.x, e.y, e.w * 2f, e.h * 2f), new Vector2(e.dx, e.dy), true));
                    // cột hổ phách dựng trên bệ đá: đứng được trên đầu cột, cao 5 u
                    else if (e.t == "socket" && ab.HasFlag(Ability.AmberPillar)) _all.Add(new Rect(e.x - 1f, e.y + 4.6f, 2f, 0.4f));
                    // bật bóng nước: coi như đứng ngay chỗ giọt nước rồi nhảy tiếp, thấp hơn cú bật thật
                    else if (e.t == "drop" && ab.HasFlag(Ability.TidalBash)) _all.Add(new Rect(e.x - 1f, e.y - 1.4f, 2f, 0.4f));
                    else if (e.t == "stop" && l.theme == "ReCay") _all.Add(new Rect(e.x - 2.8f, e.y - 0.4f, 5.6f, 0.4f));
                    else if (e.t == "seed") for (int k = 0; k < Mathf.Max(1, e.n); k++) { Vector2 at = ChapterSceneBuilder.SeedLeaf(e, k); _all.Add(new Rect(at.x - 2.8f, at.y - 0.4f, 5.6f, 0.4f)); }
                    else if (e.t == "updraft") _env.Add((new Rect(e.x - e.w, e.y, e.w * 2f, e.h * 2f), new Vector2(0f, 40f), false));
                }
                foreach (LevelEnt e in l.ents)
                    if (e.t == "gearplat" || e.t == "crumble")
                        for (int k = 0; k <= (e.t == "crumble" ? 0 : 2); k++) _all.Add(new Rect(e.x + e.dx * k * 0.5f - 3.1f, e.y + e.dy * k * 0.5f - 0.4f, 6.2f, 0.4f));
                var tuning = AssetDatabase.LoadAssetAtPath<MovementTuningSO>("Assets/_Project/Data/Player/MovementTuning_Default.asset");
                if (Handicap)
                {
                    // người chơi thật không bấm đúng từng khung hình: đường đi phải thông cả khi nhảy thấp hơn, chạy chậm hơn, lướt ngắn hơn
                    tuning = UnityEngine.Object.Instantiate(tuning);
                    tuning.maxJumpHeight *= 0.955f;
                    tuning.maxRunSpeed *= 0.88f;
                    tuning.dashDistance *= 0.85f;
                }
                _tune = tuning;
                _motor = new PlayerMotor(tuning)
                {
                    AirJumpLimit = ab.HasFlag(Ability.BloomJump) ? tuning.maxAirJumps : 0, WallClingEnabled = ab.HasFlag(Ability.WallCling), SlamEnabled = false, PillarEnabled = false,
                    GlideEnabled = ab.HasFlag(Ability.ThermalGlide), SolarEnabled = false, DiveEnabled = ab.HasFlag(Ability.HydroDash), HydroDashEnabled = ab.HasFlag(Ability.HydroDash),
                };
                _macros = Macros(ab, _anchors.Count > 0);
                if (ab.HasFlag(Ability.HydroDash) && _env.Exists(v => v.water)) _macros.AddRange(SwimMacros);
            }

            internal IReadOnlyList<Macro> For(int side) => side == 0 || side == Wet ? (IReadOnlyList<Macro>)_macros : ClingMacros;

            internal static MotorInput InputAt(in Macro m, int i, int side)
            {
                int dir = m.Turn > 0 && i >= m.Turn ? m.D2 : m.D1;
                if (side != 0 && side != Wet) dir *= side;
                return new MotorInput
                {
                    MoveX = dir, MoveY = m.DropThru && i == 0 ? -1f : m.Climb, JumpPressed = (m.Jump || m.DropThru) && i == 0 || m.Again > 0 && i == m.Again,
                    JumpHeld = m.Jump && i < m.Hold, DashPressed = i == m.Dash, GrabHeld = m.Grab || m.Climb != 0 && !m.Glide || m.Glide && i > 24 && (m.Let == 0 || i < m.Let) || m.Regrab > 0 && i >= m.Regrab,
                };
            }

            /// <summary>Nụ hoa gần nhất trong tầm móc và không bị đất che (như <see cref="GrappleAnchor.Query"/>).</summary>
            bool Anchor(Vector2 c, out Vector2 best)
            {
                best = default;
                bool found = false; // không so lại min với bán kính: Mono tính float ở độ chính xác cao hơn nên phép so đó sai
                float min = _tune.grappleRadius * 0.96f;
                foreach (Vector2 a in _anchors)
                {
                    float d = Vector2.Distance(a, c);
                    if (d >= min || a.y < c.y) continue;
                    bool clear = true;
                    for (float q = 0f; q < d && clear; q += 0.8f) { Vector2 s = Vector2.Lerp(c, a, q / d); clear = !Level.Solid(Mathf.FloorToInt(s.x / 2f), Mathf.FloorToInt(s.y / 2f)); }
                    if (clear) { min = d; best = a; found = true; }
                }
                return found;
            }

            EnvironmentSample Env(Vector2 c)
            {
                EnvironmentSample s = EnvironmentSample.None;
                foreach (var v in _env)
                {
                    if (!v.area.Contains(c)) continue;
                    if (v.water) { s.InWater = true; s.WaterSurfaceY = Mathf.Max(s.WaterSurfaceY, v.area.yMax); s.Current += v.flow; }
                    else s.Updraft += v.flow.y * Mathf.Clamp01((v.area.yMax - c.y) / (v.area.height * 0.25f));
                }
                return s;
            }

            void Run(Vector2 from, int side, in Macro m)
            {
                if (side == Wet) side = 0;
                _body.P = from;
                _body.Dead = false;
                _body.Drop = 0f;
                _motor.Reset(from, side == 0);
                if (side != 0)
                {
                    for (int i = 0; i < 3; i++) _motor.ApplyResult(_body.Move(_motor.Step(new MotorInput { GrabHeld = true }, Dt)));
                    if (!_motor.IsWallClinging) return;
                }
                if (m.DropThru)
                {
                    _body.Move(new Vector2(0f, -0.01f));
                    if (!_body.OnThin) return;
                    _body.Drop = 0.22f;
                }
                bool left = false, hung = false;
                int letGo = 0;
                for (int i = 0; i < m.Steps; i++)
                {
                    MotorInput input = InputAt(m, i, side);
                    if (m.DropThru) { input.JumpPressed = false; input.MoveY = 0f; }
                    if (m.Again > 0 && i == m.Again) input.JumpPressed = true;
                    if (_env.Count > 0) _motor.SetEnvironment(Env(_body.P + new Vector2(0f, H * 0.5f)));
                    if (m.Latch > 0)
                    {
                        if (!hung && i >= m.Latch && i < m.Latch + 14 && !_motor.Grounded && Anchor(_body.P + new Vector2(0f, H * 0.5f), out Vector2 hook))
                        {
                            _motor.BeginGrapple(hook, Vector2.Distance(hook, _body.P + new Vector2(0f, H * 0.5f)) * _tune.grappleSnap);
                            hung = true;
                            letGo = i + m.Let;
                        }
                        else if (!hung && i >= m.Latch + 14) return;
                        if (hung && i == letGo && _motor.IsGrappling) _motor.ReleaseGrapple(_tune.grappleReleaseBoost);
                    }
                    MoveResult r = _body.Move(_motor.Step(input, Dt));
                    _motor.ApplyResult(r);
                    bool grounded = _motor.Grounded;
                    if (!grounded) left = true;
                    if (_body.Dead || _body.P.y < 1f) return;
                    float cost = (i + 1) * Dt;
                    if (_motor.IsWallClinging && (m.Climb == 0 ? i > 2 : i % 12 == 11)) { _reach(_body.P, cost, _motor.WallSide, i + 1); if (m.Climb == 0) return; }
                    if (grounded && (left || m.Walk && i % 8 == 7)) _reach(_body.P, cost + (m.Dash >= 0 ? 0.6f : 0f), 0, i + 1);
                    if (grounded && left && i > 2) return;
                    // đang bơi: mỗi nhịp là một chỗ dừng được
                    if (_motor.IsSwimming && i % 20 == 19) { _reach(_body.P, cost, Wet, i + 1); if (m.Steps < 100) return; }
                }
            }

            /// <summary>Dò từ một điểm; gọi nhiều lần thì gộp thêm.</summary>
            public Route Flood(Vector2 start)
            {
                var done = new HashSet<long>();
                var open = new SortedSet<(float t, long key)>();
                Nodes.Clear();
                _into.Clear();
                _from.Clear();
                long k0 = Key(start, 0);
                Nodes[k0] = new NodeData { P = start };
                open.Add((0f, k0));
                while (open.Count > 0)
                {
                    var top = open.Min;
                    open.Remove(top);
                    done.Add(top.key);
                    NodeData nd = Nodes[top.key];
                    _body.Thin = _all.Where(t => t.xMax > nd.P.x - 40f && t.xMin < nd.P.x + 40f).ToList();
                    _reach = (p, cost, side, steps) =>
                    {
                        long k = Key(p, side);
                        if (k == top.key) return;
                        if (!_into.TryGetValue(k, out var l)) _into[k] = l = new List<(long, float)>();
                        l.Add((top.key, cost));
                        if (done.Contains(k)) return;
                        float t = nd.T + cost;
                        if (Nodes.TryGetValue(k, out NodeData o)) { if (o.T <= t) return; open.Remove((o.T, k)); }
                        Nodes[k] = new NodeData { P = p, T = t, Side = side };
                        _from[k] = top.key;
                        open.Add((t, k));
                    };
                    foreach (Macro m in For(nd.Side)) Run(nd.P, nd.Side, m);
                }
                return this;
            }

            /// <summary>Đường nhanh nhất tới một vùng: các chỗ dừng và thời điểm tới đó. Rỗng nếu không tới được.</summary>
            internal List<NodeData> Path(Rect goal)
            {
                var path = new List<NodeData>();
                long best = 0;
                float t = float.PositiveInfinity;
                foreach (var n in Nodes) if (n.Value.Side == 0 && goal.Contains(n.Value.P) && n.Value.T < t) { t = n.Value.T; best = n.Key; }
                if (float.IsInfinity(t)) return path;
                for (long k = best, prev; ; k = prev) { path.Add(Nodes[k]); if (!_from.TryGetValue(k, out prev)) break; }
                path.Reverse();
                return path;
            }

            /// <summary>Đặt đích: tính thời gian còn lại từ mọi chỗ đứng. Trả về false nếu không chỗ nào tới được đích.</summary>
            public bool SetGoal(Rect goal)
            {
                _value = new Dictionary<long, float>();
                _visits.Clear();
                var open = new SortedSet<(float t, long key)>();
                foreach (var n in Nodes) if ((n.Value.Side == 0 || n.Value.Side == Wet) && goal.Contains(n.Value.P)) { _value[n.Key] = 0f; open.Add((0f, n.Key)); }
                bool any = open.Count > 0;
                while (open.Count > 0)
                {
                    var top = open.Min;
                    open.Remove(top);
                    if (!_into.TryGetValue(top.key, out var l)) continue;
                    foreach (var (from, cost) in l)
                    {
                        float t = top.t + cost;
                        if (_value.TryGetValue(from, out float o)) { if (o <= t) continue; open.Remove((o, from)); }
                        _value[from] = t;
                        open.Add((t, from));
                    }
                }
                return any;
            }

            /// <summary>Hành động tốt nhất từ đúng vị trí đang đứng, với bệ di động ở đúng chỗ của nó lúc này.</summary>
            internal bool Best(Vector2 p, int side, List<Rect> moving, out Macro best, out int steps, out float left)
            {
                best = default;
                steps = 0;
                left = float.PositiveInfinity;
                _body.Thin = _still.Where(t => t.xMax > p.x - 40f && t.xMin < p.x + 40f).Concat(moving).ToList();
                float min = float.PositiveInfinity;
                int minSteps = 0;
                float rest = 0f;
                _reach = (q, cost, sd, st) =>
                {
                    long k = Key(q, sd);
                    if (!_value.TryGetValue(k, out float v)) return;
                    _visits.TryGetValue(k, out int seen);
                    float c = cost + v + seen * 0.7f;
                    if (c < min) { min = c; minSteps = st; rest = v; }
                };
                foreach (Macro m in For(side))
                {
                    float before = min;
                    Run(p, side, m);
                    if (min < before) { best = m; steps = minSteps; left = rest; }
                }
                if (float.IsInfinity(min)) return false;
                long here = Key(p, side);
                _visits.TryGetValue(here, out int n);
                _visits[here] = n + 1;
                return true;
            }

            internal bool HasValue(long key) => _value.ContainsKey(key);

            /// <summary>Đi bộ một đoạn ngắn có an toàn không (không rơi hố, không chạm gai).</summary>
            public bool SafeWalk(Vector2 p, int dir, List<Rect> moving)
            {
                _body.Thin = _still.Where(t => t.xMax > p.x - 40f && t.xMin < p.x + 40f).Concat(moving).ToList();
                bool ok = false;
                _reach = (q, cost, sd, st) => { if (st == 8) ok = Mathf.Abs(q.y - p.y) < 0.6f; };
                Run(p, 0, new Macro { Walk = true, D1 = dir, D2 = dir, Steps = 8, Dash = -1 });
                return ok;
            }
        }

        /// <summary>Chỗ vào được mà không còn đường ra lối thoát (hố kẹt).</summary>
        public static List<string> Traps(string area, bool wall, Vector2? goal = null) => Traps(area, Of(wall), goal);
        static Ability Of(bool wall) => wall ? Ability.Dash | Ability.WallCling : Ability.Dash;
        public static List<string> Traps(string area, Ability wall, Vector2? goal = null)
        {
            LevelFile l = Load(area);
            LevelEnt x = l.ents.Last(e => e.t == "exit");
            Route r = Explore(area, wall);
            Vector2 g = goal ?? new Vector2(x.x, x.y);
            r.SetGoal(new Rect(g.x - 3f, g.y - 1f, 6f, 5f));
            var found = new List<Vector2>();
            foreach (var n in r.Nodes)
                if ((n.Value.Side == 0 || n.Value.Side == Wet) && !r.HasValue(n.Key) && !found.Any(v => Vector2.Distance(v, n.Value.P) < 8f)) found.Add(n.Value.P);
            return found.OrderBy(v => v.x).Select(v => $"{v.x:0},{v.y:0}").ToList();
        }

        static string s_seen;
        static Route s_route;
        /// <summary>Dò từ lối vào. Giữ lại lần dò cuối vì kiểm "tới được" và kiểm "hố kẹt" luôn đi liền nhau trên cùng một khu.</summary>
        static Route Explore(string area, Ability ab)
        {
            string key = $"{area}|{ab}|{Handicap}|" + AssetDatabase.LoadAssetAtPath<TextAsset>(ChapterSceneBuilder.LevelPath(area)).text;
            if (key == s_seen) return s_route;
            LevelFile l = Load(area);
            LevelEnt s = l.ents.First(e => e.t == "entry" && e.id == "start");
            s_route = new Route(l, ab).Flood(new Vector2(s.x, s.y));
            s_seen = key;
            return s_route;
        }

        public static LevelFile Load(string area) => JsonUtility.FromJson<LevelFile>(AssetDatabase.LoadAssetAtPath<TextAsset>(ChapterSceneBuilder.LevelPath(area)).text);

        static Dictionary<long, NodeData> Flood(LevelFile l, string entry, Ability wall)
        {
            LevelEnt s = l.ents.First(e => e.t == "entry" && e.id == entry);
            return new Route(l, wall).Flood(new Vector2(s.x, s.y)).Nodes;
        }

        /// <summary>Các chỗ đứng tới được gần một điểm (để tìm chỗ tắc).</summary>
        public static string Near(string area, bool wall, float x0, float x1, float y0, float y1)
        {
            LevelFile l = Load(area);
            return string.Join(" ", Flood(l, "start", Of(wall)).Values.Where(n => n.P.x >= x0 && n.P.x <= x1 && n.P.y >= y0 && n.P.y <= y1).OrderBy(n => n.P.x).Select(n => $"{n.P.x:0.#},{n.P.y:0.#}"));
        }

        static readonly HashSet<string> Targets = new HashSet<string> { "exit", "door", "site", "shrine", "npc", "relic", "chime", "event", "forge", "ability", "dew", "hammer", "core", "ore", "plant", "mineral", "stele", "sign", "gate", "zone", "entry", "enemy", "tree", "seed" };

        /// <summary>Báo cáo một khu: vật không tới được, và thời gian tới lối ra.</summary>
        public static string Check(string area, bool wall, out List<string> missing, out float exitTime) => Check(area, Of(wall), out missing, out exitTime);
        public static string Check(string area, Ability wall, out List<string> missing, out float exitTime)
        {
            LevelFile l = Load(area);
            Dictionary<long, NodeData> f = Explore(area, wall).Nodes;
            missing = new List<string>();
            exitTime = -1f;
            var sb = new StringBuilder();
            NodeData[] nodes = f.Values.ToArray();
            foreach (LevelEnt e in l.ents)
            {
                if (!Targets.Contains(e.t) || e.kind == "crack" || ChapterContentBuilder.Flying(e.kind)) continue;
                float t = float.PositiveInfinity;
                float rx = e.t == "ore" || e.t == "dew" || e.t == "relic" || e.t == "plant" || e.t == "mineral" ? 1.8f : 3f, ry = e.t == "ore" ? 3.6f : 4f;
                foreach (NodeData n in nodes) if (Mathf.Abs(n.P.x - e.x) < rx && n.P.y > e.y - ry && n.P.y < e.y + 2.5f && n.T < t) t = n.T;
                if (float.IsInfinity(t)) missing.Add($"{e.t}:{e.id}@{e.x},{e.y}");
                else if (e.t == "exit") exitTime = t;
                else if (e.t == "shrine" || e.t == "ability") sb.Append($" {e.id}={t:0}s");
            }
            return $"{area}: {nodes.Length} chỗ đứng, tới lối ra {exitTime:0.0}s, mốc{sb}; KHÔNG TỚI: {(missing.Count == 0 ? "không có" : string.Join(" ", missing))}";
        }

        /// <summary>
        /// Chạy thử màn rượt đuổi trên giấy: đi theo đường nhanh nhất với nhân vật yếu hơn thật (<see cref="Handicap"/>), cho thứ đuổi theo chạy đúng luật
        /// của <see cref="ChaseTrial"/>, trả về khoảng cách hẹp nhất (u). Âm là không ai thoát nổi, quá lớn là chẳng có gì phải chạy.
        /// </summary>
        public static float ChaseMargin(string area, Ability ab, ChaseTuningSO tune, out float time, out float slack)
        {
            LevelFile l = Load(area);
            LevelEnt e = l.ents.First(x => x.t == "chase"), dew = l.ents.First(x => x.t == "dew");
            List<NodeData> path = Explore(area, ab).Path(new Rect(dew.x - 2f, dew.y - 0.5f, 4f, 3f));
            time = path.Count > 0 ? path[path.Count - 1].T : -1f;
            slack = 0f;
            if (path.Count == 0) return -999f;
            var dir = new Vector2(e.dx, e.dy);
            var r = new Rect(e.x - e.w, e.y, e.w * 2f, e.h * 2f);
            float first = dir.x + dir.y > 0f ? Vector2.Dot(r.min, dir) : Vector2.Dot(r.max, dir), last = dir.x + dir.y > 0f ? Vector2.Dot(r.max, dir) : Vector2.Dot(r.min, dir);
            float level = first, run = -1f, min = float.PositiveInfinity, sum = 0f, n = 0f;
            for (int i = 1; i < path.Count; i++)
                for (float t = path[i - 1].T; t < path[i].T; t += Dt)
                {
                    Vector2 c = Vector2.Lerp(path[i - 1].P, path[i].P, Mathf.InverseLerp(path[i - 1].T, path[i].T, t)) + new Vector2(0f, H * 0.5f);
                    float at = Vector2.Dot(c, dir);
                    bool inside = r.Contains(c);
                    if (run < 0f) { if (!inside || at < first + e.phase) continue; run = 0f; }
                    run += Dt;
                    level = Mathf.Min(Mathf.Max(level + e.speed * Mathf.Clamp01(0.35f + run / tune.rampUp) * Dt, inside ? at - tune.Leash(dir) : level), last);
                    if (!inside) continue;
                    float gap = at - level - (dir.x != 0f ? W : H) * 0.5f;
                    min = Mathf.Min(min, gap);
                    sum += gap; n++;
                }
            slack = n > 0f ? sum / n : 0f;
            return min;
        }

        [MenuItem("SON/Chapter 1/Check Reachability")]
        static void Menu()
        {
            foreach (string a in ChapterSceneBuilder.Areas) Debug.Log("[SON] " + Check(a, AbilityAt(a), out _, out _));
        }

        /// <summary>Khu nào SON đã có Bám Tường khi tới lần đầu (lấy từ bảng tiến trình của GameFlow).</summary>
        public static bool HasWall(string area) => GameFlow.TestStarts.First(t => t.Area == area).Abilities.HasFlag(Ability.WallCling);
        public static Ability AbilityAt(string area) => GameFlow.TestStarts.First(t => t.Area == area).Abilities;
    }
}
