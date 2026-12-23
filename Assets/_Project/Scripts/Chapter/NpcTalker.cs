using SON.Combat;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>NPC trò chuyện; lời nói chọn theo cờ trong chapter1.json. Kiem bị nhốt trong lồng tới khi phòng được dọn sạch.</summary>
    public class NpcTalker : Interactable
    {
        [SerializeField] string npcId;
        [SerializeField] SpriteActor actor;
        [SerializeField] VfxClipSO idle, talk, bound, work;
        [SerializeField] GameObject cage;
        [SerializeField] string freeFlag;
        [SerializeField] string workFlag;
        bool _talking;
        bool _free = true;

        public void Configure(string id, SpriteActor a, VfxClipSO i, VfxClipSO t, VfxClipSO b, VfxClipSO w, GameObject c, string free, string workF)
        { npcId = id; actor = a; idle = i; talk = t; bound = b; work = w; cage = c; freeFlag = free; workFlag = workF; }

        public override string Prompt => "Nói chuyện với " + (Story.Npc(npcId)?.name ?? npcId);
        public override bool Available => !_talking;

        protected override void OnEnable() { base.OnEnable(); WorldState.FlagSet += OnFlag; Refresh(false); }
        protected override void OnDisable() { base.OnDisable(); WorldState.FlagSet -= OnFlag; }
        void OnFlag(string f) => Refresh(true);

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
            Pose();
        }

        void Pose()
        {
            if (_talking) return;
            actor.Play(!_free && bound != null ? bound : work != null && WorldState.Has(workFlag) ? work : idle);
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || (work != null && WorldState.Has(workFlag) && !_talking)) return;
            float dx = p.Center.x - transform.position.x;
            if (Mathf.Abs(dx) > 1f && Mathf.Abs(dx) < 16f) actor.Renderer.flipX = dx < 0f;
        }

        public override void Interact()
        {
            StoryTalk t = Story.Pick(Story.Npc(npcId));
            StoryDialog d = t != null ? Story.Dialog(t.dialog) : null;
            if (d == null) return;
            _talking = true;
            if (_free && talk != null) actor.Play(talk);
            ChapterUI.Talk(d, () =>
            {
                _talking = false;
                WorldState.Set(t.set);
                if (t.set == "sq01_done" && Progression.PlayerInventory.Current != null) Progression.PlayerInventory.Current.Add(ChapterContentSO.Current.ore, 6);
                Pose();
                GameFlow.OnTalkEnded(npcId, t.dialog);
            });
        }
    }
}
