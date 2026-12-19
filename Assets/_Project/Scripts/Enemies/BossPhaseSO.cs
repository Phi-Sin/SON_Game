using SON.VFX;
using UnityEngine;

namespace SON.Enemies
{
    /// <summary>
    /// P2-14 thông số 3 phase của một Boss Trùm Vùng (spec §5.5). Asset: <c>Data/Enemies/Boss_*.asset</c>.
    /// Phase 1 (100→65%): bộ chiêu cơ bản, buộc dùng hệ khắc phá giáp. Phase 2 (65→30%): đổi địa hình phòng + bẫy.
    /// Phase 3 (30→0%): cuồng nộ, mở cửa sổ Tidal Bash / Phản Công để kết liễu.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Enemies/Boss Phases")]
    public class BossPhaseSO : ScriptableObject
    {
        public string displayName = "Ký Sinh Thiết Lân";
        [Tooltip("Tỉ lệ máu sang phase 2 / phase 3.")]
        [Range(0.1f, 0.95f)] public float phase2At = 0.65f;
        [Range(0.05f, 0.9f)] public float phase3At = 0.30f;
        [Tooltip("Chuyển phase: Boss gầm, đứng yên, miễn nhiễm (giây). Giáp mọc lại đầy.")]
        public float transitionTime = 1.6f;
        public string phase2Notice = "Phase 2 — Thiết Lân trồi gai!";
        public string phase3Notice = "Phase 3 — Cuồng nộ!";
        public VfxClipSO roar;

        [Header("Phase 2: bẫy gai sàn")]
        [Tooltip("Mỗi bao lâu một đợt gai (giây).")]
        public float hazardInterval = 4.2f;
        [Tooltip("Sàn nháy đỏ báo trước (giây).")]
        public float hazardWarn = 0.9f;
        [Tooltip("Gai trồi có hiệu lực (giây).")]
        public float hazardActive = 0.6f;
        public float hazardDamage = 14f;
        public VfxClipSO hazardVfx;

        [Header("Phase 3: cuồng nộ")]
        public float enrageSpeed = 1.35f;
        [Tooltip("Nhân thời gian báo trước (0.6 s × 0.8 = 0.48 s, vẫn trong 0.4–0.6 s).")]
        public float enrageTelegraph = 0.8f;
        public float enrageCooldown = 0.6f;
        public float enrageHazardInterval = 3.2f;

        [Header("Phase 3: cửa sổ phản công")]
        [Tooltip("Sau cú Đập, Boss kiệt sức (choáng) bao lâu; lõi lộ ra để Tidal Bash (giây).")]
        public float counterWindow = 2.6f;
        [Tooltip("Bash vào lõi: mất ngay tỉ lệ máu tối đa này.")]
        [Range(0f, 1f)] public float finisherPercent = 0.12f;
        public VfxClipSO finisherVfx;
    }
}
