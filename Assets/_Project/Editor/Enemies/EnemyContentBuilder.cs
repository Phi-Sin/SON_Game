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

        [MenuItem("SON/Enemies/Rebuild Enemy Data (ghi đè số liệu)")]
        static void RebuildMenu()
        {
            EnsureKimEnemy(true);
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
    }
}
