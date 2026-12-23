using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Bệ bánh răng chạy qua lại, chở SON theo. Là bệ mỏng một chiều.</summary>
    [DefaultExecutionOrder(-60)] // trước bước vật lý của SON
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] Vector2 travel;
        [SerializeField, Min(0.3f)] float time = 3f;
        Vector2 _from, _pos;
        Collider _col;
        OriMovementController _rider;

        public void Configure(Vector2 d, float seconds) { travel = d; time = Mathf.Max(0.3f, seconds); }

        void Awake() { _from = _pos = transform.position; _col = GetComponentInChildren<Collider>(); }
        void OnEnable() => UnstableGround.Add(GetComponentInChildren<Collider>());
        void OnDisable() => UnstableGround.Remove(_col);

        /// <summary>Nghỉ một nhịp ở hai đầu để kịp bước lên.</summary>
        public static float Ease(float t, float time)
        {
            float cycle = 2f * (time + 0.9f), k = Mathf.Repeat(t, cycle);
            if (k < 0.9f) return 0f;
            if (k < 0.9f + time) return Mathf.SmoothStep(0f, 1f, (k - 0.9f) / time);
            if (k < 1.8f + time) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 1.8f - time) / time);
        }

        void FixedUpdate()
        {
            Vector2 next = _from + travel * Ease(Time.fixedTime, time);
            Vector2 d = next - _pos;
            _pos = next;
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            if (_rider == null) _rider = FindAnyObjectByType<OriMovementController>();
            if (_rider != null && _rider.Body != null && _rider.Motor.Grounded && _rider.Body.Ground == _col) _rider.Carry(d);
            else Physics.SyncTransforms();
        }
    }
}
