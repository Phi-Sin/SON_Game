using System;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Đài Hoa Lõi lớn dần theo số vùng đã hồi sinh (spec §6.3): thân cao hơn, và mỗi vùng thêm một đốm sáng màu của nó bay quanh.</summary>
    public class HeartBloom : MonoBehaviour
    {
        [Serializable] public struct Petal { public ElementType element; public SpriteRenderer glow; }

        [SerializeField] Transform[] buds = Array.Empty<Transform>();
        [SerializeField] Petal[] petals = Array.Empty<Petal>();
        [Tooltip("Mỗi vùng hồi sinh làm đài lớn thêm chừng này.")]
        [SerializeField, Min(0f)] float growth = 0.11f;
        [SerializeField, Min(0.1f)] float growTime = 2.5f;
        [SerializeField] Vector2 orbit = new Vector2(8f, 2.6f);
        [SerializeField] float height = 9f, turn = 0.42f;
        float _size = -1f, _check;
        int _count;

        /// <summary>Cấp của đài: 1 lúc đầu, thêm một mỗi vùng ngũ hành hồi sinh.</summary>
        public int Level => 1 + _count;
        public void Configure(Transform[] b, Petal[] p) { buds = b; petals = p; }

        void Update()
        {
            if ((_check -= Time.deltaTime) <= 0f)
            {
                _check = 0.5f;
                _count = Realms.Petals;
                foreach (Petal p in petals) p.glow.enabled = WorldState.Has(Realms.Of(p.element).RestoredFlag);
            }
            float want = 1f + growth * _count;
            _size = _size < 0f ? want : Mathf.MoveTowards(_size, want, growth / growTime * Time.deltaTime);
            for (int i = 0; i < buds.Length; i++) buds[i].localScale = new Vector3(_size, _size, 1f);
            for (int i = 0; i < petals.Length; i++)
            {
                float a = Time.time * turn + i * Mathf.PI * 2f / petals.Length;
                petals[i].glow.transform.localPosition = new Vector3(Mathf.Cos(a) * orbit.x, height * _size + Mathf.Sin(a) * orbit.y, 0f);
            }
        }
    }
}
