using SON.Core;
using SON.Traversal;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Bệ ấn: nhận kỹ năng hoặc nguyên tố mới. Có thể bị khóa tới khi hạ xong Tinh Anh canh giữ.</summary>
    public class AbilityAltar : Interactable
    {
        [SerializeField] Ability ability;
        [SerializeField] ElementType element;
        [SerializeField] string flag;
        [SerializeField] string need;
        [SerializeField] string textId;
        [SerializeField] GameObject view;
        [SerializeField] string icon;

        public void Configure(Ability a, ElementType e, string f, string n, string text, GameObject v, string iconClip)
        { ability = a; element = e; flag = f; need = n; textId = text; view = v; icon = iconClip; }

        bool Ready => !WorldState.Has(flag) && (string.IsNullOrEmpty(need) || WorldState.Has(need));
        public override string Prompt => element == ElementType.None ? "Nhận ấn" : "Chinh phục nguyên tố";
        public override bool Available => Ready;

        protected override void OnEnable() { base.OnEnable(); WorldState.FlagSet += OnFlag; view.SetActive(Ready); }
        protected override void OnDisable() { base.OnDisable(); WorldState.FlagSet -= OnFlag; }
        void OnFlag(string f)
        {
            bool was = view.activeSelf;
            view.SetActive(Ready);
            if (!was && view.activeSelf) VfxPool.Play(SpriteBankSO.Fx("shrine_bloom"), transform.position);
        }

        public override void Interact()
        {
            var trial = GetComponent<ElementTrial>();
            if (trial != null) trial.Begin(Awaken); else Awaken();
        }

        /// <summary>Phân cảnh tiếp nhận sức mạnh (power_&lt;cờ&gt; trong chapter1.json) rồi mới trao.</summary>
        void Awaken() => StoryDirector.Play("power_" + flag, transform, Grant);

        void Grant()
        {
            PlayerAbilities.Current.Grant(ability, element);
            GameFlow.ApplyWeapon();
            VfxPool.Play(SpriteBankSO.Fx(element == ElementType.Kim ? "kim_ult" : "react_condense"), transform.position + Vector3.up * 2f);
            AudioDirector.Play("ability_get");
            ScreenShake.Kick(0.3f);
            WorldState.Set(flag);
            string[] t = Story.Text(textId).Split('|');
            ChapterUI.Banner(t[0], t.Length > 1 ? Story.Keys(t[1]) : "", icon);
            GameFlow.SaveHere();
        }
    }
}
