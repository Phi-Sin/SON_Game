using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Số liệu của hội thoại, phân cảnh, nút bấm nhanh (QTE) và bạn đồng hành Lép. Nằm ở <c>Resources/StoryTuning</c>.</summary>
    [CreateAssetMenu(menuName = "SON/Chapter/Story Tuning")]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class StoryTuningSO : ScriptableObject
    {
        [Header("Chữ hiện dần")]
        [Tooltip("Thời gian giữa hai ký tự (giây).")]
        [Min(0.005f)] public float charDelay = 0.03f;
        [Tooltip("Dừng thêm sau dấu phẩy và sau dấu chấm (giây).")]
        [Min(0f)] public float commaPause = 0.14f, stopPause = 0.28f;
        [Tooltip("Cứ mấy ký tự thì kêu một tiếng tít. 1 = ký tự nào cũng kêu.")]
        [Min(1)] public int blipEvery = 1;
        [Range(0f, 1f)] public float blipVolume = 0.45f;
        [Tooltip("Cao độ mỗi tiếng tít lệch ngẫu nhiên chừng này để nghe như đang nói.")]
        [Range(0f, 0.3f)] public float blipJitter = 0.05f;

        [Header("Nút bấm nhanh")]
        [Tooltip("Mỗi nút có bao lâu để bấm (giây thật).")]
        [Min(0.3f)] public float qteTime = 1.35f;
        [Tooltip("Thời gian trong game chậm còn bao nhiêu lúc chờ bấm.")]
        [Range(0.02f, 1f)] public float qteSlow = 0.12f;
        [Tooltip("Số lần phải bấm dồn, và thời gian cho cả loạt (giây thật).")]
        [Min(2)] public int mashCount = 9;
        [Min(1f)] public float mashTime = 3.4f;
        [Tooltip("Bấm hụt mất bao nhiêu phần máu tối đa. Không bao giờ làm SON ngã.")]
        [Range(0f, 0.5f)] public float qteDamage = 0.12f;

        [Header("Lép")]
        [Tooltip("Chỗ Lép bay cạnh SON (x tính theo phía sau lưng).")]
        public Vector2 lepOffset = new Vector2(2.5f, 4.1f);
        [Min(0.05f)] public float lepSmooth = 0.32f;
        [Tooltip("Hai câu Lép tự nói cách nhau ít nhất bao lâu (giây).")]
        [Min(1f)] public float lepGap = 14f;
        [Tooltip("Câu hỏi thăm lặp lại được thì cách nhau ít nhất bao lâu (giây).")]
        [Min(5f)] public float lepRepeat = 150f;
        [Tooltip("Câu nói xong còn nằm lại bao lâu (giây).")]
        [Min(0.5f)] public float whisperHold = 3.2f;

        [Header("Phân cảnh")]
        [Tooltip("Không bắt đầu phân cảnh khi còn quái sống trong bán kính này.")]
        [Min(0f)] public float sceneClear = 11f;
        [Min(0.05f)] public float cameraSmooth = 0.55f;

        static StoryTuningSO s_current;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_current = null;
        public static StoryTuningSO Current
        {
            get
            {
                if (s_current == null) s_current = Resources.Load<StoryTuningSO>("StoryTuning");
                if (s_current == null) s_current = CreateInstance<StoryTuningSO>();
                return s_current;
            }
        }
    }
}
