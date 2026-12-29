using SON.Progression;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Ngôi đền phép quanh Đài Hoa Nhụy. Đổ nát: chạm vào thì hoa bén lửa, lưu game và hồi đầy. Góp đá dựng lại xong mới
    /// dịch chuyển, chế tạo, đổi trang bị và khảm nguyên tố được.
    /// </summary>
    [RequireComponent(typeof(BloomShrine))]
    public class ShrineView : Interactable
    {
        [SerializeField] SpriteActor actor;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] VfxClipSO ruin, lit, rise, open;
        [SerializeField] string label;
        BloomShrine _shrine;
        bool _touched, _rebuilt;
        [Tooltip("Dựng xong thì ngắm đền bao lâu rồi mới hiện bảng (giây).")]
        [SerializeField] float admire = 1.6f;
        float _shine, _admire;

        public string Label => label;
        public bool Rebuilt => _rebuilt;
        public void Configure(SpriteActor a, SpriteRenderer g, VfxClipSO ruined, VfxClipSO touched, VfxClipSO rising, VfxClipSO whole, string name)
        { actor = a; glow = g; ruin = ruined; lit = touched; rise = rising; open = whole; label = name; }

        string Key => (Area.Current != null ? Area.Current.areaName : "") + "|" + _shrine.Id;
        public string RebuiltFlag => "rebuilt_" + Key;
        public Recipe Cost => CraftingSO.Current != null && Area.Current != null ? CraftingSO.Current.Shrine(Area.Current.areaName) : default;

        void Awake() => _shrine = GetComponent<BloomShrine>();

        void Start()
        {
            _touched = WorldState.Has("shrine_" + Key);
            _rebuilt = WorldState.Has(RebuiltFlag);
            actor.Play(_rebuilt ? open : _touched ? lit : ruin);
            glow.enabled = _touched || _rebuilt;
            Glow();
        }

        public override string Prompt => _rebuilt ? "Đền phép" : "Dựng lại ngôi đền";
        public override bool Available => _touched && actor.Clip != rise;

        public override void Interact()
        {
            if (!_rebuilt) { AskRebuild(); return; }
            bool travel = GameFlow.ShrineCount > 1;
            string[] o = travel ? new[] { "Chế tạo và trang bị", "Dịch chuyển", "Rời đi" } : new[] { "Chế tạo và trang bị", "Rời đi" };
            ChapterUI.Choose("Đền phép", WorldState.Has(WorldState.Inlay) ? "Khảm nguyên tố: mở Chế tạo, chọn vũ khí rồi bấm {E}." : null, o, i =>
            {
                if (i == 0) ChapterUI.OpenCraft(ChapterUI.CraftMode.Shrine);
                else if (travel && i == 1) GameFlow.OpenShrineTravel(RebuiltFlag);
            });
        }

        void AskRebuild()
        {
            Recipe r = Cost;
            var b = new System.Text.StringBuilder("Đền đã sập. Dựng lại thì dịch chuyển, chế tạo và khảm nguyên tố được ở đây.\n");
            foreach (ItemCost c in r.costs)
                b.Append("\n").Append(c.item.displayName).Append("   <color=").Append(Loadout.Have(c.item) >= c.count ? "#8fe07f>" : "#ff9a86>").Append(Loadout.Have(c.item)).Append('/').Append(c.count).Append("</color>   <size=22>").Append(c.item.source).Append("</size>");
            bool can = Loadout.CanPay(r);
            ChapterUI.Choose("Ngôi đền đổ nát", b.ToString(), can ? new[] { "Dựng lại", "Để sau" } : new[] { "Để sau" }, i => { if (can && i == 0) Rebuild(); });
        }

        /// <summary>Trừ nguyên liệu và cho các khối đá bay về chỗ cũ.</summary>
        public bool Rebuild()
        {
            if (_rebuilt || !Loadout.Pay(Cost)) return false;
            _rebuilt = true;
            WorldState.Set(RebuiltFlag);
            actor.Play(rise, true);
            AudioDirector.Play("forge_upgrade");
            ScreenShake.Kick(0.25f);
            return true;
        }

        void Update()
        {
            if (!_touched && BloomShrine.Current == _shrine)
            {
                _touched = true;
                WorldState.Set("shrine_" + Key);
                if (!_rebuilt) actor.Play(lit);
                glow.enabled = true;
            }
            if (actor.Clip == rise && actor.Done)
            {
                actor.Play(open);
                VfxPool.Play(SpriteBankSO.Fx("react_tempered"), transform.position + Vector3.up * 3f);
                AudioDirector.Play("shrine_bloom");
                ScreenShake.Kick(0.35f);
                _admire = admire;
            }
            if (_admire > 0f && !Player.PlayerControl.Blocked && (_admire -= Time.deltaTime) <= 0f)
            {
                ChapterUI.Banner("Đền phép đã dựng lại", "Giờ có thể dịch chuyển giữa các đền, chế tạo, đổi trang bị và khảm nguyên tố ở đây.", "shrine_open");
                GameFlow.SaveHere();
            }
            Glow();
        }

        void Glow()
        {
            if (!glow.enabled) return;
            _shine = Mathf.MoveTowards(_shine, _rebuilt ? 1f : 0.35f, Time.deltaTime);
            Color c = glow.color;
            c.a = 0.6f * _shine * (0.92f + 0.08f * Mathf.Sin(Time.time * 2.2f));
            glow.color = c;
        }
    }
}
