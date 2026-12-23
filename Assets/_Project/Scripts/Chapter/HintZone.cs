using SON.Combat;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Gợi ý điều khiển: hiện khi SON đứng trong vùng, mờ đi khi rời xa.</summary>
    public class HintZone : MonoBehaviour
    {
        [SerializeField] string textId;
        [SerializeField] Vector2 size = new Vector2(16f, 10f);
        bool _in;
        public void Configure(string id, Vector2 s) { textId = id; size = s; }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            bool now = p != null && new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 2f), size).Contains(p.Center);
            if (now != _in) ChapterUI.Hint(this, now ? Story.Text(textId) : null);
            _in = now;
        }

        void OnDisable() { if (_in) ChapterUI.Hint(this, null); _in = false; }
    }
}
