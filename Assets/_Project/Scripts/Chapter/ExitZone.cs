using SON.Combat;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Lối sang khu khác. Loại <c>rise</c> / <c>heal</c> có đoạn cảnh riêng.</summary>
    public class ExitZone : MonoBehaviour
    {
        [SerializeField] string toArea;
        [SerializeField] string toEntry;
        [SerializeField] string kind;
        [SerializeField] string need;
        [SerializeField] Vector2 size = new Vector2(6f, 12f);
        bool _armed;
        float _warn;

        public string ToArea => toArea;
        public Vector2 Size => size;
        public void Configure(string area, string entry, string k, string n, Vector2 s) { toArea = area; toEntry = entry; kind = k; need = n; size = s; }

        /// <summary>Vì sao chưa đi được: thiếu Lõi của vùng này, hoặc câu riêng của lối ra ("exit.&lt;cờ&gt;").</summary>
        string Notice()
        {
            Realm r = Realms.OfCore(need);
            return r != null ? r.CoreLeft : Story.Text("exit." + need);
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.IsDead || PlayerControl.Blocked) return;
            bool inside = new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size).Contains(p.Center);
            if (!inside) { _armed = true; return; }
            if (!_armed) return;
            if (!string.IsNullOrEmpty(need) && !WorldState.Has(need))
            {
                if (Time.time > _warn) { _warn = Time.time + 4f; ChapterUI.Toast(Notice()); }
                return;
            }
            _armed = false;
            GameFlow.Travel(toArea, toEntry, kind);
        }
    }
}
