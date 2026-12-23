using System.IO;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.EditorTools.Combat;
using SON.EditorTools.Enemies;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Enemies;
using SON.Progression;
using SON.Traversal;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Quái của chương 1 (số liệu + prefab có hình), tài nguyên và <c>Resources/Chapter1</c>. Chạy lại không ghi đè số liệu
    /// đã chỉnh tay trong asset; muốn về mặc định thì dùng menu "Rebuild Enemy Data".
    /// </summary>
    public static class ChapterContentBuilder
    {
        const string EnemyDir = "Assets/_Project/Data/Enemies/Chapter1";
        const string PrefabDir = "Assets/_Project/Prefabs/Enemies/Chapter1";
        const string HeartPath = "Assets/_Project/Data/Resources/Resource_TimGoblinThep.asset";
        public const string ContentPath = "Assets/_Project/Resources/Chapter1.asset";

        [MenuItem("SON/Chapter 1/2. Build Content")]
        static void Menu() => Build(false);
        [MenuItem("SON/Chapter 1/Rebuild Enemy Data (ghi đè số liệu)")]
        static void MenuOverwrite() => Build(true);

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

        static EnemyAttackSpec Swipe(string n, float tel, float dmg, float rx, float ry, float trig, float recover = 0.6f) => new EnemyAttackSpec
        { displayName = n, kind = EnemyAttackKind.Swipe, triggerRange = trig, telegraph = tel, active = 0.24f, recovery = recover, damage = dmg, knockback = 1f, reach = new Vector2(rx, ry), minPhase = 1 };

        static EnemyAttackSpec Lunge(string n, float tel, float dmg, float dist, float trig, float w, float h) => new EnemyAttackSpec
        { displayName = n, kind = EnemyAttackKind.Lunge, triggerRange = trig, telegraph = tel, active = 0.36f, recovery = 0.75f, damage = dmg, knockback = 1.2f, reach = new Vector2(w, h), lungeDistance = dist, minPhase = 1 };

        static void Fill(EnemyDefinitionSO d, string kind, bool weak)
        {
            d.element = ElementType.Kim;
            d.aggroHeight = 7f;
            d.contactDamage = 5f;
            d.flinchTime = 0.2f;
            d.attackCooldown = 0.9f;
            switch (kind)
            {
                case "vaybac":
                    d.displayName = "Goblin Vảy Bạc";
                    d.maxArmor = weak ? 0f : 30f; d.maxHp = weak ? 32f : 55f; d.size = new Vector2(2f, 2.5f);
                    d.moveSpeed = 3.6f; d.patrolRadius = 4f; d.patrolSpeed = 1.6f; d.aggroRange = 13f; d.leashRange = 24f;
                    d.attacks = weak
                        ? new[] { Swipe("Cào", 0.6f, 6f, 2.6f, 2.4f, 1.6f, 0.9f) }
                        : new[] { Swipe("Chém Vảy", 0.5f, 10f, 2.8f, 2.6f, 1.8f), Lunge("Lao Vảy", 0.6f, 12f, 6f, 7f, 2f, 2f) };
                    break;
                case "ret":
                    d.displayName = "Rết Thiết Lân";
                    d.maxArmor = 45f; d.maxHp = 80f; d.size = new Vector2(5f, 1.9f);
                    d.moveSpeed = 4.4f; d.patrolRadius = 6f; d.patrolSpeed = 2.4f; d.aggroRange = 14f; d.leashRange = 26f;
                    d.contactDamage = 7f; d.flinchTime = 0.1f; d.attackCooldown = 1.1f;
                    d.attacks = new[] { Lunge("Húc Ngàn Chân", 0.55f, 13f, 9f, 9f, 5.2f, 1.9f), Swipe("Ngóc Đầu Cắn", 0.5f, 11f, 3f, 3.2f, 1.6f) };
                    break;
                case "chim":
                    d.displayName = "Chim Lưỡi Dao";
                    d.maxArmor = 12f; d.maxHp = 34f; d.size = new Vector2(2.2f, 1.8f);
                    d.flying = true; d.hoverHeight = 6f; d.moveSpeed = 5f; d.patrolRadius = 5f; d.patrolSpeed = 2.2f; d.aggroRange = 16f; d.aggroHeight = 12f; d.leashRange = 28f;
                    d.attackCooldown = 1.3f;
                    d.attacks = new[] { Lunge("Bổ Nhào", 0.6f, 10f, 11f, 9f, 2f, 1.8f) };
                    break;
                case "maygac":
                    d.displayName = "Máy Gác Lò Hơi";
                    d.maxArmor = 40f; d.maxHp = 60f; d.size = new Vector2(2.2f, 3.4f);
                    d.moveSpeed = 1.4f; d.patrolRadius = 1.5f; d.patrolSpeed = 0.8f; d.aggroRange = 19f; d.aggroHeight = 9f; d.leashRange = 24f; d.flinchTime = 0.12f;
                    d.attackCooldown = 1.4f;
                    var shoot = new EnemyAttackSpec
                    {
                        displayName = "Phun Bi Lửa", kind = EnemyAttackKind.Shoot, triggerRange = 17f, telegraph = 0.6f, active = 0.3f, recovery = 0.7f, damage = 9f, knockback = 0.8f,
                        reach = new Vector2(17f, 6f), shotSpeed = 13f, shots = 1, shotSpread = 0f, muzzle = new Vector2(1.9f, 2.4f), minPhase = 1,
                    };
                    d.attacks = new[] { shoot, Swipe("Xả Hơi", 0.5f, 10f, 2.6f, 3f, 1.4f) };
                    break;
                default: // khien
                    d.displayName = "Tinh Anh Khiên Thiết";
                    d.maxArmor = 110f; d.maxHp = 230f; d.size = new Vector2(2.8f, 5f);
                    d.moveSpeed = 2.6f; d.patrolRadius = 0f; d.patrolSpeed = 1f; d.aggroRange = 22f; d.aggroHeight = 10f; d.leashRange = 60f;
                    d.contactDamage = 8f; d.flinchTime = 0f; d.attackCooldown = 1f; d.frontShell = true; d.shellBreakTime = 5f;
                    d.attacks = new[] { Swipe("Bổ Đại Đao", 0.6f, 17f, 4.6f, 5.4f, 2.6f, 0.95f), Lunge("Húc Khiên", 0.6f, 16f, 8f, 10f, 2.6f, 4f) };
                    break;
            }
        }

        static EnemyDefinitionSO Definition(string kind, bool weak, bool overwrite, ResourceSO ore)
        {
            var d = Ensure<EnemyDefinitionSO>($"{EnemyDir}/Enemy_{kind}{(weak ? "_weak" : "")}.asset", out bool created);
            if (created || overwrite)
            {
                Fill(d, kind, weak);
                d.drops = kind == "khien" ? new[] { new EnemyDrop { count = 3 } } : kind == "ret" ? new[] { new EnemyDrop { count = 1 } } : new EnemyDrop[0];
            }
            for (int i = 0; i < d.drops.Length; i++) d.drops[i].resource = ore;
            for (int i = 0; i < d.attacks.Length; i++)
            {
                d.attacks[i].vfx = d.attacks[i].kind == EnemyAttackKind.Swipe ? PixelfxImporter.LoadClip("kim_slash") : null;
                d.attacks[i].vfxOffset = new Vector2(kind == "khien" ? 1.6f : 0.5f, kind == "khien" ? 1.4f : 0.5f);
                if (d.attacks[i].kind == EnemyAttackKind.Shoot) { d.attacks[i].shotVfx = SpriteSheets.Clip("fx_bolt"); d.attacks[i].shotImpact = SpriteSheets.Clip("fx_bolt_hit"); }
            }
            d.alert = PixelfxImporter.LoadClip("enemy_alert");
            d.death = PixelfxImporter.LoadClip("enemy_poof");
            d.blockVfx = PixelfxImporter.LoadClip("guard_block");
            d.shellBreakVfx = PixelfxImporter.LoadClip("shatter_kim");
            EditorUtility.SetDirty(d);
            return d;
        }

        public static SpriteRenderer Sprite(Transform parent, string name, Sprite s, Vector3 local, int order, bool additive = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.sharedMaterial = SpriteSheets.Mat(additive ? "SpriteAdditive" : "Sprite", "SON/Sprite", null, additive);
            r.sortingOrder = order;
            return r;
        }

        static GameObject Prefab(string kind, bool weak, EnemyDefinitionSO def, CombatTuningSO tuning)
        {
            WorldManifestImporter.EnsureFolder(PrefabDir);
            string path = $"{PrefabDir}/{kind}{(weak ? "_weak" : "")}.prefab";
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                bool fly = def.flying;
                var idle = SpriteSheets.Clip($"kim_{kind}_idle");
                SpriteRenderer body = Sprite(visual, "Sprite", idle.frames[0], new Vector3(0f, fly ? def.size.y * 0.5f : 0f, 0f), SortOrder.Actors);
                var actor = body.gameObject.AddComponent<SpriteActor>();
                actor.Configure(idle);
                root.AddComponent<CombatTarget>();
                var enemy = root.AddComponent<EnemyController>();
                enemy.Configure(def, tuning, 1 << 7);
                root.AddComponent<CombatTargetFx>();
                var so = new SerializedObject(enemy);
                so.FindProperty("visual").objectReferenceValue = visual;
                so.FindProperty("startFacing").intValue = -1;
                so.ApplyModifiedPropertiesWithoutUndo();
                root.AddComponent<EnemySpriteView>().Configure(actor, idle, fly ? idle : SpriteSheets.Clip($"kim_{kind}_walk"), SpriteSheets.Clip($"kim_{kind}_wind"), SpriteSheets.Clip($"kim_{kind}_attack"), SpriteSheets.Clip($"kim_{kind}_hurt"));
                if (def.frontShell) root.AddComponent<EnemyShell>();

                float w = Mathf.Clamp(def.size.x * 1.1f, 2.4f, 4f), y = def.size.y + (kind == "khien" ? 1.8f : 1f);
                Sprite dot = SpriteSheets.Clip("fx_dot").frames[0];
                SpriteRenderer Line(string n, float yy, float ww, float h, Color c, int o)
                {
                    SpriteRenderer r = Sprite(root.transform, n, dot, new Vector3(0f, yy, -0.1f), SortOrder.Player + o);
                    r.transform.localScale = new Vector3(ww / 0.125f, h / 0.125f, 1f);
                    r.color = c;
                    r.enabled = false;
                    return r;
                }
                var back = Line("BarBack", y, w + 0.25f, 0.5f, new Color(0.05f, 0.04f, 0.08f, 0.85f), 2);
                var hp = Line("BarHp", y - 0.09f, w, 0.18f, new Color(0.93f, 0.36f, 0.42f), 3);
                var ar = Line("BarArmor", y + 0.11f, w, 0.13f, new Color(0.78f, 0.86f, 0.96f), 3);
                root.AddComponent<EnemyBar>().Configure(back, hp, ar, w);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static ChapterContentSO Build(bool overwrite)
        {
            var tuning = CombatArenaBuilder.EnsureTuning();
            var ore = EnemyContentBuilder.EnsureKimOre();
            var heart = Ensure<ResourceSO>(HeartPath, out _);
            heart.id = "goblin_heart"; heart.displayName = "Tim Goblin Thép"; heart.color = new Color(1f, 0.6f, 0.3f); heart.idleTint = heart.color;
            heart.idle = PixelfxImporter.LoadClip("ore_kim"); heart.collect = PixelfxImporter.LoadClip("collect");
            EditorUtility.SetDirty(heart);

            var c = Ensure<ChapterContentSO>(ContentPath, out _);
            string[] kinds = { "vaybac", "ret", "chim", "maygac", "khien" };
            c.enemies = new ChapterContentSO.EnemyEntry[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                c.enemies[i] = new ChapterContentSO.EnemyEntry { kind = kinds[i], prefab = Prefab(kinds[i], false, Definition(kinds[i], false, overwrite, ore), tuning) };
                if (kinds[i] == "vaybac") c.enemies[i].weakPrefab = Prefab(kinds[i], true, Definition(kinds[i], true, overwrite, ore), tuning);
            }
            c.story = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/chapter1.json");
            c.ore = ore;
            c.goblinHeart = heart;
            c.resources = new[] { ore, heart };
            c.startLoadout = AssetDatabase.LoadAssetAtPath<AbilityLoadoutSO>("Assets/_Project/Data/Player/AbilityLoadout_Start.asset");
            c.audio = AudioSourceImporter.Refresh();
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
