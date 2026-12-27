using System.Collections.Generic;
using System.Linq;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.EditorTools.VFX;
using SON.Player;
using SON.Traversal;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>Vật thể riêng của các vùng sau vùng Kim: rào chắn nguyên tố, bệ ấn kỹ năng kèm thử thách, ụ gieo hạt, câu đố.</summary>
    public static partial class ChapterSceneBuilder
    {
        struct GateLook { public ElementType key; public GateKey how; public string clip, notice, openFx; public Color glow; }

        /// <summary>Rào chắn theo tương khắc: Kim cắt gai, Mộc phá đá, Thổ chặn thác, Thủy dập lửa, Hỏa đốt mạng.</summary>
        static readonly Dictionary<string, GateLook> s_gates = new Dictionary<string, GateLook>
        {
            ["thorn"] = new GateLook { key = ElementType.Kim, clip = "prop_gate_thorn", notice = "Cắt đứt bụi gai!", openFx = "shatter_moc", glow = new Color(0.7f, 0.9f, 0.4f, 0.3f) },
            ["rock"] = new GateLook { key = ElementType.Moc, clip = "prop_gate_rock", notice = "Rễ cây tách đôi tảng đá!", openFx = "shatter_tho", glow = new Color(1f, 0.8f, 0.45f, 0.3f) },
            ["tide"] = new GateLook { key = ElementType.Tho, clip = "prop_gate_tide", notice = "Đất đá chặn đứng cột nước!", openFx = "shatter_thuy", glow = new Color(0.4f, 0.8f, 1f, 0.35f) },
            ["flame"] = new GateLook { key = ElementType.Thuy, clip = "prop_gate_flame", notice = "Dập tắt bức tường lửa!", openFx = "shatter_hoa", glow = new Color(1f, 0.5f, 0.2f, 0.4f) },
            ["crack"] = new GateLook { key = ElementType.Tho, how = GateKey.SeismicSlam, clip = "prop_gate_rock", notice = "Nền đá sụp xuống!", openFx = "shatter_tho", glow = new Color(1f, 0.8f, 0.45f, 0.3f) },
        };

        struct AltarLook { public Ability ability; public ElementType element; public string clip, icon; public Color color; public PathKind? path; public string title, sound; public float limit; public bool quake; }

        static readonly Dictionary<string, AltarLook> s_altars = new Dictionary<string, AltarLook>
        {
            ["VineGrapple"] = new AltarLook { ability = Ability.VineGrapple, clip = "prop_anchor_bud", icon = "anchor_bud", color = new Color(1f, 0.62f, 0.82f) },
            ["BloomJump"] = new AltarLook { ability = Ability.BloomJump, clip = "prop_bloom_seed", icon = "bloom_seed", color = new Color(0.8f, 1f, 0.55f) },
            ["Moc"] = new AltarLook { element = ElementType.Moc, clip = "prop_core_moc", icon = "ui_petal_moc", color = new Color(0.6f, 1f, 0.5f), path = PathKind.Grow, title = "Leo theo mầm cây", sound = "seed_grow", limit = 4.5f },
            ["SeismicSlam"] = new AltarLook { ability = Ability.SeismicSlam, clip = "prop_core_tho", icon = "ui_petal_tho", color = new Color(1f, 0.8f, 0.4f) },
            ["AmberPillar"] = new AltarLook { ability = Ability.AmberPillar, clip = "prop_core_tho", icon = "ui_petal_tho", color = new Color(1f, 0.75f, 0.35f) },
            ["Tho"] = new AltarLook { element = ElementType.Tho, clip = "prop_core_tho", icon = "ui_petal_tho", color = new Color(1f, 0.8f, 0.4f), quake = true, title = "Đứng vững trước sóng địa chấn" },
            ["HydroDash"] = new AltarLook { ability = Ability.HydroDash, clip = "prop_core_thuy", icon = "ui_petal_thuy", color = new Color(0.45f, 0.85f, 1f) },
            ["TidalBash"] = new AltarLook { ability = Ability.TidalBash, clip = "prop_core_thuy", icon = "ui_petal_thuy", color = new Color(0.5f, 0.8f, 1f) },
            ["Thuy"] = new AltarLook { element = ElementType.Thuy, clip = "prop_core_thuy", icon = "ui_petal_thuy", color = new Color(0.45f, 0.85f, 1f), path = PathKind.Flow, title = "Thuận theo dòng nước", sound = "water_splash", limit = 7f },
            ["ThermalGlide"] = new AltarLook { ability = Ability.ThermalGlide, clip = "prop_core_hoa", icon = "ui_petal_hoa", color = new Color(1f, 0.6f, 0.3f) },
            ["Hoa"] = new AltarLook { ability = Ability.SolarAwakening, element = ElementType.Hoa, clip = "prop_core_hoa", icon = "ui_petal_hoa", color = new Color(1f, 0.55f, 0.25f), path = PathKind.Flame, title = "Mang lửa lên núi", sound = "hit_hoa", limit = 9f },
        };

        static void Barrier(LevelEnt e, GateLook look)
        {
            var wrap = Obj("Gate_" + e.id, s_actors, e.x, e.y);
            var g = Obj("Lock", wrap.transform, e.x, e.y);
            bool floor = look.how == GateKey.SeismicSlam;
            if (floor) Box(g, new Vector2(Mathf.Max(2f, e.w) * T, 1.6f), new Vector2(0f, -0.8f), WorldLayers.World);
            else Box(g, new Vector2(2.6f, 24f), new Vector2(0f, 12f), WorldLayers.World);
            SpriteActor v = Actor(wrap.transform, "Sprite", look.clip, e.x, e.y - (floor ? 4.6f : 0f), 0f, SortOrder.Hazard);
            if (floor) v.transform.localScale = new Vector3(Mathf.Max(2f, e.w) * T / 5f, 0.55f, 1f);
            else
            {
                int tx = Mathf.FloorToInt(e.x / T), ty = Mathf.FloorToInt((e.y + 1f) / T);
                while (ty < s_l.h && !s_l.Solid(tx, ty)) ty++;
                for (float y = e.y + 8.4f; y < ty * T && y < e.y + 30f; y += 8.4f) Still(v.transform, "Upper", look.clip, e.x, y, 0.05f, SortOrder.Hazard - 1);
            }
            g.AddComponent<ElementGate>().Configure(look.how, look.key, look.notice, PixelfxImporter.LoadClip(look.openFx), PixelfxImporter.LoadClip("guard_block"));
            wrap.AddComponent<Gate>().Configure(e.id, v, null);
            Light(e.x, e.y + 4f, 13f, look.glow, 0.4f);
            Glow(wrap.transform, e.x, e.y + 4f, 12f, look.glow);
        }

        /// <summary>Bệ mỏng một chiều có hình lá (mốc của thử thách Mộc, bậc của dây leo).</summary>
        static GameObject LeafPad(Transform p, float x, float y, bool flip)
        {
            var g = Obj("Leaf", p, x, y);
            Box(g, new Vector2(5.6f, 0.4f), new Vector2(0f, -0.2f), WorldLayers.OneWay);
            SpriteRenderer r = Still(g.transform, "Sprite", "prop_leaf_pad", x, y, 0f, SortOrder.Hazard);
            r.flipX = flip;
            return g;
        }

        static void Altar(LevelEnt e, GameObject g, AltarLook look)
        {
            Still(g.transform, "Base", "prop_emblem_wall", e.x, e.y, 1.6f, SortOrder.Props + 1);
            Transform v = Node("View", g.transform);
            Actor(v, "Sprite", look.clip, e.x, e.y + (look.clip == "prop_anchor_bud" ? 2.4f : 0.4f), 0f, SortOrder.Actors);
            Glow(v, e.x, e.y + 2.2f, 18f, new Color(look.color.r, look.color.g, look.color.b, 0.6f), 0.18f);
            Light(e.x, e.y + 3f, 18f, look.color, 0.5f);
            var a = g.AddComponent<AbilityAltar>();
            a.Configure(look.ability, look.element, e.id, e.need, "ability." + e.kind, v.gameObject, look.icon);
            a.SetRange(new Vector2(5f, 6f), 5f);
            if (look.quake) { g.AddComponent<QuakeTrial>().Configure(new Rect(e.x - 18f, e.y - 1f, 36f, 16f)); return; }
            if (look.path == null) return;
            LevelEnt[] marks = s_l.ents.Where(q => q.t == "stop" && q.key == e.id).OrderBy(q => q.order).ToArray();
            if (marks.Length == 0) throw new System.InvalidOperationException($"{s_l.name}: thử thách '{e.id}' chưa có mốc (stop)");
            Transform root = Node("Trial", g.transform);
            var stops = new PathTrial.Stop[marks.Length];
            for (int i = 0; i < marks.Length; i++)
            {
                LevelEnt m = marks[i];
                stops[i].at = new Vector2(m.x, m.y + 1.6f);
                if (look.path == PathKind.Grow) stops[i].pad = LeafPad(root, m.x, m.y, i % 2 == 1);
                stops[i].mark = Glow(root, m.x, m.y + 2f, 9f, new Color(look.color.r, look.color.g, look.color.b, 0.8f), 0f, SortOrder.Player + 2);
            }
            g.AddComponent<PathTrial>().Configure(look.path.Value, stops, look.limit, look.title, look.sound, e.id);
        }

        /// <summary>Chỗ gieo hạt: <c>n</c> chiếc lá so le, lá đầu nghiêng về phía <c>dir</c>. Khớp <see cref="SeedLeaf"/>.</summary>
        static void Seed(LevelEnt e)
        {
            var g = Obj("Seed_" + e.id, s_actors, e.x, e.y);
            Still(g.transform, "Mound", "prop_seed_mound", e.x, e.y, 0.2f, SortOrder.Actors - 2);
            Glow(g.transform, e.x, e.y + 1f, 8f, new Color(0.7f, 1f, 0.5f, 0.45f), 0.15f);
            Light(e.x, e.y + 2f, 9f, Green, 0.3f);
            SpriteRenderer stem = Still(g.transform, "Stem", "prop_vine_stem", e.x, e.y, 0.3f, SortOrder.Hazard - 2);
            stem.drawMode = SpriteDrawMode.Tiled;
            stem.size = new Vector2(stem.sprite.bounds.size.x, 0.1f);
            var leaves = new GameObject[Mathf.Max(1, e.n)];
            for (int i = 0; i < leaves.Length; i++) { Vector2 at = SeedLeaf(e, i); leaves[i] = LeafPad(g.transform, at.x, at.y, at.x < e.x); }
            var s = g.AddComponent<SeedVine>();
            s.Configure(e.id, e.need, leaves, stem, SeedLeaf(e, leaves.Length - 1).y - e.y + 0.6f);
            s.SetRange(new Vector2(4.5f, 5f), 3.4f);
        }

        /// <summary>Vị trí mặt trên của lá thứ <paramref name="i"/>.</summary>
        public static Vector2 SeedLeaf(LevelEnt e, int i) => new Vector2(e.x + (i % 2 == 0 ? 1f : -1f) * (e.dir < 0 ? -1f : 1f) * 2.7f, e.y + 3.3f + i * 3.4f);

        static readonly Color[] SeasonColors = { new Color(1f, 0.6f, 0.78f), new Color(0.55f, 1f, 0.45f), new Color(1f, 0.66f, 0.25f), new Color(0.6f, 0.86f, 1f) };

        /// <summary>Câu đố của các vùng sau, cùng luật với chuông: đánh đúng thứ tự, hoặc thắp đủ trước khi cái đầu tắt.</summary>
        static void Puzzle(LevelEnt e, GameObject g)
        {
            Color c = e.kind == "season" ? SeasonColors[e.order % 4] : e.kind == "weight" ? new Color(1f, 0.8f, 0.42f) : e.kind == "sluice" ? new Color(0.45f, 0.85f, 1f) : new Color(1f, 0.55f, 0.25f);
            string clip = e.kind == "season" || e.kind == "weight" ? $"prop_{e.kind}_{e.order}" : "prop_" + e.kind;
            SpriteActor a = Actor(g.transform, "Sprite", clip, e.x, e.y, 0.4f, SortOrder.Actors - 2);
            SpriteRenderer gl = Glow(g.transform, e.x, e.y + 3.2f, 11f, c, 0f);
            g.AddComponent<PuzzleChime>().Configure(e.done, e.need, e.text, e.order, e.time, a.Renderer, gl, c);
        }
    }
}
