using System;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    public enum MapPinKind { Shrine, Stele, Gate, Exit, Mutant, Door, Dew }

    [Serializable]
    public struct MapPin
    {
        public MapPinKind kind;
        /// <summary>Tọa độ ô (2 u).</summary>
        public Vector2 at;
        /// <summary>Cờ báo đã xong: đền đã dựng, bia đã đọc, cổng đã mở, khu đã tới, quái đã hạ.</summary>
        public string flag;
        /// <summary>Có thì ghim chỉ hiện khi đủ các cờ này.</summary>
        public string need;
        public ElementType element;
    }

    /// <summary>Một khu trên bản đồ: hình đất nén một bit một ô và các ghim.</summary>
    [Serializable]
    public class MapArea
    {
        public string name, title;
        public int w, h;
        [HideInInspector] public byte[] solid;
        public MapPin[] pins = Array.Empty<MapPin>();
        public bool Solid(int x, int y) { int i = y * w + x; return (solid[i >> 3] & (1 << (i & 7))) != 0; }
    }

    /// <summary>Dữ liệu Bản Đồ Đóa Hoa (P4-08), sinh từ Data/Levels lúc dựng khu.</summary>
    public class WorldMapSO : ScriptableObject
    {
        public MapArea[] areas = Array.Empty<MapArea>();
        public MapArea Find(string name) { for (int i = 0; i < areas.Length; i++) if (areas[i].name == name) return areas[i]; return null; }
    }
}
