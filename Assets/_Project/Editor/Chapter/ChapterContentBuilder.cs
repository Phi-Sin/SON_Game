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
    public static partial class ChapterContentBuilder
    {
        /// <summary>Khả năng một quái nhỏ rơi món riêng của loài (Phi chốt 10%).</summary>
        public const float DropChance = 0.1f;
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

        static EnemyAttackSpec Roll(string n, float tel, float dmg, float dist, float trig, float w, float h, float time) { EnemyAttackSpec a = Lunge(n, tel, dmg, dist, trig, w, h); a.active = time; return a; }

        static EnemyAttackSpec Slam(string n, float tel, float dmg, float trig, float rx, float ry, float leap) => new EnemyAttackSpec
        { displayName = n, kind = EnemyAttackKind.Slam, triggerRange = trig, telegraph = tel, active = 0.24f, recovery = 0.8f, damage = dmg, knockback = 1.3f, reach = new Vector2(rx, ry), leapHeight = leap, minPhase = 1 };

        static EnemyAttackSpec Shoot(string n, float tel, float dmg, float trig, float speed, int shots, float spread, Vector2 muzzle) => new EnemyAttackSpec
        { displayName = n, kind = EnemyAttackKind.Shoot, triggerRange = trig, telegraph = tel, active = 0.3f, recovery = 0.7f, damage = dmg, knockback = 0.8f, reach = new Vector2(trig, 9f), shotSpeed = speed, shots = shots, shotSpread = spread, muzzle = muzzle, minPhase = 1 };

        static void Fill(EnemyDefinitionSO d, string kind, bool weak)
        {
            if (BeastOf(kind) is { Skin: not null } x) { Fill(d, x.Skin, false); Mutate(d, x.Second); return; }
            d.element = LookOf(kind).element;
            d.aggroHeight = 9f;
            d.contactDamage = 5f;
            d.flinchTime = 0.2f;
            d.attackCooldown = 0.9f;
            d.roams = true;
            d.patrolRadius = 0f; d.leashRange = 0f;
            if (BeastOf(kind) is Beast beast) { beast.Fill(d); return; }
            void Body(string n, float armor, float hp, float w, float h) { d.displayName = n; d.maxArmor = armor; d.maxHp = hp; d.size = new Vector2(w, h); }
            void Move(float run, float walk, float see, float hear) { d.moveSpeed = run; d.patrolSpeed = walk; d.aggroRange = see; d.hearRange = hear; }
            void Mini() { d.aggroHeight = 16f; d.contactDamage = 9f; d.flinchTime = 0f; d.loseTime = 6f; d.searchTime = 7f; d.callRange = 16f; d.jumpGap = 6f; }
            switch (kind)
            {
                case "soi": // chạy nhanh, đi theo bầy: con thấy trước gọi cả đàn
                    Body("Sói Than", weak ? 0f : 22f, weak ? 32f : 50f, 3.2f, 2.4f); Move(weak ? 4f : 6.2f, 1.9f, 15f, 6f);
                    d.callRange = weak ? 0f : 16f; d.jumpGap = 7f;
                    d.attacks = weak
                        ? new[] { Swipe("Táp", 0.6f, 6f, 2.4f, 2.2f, 1.4f, 0.9f) }
                        : new[] { Lunge("Vồ Lửa", 0.5f, 11f, 7f, 7f, 3f, 2.2f), Swipe("Táp", 0.4f, 9f, 2.6f, 2.4f, 1.4f) };
                    break;
                case "bo": // chậm, giáp dày, húc rất xa
                    Body("Bọ Hung Đá", 60f, 80f, 3.8f, 2f); Move(3f, 1.3f, 12f, 4f);
                    d.contactDamage = 7f; d.flinchTime = 0.08f; d.attackCooldown = 1.2f; d.callRange = 0f; d.jumpHeight = 0f; d.jumpGap = 0f;
                    d.attacks = new[] { Lunge("Húc Sừng", 0.65f, 14f, 11f, 11f, 4.2f, 2f), Swipe("Hất Sừng", 0.5f, 11f, 3f, 3.4f, 1.6f) };
                    break;
                case "coc": // nhảy lên đầu rồi đè xuống
                    Body("Cóc Rêu", 26f, 62f, 2.6f, 2f); Move(3.4f, 1.6f, 12f, 6f);
                    d.jumpHeight = 6f; d.jumpGap = 7f; d.attackCooldown = 1.1f;
                    d.attacks = new[] { Slam("Nhảy Đè", 0.55f, 13f, 10f, 3.2f, 2.2f, 5.5f), Swipe("Quất Lưỡi", 0.45f, 9f, 4.6f, 1.6f, 3.6f) };
                    break;
                case "nam": // đứng xa phun bào tử tỏa hình quạt, tới gần thì xòe mũ
                    Body("Nấm Phun", 16f, 58f, 2.2f, 2.6f); Move(1.9f, 1f, 18f, 5f);
                    d.aggroHeight = 11f; d.attackCooldown = 1.5f; d.jumpGap = 0f;
                    d.attacks = new[] { Shoot("Phun Bào Tử", 0.65f, 8f, 16f, 10f, 3, 13f, new Vector2(0.5f, 1.6f)), Swipe("Xòe Mũ", 0.5f, 9f, 3f, 3f, 1.2f) };
                    break;
                case "doi": // bay lượn, bổ nhào
                    Body("Dơi Đèn", 8f, 34f, 1.8f, 1.6f); Move(5.4f, 2.4f, 17f, 8f);
                    d.flying = true; d.hoverHeight = 6f; d.aggroHeight = 13f; d.attackCooldown = 1.2f; d.callRange = 14f;
                    d.attacks = new[] { Lunge("Bổ Nhào", 0.55f, 10f, 11f, 9f, 2f, 1.8f) };
                    break;
                case "oc": // chui vào vỏ rồi lăn băng băng
                    Body("Ốc Pha Lê", 50f, 52f, 2.8f, 2.4f); Move(1.7f, 0.8f, 13f, 5f);
                    d.flinchTime = 0.1f; d.attackCooldown = 1.3f; d.callRange = 0f; d.jumpHeight = 0f; d.jumpGap = 0f;
                    d.attacks = new[] { Roll("Lăn Pha Lê", 0.7f, 13f, 15f, 14f, 2.8f, 2.4f, 0.8f) };
                    break;
                case "huou":
                    Body("Hươu Rễ", 90f, 260f, 4.6f, 5.6f); Move(6.4f, 2f, 24f, 9f); Mini();
                    d.attackCooldown = 0.75f; d.jumpGap = 9f;
                    d.attacks = new[] { Roll("Húc Rừng", 0.6f, 17f, 15f, 15f, 5f, 4.4f, 0.55f), Swipe("Hất Gạc", 0.5f, 15f, 5f, 6.4f, 2.6f, 0.7f), Slam("Dậm Vó", 0.6f, 16f, 12f, 5f, 3f, 5f) };
                    break;
                case "cua":
                    Body("Cua Lò", 150f, 240f, 6f, 4f); Move(3.6f, 1.4f, 24f, 8f); Mini();
                    d.attackCooldown = 0.8f; d.jumpHeight = 0f;
                    d.attacks = new[] { Swipe("Kẹp Càng", 0.5f, 16f, 5.4f, 5f, 3f, 0.7f), Shoot("Phun Than", 0.6f, 11f, 22f, 13f, 5, 16f, new Vector2(1.4f, 4f)), Slam("Nện Búa", 0.65f, 19f, 13f, 5f, 3f, 5.5f) };
                    break;
                case "cu":
                    Body("Cú Thư Viện", 60f, 250f, 3.4f, 4f); Move(6.4f, 2.6f, 28f, 12f); Mini();
                    d.flying = true; d.hoverHeight = 7f; d.attackCooldown = 0.8f;
                    d.attacks = new[] { Lunge("Sà Vuốt", 0.55f, 16f, 15f, 12f, 4.4f, 4f), Shoot("Mưa Lông Mực", 0.6f, 10f, 22f, 14f, 5, 12f, new Vector2(0.6f, 1.4f)) };
                    break;
                case "ran":
                    Body("Mãng Xà Ngọc", 110f, 330f, 4.6f, 4.6f); Move(5.2f, 1.8f, 26f, 10f); Mini();
                    d.attackCooldown = 0.65f; d.jumpGap = 9f;
                    d.attacks = new[] { Swipe("Mổ", 0.42f, 16f, 6.4f, 4.6f, 4.4f, 0.55f), Shoot("Phun Nọc", 0.55f, 11f, 22f, 15f, 3, 14f, new Vector2(2.2f, 4.2f)), Roll("Trườn Quét", 0.6f, 18f, 16f, 15f, 5.4f, 2.6f, 0.6f) };
                    break;
                default: // kiemsi
                    Body("Hiệp Sĩ Rỗng", 110f, 230f, 3f, 5.6f); Move(3f, 1.2f, 22f, 8f); Mini();
                    d.contactDamage = 8f; d.attackCooldown = 0.95f; d.frontShell = true; d.shellBreakTime = 5f;
                    d.attacks = new[] { Swipe("Bổ Đại Kiếm", 0.6f, 17f, 5f, 6f, 2.8f, 0.95f), Lunge("Húc Khiên", 0.6f, 16f, 8f, 10f, 2.6f, 4.4f), Slam("Giáng Kiếm", 0.7f, 19f, 13f, 4.6f, 3f, 5f) };
                    break;
            }
        }

        /// <summary>Quái bay: lúc đặt vào bản đồ phải nâng lên khỏi sàn.</summary>
        public static bool Flying(string kind) => kind == "doi" || kind == "cu" || BeastOf(kind) is { Fly: true };
        static readonly string[] Minis = { "huou", "cua", "cu", "kiemsi", "ran" };
        public static bool IsMini(string kind) => System.Array.IndexOf(Minis, kind) >= 0 || BeastOf(kind) is { Mini: true };
        /// <summary>Câu báo khi mini boss xuất hiện trong phòng khóa.</summary>
        public static string MiniTitle(string waves)
        {
            foreach (string k in waves.Split('+', '|')) if (BeastOf(k) is { Mini: true } b) return b.Title;
            foreach (string k in Minis)
                if (System.Array.IndexOf(waves.Split('+', '|'), k) >= 0)
                    return k switch { "huou" => "Hươu Rễ đang canh khu phố", "cua" => "Cua Lò bò ra khỏi lò nung", "cu" => "Cú Thư Viện mở mắt", "ran" => "Mãng Xà Ngọc trườn khỏi đống đổ nát", _ => "Kẻ canh kho đã tỉnh giấc" };
            return "Phục kích!";
        }

        static EnemyDefinitionSO Definition(string kind, bool weak, bool overwrite, ResourceSO[] items)
        {
            var d = Ensure<EnemyDefinitionSO>(DataPath(kind, weak), out bool created);
            if (created || overwrite) Fill(d, kind, weak);
            // quái nhỏ: 10% ra một món của loài; mini boss chỉ đánh một lần nên chắc chắn rơi
            ResourceSO own = System.Array.Find(items, r => r.id == ItemTable.DropOf(SkinOf(kind)));
            if (own == null) throw new System.InvalidOperationException($"Quái '{kind}' chưa có món rơi");
            d.drops = new[] { new EnemyDrop { resource = own, count = 1, chance = IsMini(kind) ? 0f : DropChance } };
            RealmLook look = LookOf(kind);
            for (int i = 0; i < d.attacks.Length; i++)
            {
                d.attacks[i].vfx = d.attacks[i].kind == EnemyAttackKind.Swipe ? PixelfxImporter.LoadClip(look.slash) : null;
                d.attacks[i].vfxOffset = new Vector2(d.size.x * 0.3f, d.size.y * 0.28f);
                if (d.attacks[i].kind == EnemyAttackKind.Shoot) { d.attacks[i].shotVfx = SpriteSheets.Clip(look.shot); d.attacks[i].shotImpact = look.hit != null ? PixelfxImporter.LoadClip(look.hit) : SpriteSheets.Clip("fx_bolt_hit"); }
            }
            d.alert = PixelfxImporter.LoadClip("enemy_alert");
            d.death = PixelfxImporter.LoadClip("enemy_poof");
            d.blockVfx = PixelfxImporter.LoadClip("guard_block");
            d.shellBreakVfx = PixelfxImporter.LoadClip(look.shatter);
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
            string dir = Folder("Prefabs", kind), pre = RealmOf(kind), skin = SkinOf(kind);
            WorldManifestImporter.EnsureFolder(dir);
            string path = $"{dir}/{kind}{(weak ? "_weak" : "")}.prefab";
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                bool fly = def.flying;
                var idle = SpriteSheets.Clip($"{pre}_{skin}_idle");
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
                root.AddComponent<EnemySpriteView>().Configure(actor, idle, fly ? idle : SpriteSheets.Clip($"{pre}_{skin}_walk"), SpriteSheets.Clip($"{pre}_{skin}_wind"), SpriteSheets.Clip($"{pre}_{skin}_attack"), SpriteSheets.Clip($"{pre}_{skin}_hurt"));
                if (def.frontShell) root.AddComponent<EnemyShell>();

                float w = IsMini(kind) ? 6f : Mathf.Clamp(def.size.x * 1.1f, 2.4f, 4f), y = def.size.y + (kind == "huou" ? 3.6f : IsMini(kind) ? 2f : 1f) + (BeastOf(kind)?.Bar ?? 0f);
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
            ResourceSO[] items = ItemTable.EnsureAll();

            var c = Ensure<ChapterContentSO>(ContentPath, out _);
            string[] kinds = { "soi", "bo", "coc", "nam", "doi", "oc", "huou", "cua", "cu", "kiemsi", "ran" };
            kinds = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(kinds, RegionKinds));
            c.enemies = new ChapterContentSO.EnemyEntry[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                c.enemies[i] = new ChapterContentSO.EnemyEntry { kind = kinds[i], prefab = Prefab(kinds[i], false, Definition(kinds[i], false, overwrite, items), tuning) };
                if (kinds[i] == "soi") c.enemies[i].weakPrefab = Prefab(kinds[i], true, Definition(kinds[i], true, overwrite, items), tuning);
            }
            c.map = WorldMapBuilder.Build();
            c.siege = Ensure<SiegeTuningSO>("Assets/_Project/Data/World/SiegeTuning.asset", out _);
            c.english = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/english.json");
            c.input = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            c.chase = Ensure<ChaseTuningSO>("Assets/_Project/Data/World/ChaseTuning.asset", out _);
            c.story = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/chapter1.json");
            c.resources = items;
            c.ore = c.Resource("kim_ore");
            c.goblinHeart = c.Resource("goblin_heart");
            c.startLoadout = AssetDatabase.LoadAssetAtPath<AbilityLoadoutSO>("Assets/_Project/Data/Player/AbilityLoadout_Start.asset");
            c.audio = AudioSourceImporter.Refresh();
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
