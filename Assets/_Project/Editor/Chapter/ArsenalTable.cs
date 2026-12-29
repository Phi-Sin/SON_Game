using System;
using System.Linq;
using SON.Chapter;
using SON.Combat;
using SON.EditorTools.World;
using SON.Core;
using SON.Progression;
using SON.VFX;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Số liệu 12 vũ khí (combo, thu thế, đòn tráo, hai kỹ năng) và bảng nâng cấp tuyến tính. Mọi con số cân bằng nằm ở đây,
    /// chạy lại menu là ghi đè asset trong <c>Data/Weapons</c> và <c>Resources/Crafting</c>.
    /// </summary>
    public static class ArsenalTable
    {
        const string Dir = "Assets/_Project/Data/Weapons";
        const string CraftPath = "Assets/_Project/Resources/Crafting.asset";

        static VfxClipSO C(string n) => SpriteSheets.Clip(n);
        static VfxClipSO Fx(string n) => AssetDatabase.LoadAssetAtPath<VfxClipSO>($"{SON.EditorTools.VFX.PixelfxImporter.ClipDir}/{n}.asset") ?? throw new InvalidOperationException($"Thiếu hiệu ứng '{n}'");

        /// <summary>Một nhịp: <paramref name="hit"/> và <paramref name="next"/> tính theo phần của clip.</summary>
        static WeaponBeat B(string clip, float damage, float w, float h, float hit = 0.4f, float next = 0.72f, float knock = 0.4f, float step = 4f, bool around = false, int shots = 0, float spread = 0f)
        {
            VfxClipSO c = C("son_" + clip);
            return new WeaponBeat { clip = c, damage = damage, reach = new Vector2(w, h), hitAt = c.Duration * hit, next = c.Duration * next, knockback = knock, step = step, around = around, shots = shots, spread = spread };
        }

        static WeaponSkill S(string name, string text, WeaponSkillKind kind, string clip, float cost, float cooldown, float damage, float w, float h, float delay) =>
            new WeaponSkill { displayName = name, description = text, kind = kind, clip = C("son_" + clip), cost = cost, cooldown = cooldown, damage = damage, armorScale = 1f, hits = 1, reach = new Vector2(w, h), delay = delay };

        static ProjectileSpec P(string sprite, float speed, float range, float radius = 0.3f) =>
            new ProjectileSpec { speed = speed, range = range, radius = radius, muzzleHeight = 1.5f, visualLift = sprite == "ten" ? 0.8f : sprite == "dao" ? 0.6f : 1.2f, impact = Fx("hit_kim"), sprite = C("shot_" + sprite) };

        delegate void Fill(WeaponSO w);

        static readonly (string id, string name, string trait, Fill fill)[] Rows =
        {
            ("kiem", "Kiếm", "nanh_than", w =>
            {
                w.description = "Cân bằng, ba nhát chém nối liền nhau.";
                Melee(w, WeaponHand.Near, 62f, 1.56f, 2.53f);
                w.beats = new[] { B("slash_a", 1f, 2.9f, 2.8f), B("slash_b", 1f, 2.9f, 2.8f), B("slash_c", 1.5f, 3.3f, 3.2f, knock: 1f, step: 7f) };
                w.flow = B("slash_flow", 0.6f, 2.8f, 3f, step: 0f);
                w.skill = S("Lướt Trảm", "Lướt tới, chém xuyên mọi thứ trên đường.", WeaponSkillKind.Dash, "lunge", 30f, 2.4f, 0.9f, 4.4f, 3f, 0.05f);
                w.skill.hits = 3; w.skill.interval = 0.07f;
                w.burst = S("Vòng Kiếm Nở Hoa", "Xoay người chém quanh thân bốn vòng.", WeaponSkillKind.Spin, "whirl", 50f, 6f, 1.1f, 7f, 4f, 0.1f);
                w.burst.hits = 4; w.burst.interval = 0.13f; w.burst.knockback = 0.5f;
            }),
            ("khien", "Khiên", "sung_da", w =>
            {
                w.description = "Đánh chậm mà chắc. Đỡ đúng lúc thì đòn dội ngược lại.";
                Melee(w, WeaponHand.Near, 0f, 0.6f, 0.95f);
                w.trailFrom = 0f;
                w.beats = new[] { B("slash_a", 1.1f, 2.1f, 2.8f, knock: 1f), B("slash_b", 1.1f, 2.1f, 2.8f, knock: 1f), B("slash_c", 1.8f, 2.4f, 3f, knock: 2.2f, step: 8f) };
                w.flow = B("slash_flow", 0.6f, 2.1f, 3f, step: 0f);
                w.skill = S("Đỡ Phản Đòn", "Giơ khiên: chặn đòn, dội lại và làm choáng.", WeaponSkillKind.Guard, "brace", 20f, 1.6f, 2.2f, 6f, 4f, 0f);
                w.skill.duration = 0.65f; w.skill.stun = 1.6f; w.skill.knockback = 1.5f; w.skill.armorScale = 1.6f;
                w.burst = S("Húc Khiên", "Lao cả người vào, hất văng và làm choáng.", WeaponSkillKind.Dash, "lunge", 50f, 6f, 1.6f, 4f, 3.2f, 0.06f);
                w.burst.hits = 2; w.burst.interval = 0.1f; w.burst.stun = 2f; w.burst.knockback = 3f;
            }),
            ("giao", "Giáo", "gac_re", w =>
            {
                w.description = "Tầm dài nhất trong các món cận chiến.";
                Melee(w, WeaponHand.Near, 74f, 2.38f, 3.06f);
                w.trailFrom = 0.62f;
                w.beats = new[] { B("thrust_a", 1f, 4.2f, 1.8f, 0.45f), B("thrust_b", 1f, 3.8f, 3f), B("thrust_c", 1.7f, 4.8f, 2f, 0.62f, 0.8f, knock: 1.4f, step: 8f) };
                for (int i = 0; i < 3; i += 2) w.beats[i].streak = Fx("kim_thrust");
                w.flow = B("thrust_flow", 0.6f, 5.4f, 3.4f, step: 0f, around: true);
                w.skill = S("Xuyên Hàng", "Một mũi đâm dài xuyên cả hàng địch.", WeaponSkillKind.Line, "thrust_c", 30f, 2.6f, 2.4f, 8f, 2f, 0.23f);
                w.skill.armorScale = 1.8f; w.skill.push = new Vector2(9f, 0f); w.skill.knockback = 1f; w.skill.streak = Fx("kim_thrust");
                w.burst = S("Long Giáng", "Bật lên cao rồi cắm giáo xuống đất.", WeaponSkillKind.Leap, "slam", 50f, 6f, 3.6f, 8f, 3f, 0.32f);
                w.burst.push = new Vector2(5f, 17f); w.burst.stun = 1.2f; w.burst.knockback = 1.6f;
            }),
            ("gang", "Găng Đấm", "da_reu", w =>
            {
                w.description = "Rất nhanh, phải áp sát.";
                Melee(w, WeaponHand.Both, 25f, 0.5f, 1.06f);
                w.scale = 0.78f;
                w.trailFrom = 0f;
                w.beats = new[] { B("dual_a", 0.7f, 1.9f, 2.4f), B("dual_b", 0.7f, 1.9f, 2.4f), B("dual_c", 1.4f, 2.3f, 3f, knock: 1.6f, step: 7f) };
                w.flow = B("dual_flow", 0.5f, 2.4f, 3f, step: 0f, around: true);
                w.skill = S("Liên Hoàn Quyền", "Tám cú đấm liền tay.", WeaponSkillKind.Flurry, "dual_a", 25f, 2.4f, 0.55f, 2.6f, 2.6f, 0.08f);
                w.skill.hits = 8; w.skill.interval = 0.07f;
                w.burst = S("Móc Hất Trời", "Cú móc hất tung mục tiêu, để lại nó choáng.", WeaponSkillKind.Flurry, "dual_c", 50f, 6f, 3.4f, 2.8f, 4f, 0.15f);
                w.burst.stun = 1.6f; w.burst.knockback = 2f; w.burst.push = new Vector2(4f, 8f);
            }),
            ("con", "Côn Nhị Khúc", "tui_bao_tu", w =>
            {
                w.description = "Hai đốt nối xích, đánh cả trước lẫn sau.";
                Melee(w, WeaponHand.Near, -70f, 2.2f, 3f);
                w.flail = true; w.flailLink = 1.2f;
                w.beats = new[] { B("spin_a", 0.8f, 3f, 2.6f), B("spin_b", 0.8f, 4.8f, 3f, around: true), B("spin_c", 1.4f, 3.6f, 2.8f, 0.55f, knock: 1.2f, step: 6f) };
                w.flow = B("spin_flow", 0.6f, 4.8f, 3.2f, step: 0f, around: true);
                w.skill = S("Múa Côn", "Múa côn chặn đòn từ mọi phía, đánh dội lại.", WeaponSkillKind.Guard, "whirl", 25f, 2f, 1.4f, 5.4f, 3.6f, 0f);
                w.skill.duration = 0.9f; w.skill.stun = 0.8f;
                w.burst = S("Vòng Quật Cuồng Phong", "Quật sáu vòng rất rộng.", WeaponSkillKind.Spin, "whirl", 50f, 6f, 0.85f, 9f, 3.6f, 0.08f);
                w.burst.hits = 6; w.burst.interval = 0.12f; w.burst.knockback = 0.6f;
            }),
            ("daogam", "Dao Găm", "mang_den", w =>
            {
                w.description = "Nhanh, ngắn, mạnh nhất khi đánh từ sau lưng.";
                Melee(w, WeaponHand.Near, 35f, 0.94f, 1.5f);
                w.beats = new[] { B("slash_a", 0.75f, 2.1f, 2.4f, next: 0.6f), B("thrust_a", 0.75f, 2.4f, 2f, next: 0.62f), B("slash_c", 1.3f, 2.5f, 2.8f, next: 0.68f, step: 7f) };
                w.flow = B("slash_flow", 0.5f, 2.2f, 2.8f, step: 0f);
                w.skill = S("Lách Bóng", "Biến ra sau lưng kẻ gần nhất, đâm chí mạng.", WeaponSkillKind.Blink, "lunge", 30f, 2.8f, 2f, 7f, 2.6f, 0.1f);
                w.skill.armorScale = 1.4f;
                w.burst = S("Quạt Dao", "Phóng bảy con dao xòe như quạt.", WeaponSkillKind.Shot, "toss", 50f, 5f, 0.9f, 0f, 0f, 0.12f);
                w.burst.hits = 7; w.burst.spread = 9f; w.burst.shot = P("dao", 30f, 12f);
            }),
            ("dao", "Đao", "vo_pha_le", w =>
            {
                w.description = "Nặng và chậm, phá giáp giỏi nhất.";
                Melee(w, WeaponHand.Near, 70f, 1.91f, 2.88f);
                w.beats = new[] { B("slash_a", 1.4f, 3.2f, 3f, 0.42f, 0.85f, 1f), B("slash_b", 1.4f, 3.2f, 3f, 0.42f, 0.85f, 1f), B("slam", 2.3f, 3.6f, 3.6f, 0.55f, 0.85f, 1.8f, 6f) };
                w.flow = B("slash_flow", 0.8f, 3.2f, 3.2f, step: 0f);
                w.skill = S("Bổ Giáp", "Bổ thẳng xuống, giáp vỡ nhanh gấp ba.", WeaponSkillKind.Line, "slam", 30f, 2.8f, 2.4f, 3.8f, 4f, 0.23f);
                w.skill.armorScale = 3f; w.skill.push = new Vector2(6f, 0f); w.skill.knockback = 1f;
                w.burst = S("Sóng Đất", "Chém xuống đất, sóng chạy dài về phía trước.", WeaponSkillKind.Shot, "slam", 50f, 6f, 3.4f, 0f, 0f, 0.23f);
                w.burst.armorScale = 1.6f;
                w.burst.shot = new ProjectileSpec { speed = 20f, range = 15f, radius = 0.9f, muzzleHeight = 1f, flight = Fx("hoa_slash"), impact = Fx("slam_impact"), pierce = true, stun = 0.8f };
            }),
            ("songkiem", "Song Kiếm Ngắn", "long_vu", w =>
            {
                w.description = "Hai lưỡi thay nhau chém không nghỉ.";
                Melee(w, WeaponHand.Both, 45f, 1.22f, 1.88f);
                w.beats = new[] { B("dual_a", 0.8f, 2.5f, 2.6f), B("dual_b", 0.8f, 2.5f, 2.6f), B("dual_c", 1.4f, 2.9f, 3f, knock: 0.8f, step: 7f) };
                w.flow = B("dual_flow", 0.6f, 4f, 3f, step: 0f, around: true);
                w.skill = S("Xoáy Lưỡi", "Vừa lướt vừa xoáy hai lưỡi.", WeaponSkillKind.Dash, "whirl", 30f, 2.4f, 0.7f, 4.6f, 3f, 0.04f);
                w.skill.hits = 4; w.skill.interval = 0.06f;
                w.burst = S("Thập Tự Liên Trảm", "Mười nhát chém chéo trước mặt.", WeaponSkillKind.Flurry, "dual_b", 50f, 6f, 0.62f, 3.4f, 3.2f, 0.06f);
                w.burst.hits = 10; w.burst.interval = 0.06f;
            }),
            ("cung", "Cung", "long_vu", w =>
            {
                w.description = "Bắn xa, chính xác, nhịp cuối ba mũi.";
                Ranged(w, WeaponHand.Far, 10f, P("ten", 34f, 17f));
                w.stringNear = new Vector2(0f, 1.19f); w.stringFar = new Vector2(-0.07f, 1.69f);
                w.beats = new[] { B("bow_a", 0.8f, 0f, 0f, 0.5f, 0.8f, step: 0f, shots: 1), B("bow_a", 0.8f, 0f, 0f, 0.5f, 0.8f, step: 0f, shots: 1), B("bow_c", 0.6f, 0f, 0f, 0.55f, 0.85f, step: 0f, shots: 3, spread: 7f) };
                w.flow = B("bow_flow", 0f, 0f, 0f, step: 0f);
                w.skill = S("Tên Xuyên", "Một mũi tên xuyên qua mọi mục tiêu.", WeaponSkillKind.Shot, "bow_c", 30f, 2.4f, 2.2f, 0f, 0f, 0.21f);
                w.skill.armorScale = 1.5f; w.skill.shot = P("ten", 46f, 24f, 0.4f); w.skill.shot.pierce = true;
                w.burst = S("Mưa Tên", "Mười hai mũi tên rơi xuống phía trước.", WeaponSkillKind.Rain, "bow_c", 50f, 6f, 0.75f, 7f, 9f, 0.3f);
                w.burst.hits = 12; w.burst.interval = 0.07f; w.burst.shot = P("ten", 32f, 12f, 0.35f);
            }),
            ("no", "Nỏ", "cang_lo", w =>
            {
                w.description = "Mũi tên ngắn mà nặng, trừ giáp tốt.";
                Ranged(w, WeaponHand.Near, 8f, P("tenno", 40f, 14f));
                w.beats = new[] { B("gun_a", 1f, 0f, 0f, 0.15f, 0.9f, step: -2f, shots: 1), B("gun_a", 1f, 0f, 0f, 0.15f, 0.9f, step: -2f, shots: 1), B("gun_c", 0.8f, 0f, 0f, 0.3f, 0.85f, step: -4f, shots: 2, spread: 5f) };
                w.flow = B("gun_flow", 0f, 0f, 0f, step: 0f);
                w.skill = S("Chùm Ba", "Ba mũi cùng lúc, tách ra ba hướng.", WeaponSkillKind.Shot, "gun_c", 25f, 2f, 1.1f, 0f, 0f, 0.12f);
                w.skill.hits = 3; w.skill.spread = 12f; w.skill.shot = P("tenno", 40f, 15f, 0.35f);
                w.burst = S("Tên Ghim", "Mũi tên ghim chân mục tiêu xuống đất.", WeaponSkillKind.Shot, "gun_c", 50f, 6f, 2.6f, 0f, 0f, 0.12f);
                w.burst.armorScale = 1.6f; w.burst.shot = P("tenno", 44f, 20f, 0.5f); w.burst.shot.root = 3f; w.burst.shot.pierce = true;
            }),
            ("sung", "Súng", "manh_giap_rong", w =>
            {
                w.description = "Bắn nhanh, từng viên nhẹ.";
                Ranged(w, WeaponHand.Near, 12f, P("dan", 52f, 13f, 0.25f));
                w.beats = new[] { B("gun_a", 0.6f, 0f, 0f, 0.1f, 0.7f, step: 0f, shots: 1), B("gun_a", 0.6f, 0f, 0f, 0.1f, 0.7f, step: 0f, shots: 1), B("gun_c", 0.9f, 0f, 0f, 0.3f, 0.8f, step: -3f, shots: 1) };
                w.flow = B("gun_flow", 0f, 0f, 0f, step: 0f);
                w.skill = S("Sáu Viên Nhanh", "Xả sáu viên liên tiếp.", WeaponSkillKind.Shot, "gun_a", 30f, 2.6f, 0.65f, 0f, 0f, 0.04f);
                w.skill.hits = 6; w.skill.interval = 0.08f; w.skill.spread = 2.5f; w.skill.shot = P("dan", 54f, 15f, 0.25f);
                w.burst = S("Phát Ngắm", "Ngắm kỹ rồi bắn một viên xuyên giáp.", WeaponSkillKind.Shot, "gun_c", 50f, 5f, 4.2f, 0f, 0f, 0.3f);
                w.burst.armorScale = 2.6f; w.burst.shot = P("dan", 70f, 26f, 0.35f); w.burst.shot.pierce = true;
            }),
            ("phao", "Đại Bác", "gac_re", w =>
            {
                w.description = "Chậm nhất, mỗi phát nổ lan.";
                Ranged(w, WeaponHand.Near, 4f, Shell(20f, 13f, 1.8f));
                w.gripOffset = new Vector2(0f, 0.15f);
                w.beats = new[] { B("cannon_a", 1.6f, 0f, 0f, 0.3f, 0.95f, step: -5f, shots: 1), B("cannon_a", 1.6f, 0f, 0f, 0.3f, 0.95f, step: -5f, shots: 1), B("cannon_a", 2.1f, 0f, 0f, 0.3f, 0.95f, step: -8f, shots: 1) };
                w.flow = B("gun_flow", 0f, 0f, 0f, step: 0f);
                w.skill = S("Đạn Nổ Lớn", "Một quả đạn nổ rất rộng.", WeaponSkillKind.Shot, "cannon_a", 35f, 3.2f, 2.8f, 0f, 0f, 0.13f);
                w.skill.armorScale = 1.5f; w.skill.shot = Shell(18f, 15f, 3.6f);
                w.burst = S("Giật Lùi", "Bắn sát người, sức giật đẩy SON bật ra sau.", WeaponSkillKind.Line, "cannon_a", 50f, 5f, 3.8f, 4.6f, 4f, 0.05f);
                w.burst.push = new Vector2(-15f, 9f); w.burst.knockback = 3f; w.burst.stun = 1f; w.burst.armorScale = 1.5f;
            }),
        };

        static ProjectileSpec Shell(float speed, float range, float blast) =>
            new ProjectileSpec { speed = speed, range = range, radius = 0.45f, blastRadius = blast, muzzleHeight = 1.5f, visualLift = 1.1f, impact = Fx("hoa_impact"), sprite = C("shot_daiphao"), spin = 420f };

        static void Melee(WeaponSO w, WeaponHand hand, float rest, float tip1, float tip7)
        {
            w.ranged = false; w.hand = hand; w.restAngle = rest; w.tip = new Vector2(tip1, tip7);
            w.draw = B("swap", 1.2f, 3f, 3f, 0.75f, 0.85f, 0.8f, 6f);
        }

        static void Ranged(WeaponSO w, WeaponHand hand, float rest, ProjectileSpec shot)
        {
            w.ranged = true; w.hand = hand; w.restAngle = rest; w.shot = shot;
            w.draw = B("swap", 0.9f, 0f, 0f, 0.8f, 0.88f, 0f, 0f, shots: 1);
        }

        // ---------- bảng nâng cấp ----------

        static ResourceSO Res(string id) => ItemTable.Get(id);

        /// <summary>"kim_ore 3, dia_y_bac 2" → giá.</summary>
        static Recipe R(string text, string keep = null) => new Recipe
        {
            costs = text.Split(',').Select(p => p.Trim().Split(' ')).Select(p => new ItemCost { item = Res(p[0]), count = int.Parse(p[1]) }).ToArray(),
            keep = keep != null ? Res(keep) : null,
        };

        /// <summary>Khung ôm sát hình của từng bậc trong sheet (điểm ảnh, gốc dưới trái) để vẽ biểu tượng to vừa ô.</summary>
        static RectInt[] IconRects(VfxClipSO clip)
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(clip.frames[0].texture)));
            Color32[] px = tex.GetPixels32();
            int w = tex.width;
            RectInt[] all = clip.frames.Select(f =>
            {
                RectInt r = new RectInt((int)f.rect.x, (int)f.rect.y, (int)f.rect.width, (int)f.rect.height);
                int x0 = r.xMax, x1 = r.xMin, y0 = r.yMax, y1 = r.yMin;
                for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) if (px[y * w + x].a > 20) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
                return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            }).ToArray();
            UnityEngine.Object.DestroyImmediate(tex);
            return all;
        }

        static ValleySite Site(ElementType e, string title, string text, string perk, float shown, float value, string cost) =>
            new ValleySite { element = e, title = title, description = text, perk = perk, shown = shown, value = value, recipe = R(cost) };

        static SealLine Seal(ElementType e, string title, string perk, string source, float shown, float value, string second, string third) =>
            new SealLine { element = e, title = title, perk = perk, source = source, shown = shown, value = value, second = R(second), third = R(third) };

        static ToolItem Tool(string id, string name, string about, ToolKind kind, int rgb, float value, float duration, float life, string cost) => new ToolItem
        {
            id = id, displayName = name, description = about, kind = kind, value = value, duration = duration, lifetime = life, recipe = R(cost),
            color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
        };

        static GearLine G(GearSlot slot, string name, string stat, float[] values, params string[] tiers) => new GearLine
        {
            slot = slot, displayName = name, stat = stat, values = values, recipes = new[] { default(Recipe) }.Concat(tiers.Select(t => R(t))).ToArray(),
        };

        [MenuItem("SON/Chapter 1/Rebuild Weapons and Crafting")]
        public static void BuildMenu() => Debug.Log("[SON] " + Build());

        public static string Build()
        {
            WorldManifestImporter.EnsureFolder(Dir);
            var weapons = new WeaponSO[Rows.Length];
            for (int i = 0; i < Rows.Length; i++)
            {
                var (id, name, _, fill) = Rows[i];
                string path = $"{Dir}/Weapon_{id}.asset";
                var w = AssetDatabase.LoadAssetAtPath<WeaponSO>(path);
                if (w == null) { w = ScriptableObject.CreateInstance<WeaponSO>(); AssetDatabase.CreateAsset(w, path); }
                w.id = id; w.displayName = name;
                w.gripOffset = Vector2.zero; w.scale = 1f; w.behind = id == "phao"; w.muzzleFlash = id is "no" or "sung" or "phao"; w.flail = false; w.trailFrom = 0.35f; w.stringNear = w.stringFar = Vector2.zero;
                w.body = C("weapon_" + id); w.glow = C($"weapon_{id}_el"); w.myth = C($"weapon_{id}_myth");
                w.iconRects = IconRects(w.body);
                fill(w);
                EditorUtility.SetDirty(w);
                weapons[i] = w;
            }

            var c = AssetDatabase.LoadAssetAtPath<CraftingSO>(CraftPath);
            if (c == null) { c = ScriptableObject.CreateInstance<CraftingSO>(); AssetDatabase.CreateAsset(c, CraftPath); }
            c.weapons = weapons;
            c.weaponTraits = Rows.Select(r => Res(r.trait)).ToArray();
            c.weaponPower = new[] { 1f, 1.8f, 2.6f, 3.6f, 4.8f, 6.2f, 8f };
            c.weaponSpeed = new[] { 1f, 1.08f, 1.1f, 1.13f, 1.16f, 1.2f, 1.25f };
            c.weaponRecipes = new[]
            {
                R("dong_thau 2, kim_ore 2"),
                R("kim_ore 6, thep_co 2", "goblin_heart"),
                R("sat_re 6, nhua_hoa_thach 3, lan_dem 2"),
                R("quang_sau 7, ho_phach 3, xuong_rong_hoa 2"),
                R("san_ho_thep 8, ngoc_bien_sau 3, sen_mua 3"),
                R("than_loi_do 9, thuy_tinh_dung_nham 4, hoa_tan_lua 3"),
                R("thep_nguyen_sinh 10, bui_sao_dat 5, loi_dia_cau 1"),
            };
            c.gear = new[]
            {
                G(GearSlot.Head, "Giáp Đầu", "Spirit tối đa +{0:0}", new[] { 0f, 10f, 20f, 32f, 46f, 62f, 80f },
                    "mang_den 2, kim_ore 3, dia_y_bac 2", "lan_dem 3, sat_re 3", "ho_phach 3, quang_sau 4", "rong_sang 4, san_ho_thep 4", "reu_than 4, than_loi_do 5", "bui_sao_dat 4, thep_nguyen_sinh 5"),
                G(GearSlot.Body, "Giáp Người", "Máu tối đa +{0:0}", new[] { 0f, 20f, 45f, 75f, 110f, 150f, 200f },
                    "da_reu 2, da_mem 2, kim_ore 4", "duong_xi_bac 4, sat_re 5", "xuong_rong_hoa 3, quang_sau 6", "sua_kinh 3, san_ho_thep 6", "ca_dung_nham 3, than_loi_do 7", "loi_dia_cau 1, thep_nguyen_sinh 7"),
                G(GearSlot.Arms, "Giáp Tay", "Giảm sát thương nhận {0:0}%", new[] { 0f, 5f, 10f, 15f, 21f, 27f, 34f },
                    "sung_da 2, kim_ore 3, dong_thau 2", "nhua_hoa_thach 3, sat_re 4", "ho_phach 3, quang_sau 5", "ngoc_bien_sau 3, san_ho_thep 5", "thuy_tinh_dung_nham 4, than_loi_do 5", "bui_sao_dat 5, thep_nguyen_sinh 5"),
                G(GearSlot.Gloves, "Găng Tay", "Sát thương +{0:0}%", new[] { 0f, 6f, 12f, 19f, 27f, 36f, 46f },
                    "nanh_than 2, da_mem 1, dong_thau 2", "duong_xi_bac 3, sat_re 3", "co_cat 4, quang_sau 4", "rong_sang 3, san_ho_thep 4", "hoa_tan_lua 4, than_loi_do 4", "bui_sao_dat 4, thep_nguyen_sinh 4"),
                G(GearSlot.Legs, "Quần", "Giảm lực hất {0:0}%", new[] { 0f, 12f, 22f, 32f, 42f, 52f, 65f },
                    "da_mem 2, hoa_gi 2, dong_thau 1", "ca_la 2, sat_re 3", "ca_hang_trang 2, quang_sau 4", "sen_mua 3, san_ho_thep 4", "reu_than 4, than_loi_do 4", "bui_sao_dat 4, thep_nguyen_sinh 4"),
                G(GearSlot.Boots, "Giày", "Hồi Dash nhanh hơn {0:0}%", new[] { 0f, 8f, 15f, 22f, 30f, 38f, 48f },
                    "long_vu 2, da_reu 1, co_tro 2", "ca_la 2, duong_xi_bac 2", "co_cat 3, ca_hang_trang 2", "sua_kinh 2, rong_sang 3", "ca_dung_nham 2, reu_than 3", "bui_sao_dat 5, thep_nguyen_sinh 3"),
            };
            c.shrines = new[]
            {
                new ShrineCost { area = "LongThan", recipe = R("da_den 3") }, new ShrineCost { area = "DatHoang", recipe = R("da_den 3") },
                new ShrineCost { area = "NgoaiO", recipe = R("da_den 2, dong_thau 1") }, new ShrineCost { area = "XuongGiaKim", recipe = R("da_den 2, dong_thau 1") },
                new ShrineCost { area = "ThuVien", recipe = R("da_den 2, kim_ore 1") }, new ShrineCost { area = "KhoVuKhi", recipe = R("da_den 2, thep_co 1") },
                new ShrineCost { area = "DaiTanTich", recipe = R("da_den 3") }, new ShrineCost { area = "LoPhanUng", recipe = R("da_den 2, kim_ore 1") },
                new ShrineCost { area = "DongCo", recipe = R("da_den 2, duong_xi_bac 1") }, new ShrineCost { area = "BiaRung", recipe = R("nhua_hoa_thach 1, sat_re 1") },
                new ShrineCost { area = "RungGia", recipe = R("nhua_hoa_thach 1, sat_re 1") }, new ShrineCost { area = "ReCo", recipe = R("nhua_hoa_thach 1, sat_re 1") },
                new ShrineCost { area = "LongCay", recipe = R("nhua_hoa_thach 1, sat_re 1") },
                new ShrineCost { area = "HemNui", recipe = R("ho_phach 1, quang_sau 1") }, new ShrineCost { area = "SaMac", recipe = R("ho_phach 1, quang_sau 1") },
                new ShrineCost { area = "MoQuang", recipe = R("quang_sau 2") }, new ShrineCost { area = "LongNui", recipe = R("quang_sau 2") },
                new ShrineCost { area = "BoSuoi", recipe = R("san_ho_thep 1, sen_mua 1") }, new ShrineCost { area = "ThacNuoc", recipe = R("san_ho_thep 1, sen_mua 1") },
                new ShrineCost { area = "DaySau", recipe = R("san_ho_thep 2") }, new ShrineCost { area = "ThanhPhoChim", recipe = R("san_ho_thep 2") },
                new ShrineCost { area = "RungChay", recipe = R("than_loi_do 1, reu_than 1") }, new ShrineCost { area = "DongTro", recipe = R("than_loi_do 1, reu_than 1") },
                new ShrineCost { area = "SuonLua", recipe = R("than_loi_do 2") }, new ShrineCost { area = "MiengLua", recipe = R("than_loi_do 2") },
                new ShrineCost { area = "HanhLang", recipe = R("thep_nguyen_sinh 1") }, new ShrineCost { area = "TamLoi", recipe = R("thep_nguyen_sinh 1") },
            };
            c.sites = new[]
            {
                Site(ElementType.Kim, "Lò Rèn Bạc", "Kiem muốn nhóm lại lò rèn ngay giữa thung lũng.", "Sát thương vũ khí +{0:0}%", 100f, 0.1f, "dong_thau 3, kim_ore 3, thep_co 2"),
                Site(ElementType.Moc, "Vườn Giả Kim", "Mien đã chọn chỗ này để trồng lại hoa thuốc.", "Bình Nhựa Hoa hồi thêm {0:0}%", 100f, 0.5f, "nhua_hoa_thach 3, duong_xi_bac 3, sat_re 2"),
                Site(ElementType.Tho, "Đài Khảm Hổ Phách", "Thạch bảo hổ phách nằm đúng chỗ thì tự biết ngân.", "Kỹ năng vũ khí hồi nhanh hơn {0:0}%", 100f, 0.15f, "ho_phach 3, quang_sau 4, co_cat 2"),
                Site(ElementType.Thuy, "Tháp Hải Đồ", "Từ trên cao, Lưu vẽ được cả những nơi mình lỡ đi qua.", "Bản đồ chỉ ra bia, cổng, đền và Hạt Sương Lõi còn sót ở mọi khu đã tới", 1f, 1f, "ngoc_bien_sau 2, san_ho_thep 4, sen_mua 2"),
                Site(ElementType.Hoa, "Lò Chân Hỏa", "Nhật giữ một mồi lửa không bao giờ tắt cho thung lũng.", "Linh Lực tối đa +{0:0}", 1f, 40f, "thuy_tinh_dung_nham 2, than_loi_do 4, reu_than 2"),
            };
            c.seals = new[]
            {
                Seal(ElementType.Kim, "Ấn Kim", "Mọi nhát chém hệ Kim chém vỡ đạn của quái", "Kho Vũ Khí", 1f, 1f, "kim_ore 6, thep_co 3", "kim_ore 8, thep_co 5, dia_y_bac 3"),
                Seal(ElementType.Moc, "Ấn Mộc", "Chiêu trúng đích hồi {0:0}% máu", "Rễ Cổ Thụ", 100f, 0.05f, "sat_re 6, nhua_hoa_thach 3", "sat_re 8, nhua_hoa_thach 4, lan_dem 3"),
                Seal(ElementType.Tho, "Ấn Thổ", "Chiêu trúng đích làm choáng {0:0.0} giây", "Mỏ Quặng", 1f, 0.6f, "quang_sau 6, ho_phach 3", "quang_sau 8, ho_phach 5, xuong_rong_hoa 2"),
                Seal(ElementType.Thuy, "Ấn Thủy", "Chiêu trúng đích hoàn lại {0:0} Linh Lực, Ngưng Sương tạo hai giọt", "Thác Nước", 1f, 10f, "san_ho_thep 6, rong_sang 3", "san_ho_thep 8, ngoc_bien_sau 3, sen_mua 2"),
                Seal(ElementType.Hoa, "Ấn Hỏa", "Chiêu trúng đích thiêu cháy mục tiêu, mỗi giây {0:0}% sát thương gốc", "Sườn Lửa", 100f, 0.5f, "than_loi_do 6, reu_than 3", "than_loi_do 8, thuy_tinh_dung_nham 3, hoa_tan_lua 3"),
            };
            c.toolMax = 3;
            c.tools = new[]
            {
                Tool("cao", "Cao Hồi Máu", "Hồi ngay 45% máu tối đa.", ToolKind.Heal, 0xff8c80, 0.45f, 0f, 0f, "ca_mu_cong 1, co_tro 1"),
                Tool("cuong", "Thuốc Cuồng Lực", "Sát thương +35% trong 25 giây.", ToolKind.Rage, 0xf88028, 0.35f, 25f, 0f, "nanh_than 1, hoa_gi 1"),
                Tool("da", "Thuốc Da Đá", "Giảm 35% sát thương nhận trong 25 giây.", ToolKind.Skin, 0xb8a890, 0.35f, 25f, 0f, "sung_da 1, da_den 1"),
                Tool("suong", "Thuốc Sương", "Hồi 6 Spirit mỗi giây trong 15 giây.", ToolKind.Mist, 0x6cb4cc, 6f, 15f, 0f, "tom_kinh 1, dia_y_bac 1"),
                Tool("gai", "Bẫy Gai", "Đặt xuống đất. Quái giẫm vào thì bị gai đâm và choáng 1,2 giây.", ToolKind.Spikes, 0xe2eaf0, 5f, 1.2f, 60f, "dong_thau 1, kim_ore 1"),
                Tool("nhua", "Bẫy Nhựa", "Đặt xuống đất. Quái giẫm vào thì dính chân 4 giây.", ToolKind.Resin, 0xffcc5c, 0f, 4f, 60f, "da_reu 1, co_tro 1"),
                Tool("baotu", "Lọ Bào Tử", "Ném đi, vỡ thành vùng độc trong 5 giây, quái ở trong bị chậm.", ToolKind.Spores, 0xc4a0ec, 1.6f, 5f, 0f, "tui_bao_tu 1, hoa_gi 1"),
            };
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return $"{weapons.Length} vũ khí, {c.gear.Length} món giáp";
        }
    }
}
