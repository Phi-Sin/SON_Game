using System.Collections.Generic;
using SON.Combat;
using SON.Progression;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// NPC trò chuyện; lời nói, nhiệm vụ, quà, câu đố chọn theo cờ và túi đồ trong chapter1.json. Trên đầu có dấu ! khi còn chuyện mới, dấu ? khi trả nhiệm vụ được.
    /// Kiem bị nhốt trong lồng tới khi phòng được dọn sạch; vài người chỉ hiện ra sau một phân cảnh hoặc một cờ.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class NpcTalker : Interactable
    {
        static readonly List<NpcTalker> s_npcs = new List<NpcTalker>(8);

        [SerializeField] string npcId;
        [SerializeField] SpriteActor actor;
        [SerializeField] VfxClipSO idle, talk, bound, work;
        [SerializeField] GameObject cage;
        [SerializeField] string freeFlag;
        [SerializeField] string workFlag;
        [Tooltip("Chỉ có mặt khi đủ các cờ này; bỏ trống = lúc nào cũng có.")]
        [SerializeField] string hereFlag;
        [Tooltip("Có cờ này thì đi khỏi đây.")]
        [SerializeField] string goneFlag;
        [SerializeField] SpriteRenderer mark;
        bool _talking, _free = true, _here = true;
        StoryNpc _npc;
        Vector3 _markAt;
        PlayerInventory _bag;

        public string Id => npcId;
        public bool Here => _here;

        public void Configure(string id, SpriteActor a, VfxClipSO i, VfxClipSO t, VfxClipSO b, VfxClipSO w, GameObject c, string free, string workF)
        { npcId = id; actor = a; idle = i; talk = t; bound = b; work = w; cage = c; freeFlag = free; workFlag = workF; }
        public void SetPresence(string here, string gone, SpriteRenderer m) { hereFlag = here; goneFlag = gone; mark = m; }

        public static NpcTalker Find(string id)
        {
            NpcTalker any = null;
            for (int i = 0; i < s_npcs.Count; i++)
            {
                if (s_npcs[i].npcId != id) continue;
                if (s_npcs[i]._here) return s_npcs[i];
                if (any == null) any = s_npcs[i];
            }
            return any;
        }

        public override string Prompt => "Nói chuyện với " + (_npc != null && (WorldState.Has(npcId + "_met") || npcId == "oru" || npcId == "kiem") ? _npc.name : "người lạ");
        public override bool Available => _here && !_talking;

        void Awake() { _npc = Story.Npc(npcId); if (mark != null) _markAt = mark.transform.localPosition; }

        protected override void OnEnable()
        {
            base.OnEnable();
            s_npcs.Add(this);
            WorldState.FlagSet += OnFlag;
            Refresh(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            s_npcs.Remove(this);
            WorldState.FlagSet -= OnFlag;
            if (_bag != null) _bag.Changed -= OnBag;
            _bag = null;
        }

        void OnFlag(string f) => Refresh(true);
        void OnBag(ResourceSO r, int gained, int total) => Mark();

        void Refresh(bool live)
        {
            bool free = string.IsNullOrEmpty(freeFlag) || WorldState.Has(freeFlag);
            if (cage != null && cage.activeSelf && free && live)
            {
                VfxPool.Play(SpriteBankSO.Fx("shatter_kim"), transform.position + Vector3.up * 3f);
                AudioDirector.Play("cage_break");
            }
            if (cage != null) cage.SetActive(!free);
            _free = free;
            Show(Story.Match(hereFlag, goneFlag));
            Pose();
            Mark();
        }

        void Show(bool on)
        {
            _here = on;
            if (actor.gameObject.activeSelf != on) actor.gameObject.SetActive(on);
        }

        /// <summary>Phân cảnh cho người này hiện ra (cờ có mặt phải được bật trong cùng cảnh để lần sau còn thấy).</summary>
        public void Reveal(bool fx)
        {
            if (!_here && fx) { VfxPool.Play(SpriteBankSO.Fx("react_condense"), transform.position + Vector3.up * 2f); AudioDirector.Play("prop_chime"); }
            Show(true);
            Pose();
        }

        /// <summary>Còn chuyện mới để nói: 0 không, 1 chuyện mới, 2 trả nhiệm vụ được.</summary>
        public int News
        {
            get
            {
                if (!_here) return 0;
                StoryTalk t = Story.Pick(_npc);
                if (t == null || (string.IsNullOrEmpty(t.set) && string.IsNullOrEmpty(t.quiz)) || (!string.IsNullOrEmpty(t.set) && WorldState.Has(t.set) && string.IsNullOrEmpty(t.quiz))) return 0;
                return !string.IsNullOrEmpty(t.cost) || !string.IsNullOrEmpty(t.gift) ? 2 : 1;
            }
        }

        void Mark()
        {
            if (mark == null) return;
            int n = News;
            mark.enabled = n > 0;
            if (n > 0) mark.sprite = SpriteBankSO.Frame(n == 2 ? "prop_mark_ask" : "prop_mark_new");
        }

        void Pose()
        {
            if (_talking || !_here) return;
            actor.Play(!_free && bound != null ? bound : work != null && WorldState.Has(workFlag) ? work : idle);
        }

        void Update()
        {
            if (_bag == null && PlayerInventory.Current != null) { _bag = PlayerInventory.Current; _bag.Changed += OnBag; Mark(); }
            if (mark != null && mark.enabled) mark.transform.localPosition = _markAt + Vector3.up * (0.22f * Mathf.Sin(Time.time * 3.2f));
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || !_here || (work != null && WorldState.Has(workFlag) && !_talking)) return;
            float dx = p.Center.x - transform.position.x;
            if (Mathf.Abs(dx) > 1f && Mathf.Abs(dx) < 16f) actor.Renderer.flipX = dx < 0f;
        }

        public override void Interact()
        {
            StoryTalk t = Story.Pick(_npc);
            StoryDialog d = t != null ? Story.Dialog(t.dialog) : null;
            if (d == null) return;
            _talking = true;
            if (_free && talk != null) actor.Play(talk);
            PlayerHealth p = PlayerHealth.Current;
            if (p != null && CameraDirector.Current != null) CameraDirector.Current.FocusTalk(transform.position, p.transform.position);
            ChapterUI.Talk(d, () =>
            {
                _talking = false;
                if (CameraDirector.Current != null) CameraDirector.Current.Release();
                Rewards.Pay(t.cost);
                bool first = string.IsNullOrEmpty(t.set) || !WorldState.Has(t.set);
                WorldState.Set(npcId + "_met");
                WorldState.Set(t.set);
                if (first) Rewards.Give(t.gift);
                Pose();
                Mark();
                GameFlow.OnTalkEnded(npcId, t.dialog);
                if (!string.IsNullOrEmpty(t.quiz)) Ask(Story.Quiz(t.quiz));
                else if (!string.IsNullOrEmpty(t.scene)) StoryDirector.Play(t.scene, transform, null);
            });
        }

        void Ask(StoryQuiz q)
        {
            if (q == null || WorldState.Has(q.set)) return;
            var o = new string[q.options.Length + 1];
            q.options.CopyTo(o, 0);
            o[q.options.Length] = "Để tôi nghĩ thêm";
            ChapterUI.Choose(q.title, q.question, o, i =>
            {
                if (i >= q.options.Length) return;
                bool ok = i == q.right;
                ChapterUI.Talk(Story.Dialog(ok ? q.ok : q.bad), () =>
                {
                    if (!ok) return;
                    WorldState.Set(q.set);
                    Rewards.Give(q.gift);
                    GameFlow.SaveHere();
                });
            });
        }
    }
}
