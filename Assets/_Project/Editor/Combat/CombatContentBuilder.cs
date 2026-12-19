using System.IO;
using SON.Combat;
using SON.Core;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.VFX;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Combat
{
    /// <summary>
    /// GĐ2 tuần 2: dữ liệu chiêu thức 5 hệ (<see cref="ElementMovesetSO"/>: combo 3 nhịp, Kỹ năng Nguyên Tố, Tuyệt kỹ Lõi
    /// theo spec §5.4) và thư viện hiệu ứng chung (<see cref="CombatVfxSO"/>), nối với các clip pixelfx đã nạp.
    /// Bộ chiêu chỉ tạo khi chưa có (giữ số Phi đã chỉnh); <c>overwrite</c> = ghi lại số mặc định.
    /// </summary>
    public static class CombatContentBuilder
    {
        public const string MovesetDir = "Assets/_Project/Data/Elements/Movesets";
        public const string VfxLibraryPath = "Assets/_Project/Data/VFX/CombatVfx.asset";
        public const string SpriteMaterialPath = "Assets/_Project/Art/Materials/M_VFX_Sprite.mat";

        [MenuItem("SON/Combat/Rebuild Movesets (ghi đè số mặc định)")]
        public static void RebuildMovesetsMenu()
        {
            if (!EditorUtility.DisplayDialog("Ghi đè bộ chiêu", "Ghi lại số mặc định cho 5 bộ chiêu? Số đã chỉnh tay sẽ mất.", "Ghi đè", "Thôi")) return;
            PixelfxImporter.ImportAll();
            EnsureMovesets(true);
            AssetDatabase.SaveAssets();
        }

        public static string MovesetPath(ElementType e) => $"{MovesetDir}/Moveset_{e}.asset";

        public static ElementMovesetSO[] EnsureMovesets(bool overwrite)
        {
            WorldManifestImporter.EnsureFolder(MovesetDir);
            var all = new ElementMovesetSO[Elements.Count];
            for (int i = 0; i < Elements.Count; i++)
            {
                var e = (ElementType)(i + 1);
                string path = MovesetPath(e);
                var m = AssetDatabase.LoadAssetAtPath<ElementMovesetSO>(path);
                bool fresh = m == null;
                if (fresh)
                {
                    m = ScriptableObject.CreateInstance<ElementMovesetSO>();
                    AssetDatabase.CreateAsset(m, path);
                }
                if (fresh || overwrite)
                {
                    Fill(m, e);
                    EditorUtility.SetDirty(m);
                }
                all[i] = m;
            }
            return all;
        }

        static VfxClipSO C(string name)
        {
            var clip = PixelfxImporter.LoadClip(name);
            if (clip == null) Debug.LogWarning($"[SON] Thiếu clip hiệu ứng '{name}' (chạy SON/VFX/Import Pixelfx Sheets)");
            return clip;
        }

        static ComboStep Melee(float damage, float reachX, float reachY, float lockout, string vfx, float knockback = 0f, float embers = 0f,
            Vector2 vfxOffset = default) =>
            new ComboStep
            {
                damage = damage, reach = new Vector2(reachX, reachY), lockout = lockout, knockback = knockback, embers = embers,
                vfx = C(vfx), vfxOffset = vfxOffset,
            };

        /// <summary>Số mặc định (đề xuất; spec §5.4 chỉ tả kiểu đánh). Sát thương là hệ số × CombatTuning.basicDamage.</summary>
        static void Fill(ElementMovesetSO m, ElementType e)
        {
            m.element = e;
            switch (e)
            {
                case ElementType.Kim:
                    m.style = "Nhanh, chính xác: 3 nhát chém bạc, nhát cuối tạo sóng cắt ngắn";
                    m.combo = new[]
                    {
                        Melee(0.9f, 2.6f, 2.4f, 0.22f, "kim_slash"),
                        Melee(0.9f, 2.8f, 2.4f, 0.22f, "kim_double"),
                        Melee(1.4f, 4.4f, 1.8f, 0.34f, "kim_thrust", knockback: 0.6f),
                    };
                    m.skill = new AbilitySpec
                    {
                        displayName = "Liên Trảm Bạc", cost = 30f, cooldown = 2.5f, damage = 1.2f, armorScale = 2f,
                        range = 9f, hits = 3, delay = 0.12f, interval = 0.08f, vfx = C("kim_skill"), vfxOffset = new Vector2(1.2f, 0.4f),
                    };
                    m.ultimate = new AbilitySpec
                    {
                        displayName = "Bão Kiếm Cánh Bạc", cost = 100f, damage = 0.8f, armorScale = 1.5f,
                        radius = 3.4f, height = 4.2f, duration = 6f, interval = 0.35f, vfx = C("kim_ult"), vfxOffset = new Vector2(0f, 0.4f),
                    };
                    break;

                case ElementType.Moc:
                    m.style = "Tầm trung, trói buộc: quất roi dây leo, nhát cuối đâm gai";
                    m.combo = new[]
                    {
                        Melee(0.9f, 4.2f, 1.8f, 0.30f, "moc_whip"),
                        Melee(0.9f, 4.2f, 1.8f, 0.30f, "moc_whip"),
                        Melee(1.3f, 5.0f, 1.4f, 0.40f, "moc_thrust", knockback: 0.4f),
                    };
                    m.skill = new AbilitySpec
                    {
                        displayName = "Rễ Đâm Xuyên Địa", cost = 30f, cooldown = 3f, damage = 1.3f, armorScale = 2.5f,
                        range = 10f, height = 2.6f, delay = 0.4f, status = 2.5f, vfx = C("moc_skill"),
                    };
                    m.ultimate = new AbilitySpec
                    {
                        displayName = "Cổ Thụ Nở Rộ", cost = 100f, damage = 3f, armorScale = 1.5f,
                        radius = 7f, height = 5f, delay = 0.6f, status = 3f, percent = 0.3f, vfx = C("moc_ult"), vfxExtra = C("moc_ult_ring"),
                    };
                    break;

                case ElementType.Tho:
                    m.style = "Chậm, nặng: đập hổ phách, đẩy lùi mạnh";
                    m.combo = new[]
                    {
                        Melee(1.2f, 2.6f, 2.8f, 0.40f, "tho_blunt", knockback: 0.5f, vfxOffset: new Vector2(1.9f, 0f)),
                        Melee(1.2f, 2.6f, 2.8f, 0.40f, "tho_blunt", knockback: 0.5f, vfxOffset: new Vector2(1.9f, 0f)),
                        Melee(2.0f, 3.4f, 3.0f, 0.60f, "tho_smash", knockback: 2f),
                    };
                    m.skill = new AbilitySpec
                    {
                        displayName = "Địa Chấn Hổ Phách", cost = 35f, cooldown = 4f, damage = 1.5f, armorScale = 2f,
                        range = 7f, height = 3f, delay = 0.2f, status = 1.2f, percent = 0.2f, duration = 5f, vfx = C("tho_skill"),
                    };
                    m.ultimate = new AbilitySpec
                    {
                        displayName = "Thiên Thạch Tinh Thể", cost = 100f, damage = 3f, armorScale = 2f,
                        hits = 3, range = 3.2f, interval = 0.3f, delay = 0.5f, radius = 1.8f, height = 5f, status = 1.5f, vfx = C("tho_ult"),
                    };
                    break;

                case ElementType.Thuy:
                    m.style = "Linh hoạt: sóng nước hình quạt, nhát cuối bắn giọt nước áp lực";
                    m.combo = new[]
                    {
                        Melee(0.8f, 3f, 3f, 0.26f, "thuy_slash"),
                        Melee(0.8f, 3f, 3f, 0.26f, "thuy_slash"),
                        new ComboStep
                        {
                            damage = 1.3f, lockout = 0.36f, projectile = true,
                            shot = new ProjectileSpec { speed = 22f, range = 12f, radius = 0.4f, muzzleHeight = 1.7f, flight = C("thuy_drop"), impact = C("hit_thuy") },
                        },
                    };
                    m.skill = new AbilitySpec
                    {
                        displayName = "Thác Cuốn Xoáy", cost = 30f, cooldown = 3f, damage = 0.45f, armorScale = 2f,
                        range = 10f, height = 1.6f, duration = 0.9f, interval = 0.15f, delay = 0.05f, knockback = 0.8f,
                        vfx = C("thuy_skill"), vfxOffset = new Vector2(0.75f, 1.8f),
                    };
                    m.ultimate = new AbilitySpec
                    {
                        displayName = "Hải Lưu Tịnh Hóa", cost = 100f, damage = 2.5f, armorScale = 1.5f,
                        range = 12f, radius = 2f, height = 5f, delay = 0.75f, knockback = 3f, vfx = C("thuy_ult"),
                    };
                    break;

                case ElementType.Hoa:
                    m.style = "Bùng nổ: quét lửa, nhát cuối để lại tàn lửa";
                    m.combo = new[]
                    {
                        Melee(0.9f, 2.8f, 2.6f, 0.24f, "hoa_slash"),
                        Melee(0.9f, 2.8f, 2.6f, 0.24f, "hoa_claw"),
                        Melee(1.3f, 3.2f, 2.8f, 0.34f, "hoa_slash", embers: 2f),
                    };
                    m.skill = new AbilitySpec
                    {
                        displayName = "Cầu Dung Nham", cost = 30f, cooldown = 2.5f, damage = 2f, armorScale = 2.5f, burn = 3f, status = 3f,
                        shot = new ProjectileSpec
                        {
                            speed = 18f, range = 16f, radius = 0.6f, blastRadius = 2.6f, muzzleHeight = 1.7f,
                            flight = C("hoa_fireball"), impact = C("hoa_impact"),
                        },
                    };
                    m.ultimate = new AbilitySpec
                    {
                        displayName = "Nhật Thực Nở Hoa", cost = 100f, damage = 4f, armorScale = 1.5f, burn = 5f, status = 4f,
                        radius = 7f, height = 7f, delay = 1.2f, knockback = 1f,
                        vfx = C("hoa_ult"), vfxExtra = C("hoa_blast"), vfxOffset = new Vector2(0f, 1.6f),
                    };
                    break;
            }
        }

        /// <summary>Vật liệu sprite cho hiệu ứng: unlit, trong suốt, không đổ bóng.</summary>
        public static Material EnsureSpriteMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            if (m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            m = new Material(shader) { name = "M_VFX_Sprite" };
            AssetDatabase.CreateAsset(m, SpriteMaterialPath);
            return m;
        }

        public static CombatVfxSO EnsureVfxLibrary()
        {
            WorldManifestImporter.EnsureFolder(Path.GetDirectoryName(VfxLibraryPath).Replace('\\', '/'));
            var lib = AssetDatabase.LoadAssetAtPath<CombatVfxSO>(VfxLibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<CombatVfxSO>();
                AssetDatabase.CreateAsset(lib, VfxLibraryPath);
            }
            lib.spriteMaterial = EnsureSpriteMaterial();
            lib.digits = AssetDatabase.LoadAssetAtPath<PixelDigitsSO>(PixelfxImporter.DigitsPath);
            string[] key = { "kim", "moc", "tho", "thuy", "hoa" };
            lib.hit = new VfxClipSO[Elements.Count];
            lib.shatter = new VfxClipSO[Elements.Count];
            for (int i = 0; i < Elements.Count; i++)
            {
                lib.hit[i] = C("hit_" + key[i]);
                lib.shatter[i] = C("shatter_" + key[i]);
            }
            lib.crit = C("crit");
            lib.burning = C("status_burning");
            lib.stunned = C("status_stunned");
            lib.rooted = C("status_root");
            lib.wildfire = C("react_wildfire");
            lib.magmaShield = C("tho_shield");
            lib.tempered = C("react_tempered");
            lib.condense = C("react_condense");
            lib.bloom = C("react_bloom");
            lib.playerDeath = C("enemy_poof");
            lib.respawn = C("son_respawn");
            EditorUtility.SetDirty(lib);
            return lib;
        }
    }
}
