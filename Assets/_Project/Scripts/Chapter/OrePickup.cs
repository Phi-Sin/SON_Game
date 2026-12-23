using SON.Combat;
using SON.Progression;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Cụm quặng đặt sẵn trên bản đồ: chạm là nhặt, mỗi cụm chỉ một lần trong lần chơi.</summary>
    public class OrePickup : MonoBehaviour
    {
        [SerializeField] int amount = 1;
        [SerializeField] string flag;
        public void Configure(int n, string f) { amount = n; flag = f; }

        void Start() { if (WorldState.Has(flag)) gameObject.SetActive(false); }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.IsDead) return;
            Vector2 c = (Vector2)transform.position + Vector2.up;
            if ((p.Center - c).sqrMagnitude > 2.6f * 2.6f) return;
            WorldState.Set(flag);
            PlayerInventory.Current?.Add(ChapterContentSO.Current.ore, amount);
            VfxPool.Play(SpriteBankSO.Fx("collect"), c);
            AudioDirector.Play("pickup_ore");
            gameObject.SetActive(false);
        }
    }
}
