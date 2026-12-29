using System;
using System.Linq;
using SON.Chapter;
using SON.Core;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>Thử Thách Đền và cổng đá.</summary>
    public static partial class ChapterSceneBuilder
    {
        /// <summary>Màu thân, màu mép và màu mảnh vụn của từng thứ đuổi theo.</summary>
        static (Color body, Color hot, Color bits) ChaseLook(ChaseKind k) => k switch
        {
            ChaseKind.Storm => (new Color(0.035f, 0.045f, 0.12f, 0.98f), new Color(0.42f, 0.62f, 1f), new Color(0.6f, 0.8f, 1f)),
            ChaseKind.Thorn => (new Color(0.075f, 0.07f, 0.06f, 1f), new Color(1f, 0.24f, 0.34f), new Color(0.45f, 0.7f, 0.3f)),
            ChaseKind.Cave => (new Color(0.42f, 0.32f, 0.24f, 1f), new Color(0.72f, 0.58f, 0.42f), new Color(0.72f, 0.58f, 0.42f)),
            ChaseKind.Tide => (new Color(0.03f, 0.2f, 0.32f, 0.93f), new Color(0.5f, 0.95f, 1f), new Color(0.75f, 0.95f, 1f)),
            _ => (new Color(0.17f, 0.05f, 0.05f, 1f), new Color(1f, 0.42f, 0.1f), new Color(1f, 0.6f, 0.2f)),
        };

        static void Chase(LevelEnt e)
        {
            var kind = (ChaseKind)Enum.Parse(typeof(ChaseKind), e.kind, true);
            var (body, hot, bits) = ChaseLook(kind);
            var g = Obj("Chase_" + e.kind, s_hazards, e.x, e.y);
            Material m = SpriteSheets.Make("Chase_" + kind, "SON/Chase", x => { x.SetColor("_BaseColor", body); x.SetColor("_Hot", hot); x.SetFloat("_Kind", (float)kind); });
            GameObject view = AreaArtBuilder.Cover(g.transform, "Front", m, -1.2f, SortOrder.Foreground - 3);
            view.SetActive(false);
            Material mote = SpriteSheets.Mat("MoteGlow", "SON/World", SpriteSheets.Tex(SpriteSheets.DecorDir + "/Mote.png"), true);
            bool heavy = kind == ChaseKind.Cave || kind == ChaseKind.Tide;
            ParticleSystem ps = AreaArtBuilder.Particles("Debris", g.transform, mote, SortOrder.Foreground - 2, heavy ? 1.2f : 0.1f, heavy ? 0f : 1.2f, 1.2f);
            LevelEnt s = s_l.ents.First(x => x.t == "entry" && x.id == "start");
            var dir = new Vector2(e.dx, e.dy).normalized;
            var r = new Rect(e.x - e.w * T * 0.5f, e.y, e.w * T, e.h * T);
            g.AddComponent<ChaseTrial>().Configure(r, dir, kind, e.speed, e.phase, e.done, new Vector2(s.x, s.y), ChapterContentSO.Current.chase, view, ps, bits);
        }

        static void Door(LevelEnt e)
        {
            var g = Obj("StoneDoor_" + e.to, s_actors, e.x, e.y);
            var el = (ElementType)Enum.Parse(typeof(ElementType), e.kind);
            Color c = Color.Lerp(ChapterUI.Hue(el), Color.white, 0.2f);
            SpriteRenderer arch = Still(g.transform, "Arch", "prop_silver_arch", e.x, e.y - 0.2f, 0.7f, SortOrder.Props + 2);
            arch.color = Color.Lerp(new Color(0.62f, 0.6f, 0.68f), c, 0.22f);
            Transform lit = Node("Lit", g.transform);
            Material m = SpriteSheets.Make("Door_" + el, "SON/Chase", x => { x.SetColor("_BaseColor", new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.28f, 1f)); x.SetColor("_Hot", c); x.SetFloat("_Kind", 5f); });
            Renderer veil = AreaArtBuilder.Quad(lit, "Veil", m, SortOrder.Props + 1);
            float h = arch.sprite.bounds.max.y;
            veil.transform.position = new Vector3(e.x, e.y + h * 0.43f, 0.75f);
            veil.transform.localScale = new Vector3(arch.sprite.bounds.size.x * 0.86f, h * 0.98f, 1f);
            Glow(lit, e.x, e.y + h * 0.45f, h * 2f, new Color(c.r, c.g, c.b, 0.5f), 0.1f);
            Light(e.x, e.y + h * 0.4f, 14f, c, 0.35f);
            lit.gameObject.SetActive(false);
            var to = JsonUtility.FromJson<LevelFile>(AssetDatabase.LoadAssetAtPath<TextAsset>(LevelPath(e.to)).text);
            var d = g.AddComponent<StoneDoor>();
            d.Configure(e.to, e.entry, e.need, to.title, lit.gameObject);
            d.SetRange(new Vector2(5f, 6f), h * 0.62f);
        }
    }
}
