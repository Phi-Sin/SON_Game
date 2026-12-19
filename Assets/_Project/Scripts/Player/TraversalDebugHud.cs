using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Player
{
    /// <summary>
    /// Bảng gợi ý phím và trạng thái di chuyển cho bản thử (chỉ Editor / bản debug). F1 để ẩn/hiện.
    /// UI thật sẽ làm bằng UI Toolkit ở GĐ sau.
    /// </summary>
    public class TraversalDebugHud : MonoBehaviour
    {
        [SerializeField] OriMovementController player;
        [SerializeField] bool visible = true;

        GUIStyle _box;
        GUIStyle _hint;

        const string Controls =
            "PHÍM THỬ (F1 ẩn/hiện)\n" +
            "Di chuyển: A/D hoặc ←/→ · cần trái\n" +
            "Nhảy: Space · A   (nhảy thêm 2 lần trên không)\n" +
            "Dash: Left Shift · B\n" +
            "Bám tường: giữ Ctrl · RT (sát tường), W/S để leo lên/xuống, Space để bật ra\n" +
            "Tidal Bash: tới gần giọt sương xanh, giữ L hoặc chuột phải · LT,\n" +
            "    chọn hướng bằng WASD/cần, thả ra để phóng\n" +
            "Combo 3 nhịp: J · chuột trái · X     Đổi hệ: 1–5 · Q/E · LB/RB\n" +
            "Kỹ năng Nguyên Tố: K · Y (tốn Spirit)   Tuyệt kỹ Lõi: U · RT (đầy Nộ Hoa)\n" +
            "Bánh xe Ngũ Hành: giữ Tab · LT (xa giọt sương), chọn hướng, thả\n" +
            "F3: nạp đầy Spirit + Nộ Hoa · F4: khóa/mở hệ Hỏa (thử ổ khóa trên quái Kim)\n" +
            "Quái: dấu ! đỏ = sắp ra đòn (né / lùi); Đài Hoa Nhụy hồng = điểm hồi sinh, hồi đầy";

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

            string status = $"Trạng thái: {player.StateMachine.Current}   Nhảy trên không còn: {m.AirJumpsLeft}   " +
                            $"Dash: {(m.CanDash ? "sẵn sàng" : $"hồi {Mathf.Max(0f, m.DashCooldownTimer):0.0}s")}";
            GUI.Box(new Rect(16, 16, 900, 440), Controls + "\n\n" + status, _box);

            TidalBash bash = player.Bash;
            if (bash != null && (bash.IsAiming || bash.Candidate != null))
            {
                string hint = bash.IsAiming
                    ? $"Chọn hướng rồi THẢ để phóng  ({bash.AimTimeRemaining:0.0}s)"
                    : "Trong tầm Bash: GIỮ L / chuột phải / LT";
                float w = 820f;
                float virtualWidth = Screen.width / scale;
                GUI.Box(new Rect((virtualWidth - w) * 0.5f, 880f, w, 64f), hint, _hint);
            }
        }
    }
}
