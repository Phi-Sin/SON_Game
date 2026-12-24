using SON.Core;
using SON.Progression;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Cây cỏ, đá, quặng, kim loại mọc sẵn trên bản đồ. Cây thì bấm F để hái, đá và kim loại phải đánh vỡ.
    /// Số lượng cố định mỗi khu; lấy rồi thì hết cho tới khi thoát ra menu và vào lại game (<see cref="WorldState.Taken"/>).
    /// </summary>
    public class GatherNode : Interactable, IStrikeReceiver
    {
        [SerializeField] ResourceSO resource;
        [SerializeField, Min(1)] int amount = 1;
        [Tooltip("Số đòn để vỡ. 0 = bấm F để hái.")]
        [SerializeField, Min(0)] int hits;
        [SerializeField] string key;
        [SerializeField] Transform view;
        [SerializeField] Vector2 size = new Vector2(2.4f, 2.4f);
        int _left;
        float _shake;
        Vector3 _home;

        public ResourceSO Resource => resource;
        public int Amount => amount;
        public string Key => key;
        public void Configure(ResourceSO r, int n, int hitCount, string k, Transform v) { resource = r; amount = n; hits = hitCount; key = k; view = v; }

        public override string Prompt => "Hái " + resource.displayName;
        public override bool Available => hits == 0;
        public Rect StrikeBounds => new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);

        protected override void OnEnable()
        {
            base.OnEnable();
            _left = hits;
            if (view != null) _home = view.localPosition;
            if (hits > 0) StrikeReceivers.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StrikeReceivers.Remove(this);
        }

        void Start() { if (WorldState.Taken(key)) gameObject.SetActive(false); }

        void Update()
        {
            if (_shake <= 0f || view == null) return;
            _shake = Mathf.Max(0f, _shake - Time.deltaTime);
            view.localPosition = _home + new Vector3(Mathf.Sin(_shake * 90f) * _shake * 0.5f, 0f, 0f);
        }

        public override void Interact()
        {
            VfxPool.Play(SpriteBankSO.Fx("collect"), transform.position + Vector3.up);
            AudioDirector.Play("pickup_ore");
            Take();
        }

        public void Struck(ElementType e, Rect area)
        {
            if (hits == 0) return;
            Vector2 c = StrikeBounds.center;
            if (--_left > 0)
            {
                _shake = 0.25f;
                VfxPool.Play(SpriteBankSO.Fx("hit_kim"), c);
                AudioDirector.Play("crate_hit");
                return;
            }
            VfxPool.Play(SpriteBankSO.Fx("shatter_tho"), c);
            AudioDirector.Play("crate_break");
            HitstopService.Light();
            Take();
        }

        void Take()
        {
            WorldState.Take(key);
            ResourcePickup.Spawn(resource, StrikeBounds.center, amount, Player.WorldLayers.WorldMask);
            gameObject.SetActive(false);
        }
    }
}
