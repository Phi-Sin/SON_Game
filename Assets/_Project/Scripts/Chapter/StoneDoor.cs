using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Cổng đá: bấm F để bước sang một khu khác. Dùng cho cửa năm Thử Thách Đền và năm cổng Tương Sinh nối vòng ngoài.
    /// Chưa đủ cờ thì vẫn đứng đó, tối om, và nói lý do.
    /// </summary>
    public class StoneDoor : Interactable
    {
        [SerializeField] string toArea;
        [SerializeField] string toEntry;
        [SerializeField] string need;
        [SerializeField] string title;
        [SerializeField] GameObject open;
        float _check;
        bool _open;

        public string ToArea => toArea;
        public string Need => need;
        public bool Open => Story.Match(need, null);
        public override string Prompt => Open ? "Bước qua: " + title : "Xem cổng đá";

        public void Configure(string area, string entry, string n, string name, GameObject lit) { toArea = area; toEntry = entry; need = n; title = name; open = lit; }

        void Start() { _open = !Open; Refresh(); }
        void Update() { if ((_check -= Time.deltaTime) > 0f) return; _check = 0.5f; Refresh(); }
        void Refresh() { bool now = Open; if (now == _open) return; _open = now; if (open != null) open.SetActive(now); }

        /// <summary>Cờ đầu tiên còn thiếu có câu riêng ("door.&lt;cờ&gt;"); chưa từng tới bên kia thì dùng chung một câu.</summary>
        public string Reason
        {
            get
            {
                foreach (string f in need.Split('|')) if (!WorldState.Has(f)) return Story.Text(f.StartsWith("visit_") ? "door.far" : "door." + f);
                return "";
            }
        }

        public override void Interact()
        {
            if (!Open) { AudioDirector.Play("ui_close"); ChapterUI.Toast(Reason); return; }
            GameFlow.Travel(toArea, toEntry, "door");
        }
    }
}
