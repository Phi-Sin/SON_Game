using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Player
{
    /// <summary>
    /// Bảng gợi ý phím và trạng thái di chuyển cho bản thử (chỉ Editor / bản debug). F1 để ẩn/hiện.
    /// UI thật sẽ làm bằng UI Toolkit ở GĐ sau.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // chỉ có bộ đệm chữ
    public class TraversalDebugHud : MonoBehaviour
    {
        [SerializeField] OriMovementController player;
        [SerializeField] bool visible = true;

        GUIStyle _box;
        GUIStyle _hint;

        const string Controls =
            "PHÍM THỬ (F1 ẩn/hiện)\n" +
            "Di chuyển: A/D hoặc ←/→ · cần trái\n" +
            "Nhảy: Space · A   (Nhảy Kép Nở Hoa: thêm 2 lần trên không)\n" +
            "Dash: Left Shift · B\n" +
            "Bám tường: giữ Ctrl · RT (sát tường), W/S để leo lên/xuống, Space để bật ra\n" +
            "Tidal Bash: tới gần giọt sương xanh, giữ L hoặc chuột phải · LT,\n" +
            "    chọn hướng bằng WASD/cần, thả ra để phóng\n" +
            "Móc Dây Leo: gần nụ hoa hồng giữ L · LT, A/D đẩy đà, W/S thu/thả dây, thả để văng\n" +
            "Đập Đất: trên không giữ S + Shift · Cột Hổ Phách: trên đất giữ S + Shift\n" +
            "Nước: A/D bơi, Space nhảy lên bờ · Lặn Sâu: W/S lặn · Lướt Nước: Shift theo hướng phím (360°)\n" +
            "Lướt Khí Nóng: trên không giữ Ctrl · RT (vào luồng khí nóng để bay lên) · Chân Hỏa: trên không W + Shift\n" +
            "Tidal Bash được cả vào quái đang choáng · Đánh hệ Thủy xuống dung nham để làm nguội thành đá\n" +
            "Combo 3 nhịp: J · chuột trái · X     Đổi hệ: 1–5 · Q/E · LB/RB\n" +
            "Kỹ năng Nguyên Tố: K · Y (tốn Spirit)   Tuyệt kỹ Lõi: U · RT (đầy Nộ Hoa)\n" +
            "Bánh xe Ngũ Hành: giữ Tab · LT (xa giọt sương), chọn hướng, thả\n" +
            "F3: nạp đầy Spirit + Nộ Hoa · F4: khóa/mở hệ Hỏa (thử ổ khóa trên quái Kim)\n" +
            "Quái: dấu ! đỏ = sắp ra đòn (né / lùi); Đài Hoa Nhụy hồng = điểm hồi sinh, hồi đầy\n" +
            "Phòng khóa–chìa: F5 khóa lại kỹ năng + đóng cổng · F6 mở hết";

        void Awake()
        {
            if (player == null) player = FindAnyObjectByType<OriMovementController>();
            if (!Application.isEditor && !Debug.isDebugBuild) enabled = false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) visible = !visible;
        }

        void OnGUI()
        {
            if (!visible || player == null || player.Motor == null) return;
            if (_box == null)
            {
                _box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 22, wordWrap = false };
                _box.padding = new RectOffset(10, 10, 8, 8);
                _hint = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 28, fontStyle = FontStyle.Bold };
            }

            var m = player.Motor;
            float scale = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            string status = $"Trạng thái: {player.StateMachine.Current}{(m.IsSwimming ? " (bơi)" : m.IsGliding ? " (lướt khí nóng)" : "")}   " +
                            $"Nhảy trên không còn: {m.AirJumpsLeft}   " +
                            $"Dash: {(m.CanDash ? "sẵn sàng" : $"hồi {Mathf.Max(0f, m.DashCooldownTimer):0.0}s")}";
            var abilities = SON.Traversal.PlayerAbilities.Current;
            if (abilities != null && abilities.Set != null) status += "\nKỹ năng: " + AbilityList(abilities.Set);
            GUI.Box(new Rect(16, 16, 1080, 650), Controls + "\n\n" + status, _box);

            if (m.IsSwimming && !m.DiveEnabled)
            {
                const float sw = 900f;
                GUI.Box(new Rect((Screen.width / scale - sw) * 0.5f, 800f, sw, 64f), "Chưa có Lặn Sâu: chỉ nổi trên mặt nước", _hint);
            }

            VineGrapple grapple = player.Grapple;
            if (grapple != null && grapple.Enabled && (grapple.IsAttached || grapple.Candidate != null) &&
                (player.Bash == null || !player.Bash.Enabled || (!player.Bash.IsAiming && player.Bash.Candidate == null)))
            {
                string gh = grapple.IsAttached ? "Đang đu: A/D đẩy đà · W/S thu/thả dây · thả L để văng · Space bật lên"
                                               : "Trong tầm nụ hoa: GIỮ L / chuột phải / LT để móc dây";
                float gw = 1000f;
                GUI.Box(new Rect((Screen.width / scale - gw) * 0.5f, 880f, gw, 64f), gh, _hint);
            }

            TidalBash bash = player.Bash;
            if (bash != null && bash.Enabled && (bash.IsAiming || bash.Candidate != null))
            {
                string hint = bash.IsAiming
                    ? $"Chọn hướng rồi THẢ để phóng  ({bash.AimTimeRemaining:0.0}s)"
                    : "Trong tầm Bash: GIỮ L / chuột phải / LT";
                float w = 820f;
                float virtualWidth = Screen.width / scale;
                GUI.Box(new Rect((virtualWidth - w) * 0.5f, 880f, w, 64f), hint, _hint);
            }
        }
        static readonly System.Text.StringBuilder s_sb = new System.Text.StringBuilder(256);

        static string AbilityList(SON.Traversal.AbilitySet set)
        {
            s_sb.Clear();
            for (int i = 0; i < SON.Traversal.Abilities.Count; i++)
            {
                var a = SON.Traversal.Abilities.At(i);
                if (!set.Has(a)) continue;
                if (s_sb.Length > 0) s_sb.Append(" · ");
                s_sb.Append(SON.Traversal.Abilities.DisplayName(a));
            }
            if (s_sb.Length == 0) s_sb.Append("(chưa có)");
            return s_sb.ToString();
        }
    }
}
