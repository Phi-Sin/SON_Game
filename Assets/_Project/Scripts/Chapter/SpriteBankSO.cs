using System.Collections.Generic;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Kho mọi clip sprite của chương chơi (nhân vật, quái, đạo cụ, HUD) và hiệu ứng, tra theo tên file.
    /// Nằm ở <c>Resources/SpriteBank</c>, do menu SON/Chapter 1/Import Sprites tự điền.
    /// </summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class SpriteBankSO : ScriptableObject
    {
        public VfxClipSO[] sprites;
        public VfxClipSO[] effects;
        [Tooltip("Vật liệu sprite trộn cộng cho quầng sáng.")]
        public Material additive;
        public Material sprite;

        static SpriteBankSO s_current;
        static readonly Dictionary<string, VfxClipSO> s_sprites = new Dictionary<string, VfxClipSO>(256);
        static readonly Dictionary<string, VfxClipSO> s_effects = new Dictionary<string, VfxClipSO>(128);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_current = null;
            s_sprites.Clear();
            s_effects.Clear();
        }

        public static SpriteBankSO Current
        {
            get
            {
                if (s_current != null) return s_current;
                s_current = Resources.Load<SpriteBankSO>("SpriteBank");
                s_sprites.Clear();
                s_effects.Clear();
                if (s_current == null) return null;
                foreach (var c in s_current.sprites) if (c != null) s_sprites[c.name] = c;
                foreach (var c in s_current.effects) if (c != null) s_effects[c.name] = c;
                return s_current;
            }
        }

        /// <summary>Clip hình theo tên sheet (vd. <c>son_idle</c>); null nếu thiếu.</summary>
        public static VfxClipSO Get(string name) => Current != null && s_sprites.TryGetValue(name, out VfxClipSO c) ? c : null;
        public static VfxClipSO Fx(string name) => Current != null && s_effects.TryGetValue(name, out VfxClipSO c) ? c : null;
        public static Sprite Frame(string name, int i = 0)
        {
            VfxClipSO c = Get(name);
            return c != null && c.frames.Length > 0 ? c.frames[Mathf.Clamp(i, 0, c.frames.Length - 1)] : null;
        }
    }
}
