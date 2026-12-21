using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.World
{
    /// <summary>
    /// Scene xem thử thế giới (P7-01): bật từng bộ nền vùng (Hỏa, Thủy, Mộc, Thổ, Kim, Làng 6 giai đoạn) quanh SON để
    /// soi quy mô và không khí. Phím <c>[</c> / <c>]</c> (hoặc PageUp / PageDown) đổi vùng, <c>1–9</c> chọn thẳng.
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
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();
        [SerializeField] int startIndex;
        [SerializeField] bool showLabel = true;

        GameObject _current;
        int _index = -1;
        GUIStyle _style;

        public int Index => _index;
        public int Count => entries.Length;
        public GameObject Current => _current;

        public void SetEntries(Entry[] list) => entries = list ?? Array.Empty<Entry>();

        void Start() => Show(Mathf.Clamp(startIndex, 0, Mathf.Max(0, entries.Length - 1)));

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || entries.Length == 0) return;
            if (kb.rightBracketKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame) Show((_index + 1) % entries.Length);
            if (kb.leftBracketKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame) Show((_index - 1 + entries.Length) % entries.Length);
            for (int i = 0; i < Mathf.Min(9, entries.Length); i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) Show(i);
        }

        public void Show(int index)
        {
            if (index < 0 || index >= entries.Length || index == _index) return;
            if (_current != null) Destroy(_current);
            _index = index;
            var e = entries[index];
            if (e.prefab == null) return;

            var cam = Camera.main;
            Vector3 at = cam != null ? new Vector3(cam.transform.position.x, cam.transform.position.y, 0f) : transform.position;
            _current = Instantiate(e.prefab, at, Quaternion.identity, transform);
            _current.name = e.prefab.name;
            if (e.ambience != null)
            {
                var amb = _current.AddComponent<WorldAmbience>();
                amb.Clip = e.ambience;
                amb.Volume = e.volume > 0f ? e.volume : 0.6f;
                amb.enabled = false; // bật lại để OnEnable chạy sau khi đã gán clip
                amb.enabled = true;
            }
        }

        void OnGUI()
        {
            if (!showLabel || _index < 0 || _index >= entries.Length) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = new Color(1f, 0.95f, 0.85f) } };
            GUI.Label(new Rect(16, Screen.height - 36, 1000, 28), $"[{_index + 1}/{entries.Length}] {entries[_index].label}   —   [ / ] đổi vùng, 1–9 chọn", _style);
        }
    }
}
