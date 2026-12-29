using System;
using SON.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SON.Chapter
{
    /// <summary>Việc người chơi đổi phím được.</summary>
    public enum GameAct { Left, Right, Up, Down, Jump, Dash, Grab, Bash, Attack, Skill, Ultimate, Swap, Flask, Tool1, Tool2, Tool3, Tool4, Interact, Map, Ask }

    /// <summary>
    /// Phím của từng việc: đổi phím, lưu lại, và tên phím theo thiết bị đang dùng (bàn phím, tay cầm Xbox, PlayStation, Switch).
    /// Mọi chữ trong game viết phím mặc định trong ngoặc nhọn, vd. {F}; <see cref="Resolve"/> đổi nó thành phím thật.
    /// </summary>
    [NoAutoStaticsCleanup] // tự dọn trong ResetStatics
    public static class KeyMap
    {
        /// <summary>token: tên trong ngoặc nhọn; key, pad: đường dẫn mặc định, dùng để tìm đúng chỗ gắn phím trong file input.</summary>
        readonly struct Row
        {
            public readonly GameAct Act; public readonly string Action, Token, Key, Pad, Label;
            public Row(GameAct a, string action, string token, string key, string pad, string label) { Act = a; Action = action; Token = token; Key = key; Pad = pad; Label = label; }
        }

        static readonly Row[] s_rows =
        {
            new Row(GameAct.Left, "Move", "A", "<Keyboard>/a", null, "Sang trái"),
            new Row(GameAct.Right, "Move", "D", "<Keyboard>/d", null, "Sang phải"),
            new Row(GameAct.Up, "Move", "W", "<Keyboard>/w", null, "Nhìn lên, leo lên"),
            new Row(GameAct.Down, "Move", "S", "<Keyboard>/s", null, "Nhìn xuống, leo xuống"),
            new Row(GameAct.Jump, "Jump", "SPACE", "<Keyboard>/space", "<Gamepad>/buttonSouth", "Nhảy"),
            new Row(GameAct.Dash, "Dash", "SHIFT", "<Keyboard>/leftShift", "<Gamepad>/buttonEast", "Lướt"),
            new Row(GameAct.Grab, "Grab", "CTRL", "<Keyboard>/leftCtrl", "<Gamepad>/rightTrigger", "Bám tường, lượn"),
            new Row(GameAct.Bash, "Bash", "L", "<Keyboard>/l", "<Gamepad>/leftTrigger", "Kỹ năng di chuyển"),
            new Row(GameAct.Attack, "Attack", "J", "<Keyboard>/j", "<Gamepad>/buttonWest", "Đánh"),
            new Row(GameAct.Skill, "Skill", "K", "<Keyboard>/k", "<Gamepad>/buttonNorth", "Kỹ năng 1"),
            new Row(GameAct.Ultimate, "Ultimate", "U", "<Keyboard>/u", "<Gamepad>/rightTrigger", "Kỹ năng 2"),
            new Row(GameAct.Swap, "Previous", "Q", "<Keyboard>/q", "<Gamepad>/leftShoulder", "Đổi vũ khí"),
            new Row(GameAct.Flask, "Flask", "R", "<Keyboard>/r", "<Gamepad>/dpad/down", "Uống Bình Nhựa Hoa"),
            new Row(GameAct.Tool1, "Tool1", "1", "<Keyboard>/1", null, "Đồ nghề 1"),
            new Row(GameAct.Tool2, "Tool2", "2", "<Keyboard>/2", null, "Đồ nghề 2"),
            new Row(GameAct.Tool3, "Tool3", "3", "<Keyboard>/3", null, "Đồ nghề 3"),
            new Row(GameAct.Tool4, "Tool4", "4", "<Keyboard>/4", null, "Đồ nghề 4"),
            new Row(GameAct.Interact, "Interact", "F", "<Keyboard>/f", "<Gamepad>/dpad/up", "Tương tác, nói chuyện"),
            new Row(GameAct.Map, "Map", "M", "<Keyboard>/m", "<Gamepad>/select", "Bản đồ"),
            new Row(GameAct.Ask, "Ask", "T", "<Keyboard>/t", "<Gamepad>/rightStickPress", "Hỏi Lép"),
        };

        const string Saved = "son.keys";
        static InputAction[] s_actions;
        static int[] s_key, s_pad;
        static InputActionRebindingExtensions.RebindingOperation s_wait;

        /// <summary>Tay cầm đang là thiết bị dùng gần nhất.</summary>
        public static bool Pad { get; private set; }
        public static bool Waiting => s_wait != null;
        /// <summary>Đổi thiết bị, đổi phím: mọi chữ có tên phím phải viết lại.</summary>
        public static event Action Changed;
        public static int Count => s_rows.Length;
        public static string Label(GameAct a) => s_rows[(int)a].Label;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_actions = null; s_wait?.Dispose(); s_wait = null; Pad = false; Changed = null; }

        static bool Load()
        {
            if (s_actions != null) return true;
            InputActionAsset asset = ChapterContentSO.Current != null ? ChapterContentSO.Current.input : null;
            if (asset == null) return false;
            asset.RemoveAllBindingOverrides();
            string kept = PlayerPrefs.GetString(Saved, "");
            if (kept.Length > 0) asset.LoadBindingOverridesFromJson(kept);
            InputActionMap map = asset.FindActionMap("Player", true);
            s_key = new int[s_rows.Length]; s_pad = new int[s_rows.Length];
            var found = new InputAction[s_rows.Length];
            for (int i = 0; i < s_rows.Length; i++)
            {
                InputAction a = found[i] = map.FindAction(s_rows[i].Action, true);
                s_key[i] = s_pad[i] = -1;
                for (int b = 0; b < a.bindings.Count; b++)
                {
                    if (a.bindings[b].path == s_rows[i].Key) s_key[i] = b;
                    if (a.bindings[b].path == s_rows[i].Pad) s_pad[i] = b;
                }
                a.Enable();
            }
            s_actions = found;
            return true;
        }

        public static InputAction Action(GameAct a) => Load() ? s_actions[(int)a] : null;
        public static bool Pressed(GameAct a) { InputAction x = Action(a); return x != null && s_wait == null && x.WasPressedThisFrame(); }

        // ---------- thiết bị ----------

        /// <summary>Gọi mỗi khung: xem người chơi vừa bấm vào bàn phím, chuột hay tay cầm.</summary>
        public static void Tick()
        {
            Load();
            bool pad = Pad;
            Gamepad g = Gamepad.current;
            if (g != null && (Hit(g.buttonSouth) || Hit(g.buttonEast) || Hit(g.buttonWest) || Hit(g.buttonNorth) || Hit(g.leftShoulder) || Hit(g.rightShoulder) || Hit(g.leftTrigger) || Hit(g.rightTrigger)
                || Hit(g.dpad.up) || Hit(g.dpad.down) || Hit(g.dpad.left) || Hit(g.dpad.right) || Hit(g.startButton) || Hit(g.selectButton) || g.leftStick.ReadValue().sqrMagnitude > 0.3f)) pad = true;
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) pad = false;
            if (g == null) pad = false;
            Use(pad);
        }

        static bool Hit(ButtonControl b) => b.wasPressedThisFrame;
        public static void Use(bool pad) { if (pad == Pad) return; Pad = pad; Changed?.Invoke(); }
        public static void Refresh() => Changed?.Invoke();

        // ---------- đổi phím ----------

        public static bool CanRebind(GameAct a, bool pad) => Load() && (pad ? s_pad : s_key)[(int)a] >= 0;

        public static string PathOf(GameAct a, bool pad)
        {
            if (!Load()) return pad ? s_rows[(int)a].Pad : s_rows[(int)a].Key;
            int i = (pad ? s_pad : s_key)[(int)a];
            return i < 0 ? null : s_actions[(int)a].bindings[i].effectivePath;
        }

        /// <summary>Chờ người chơi bấm phím mới. Esc hoặc Start thì thôi. Xong gọi <paramref name="done"/>.</summary>
        public static void Listen(GameAct a, bool pad, Action done)
        {
            if (!CanRebind(a, pad) || s_wait != null) { done?.Invoke(); return; }
            InputAction x = s_actions[(int)a];
            x.Disable();
            var op = x.PerformInteractiveRebinding((pad ? s_pad : s_key)[(int)a])
                .WithControlsHavingToMatchPath(pad ? "<Gamepad>" : "<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey").WithControlsExcluding("<Keyboard>/escape").WithControlsExcluding("<Gamepad>/start").WithControlsExcluding("<Gamepad>/leftStick").WithControlsExcluding("<Gamepad>/rightStick")
                .WithCancelingThrough(pad ? "<Gamepad>/start" : "<Keyboard>/escape")
                .OnMatchWaitForAnother(0.05f);
            if (!pad) op.WithControlsHavingToMatchPath("<Mouse>/middleButton").WithControlsHavingToMatchPath("<Mouse>/forwardButton").WithControlsHavingToMatchPath("<Mouse>/backButton");
            // tự áp phím để còn đổi chỗ với việc đang giữ phím đó
            op.OnApplyBinding((o, path) => Set(a, pad, path));
            void End() { op.Dispose(); s_wait = null; x.Enable(); done?.Invoke(); }
            op.OnComplete(_ => End()).OnCancel(_ => End());
            s_wait = op;
            op.Start();
        }

        /// <summary>Gắn phím mới. Việc khác đang dùng đúng phím đó thì nhận lại phím cũ, nên không bao giờ có hai việc chung một phím vì đổi phím.</summary>
        public static void Set(GameAct a, bool pad, string path)
        {
            if (!CanRebind(a, pad)) return;
            path = Short(path);
            string old = PathOf(a, pad);
            if (old == path) return;
            for (int i = 0; i < s_rows.Length; i++)
                if (i != (int)a && CanRebind((GameAct)i, pad) && PathOf((GameAct)i, pad) == path) { Apply((GameAct)i, pad, old); break; }
            Apply(a, pad, path);
            Save();
        }

        static void Apply(GameAct a, bool pad, string path) => s_actions[(int)a].ApplyBindingOverride((pad ? s_pad : s_key)[(int)a], path);

        /// <summary>"/Keyboard/k" và "&lt;Keyboard&gt;/k" là một.</summary>
        static string Short(string p)
        {
            if (string.IsNullOrEmpty(p) || p[0] != '/') return p;
            int s = p.IndexOf('/', 1);
            string device = p.Substring(1, s - 1);
            string kind = device.StartsWith("Keyboard") ? "Keyboard" : device.StartsWith("Mouse") ? "Mouse" : "Gamepad";
            return "<" + kind + ">" + p.Substring(s);
        }

        public static void ResetAll()
        {
            if (!Load()) return;
            foreach (InputAction a in s_actions) a.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(Saved);
            Changed?.Invoke();
        }

        static void Save()
        {
            PlayerPrefs.SetString(Saved, ChapterContentSO.Current.input.SaveBindingOverridesAsJson());
            Changed?.Invoke();
        }

        // ---------- tên phím ----------

        enum Family { Xbox, PlayStation, Switch }
        static Family Kind
        {
            get
            {
                Gamepad g = Gamepad.current;
                if (g == null) return Family.Xbox;
                string n = g.layout + g.description.manufacturer + g.description.product;
                if (n.Contains("DualShock") || n.Contains("DualSense") || n.Contains("Sony")) return Family.PlayStation;
                return n.Contains("Switch") || n.Contains("Nintendo") ? Family.Switch : Family.Xbox;
            }
        }

        static readonly string[] s_faces = { "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger", "start", "select", "leftStickPress", "rightStickPress" };
        static readonly string[][] s_faceNames =
        {
            new[] { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "Menu", "View", "L3", "R3" },
            new[] { "✕", "○", "□", "△", "L1", "R1", "L2", "R2", "Options", "Share", "L3", "R3" },
            new[] { "B", "A", "Y", "X", "L", "R", "ZL", "ZR", "+", "-", "L3", "R3" },
        };
        static readonly Color[][] s_faceColors =
        {
            new[] { new Color(0.56f, 0.9f, 0.5f), new Color(1f, 0.5f, 0.44f), new Color(0.5f, 0.74f, 1f), new Color(1f, 0.84f, 0.42f) },
            new[] { new Color(0.6f, 0.74f, 1f), new Color(1f, 0.5f, 0.5f), new Color(1f, 0.64f, 0.86f), new Color(0.5f, 0.9f, 0.72f) },
            new[] { new Color(1f, 0.84f, 0.42f), new Color(1f, 0.5f, 0.44f), new Color(0.56f, 0.9f, 0.5f), new Color(0.5f, 0.74f, 1f) },
        };
        static readonly Color s_gold = new Color(1f, 0.83f, 0.42f);

        /// <summary>Tên và màu của một phím theo đường dẫn.</summary>
        static string Name(string path, out Color color)
        {
            color = s_gold;
            if (string.IsNullOrEmpty(path)) return "?";
            string k = path.Substring(path.IndexOf('/') + 1);
            if (path.StartsWith("<Gamepad>"))
            {
                if (k.StartsWith("dpad/")) return "D-pad " + (k[5] == 'u' ? "↑" : k[5] == 'd' ? "↓" : k[5] == 'l' ? "←" : "→");
                int i = Array.IndexOf(s_faces, k), f = (int)Kind;
                if (i < 0) return k;
                if (i < 4) color = s_faceColors[f][i];
                return s_faceNames[f][i];
            }
            if (path.StartsWith("<Mouse>")) return k switch { "leftButton" => "LMB", "rightButton" => "RMB", "middleButton" => "MMB", "forwardButton" => "Mouse 5", "backButton" => "Mouse 4", _ => k };
            switch (k)
            {
                case "leftShift": case "rightShift": return "Shift";
                case "leftCtrl": case "rightCtrl": return "Ctrl";
                case "leftAlt": case "rightAlt": return "Alt";
                case "upArrow": return "↑";
                case "downArrow": return "↓";
                case "leftArrow": return "←";
                case "rightArrow": return "→";
            }
            if (k.Length == 1) return k.ToUpperInvariant();
            return char.ToUpperInvariant(k[0]) + k.Substring(1);
        }

        /// <summary>Tên phím của một việc trên thiết bị đang dùng (hoặc <paramref name="pad"/> chỉ định).</summary>
        public static string Name(GameAct a, out Color color, bool? pad = null)
        {
            bool p = pad ?? Pad;
            string path = PathOf(a, p);
            if (path != null) return Name(path, out color);
            color = s_gold;
            // việc không có nút riêng trên tay cầm
            if (a <= GameAct.Down) return a == GameAct.Left ? "L ←" : a == GameAct.Right ? "L →" : a == GameAct.Up ? "L ↑" : "L ↓";
            return "D-pad →";
        }

        public static string Name(GameAct a) => Name(a, out _);

        /// <summary>Chữ trong ngoặc nhọn thành phím thật, có màu. Không phải tên phím quen thì giữ nguyên.</summary>
        static string Tag(string token)
        {
            string name = null;
            Color c = s_gold;
            for (int i = 0; i < s_rows.Length; i++) if (s_rows[i].Token == token) { name = Name(s_rows[i].Act, out c); break; }
            if (name == null)
                switch (token)
                {
                    // phím cố định của menu
                    case "ESC": name = Pad ? Name("<Gamepad>/buttonEast", out c) : "Esc"; break;
                    case "PAUSE": name = Pad ? Name("<Gamepad>/start", out c) : "Esc"; break;
                    case "OK": name = Pad ? Name("<Gamepad>/buttonSouth", out c) : Name(GameAct.Interact); break;
                    case "TAB": name = Pad ? Name("<Gamepad>/rightShoulder", out c) : "Tab"; break;
                    case "E": name = Pad ? Name("<Gamepad>/buttonNorth", out c) : "E"; break;
                    case "EQUIP": name = Pad ? Name("<Gamepad>/buttonWest", out c) : "R"; break;
                    case "MOVE": name = Pad ? "L" : "W A S D"; break;
                    default: name = token; break;
                }
            return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + "><b>[" + name + "]</b></color>";
        }

        public static string Resolve(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('{') < 0) return s;
            var b = new System.Text.StringBuilder(s.Length + 48);
            for (int i = 0; i < s.Length; i++)
            {
                int e = s[i] == '{' ? s.IndexOf('}', i) : -1;
                if (e < 0) { b.Append(s[i]); continue; }
                b.Append(Tag(s.Substring(i + 1, e - i - 1)));
                i = e;
            }
            return b.ToString();
        }
    }
}
