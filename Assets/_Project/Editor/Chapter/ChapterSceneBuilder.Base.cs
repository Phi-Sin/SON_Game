using System;
using System.Linq;
using SON.Chapter;
using SON.Core;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>Căn cứ ở Vùng Đất Hoang: năm ô công trình và Đài Hoa Lõi lớn dần (P4-11).</summary>
    public static partial class ChapterSceneBuilder
    {
        /// <summary>Công trình vẽ sẵn trong Props_CanCu: site_&lt;hệ&gt;_0 nền móng, site_&lt;hệ&gt;_1 dựng xong.</summary>
        static void Site(LevelEnt e)
        {
            var el = (ElementType)Enum.Parse(typeof(ElementType), e.kind);
            PropAtlas atlas = PropAtlas.Load("CanCu");
            var g = Obj("Site_" + e.kind, s_actors, e.x, e.y);
            Color c = Color.Lerp(ChapterUI.Hue(el), Color.white, 0.25f);
            GameObject[] v = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                Transform t = Node(i == 0 ? "Foundation" : "Whole", g.transform);
                t.position = new Vector3(e.x, e.y - 0.3f, 1.1f);
                const float k = 0.78f;
                PropAtlas.Item it = atlas.Get($"site_{e.kind.ToLowerInvariant()}_{i}");
                SpriteRenderer r = ChapterContentBuilder.Sprite(t, "View", atlas.Sprite(it.n), Vector3.zero, SortOrder.Props - 3);
                r.transform.localScale = Vector3.one * k;
                foreach (PropAtlas.LampInfo l in it.lamps.OrderByDescending(q => q.r).Take(6))
                    Glow(r.transform, e.x + l.x * k, e.y - 0.3f + l.y * k, l.r * 2.6f, new Color(l.cr, l.cg, l.cb, 0.34f), 0.12f, SortOrder.Props - 2);
                v[i] = t.gameObject;
            }
            Light(e.x, e.y + 4f, 18f, c, 0.4f);
            v[1].SetActive(false);
            var s = g.AddComponent<BaseSite>();
            s.Configure(el, v[0], v[1]);
            s.SetRange(new Vector2(4.5f, 5f), 6f);
        }

        static void Heart(LevelEnt e, params Transform[] buds)
        {
            var g = Obj("HeartBloom", s_actors, e.x, e.y);
            var p = Realms.All.Where(r => r.Element != ElementType.None).Select(r => new HeartBloom.Petal
            {
                element = r.Element,
                glow = Glow(g.transform, e.x, e.y + 9f, 3.4f, Color.Lerp(ChapterUI.Hue(r.Element), Color.white, 0.35f), 0.25f, SortOrder.BackProps + 1),
            }).ToArray();
            g.AddComponent<HeartBloom>().Configure(buds, p);
        }
    }
}
