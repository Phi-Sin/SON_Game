using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Tấm lưới của một dòng thác, chia nhỏ theo chiều dọc để lượn theo đất; shader SON/Water lo phần chảy.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class FallSheet : MonoBehaviour
    {
        [SerializeField] float width = 2f, height = 10f;
        Mesh _mesh;

        public void Configure(float w, float h) { width = w; height = h; OnDisable(); OnEnable(); }

        void OnEnable()
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(height / 2f));
            float full = width + 1.2f; // chừa chỗ cho mép nước loe ra
            var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var k = new Vector2[v.Length]; var t = new int[n * 6];
            for (int i = 0; i <= n; i++)
                for (int e = 0; e < 2; e++)
                {
                    int a = i * 2 + e; float y = i / (float)n;
                    v[a] = new Vector3((e - 0.5f) * full, height * (1f - y), 0f); uv[a] = new Vector2(e, y); k[a] = new Vector2(full, height);
                }
            for (int i = 0; i < n; i++) { int a = i * 2, b = i * 6; t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a + 1; t[b + 4] = a + 3; t[b + 5] = a + 2; }
            _mesh = new Mesh { name = "Fall", hideFlags = HideFlags.HideAndDontSave, vertices = v, uv = uv, uv2 = k, triangles = t };
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void OnDisable()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
            _mesh = null;
        }
    }
}
