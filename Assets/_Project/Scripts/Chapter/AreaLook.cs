using System;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Hai diện mạo của một khu: hoang tàn, và đã hồi sinh sau khi lấy lại Lõi của vùng (<see cref="Realm.RestoredFlag"/>):
    /// đổi chất liệu đất đá, nền xa, không khí (<see cref="AreaStage"/>) và bật tắt các nhóm vật (cỏ hoa, cây, thác nước...).
    /// </summary>
    public class AreaLook : MonoBehaviour
    {
        [Serializable] public struct Swap { public Renderer renderer; public Material barren, restored; }

        [SerializeField] Swap[] swaps = Array.Empty<Swap>();
        [SerializeField] GameObject[] barrenOnly = Array.Empty<GameObject>();
        [SerializeField] GameObject[] restoredOnly = Array.Empty<GameObject>();
        [SerializeField] AreaStage stage;
        string _flag;
        bool _applied;
        public bool IsRestored { get; private set; }

        public void Configure(Swap[] s, GameObject[] off, GameObject[] on, AreaStage st) { swaps = s; barrenOnly = off; restoredOnly = on; stage = st; }

        void OnEnable()
        {
            WorldState.FlagSet += OnFlag;
            var area = GetComponent<Area>();
            _flag = Realms.Of(area != null ? area.areaName : "").RestoredFlag;
            Apply(WorldState.Has(_flag));
        }

        void OnDisable() { WorldState.FlagSet -= OnFlag; _applied = false; }
        void OnFlag(string f) { if (f == _flag) Apply(true); }

        public void Apply(bool on)
        {
            IsRestored = on;
            if (stage != null) stage.SetRestored(on, !_applied);
            _applied = true;
            foreach (Swap s in swaps) if (s.renderer != null) s.renderer.sharedMaterial = on && s.restored != null ? s.restored : s.barren;
            foreach (GameObject g in barrenOnly) if (g != null) g.SetActive(!on);
            foreach (GameObject g in restoredOnly) if (g != null) g.SetActive(on);
        }
    }
}
