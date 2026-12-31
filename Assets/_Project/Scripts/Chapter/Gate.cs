using SON.Combat;
using SON.Traversal;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Cổng khóa nguyên tố có hình riêng: cổng thép chảy ra (Hỏa), xích đứt (Kim). Nhớ đã mở bằng cờ.</summary>
    public class Gate : MonoBehaviour
    {
        [SerializeField] string flag;
        [SerializeField] SpriteActor view;
        [SerializeField] VfxClipSO melt;
        ElementGate _gate;
        SpriteRenderer[] _column; // khúc gốc và các khúc xếp lên tới trần
        float _t = -1f;

        public void Configure(string f, SpriteActor v, VfxClipSO m) { flag = f; view = v; melt = m; }

        void Awake()
        {
            _gate = GetComponentInChildren<ElementGate>(); // ổ khóa nằm ở con "Lock"
            _gate.Opened += OnOpened;
            _column = view.GetComponentsInChildren<SpriteRenderer>(true);
        }

        void Start()
        {
            if (!WorldState.Has(flag)) return;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            _gate.enabled = false;
            view.gameObject.SetActive(false);
        }

        void OnOpened(ElementGate g)
        {
            WorldState.Set(flag);
            AudioDirector.Play(melt != null ? "gate_melt" : "gate_chain");
            ScreenShake.Kick(0.35f);
            if (melt != null) view.Play(melt, true);
            _t = 0f;
        }

        void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime;
            float len = melt != null ? melt.Duration : 0.7f;
            Color c = Color.white;
            if (melt == null) { view.transform.localPosition += Vector3.up * (Time.deltaTime * 9f); c.a = 1f - _t / len; }
            else c.a = Mathf.Clamp01((len + 0.35f - _t) / 0.35f);
            for (int i = 0; i < _column.Length; i++) _column[i].color = c;
            if (_t < len + 0.4f) return;
            _t = -1f;
            view.gameObject.SetActive(false);
        }
    }
}
