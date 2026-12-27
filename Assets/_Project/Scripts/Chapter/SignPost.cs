using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Bảng chỉ dẫn hoặc bia Mảnh Hồi Ức: bấm F để đọc. Bia đọc xong thì sáng lên và ghi vào sổ.</summary>
    public class SignPost : Interactable
    {
        [SerializeField] string textId;
        [SerializeField] string flag;
        [SerializeField] SpriteRenderer glow;

        public void Configure(string text, string f, SpriteRenderer g) { textId = text; flag = f; glow = g; }
        public override string Prompt => string.IsNullOrEmpty(flag) ? "Đọc bảng" : "Đọc bia ký ức";

        void Start() => Refresh();
        void Refresh() { if (glow != null) glow.enabled = WorldState.Has(flag); }

        public override void Interact()
        {
            AudioDirector.Play(string.IsNullOrEmpty(flag) ? "ui_open" : "stele_read");
            ChapterUI.Read(Story.Text(textId), () =>
            {
                bool fresh = !string.IsNullOrEmpty(flag) && !WorldState.Has(flag);
                WorldState.Set(flag);
                Story.CheckMemories();
                Refresh();
                if (fresh) ChapterUI.Toast("Đã ghi lại ký ức vào Sổ Tay");
            });
        }
    }
}
