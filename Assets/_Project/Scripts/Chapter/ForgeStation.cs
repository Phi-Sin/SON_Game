using SON.Progression;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Lò Rèn Tuyến Tính (spec §6): nâng vũ khí Tier II khi đủ vật liệu. Chỉ mở sau khi cứu Kiem.</summary>
    public class ForgeStation : Interactable
    {
        public override string Prompt => "Lò Rèn";
        public override bool Available => WorldState.Has("kiem_talk");

        static int Tier { get { WorldState.Data.Upgrade(); return WorldState.Data.Weapon("kiem").tier; } }

        public static bool CanForge
        {
            get
            {
                ChapterContentSO c = ChapterContentSO.Current;
                PlayerInventory inv = PlayerInventory.Current;
                return Tier < 2 && inv != null && inv.Count(c.ore) >= c.tier2Ore && inv.Count(c.goblinHeart) >= c.tier2Heart;
            }
        }

        public override void Interact()
        {
            ChapterContentSO c = ChapterContentSO.Current;
            PlayerInventory inv = PlayerInventory.Current;
            if (Tier >= 2) { ChapterUI.Read(Story.Text("forge.done"), null); return; }
            if (!CanForge)
            {
                ChapterUI.Read(Story.Text("forge.need") + $"\n\n{c.ore.displayName}: {inv.Count(c.ore)}/{c.tier2Ore}    {c.goblinHeart.displayName}: {inv.Count(c.goblinHeart)}/{c.tier2Heart}", null);
                return;
            }
            ChapterUI.Choose(Story.Text("forge.title"), Story.Text("forge.need"), new[] { "Rèn Nhánh Hoa Bạc", "Để sau" }, i =>
            {
                if (i != 0 || !CanForge) return;
                inv.Spend(c.ore, c.tier2Ore);
                inv.Spend(c.goblinHeart, c.tier2Heart);
                WorldState.Data.Weapon("kiem").tier = 2;
                WorldState.Set("weapon_tier2");
                GameFlow.ApplyWeapon();
                VfxPool.Play(SpriteBankSO.Fx("react_tempered"), transform.position + Vector3.up * 3f);
                AudioDirector.Play("forge_upgrade");
                ScreenShake.Kick(0.4f);
                ChapterUI.Banner("Nhánh Hoa Bạc", "Vũ khí Lõi đã lên Bậc II: sát thương +80%, đánh nhanh hơn 15%.", "anvil_forge");
            });
        }
    }
}
