using System;
using System.Collections.Generic;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Thư viện âm thanh: mỗi khóa (tên file trong <c>Assets/_Project/Audio/Source</c>) có một hay nhiều biến thể.
    /// Tự điền khi thả file vào folder (AudioSourceImporter). Thiếu khóa nào thì chỗ đó im lặng.
    /// </summary>
    public class AudioLibrarySO : ScriptableObject
    {
        [Serializable] public struct Entry { public string key; public AudioClip[] clips; }
        public Entry[] entries = Array.Empty<Entry>();

        Dictionary<string, AudioClip[]> _map;

        void OnEnable() => _map = null;

        public AudioClip[] Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_map == null)
            {
                _map = new Dictionary<string, AudioClip[]>(entries.Length);
                foreach (Entry e in entries) if (!string.IsNullOrEmpty(e.key)) _map[e.key] = e.clips;
            }
            return _map.TryGetValue(key, out AudioClip[] c) && c != null && c.Length > 0 ? c : null;
        }
    }
}
