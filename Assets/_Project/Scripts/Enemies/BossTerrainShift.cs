using UnityEngine;

namespace SON.Enemies
{
    /// <summary>
    /// P2-14 địa hình phòng Boss đổi ở phase 2 (spec §5.5): bục đá từ trên trần hạ xuống chỗ đứng.
    /// Ẩn (lệch <see cref="hiddenOffset"/>) cho tới khi <see cref="Deploy"/>; SON hồi sinh thì về lại chỗ ẩn.
    /// </summary>
    public class BossTerrainShift : MonoBehaviour
    {
        [SerializeField] Vector3 hiddenOffset = new Vector3(0f, 14f, 0f);
        [SerializeField, Min(0.05f)] float moveTime = 1.2f;

        Vector3 _home;
        float _t = -1f;

        public bool Deployed { get; private set; }

        void Awake()
        {
            _home = transform.position;
            Hide();
        }

        public void Configure(Vector3 offset, float time)
        {
            hiddenOffset = offset;
            moveTime = time;
        }

        public void Deploy()
        {
            if (Deployed) return;
            Deployed = true;
            _t = 0f;
        }

        public void Hide()
        {
            Deployed = false;
            _t = -1f;
            transform.position = _home + hiddenOffset;
        }

        void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / moveTime);
            float e = 1f - (1f - k) * (1f - k) * (1f - k);
            transform.position = Vector3.LerpUnclamped(_home + hiddenOffset, _home, e);
            if (k >= 1f) _t = -1f;
        }
    }
}
