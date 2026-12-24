using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Lò rèn của Kiem: chế tạo và đổi trang bị. Khảm nguyên tố thì phải tới đền phép. Chỉ mở sau khi cứu Kiem.</summary>
    public class ForgeStation : Interactable
    {
        public override string Prompt => "Lò rèn của Kiem";
        public override bool Available => WorldState.Has("kiem_talk");
        public override void Interact() => ChapterUI.OpenCraft(ChapterUI.CraftMode.Forge);
    }
}
