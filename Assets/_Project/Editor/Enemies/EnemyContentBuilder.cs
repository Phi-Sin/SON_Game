using System.IO;
using SON.Combat;
using SON.Core;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Enemies;
using SON.Progression;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Enemies
{
    /// <summary>
    /// GĐ2 tuần 3: dữ liệu quái và tài nguyên. Số liệu là giá trị đề xuất (spec §5.5 chỉ quy định báo trước 0.4–0.6 s
    /// và 2–3 đòn dễ đọc); chỉnh trực tiếp trong asset, chạy lại builder không ghi đè trừ khi gọi với overwrite.
    /// </summary>
    public static class EnemyContentBuilder
    {
        public const string KimOrePath = "Assets/_Project/Data/Resources/Resource_QuangBacRen.asset";
        public const string KimEnemyPath = "Assets/_Project/Data/Enemies/Enemy_BacterianVayBac.asset";
        public const string ElitePath = "Assets/_Project/Data/Enemies/Enemy_TinhAnhKhienThiet.asset";
        public const string MutantPath = "Assets/_Project/Data/Enemies/Enemy_DotBienKimMoc.asset";
        public const string BossPath = "Assets/_Project/Data/Enemies/Enemy_Boss_KySinhThietLan.asset";
        public const string BossPhasesPath = "Assets/_Project/Data/Enemies/Boss_KySinhThietLan.asset";
        const string EssencePath = "Assets/_Project/Data/Resources/Resource_TinhChatTinhAnh.asset";
        const string MutantCorePath = "Assets/_Project/Data/Resources/Resource_LoiQuaiDotBien.asset";
        const string BossScalePath = "Assets/_Project/Data/Resources/Resource_ManhGiapThietLan.asset";

        [MenuItem("SON/Enemies/Rebuild Enemy Data (ghi đè số liệu)")]
        static void RebuildMenu()
        {
            EnsureKimEnemy(true);
            EnsureElite(true);
            EnsureMutant(true);
            EnsureBoss(true);
            EnsureBossPhases(true);
            AssetDatabase.SaveAssets();
        }

        static T Ensure<T>(string path, out bool created) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            created = a == null;
            if (a != null) return a;
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        public static ResourceSO EnsureKimOre()
        {
            var r = Ensure<ResourceSO>(KimOrePath, out _);
            r.id = "kim_ore";
            r.displayName = "Quặng Bạc Rèn";
            r.color = Elements.Color(ElementType.Kim);
            r.idle = PixelfxImporter.LoadClip("ore_kim");
            r.collect = PixelfxImporter.LoadClip("collect");
            EditorUtility.SetDirty(r);
            return r;
        }

        /// <summary>Bacterian Vảy Bạc (hệ Kim, quái thường Vùng 1): Chém Vảy Bạc tầm gần + Lao Thiết Lân tầm trung.</summary>
        public static EnemyDefinitionSO EnsureKimEnemy(bool overwrite)
        {
            var d = Ensure<EnemyDefinitionSO>(KimEnemyPath, out bool created);
            var ore = EnsureKimOre();
            if (created || overwrite)
            {
                d.displayName = "Bacterian Vảy Bạc";
                d.element = ElementType.Kim;
                d.maxArmor = 60f;
                d.maxHp = 120f;
                d.size = new Vector2(1.6f, 2.6f);
                d.moveSpeed = 2.6f;
                d.patrolRadius = 3f;
                d.patrolSpeed = 1.2f;
                d.aggroRange = 9f;
                d.aggroHeight = 4f;
                d.leashRange = 16f;
                d.attackCooldown = 0.9f;
                d.contactDamage = 5f;
                d.flinchTime = 0.22f;
                d.attacks = new[]
                {
                    new EnemyAttackSpec
                    {
                        displayName = "Chém Vảy Bạc", kind = EnemyAttackKind.Swipe, triggerRange = 1.4f,
                        telegraph = 0.5f, active = 0.18f, recovery = 0.55f, damage = 12f, knockback = 1f,
                        reach = new Vector2(2.4f, 2.4f), vfxOffset = new Vector2(0.4f, 0.5f),
                    },
                    new EnemyAttackSpec
                    {
                        displayName = "Lao Thiết Lân", kind = EnemyAttackKind.Lunge, triggerRange = 5f,
                        telegraph = 0.6f, active = 0.3f, recovery = 0.75f, damage = 16f, knockback = 1.3f,
                        reach = new Vector2(1.4f, 2f), lungeDistance = 4.5f, vfxOffset = new Vector2(0f, 0.5f),
                    },
                };
                d.drops = new[] { new EnemyDrop { count = 2 } };
            }
            // hiệu ứng và tài nguyên luôn nối lại (đổi tên clip không làm mất liên kết)
            if (d.attacks.Length > 0) d.attacks[0].vfx = PixelfxImporter.LoadClip("kim_slash");
            if (d.attacks.Length > 1) d.attacks[1].vfx = PixelfxImporter.LoadClip("kim_thrust");
            if (d.drops.Length > 0) d.drops[0].resource = ore;
            d.alert = PixelfxImporter.LoadClip("enemy_alert");
            d.death = PixelfxImporter.LoadClip("enemy_poof");
            EditorUtility.SetDirty(d);
            return d;
        }

        static ResourceSO EnsureResource(string path, string id, string name, Color color)
        {
            var r = Ensure<ResourceSO>(path, out _);
            r.id = id;
            r.displayName = name;
            r.color = color;
            r.idleTint = color;
            r.idle = PixelfxImporter.LoadClip("ore_kim");
            r.collect = PixelfxImporter.LoadClip("collect");
            EditorUtility.SetDirty(r);
            return r;
        }

        /// <summary>Spec §6.2 nhánh 3: "3× Tinh chất quái Elite" để rèn Ấn bậc 2.</summary>
        public static ResourceSO EnsureEssence() => EnsureResource(EssencePath, "elite_essence", "Tinh Chất Tinh Anh", new Color(1f, 0.85f, 0.45f));
        /// <summary>Spec §6.2 nhánh 3: "1× Lõi Quái Đột Biến" để rèn Ấn bậc 3.</summary>
        public static ResourceSO EnsureMutantCore() => EnsureResource(MutantCorePath, "mutant_core", "Lõi Quái Đột Biến", new Color(0.6f, 1f, 0.55f));
        /// <summary>Spec §3 Vùng Kim: tài nguyên Boss "Mảnh Giáp Thiết Lân".</summary>
        public static ResourceSO EnsureBossScale() => EnsureResource(BossScalePath, "kim_boss_scale", "Mảnh Giáp Thiết Lân", new Color(0.8f, 0.9f, 1f));

        static void Base(EnemyDefinitionSO d, string name, ElementType e, float armor, float hp, Vector2 size, float speed)
        {
            d.displayName = name;
            d.element = e;
            d.maxArmor = armor;
            d.maxHp = hp;
            d.size = size;
            d.moveSpeed = speed;
            d.patrolRadius = 2.5f;
            d.patrolSpeed = 1f;
            d.aggroRange = 10f;
            d.aggroHeight = 4f;
            d.leashRange = 18f;
            d.attackCooldown = 1f;
            d.contactDamage = 6f;
            d.flinchTime = 0.15f;
            d.frontShell = false;
            d.secondElement = ElementType.None;
        }

        static void LinkCommon(EnemyDefinitionSO d)
        {
            d.alert = PixelfxImporter.LoadClip("enemy_alert");
            d.death = PixelfxImporter.LoadClip("enemy_poof");
            d.blockVfx = PixelfxImporter.LoadClip("guard_block");
            d.shellBreakVfx = PixelfxImporter.LoadClip("shatter_kim");
            d.shiftVfx = PixelfxImporter.LoadClip("mutant_shift");
            if (d.attacks == null) return;
            for (int i = 0; i < d.attacks.Length; i++)
                d.attacks[i].vfx = PixelfxImporter.LoadClip(d.attacks[i].kind switch
                {
                    EnemyAttackKind.Swipe => "kim_slash",
                    EnemyAttackKind.Lunge => "kim_thrust",
                    _ => "boss_slam",
                });
        }

        static EnemyAttackSpec Swipe(string name, float telegraph, float damage, Vector2 reach, float trigger) => new EnemyAttackSpec
        {
            displayName = name, kind = EnemyAttackKind.Swipe, triggerRange = trigger, telegraph = telegraph, active = 0.2f, recovery = 0.6f,
            damage = damage, knockback = 1.1f, reach = reach, vfxOffset = new Vector2(0.5f, 0.6f), minPhase = 1,
        };

        static EnemyAttackSpec Lunge(string name, float telegraph, float damage, float distance, float trigger) => new EnemyAttackSpec
        {
            displayName = name, kind = EnemyAttackKind.Lunge, triggerRange = trigger, telegraph = telegraph, active = 0.32f, recovery = 0.8f,
            damage = damage, knockback = 1.3f, reach = new Vector2(1.6f, 2.2f), lungeDistance = distance, vfxOffset = new Vector2(0f, 0.6f), minPhase = 1,
        };

        /// <summary>
        /// P2-13 Tinh Anh Khiên Thiết (Kim): giáp dày gấp 2.5 quái thường, vỏ chắn phía trước. Phá bằng cách đánh sau lưng,
        /// đánh lúc nó ra đòn, hoặc Địa Chấn (Thổ) làm choáng → vỡ vỏ 5 s.
        /// </summary>
        public static EnemyDefinitionSO EnsureElite(bool overwrite)
        {
            var d = Ensure<EnemyDefinitionSO>(ElitePath, out bool created);
            if (created || overwrite)
            {
                Base(d, "Tinh Anh Khiên Thiết", ElementType.Kim, 150f, 260f, new Vector2(2f, 3f), 2.1f);
                d.frontShell = true;
                d.shellBreakTime = 5f;
                d.flinchTime = 0.12f;
                d.contactDamage = 8f;
                d.attackCooldown = 1.1f;
                d.attacks = new[]
                {
                    Swipe("Đập Khiên", 0.55f, 16f, new Vector2(2.8f, 2.8f), 1.6f),
                    Lunge("Húc Thiết Lân", 0.6f, 18f, 4f, 5f),
                };
                d.drops = new[] { new EnemyDrop { count = 1 }, new EnemyDrop { count = 3 } };
            }
            if (d.drops.Length > 0) d.drops[0].resource = EnsureEssence();
            if (d.drops.Length > 1) d.drops[1].resource = EnsureKimOre();
            LinkCommon(d);
            EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>P2-13 Bacterian Đột Biến Kim ⇄ Mộc: giữ một hệ 8 s, đứng yên 1.0 s đổi màu rồi sang hệ kia (khắc chế: Hỏa ⇄ Kim).</summary>
        public static EnemyDefinitionSO EnsureMutant(bool overwrite)
        {
            var d = Ensure<EnemyDefinitionSO>(MutantPath, out bool created);
            if (created || overwrite)
            {
                Base(d, "Đột Biến Kim–Mộc", ElementType.Kim, 80f, 180f, new Vector2(1.7f, 2.8f), 2.5f);
                d.secondElement = ElementType.Moc;
                d.shiftInterval = 8f;
                d.shiftTime = 1f;
                d.attacks = new[]
                {
                    Swipe("Quất Gai", 0.5f, 13f, new Vector2(2.6f, 2.4f), 1.5f),
                    Lunge("Lao Đột Biến", 0.6f, 16f, 4.5f, 5f),
                };
                d.drops = new[] { new EnemyDrop { count = 1 }, new EnemyDrop { count = 2 } };
            }
            if (d.drops.Length > 0) d.drops[0].resource = EnsureMutantCore();
            if (d.drops.Length > 1) d.drops[1].resource = EnsureKimOre();
            LinkCommon(d);
            EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>P2-14 Boss thử Ký Sinh Thiết Lân (Vùng Kim, spec §11): Vuốt, Lao (phase 1), thêm Đập Giáp Trời (phase 2+).</summary>
        public static EnemyDefinitionSO EnsureBoss(bool overwrite)
        {
            var d = Ensure<EnemyDefinitionSO>(BossPath, out bool created);
            if (created || overwrite)
            {
                Base(d, "Ký Sinh Thiết Lân", ElementType.Kim, 160f, 900f, new Vector2(3.2f, 4.4f), 2.6f);
                d.patrolRadius = 0f;
                d.aggroRange = 26f;
                d.aggroHeight = 10f;
                d.leashRange = 90f;
                d.attackCooldown = 0.85f;
                d.contactDamage = 8f;
                d.flinchTime = 0f;
                var swipe = Swipe("Vuốt Thiết Lân", 0.55f, 16f, new Vector2(3.8f, 3.6f), 2.2f);
                swipe.vfxOffset = new Vector2(0.8f, 1f);
                var lunge = Lunge("Lao Thiết Lân", 0.6f, 20f, 7f, 8f);
                lunge.reach = new Vector2(2.2f, 3.2f);
                lunge.active = 0.4f;
                d.attacks = new[]
                {
                    swipe,
                    lunge,
                    new EnemyAttackSpec
                    {
                        displayName = "Đập Giáp Trời", kind = EnemyAttackKind.Slam, triggerRange = 16f, telegraph = 0.6f, active = 0.7f,
                        recovery = 0.9f, damage = 22f, knockback = 1.5f, reach = new Vector2(7f, 3f), lungeDistance = 12f,
                        leapHeight = 6f, minPhase = 2,
                    },
                };
                d.drops = new[] { new EnemyDrop { count = 1 }, new EnemyDrop { count = 6 } };
            }
            if (d.drops.Length > 0) d.drops[0].resource = EnsureBossScale();
            if (d.drops.Length > 1) d.drops[1].resource = EnsureKimOre();
            LinkCommon(d);
            EditorUtility.SetDirty(d);
            return d;
        }

        public static BossPhaseSO EnsureBossPhases(bool overwrite)
        {
            var p = Ensure<BossPhaseSO>(BossPhasesPath, out bool created);
            if (created || overwrite)
            {
                var fresh = ScriptableObject.CreateInstance<BossPhaseSO>();
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), p);
                Object.DestroyImmediate(fresh);
            }
            p.roar = PixelfxImporter.LoadClip("mutant_shift");
            p.hazardVfx = PixelfxImporter.LoadClip("hazard_spikes");
            p.finisherVfx = PixelfxImporter.LoadClip("crit");
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
