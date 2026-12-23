using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Hình Đài Hoa Nhụy: khép khi chưa chạm, nở khi chạm. Bấm F để dịch chuyển tới đài khác đã mở.</summary>
    [RequireComponent(typeof(BloomShrine))]
    public class ShrineView : Interactable
    {
        [SerializeField] SpriteActor actor;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] VfxClipSO closed, bloom, open;
        [SerializeField] string label;
        BloomShrine _shrine;
        bool _open;

        public string Label => label;
        public void Configure(SpriteActor a, SpriteRenderer g, VfxClipSO c, VfxClipSO b, VfxClipSO o, string name) { actor = a; glow = g; closed = c; bloom = b; open = o; label = name; }
        string Flag => "shrine_" + (Area.Current != null ? Area.Current.areaName : "") + "|" + _shrine.Id;

        void Awake() => _shrine = GetComponent<BloomShrine>();
        void Start()
        {
            _open = WorldState.Has(Flag);
            actor.Play(_open ? open : closed);
            glow.enabled = _open;
        }

        public override string Prompt => "Dịch chuyển";
        public override bool Available => _open && GameFlow.ShrineCount > 1;
        public override void Interact() => GameFlow.OpenShrineTravel(Flag);

        void Update()
        {
            if (!_open && BloomShrine.Current == _shrine)
            {
                _open = true;
                WorldState.Set(Flag);
                actor.Play(bloom, true);
                glow.enabled = true;
            }
            else if (_open && actor.Clip == bloom && actor.Done) actor.Play(open);
        }
    }
}
