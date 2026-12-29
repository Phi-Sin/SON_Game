using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>Chữ của HUD và menu: nhớ câu gốc để viết lại khi đổi thiết bị, đổi phím hay đổi ngôn ngữ.</summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class LiveText : Text
    {
        static readonly List<LiveText> s_all = new List<LiveText>(256);
        string _raw = "";

        /// <summary>Câu gốc, chưa thay phím.</summary>
        public string Raw => _raw;

        public override string text
        {
            get => base.text;
            set { _raw = value ?? ""; base.text = Show(_raw); }
        }

        static string Show(string s) => KeyMap.Resolve(s);
        protected override void OnEnable() { base.OnEnable(); s_all.Add(this); string t = Show(_raw); if (base.text != t) base.text = t; }
        protected override void OnDisable() { s_all.Remove(this); base.OnDisable(); }
        public static void RefreshAll() { for (int i = 0; i < s_all.Count; i++) s_all[i].text = s_all[i]._raw; }
    }
}
