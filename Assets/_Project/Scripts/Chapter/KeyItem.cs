using SON.Combat;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Vật phẩm quan trọng nhặt một lần: Hạt Sương Lõi (thêm bình), Búa Của Kiem, Lõi Kim.</summary>
    public class KeyItem : MonoBehaviour
    {
        [SerializeField] string flag;
        [SerializeField] string textId;
        [SerializeField] string need;
        [SerializeField] string icon;
        [SerializeField] int flask;
        [SerializeField] GameObject view;
        [SerializeField] Vector2 size = new Vector2(3f, 5f);

        public void Configure(string f, string text, string n, string iconClip, int flaskBonus, GameObject v)
        { flag = f; textId = text; need = n; icon = iconClip; flask = flaskBonus; view = v; }

        bool Ready => !WorldState.Has(flag) && (string.IsNullOrEmpty(need) || WorldState.Has(need));

        void Update()
        {
            bool on = Ready;
            if (view.activeSelf != on) view.SetActive(on);
            if (!on) return;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.IsDead || Player.PlayerControl.Blocked) return;
            var area = new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);
            if (!area.Overlaps(p.Hurtbox)) return;
            WorldState.Set(flag);
            if (flask > 0) { WorldState.Data.flaskMax += flask; FlaskBelt.Refill(); }
            VfxPool.Play(SpriteBankSO.Fx("solar_burst"), transform.position + Vector3.up * 1.5f);
            AudioDirector.Play("item_key");
            view.SetActive(false);
            string[] t = Story.Text(textId).Split('|');
            ChapterUI.Banner(t[0], t.Length > 1 ? Story.Keys(t[1]) : "", icon);
            GameFlow.SaveHere();
        }
    }
}
