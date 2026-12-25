using SON.Combat;
using SON.Core;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Vùng kích hoạt một phân cảnh, mỗi bản lưu một lần.</summary>
    public class StoryTrigger : MonoBehaviour
    {
        [SerializeField] string scene, need;
        [SerializeField] Vector2 size = new Vector2(8f, 10f);
        string _flag;

        public string Scene => scene;
        public void Configure(string id, string needFlags, Vector2 s) { scene = id; need = needFlags; size = s; }

        void Start() { _flag = "scene_" + scene; if (WorldState.Has(_flag)) enabled = false; }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.IsDead || PlayerControl.Blocked || GameFlow.State != GameFlow.Mode.Playing || StoryDirector.Playing) return;
            Vector2 at = transform.position;
            if (!new Rect(at.x - size.x * 0.5f, at.y - 1f, size.x, size.y).Contains(p.Center)) return;
            if (WorldState.Has(_flag)) { enabled = false; return; }
            if (p.Motor == null || !p.Motor.Grounded || !Story.Match(need, null) || !StoryDirector.Quiet(p.Center)) return;
            enabled = false;
            StoryDirector.Play(scene, transform, null);
        }
    }
}
