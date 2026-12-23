using System.Collections.Generic;
using SON.Core;
using SON.Progression;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Thùng, tượng nhỏ... đánh vỡ được; có thể rơi quặng (một lần duy nhất, nhớ bằng cờ).</summary>
    public class Breakable : MonoBehaviour, IStrikeReceiver
    {
        [SerializeField] Vector2 size = new Vector2(2.4f, 2.4f);
        [SerializeField, Min(1)] int hits = 1;
        [SerializeField] int ore;
        [SerializeField] string flag;
        int _left;

        public Rect StrikeBounds => new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);

        public void Configure(Vector2 s, int h, int oreCount, string f) { size = s; hits = h; ore = oreCount; flag = f; }

        void OnEnable() { _left = hits; StrikeReceivers.Add(this); }
        void OnDisable() => StrikeReceivers.Remove(this);

        public void Struck(ElementType e, Rect area)
        {
            Vector2 c = StrikeBounds.center;
            if (--_left > 0)
            {
                VfxPool.Play(SpriteBankSO.Fx("hit_kim"), c);
                AudioDirector.Play("crate_hit");
                return;
            }
            VfxPool.Play(SpriteBankSO.Fx("shatter_tho"), c);
            AudioDirector.Play("crate_break");
            HitstopService.Light();
            if (ore > 0 && !WorldState.Has(flag))
            {
                WorldState.Set(flag);
                ResourcePickup.Spawn(ChapterContentSO.Current.ore, c, ore, Player.WorldLayers.WorldMask);
            }
            gameObject.SetActive(false);
        }
    }
}
