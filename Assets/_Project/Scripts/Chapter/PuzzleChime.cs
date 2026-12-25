using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Một chuông / gương của câu đố, đánh vào để kêu. Các chiếc chung <see cref="done"/> là một câu đố:
    /// có <see cref="hold"/> thì phải thắp đủ trước khi chiếc đầu tắt; không có thì phải đánh đúng thứ tự, sai là làm lại từ đầu.
    /// Giải xong bật cờ và diễn phân cảnh kết.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class PuzzleChime : MonoBehaviour, IStrikeReceiver
    {
        const float Cooldown = 0.45f;
        static readonly List<PuzzleChime> s_all = new List<PuzzleChime>(8);

        [SerializeField] string done, need, scene;
        [SerializeField] int order;
        [SerializeField] float hold;
        [SerializeField] SpriteRenderer body, glow;
        [SerializeField] Color color = Color.white;
        [SerializeField] Vector2 size = new Vector2(4f, 6f);
        float _lit, _next, _shake, _k;

        public static IReadOnlyList<PuzzleChime> All => s_all;
        public bool Lit => _lit > 0f;
        public int Order => order;
        public string Done => done;
        public bool StopsShots => false;
        public Rect StrikeBounds => new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);

        public void Configure(string doneFlag, string needFlags, string endScene, int index, float seconds, SpriteRenderer b, SpriteRenderer g, Color c)
        { done = doneFlag; need = needFlags; scene = endScene; order = index; hold = seconds; body = b; glow = g; color = c; }

        void OnEnable() { s_all.Add(this); StrikeReceivers.Add(this); }
        void OnDisable() { s_all.Remove(this); StrikeReceivers.Remove(this); }

        public void Struck(ElementType e, Rect area)
        {
            if (Time.time < _next) return;
            _next = Time.time + Cooldown;
            _shake = 1f;
            AudioDirector.Tone("puzzle_chime", 0.8f + 0.2f * order, 0.9f);
            if (PropFx.Current != null) PropFx.Current.Spark(StrikeBounds.center, color, 14, 6f, 1f);
            if (WorldState.Has(done)) return;
            if (!Story.Match(need, null)) { if (StoryDirector.Quiet(StrikeBounds.center)) ChapterUI.Toast("Tiếng chuông vang lên rồi tắt. Có lẽ ai đó gần đây biết cách dùng nó"); return; }

            int total = 0, lit = 0;
            foreach (PuzzleChime c in s_all) if (c.done == done) { total++; if (c.Lit) lit++; }
            if (hold > 0f) { if (!Lit) lit++; _lit = hold; }
            else if (Lit) return;
            else if (order == lit) { _lit = 1f; lit++; }
            else
            {
                foreach (PuzzleChime c in s_all) if (c.done == done) c._lit = 0f;
                AudioDirector.Play("qte_miss", 0.7f);
                ChapterUI.Toast("Sai nhịp rồi, đánh lại từ đầu");
                return;
            }
            if (lit < total) return;
            WorldState.Set(done);
            AudioDirector.Play("ability_get");
            StoryDirector.Play(scene, transform, GameFlow.SaveHere);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool solved = WorldState.Has(done);
            if (hold > 0f && _lit > 0f && !solved) _lit = Mathf.Max(0f, _lit - dt);
            _k = Mathf.MoveTowards(_k, solved || Lit ? 1f : 0f, dt * 4f);
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 1.4f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * _shake * Mathf.Sin(Time.time * 22f));
            // sắp tắt thì nhấp nháy
            float left = solved || hold <= 0f ? 1f : _lit / hold, blink = left < 0.3f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 18f) : 1f;
            Color c = color;
            c.a = Mathf.Lerp(0.12f, 0.75f + 0.1f * Mathf.Sin(Time.time * 4f), _k) * blink + 0.3f * _shake;
            glow.color = c;
        }
    }
}
