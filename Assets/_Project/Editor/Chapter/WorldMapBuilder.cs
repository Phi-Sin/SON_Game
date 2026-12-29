using System.Collections.Generic;
using SON.Chapter;
using SON.Core;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>Sinh dữ liệu Bản Đồ Đóa Hoa từ các file khu trong Data/Levels: hình đất và ghim đền, bia, cổng, lối ra.</summary>
    public static class WorldMapBuilder
    {
        const string Path = "Assets/_Project/Data/World/WorldMap.asset";

        public static WorldMapSO Build()
        {
            var map = AssetDatabase.LoadAssetAtPath<WorldMapSO>(Path);
            if (map == null) { map = ScriptableObject.CreateInstance<WorldMapSO>(); AssetDatabase.CreateAsset(map, Path); }
            var areas = new List<MapArea>();
            foreach (Realm r in Realms.All) foreach (string name in r.Areas) areas.Add(Read(ChapterReach.Load(name)));
            map.areas = areas.ToArray();
            EditorUtility.SetDirty(map);
            return map;
        }

        static MapArea Read(LevelFile l)
        {
            var a = new MapArea { name = l.name, title = l.title, w = l.w, h = l.h, solid = new byte[(l.w * l.h + 7) / 8] };
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                    if (l.Solid(x, y)) { int i = y * l.w + x; a.solid[i >> 3] |= (byte)(1 << (i & 7)); }
            var pins = new List<MapPin>();
            foreach (LevelEnt e in l.ents)
            {
                var p = new MapPin { at = new Vector2(e.x, e.y + 2f) / LevelFile.Tile, need = e.need ?? "" };
                switch (e.t)
                {
                    case "shrine": p.kind = MapPinKind.Shrine; p.flag = $"rebuilt_{l.name}|{e.id}"; break;
                    case "stele": p.kind = MapPinKind.Stele; p.flag = "stele_" + e.text.Substring(5); if (p.flag == "stele_0") continue; break;
                    case "dew": p.kind = MapPinKind.Dew; p.flag = e.id; break;
                    case "exit": p.kind = MapPinKind.Exit; p.flag = "visit_" + e.to; p.need = ""; break;
                    case "door":
                        // luôn hiện khi đã thấy; sáng hay tối tùy đã đủ cờ chưa
                        p.kind = MapPinKind.Door; p.flag = e.need; p.need = "";
                        System.Enum.TryParse(e.kind, out p.element);
                        break;
                    case "gate":
                        if (e.kind == "arena") continue;
                        p.kind = MapPinKind.Gate; p.flag = e.id;
                        System.Enum.TryParse(e.key, out p.element);
                        break;
                    case "zone":
                        if (string.IsNullOrEmpty(e.need)) continue;
                        p.kind = MapPinKind.Mutant; p.flag = e.done;
                        break;
                    default: continue;
                }
                pins.Add(p);
            }
            a.pins = pins.ToArray();
            return a;
        }
    }
}
