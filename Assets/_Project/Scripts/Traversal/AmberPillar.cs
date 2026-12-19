using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Cột Hổ Phách (P3-03): trồi từ đất dưới chân SON thành bục đứng được (va chạm lớp địa hình), đứng
    /// <see cref="TraversalAbilitySO.pillarLifetime"/> giây rồi lún xuống. Chỉ có một cột: dựng cột mới thì cột cũ biến mất.
    /// Đổi kích thước BoxCollider (không di chuyển transform) nên thân SON thấy ngay trong cùng bước vật lý.
    /// Chạy trước bộ điều khiển SON để SON va chạm với chiều cao mới.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class AmberPillar : MonoBehaviour
    {
        enum State { Idle, Rising, Standing, Sinking }

        TraversalAbilitySO _s;
        BoxCollider _collider;
        Transform _visual;
        State _state;
        float _timer;
        float _target;

        public float Height { get; private set; }
        public bool Active => _state != State.Idle;
        public Vector2 Base => transform.position;
        public float Width => _s != null ? _s.pillarWidth : 2f;

        /// <summary>Tạo cột (một lần, lúc khởi tạo SON).</summary>
        public static AmberPillar Create(TraversalAbilitySO settings, int layer)
        {
            var go = new GameObject("AmberPillar") { layer = layer };
            var p = go.AddComponent<AmberPillar>();
            p._s = settings;
            p._collider = go.AddComponent<BoxCollider>();
            p._collider.enabled = false;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());
            cube.name = "Pillar_Placeholder";
            cube.layer = layer;
            cube.transform.SetParent(go.transform, false);
            if (settings.pillarMaterial != null) cube.GetComponent<Renderer>().sharedMaterial = settings.pillarMaterial;
            p._visual = cube.transform;
            p.SetHeight(0f);
            cube.SetActive(false);
            return p;
        }

        /// <summary>SON đang đứng trên đỉnh cột.</summary>
        public bool IsOnTop(Vector2 feet) =>
            Active && Mathf.Abs(feet.x - Base.x) < Width * 0.5f + 0.9f && Mathf.Abs(feet.y - (Base.y + Height)) < 0.3f;

        public void Raise(Vector2 groundFeet, float height)
        {
            transform.position = new Vector3(groundFeet.x, groundFeet.y, 0f);
            _target = height;
            _timer = 0f;
            _state = State.Rising;
            _collider.enabled = true;
            _visual.gameObject.SetActive(true);
            SetHeight(0f);
        }

        /// <summary>Lún ngay (F5, dịch chuyển).</summary>
        public void Clear()
        {
            _state = State.Idle;
            SetHeight(0f);
            _collider.enabled = false;
            _visual.gameObject.SetActive(false);
        }

        void FixedUpdate()
        {
            if (_state == State.Idle) return;
            _timer += Time.fixedDeltaTime;
            switch (_state)
            {
                case State.Rising:
                    // tuyến tính: SON bật lên nhanh hơn nên không bao giờ bị cột "nuốt"
                    SetHeight(_target * Mathf.Clamp01(_timer / _s.pillarRiseTime));
                    if (_timer >= _s.pillarRiseTime) { _state = State.Standing; _timer = 0f; }
                    break;
                case State.Standing:
                    if (_timer >= _s.pillarLifetime) { _state = State.Sinking; _timer = 0f; }
                    break;
                case State.Sinking:
                    SetHeight(_target * (1f - Mathf.Clamp01(_timer / _s.pillarSinkTime)));
                    if (_timer >= _s.pillarSinkTime) Clear();
                    break;
            }
        }

        void SetHeight(float h)
        {
            Height = h;
            float w = Width;
            float hh = Mathf.Max(h, 0.01f);
            _collider.center = new Vector3(0f, hh * 0.5f, 0f);
            _collider.size = new Vector3(w, hh, 4f);
            _visual.localPosition = new Vector3(0f, hh * 0.5f, 0f);
            _visual.localScale = new Vector3(w, hh, 3f);
        }
    }
}
