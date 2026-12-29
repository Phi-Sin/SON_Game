using System;
using SON.Enemies;
using SON.Progression;
using SON.Traversal;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Mọi dữ liệu chương 1 cần khi chạy: prefab quái theo tên, tài nguyên, bộ kỹ năng đầu, lời thoại, thư viện âm thanh.</summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class ChapterContentSO : ScriptableObject
    {
        [Serializable] public struct EnemyEntry { public string kind; public GameObject prefab; public GameObject weakPrefab; }

        public TextAsset story;
        [Tooltip("Bản tiếng Anh, sinh bởi Tools/son-lang/build.mjs")]
        public TextAsset english;
        public EnemyEntry[] enemies;
        public ResourceSO ore;
        public ResourceSO goblinHeart;
        public ResourceSO[] resources;
        public AbilityLoadoutSO startLoadout;
        public AudioLibrarySO audio;
        public WorldMapSO map;
        public SiegeTuningSO siege;
        public ChaseTuningSO chase;
        [Header("Phím")]
        public UnityEngine.InputSystem.InputActionAsset input;

        [Header("Bình Nhựa Hoa")]
        public float flaskHeal = 40f;
        public float flaskTime = 0.55f;

        [Header("Lò rèn: Nhánh Hoa Bạc (Tier II, spec §6)")]
        public int tier2Ore = 8;
        public int tier2Heart = 1;
        public float tier2Power = 1.8f;
        public float tier2Speed = 1.15f;

        [Header("Bẫy")]
        public float hazardDamage = 15f;
        public float sawDamage = 18f;
        public float pressDamage = 25f;

        static ChapterContentSO s_current;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_current = null;
        public static ChapterContentSO Current => s_current != null ? s_current : s_current = Resources.Load<ChapterContentSO>("Chapter1");

        public GameObject EnemyPrefab(string kind, bool weak = false)
        {
            if (enemies != null)
                foreach (var e in enemies) if (e.kind == kind) return weak && e.weakPrefab != null ? e.weakPrefab : e.prefab;
            return null;
        }

        public ResourceSO Resource(string id)
        {
            if (resources != null) foreach (var r in resources) if (r != null && r.id == id) return r;
            return null;
        }
    }
}
