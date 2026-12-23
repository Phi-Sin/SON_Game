using System;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Gốc của một scene khu chơi: tên, nhạc, các điểm vào. Do ChapterSceneBuilder dựng từ JSON.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class Area : MonoBehaviour
    {
        [Serializable] public struct Entry { public string id; public Vector2 position; }

        public string areaName;
        public string title;
        public string music;
        public string ambience;
        public string restoredMusic;
        public string restoredAmbience;
        public Entry[] entries = Array.Empty<Entry>();
        public Vector2 size;

        public static Area Current { get; private set; }

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        public Vector2 EntryPoint(string id)
        {
            foreach (Entry e in entries) if (e.id == id) return e.position;
            BloomShrine s = Shrine(id);
            if (s != null) return s.RespawnPosition;
            return entries.Length > 0 ? entries[0].position : Vector2.zero;
        }

        public BloomShrine Shrine(string id)
        {
            foreach (var s in GetComponentsInChildren<BloomShrine>(true)) if (s.Id == id) return s;
            return null;
        }
    }
}
