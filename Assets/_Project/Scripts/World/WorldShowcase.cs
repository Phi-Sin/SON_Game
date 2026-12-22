using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.World
{
    /// <summary>
    /// Scene xem thử thế giới (P7-01): bật từng bộ nền (Thung Lũng Lõi 6 giai đoạn, rồi 5 vùng) quanh SON để soi quy mô
    /// và không khí. Phím <c>[</c> / <c>]</c> (hoặc PageUp / PageDown) đổi bộ nền, <c>1–9</c> chọn thẳng, <c>R</c> chuyển
    /// một vùng giữa lúc u ám và lúc đã được giải phóng (Hồi Sinh Màu Sắc). Mỗi lần đổi, bộ mới hiện dần đè lên bộ cũ.
    /// Bộ nền được đặt tại vị trí camera lúc bật, để bố cục khớp đúng như lúc vẽ.
    /// </summary>
    public class WorldShowcase : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public string label;
            public GameObject prefab;
            public AudioClip ambience;
            [Range(0f, 1f)] public float volume;
            [Tooltip("Bản sau khi vùng được giải phóng (để trống nếu không có).")]
            public GameObject restoredPrefab;
            public AudioClip restoredAmbience;
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();
        [SerializeField] int startIndex;
        [SerializeField] bool showLabel = true;
        [Tooltip("Số giây hiện dần khi đổi bộ nền.")]
        [SerializeField, Min(0f)] float fadeSeconds = 1.6f;

        GameObject _current;
        int _index = -1;
        bool _restored;
        GUIStyle _style;

        public int Index => _index;
        public int Count => entries.Length;
        public bool Restored => _restored;
        public GameObject Current => _current;

        public void SetEntries(Entry[] list) => entries = list ?? Array.Empty<Entry>();

        void Start() => Show(Mathf.Clamp(startIndex, 0, Mathf.Max(0, entries.Length - 1)), false, false);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || entries.Length == 0) return;
            if (kb.rightBracketKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame) Show((_index + 1) % entries.Length, false);
            if (kb.leftBracketKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame) Show((_index - 1 + entries.Length) % entries.Length, false);
            for (int i = 0; i < Mathf.Min(9, entries.Length); i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) Show(i, false);
            if (kb.rKey.wasPressedThisFrame) ToggleRestored();
        }

        /// <summary>Chuyển vùng đang xem giữa u ám và đã giải phóng (nếu vùng có bản đã giải phóng).</summary>
        public void ToggleRestored()
        {
            if (_index < 0 || entries[_index].restoredPrefab == null) return;
            Show(_index, !_restored);
        }

        public void Show(int index, bool restored, bool fade = true)
        {
            if (index < 0 || index >= entries.Length) return;
            var e = entries[index];
            if (restored && e.restoredPrefab == null) restored = false;
            if (index == _index && restored == _restored && _current != null) return;
            var prefab = restored ? e.restoredPrefab : e.prefab;
            if (prefab == null) return;

            var old = _current;
            if (old != null && old.TryGetComponent(out WorldAmbience oldAmb)) oldAmb.FadeOut();
            _index = index;
            _restored = restored;

            var cam = Camera.main;
            Vector3 at = cam != null ? new Vector3(cam.transform.position.x, cam.transform.position.y, 0f) : transform.position;
            _current = Instantiate(prefab, at, Quaternion.identity, transform);
            _current.name = prefab.name;
            var clip = restored && e.restoredAmbience != null ? e.restoredAmbience : e.ambience;
            if (clip != null)
            {
                var amb = _current.AddComponent<WorldAmbience>();
                amb.Clip = clip;
                amb.Volume = e.volume > 0f ? e.volume : 0.6f;
                amb.enabled = false; // bật lại để OnEnable chạy sau khi đã gán clip
                amb.enabled = true;
            }
            if (old == null) return;
            if (!fade || fadeSeconds <= 0f) { Destroy(old); return; }
            var f = _current.AddComponent<WorldArtFade>();
            f.Duration = fadeSeconds;
            f.Begin(old);
        }

        void OnGUI()
        {
            if (!showLabel || _index < 0 || _index >= entries.Length) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = new Color(1f, 0.95f, 0.85f) } };
            var e = entries[_index];
            string state = e.restoredPrefab == null ? "" : _restored ? "  · đã giải phóng (R: u ám)" : "  · u ám (R: đã giải phóng)";
            GUI.Label(new Rect(16, Screen.height - 36, 1200, 28), $"[{_index + 1}/{entries.Length}] {e.label}{state}   —   [ / ] đổi, 1–9 chọn", _style);
        }
    }
}
