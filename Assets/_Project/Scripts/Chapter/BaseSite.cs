using SON.Combat;
using SON.Core;
using SON.Progression;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Một trong năm ô công trình cố định ở Vùng Đất Hoang (spec §6.3). Vùng của nó hồi sinh thì nền móng hiện ra, góp đủ nguyên liệu
    /// thì công trình mọc lên và cho SON một điều có ích vĩnh viễn (<see cref="Loadout.Perk"/>).
    /// </summary>
    public class BaseSite : Interactable
    {
        [SerializeField] ElementType element;
        [SerializeField] GameObject foundation, whole;
        [Tooltip("Công trình mọc lên trong bao lâu (giây).")]
        [SerializeField] float riseTime = 2.4f;
        [Tooltip("Dựng xong thì ngắm bao lâu rồi mới hiện bảng (giây).")]
        [SerializeField] float admire = 1.2f;
        float _rise, _puff, _admire, _check;
        bool _built, _shown;

        public ElementType Element => element;
        public bool Built => _built;
        public ValleySite Data => CraftingSO.Current.Site(element);
        bool Ready => WorldState.Has(Realms.Of(element).RestoredFlag);

        public void Configure(ElementType el, GameObject half, GameObject done) { element = el; foundation = half; whole = done; }

        void Start() { _built = WorldState.Has(CraftingSO.SiteFlag(element)); Show(); }

        void Show()
        {
            _shown = Ready;
            foundation.SetActive(_shown && !_built);
            whole.SetActive(_built);
        }

        public override bool Available => _shown && _rise <= 0f && _admire <= 0f;
        public override string Prompt => !_built ? "Dựng " + Data.title : element switch
        {
            ElementType.Kim => "Rèn ở " + Data.title,
            ElementType.Moc => "Nạp Bình Nhựa Hoa",
            ElementType.Tho => "Khảm ở " + Data.title,
            ElementType.Thuy => "Xem hải đồ",
            _ => "Sưởi ở " + Data.title,
        };

        public override void Interact()
        {
            if (!_built) { Ask(); return; }
            switch (element)
            {
                case ElementType.Kim: ChapterUI.OpenCraft(ChapterUI.CraftMode.Forge); break;
                case ElementType.Tho: ChapterUI.OpenCraft(ChapterUI.CraftMode.Shrine); break;
                case ElementType.Thuy: ChapterUI.OpenMap(); break;
                case ElementType.Moc:
                    FlaskBelt.Refill();
                    AudioDirector.Play("flask_heal");
                    ChapterUI.Toast("Bình Nhựa Hoa đã đầy");
                    break;
                default:
                    PlayerHealth.Current.Vitals.RestoreAll();
                    AudioDirector.Play("shrine_bloom");
                    ChapterUI.Toast("Ấm tới tận đầu cánh hoa. Máu và Linh Lực đã đầy");
                    break;
            }
        }

        void Ask()
        {
            ValleySite s = Data;
            var b = new System.Text.StringBuilder(s.description).Append("\n<color=#ffd36a>").Append(s.PerkText).Append("</color>\n");
            foreach (ItemCost c in s.recipe.costs)
                b.Append("\n").Append(c.item.displayName).Append("   <color=").Append(Loadout.Have(c.item) >= c.count ? "#8fe07f>" : "#ff9a86>").Append(Loadout.Have(c.item)).Append('/').Append(c.count).Append("</color>");
            bool can = Loadout.CanPay(s.recipe);
            ChapterUI.Choose(s.title, b.ToString(), can ? new[] { "Dựng lên", "Để sau" } : new[] { "Để sau" }, i => { if (can && i == 0) Build(); });
        }

        /// <summary>Trừ nguyên liệu rồi cho công trình mọc lên.</summary>
        public bool Build()
        {
            if (_built || !Ready || !Loadout.Pay(Data.recipe)) return false;
            _built = true;
            WorldState.Set(CraftingSO.SiteFlag(element));
            Loadout.Apply();
            Show();
            _rise = riseTime;
            Grow(0f);
            AudioDirector.Play("forge_upgrade");
            return true;
        }

        void Grow(float k) => whole.transform.localScale = new Vector3(1f, Mathf.Max(0.001f, k), 1f);

        void Update()
        {
            if (!_shown && (_check -= Time.deltaTime) <= 0f) { _check = 0.5f; if (Ready) Show(); }
            if (_rise > 0f)
            {
                _rise -= Time.deltaTime;
                float k = Mathf.Clamp01(1f - _rise / riseTime);
                Grow(1f - Mathf.Pow(1f - k, 3f) * Mathf.Cos(k * 9f)); // mọc nhanh, nảy nhẹ rồi đứng yên
                if ((_puff -= Time.deltaTime) <= 0f && k < 0.8f)
                {
                    _puff = 0.16f;
                    VfxPool.Play(SpriteBankSO.Fx("react_tempered"), transform.position + new Vector3(Random.Range(-7f, 7f), Random.Range(0.4f, 1.6f), 0f));
                    ScreenShake.Kick(0.16f);
                }
                if (_rise > 0f) return;
                Grow(1f);
                AudioDirector.Play("shrine_bloom");
                ScreenShake.Kick(0.35f);
                _admire = admire;
            }
            if (_admire > 0f && !Player.PlayerControl.Blocked && (_admire -= Time.deltaTime) <= 0f)
            {
                ChapterUI.Banner(Data.title, Data.PerkText, "shrine_open");
                GameFlow.SaveHere();
            }
        }
    }
}
