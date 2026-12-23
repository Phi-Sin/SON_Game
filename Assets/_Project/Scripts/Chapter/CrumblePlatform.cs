using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Bệ gỉ: đứng lên thì rung rồi sập, vài giây sau hiện lại.</summary>
    public class CrumblePlatform : MonoBehaviour
    {
        const float Hold = 0.6f, Gone = 2.4f;
        [SerializeField] SpriteRenderer view;
        Collider _col;
        OriMovementController _rider;
        float _t = -1f;
        Vector3 _base;

        public void Configure(SpriteRenderer r) => view = r;
        void Awake() { _col = GetComponentInChildren<Collider>(); _base = view.transform.localPosition; }
        void OnEnable() => UnstableGround.Add(GetComponentInChildren<Collider>());
        void OnDisable() => UnstableGround.Remove(_col);

        void Update()
        {
            if (_t < 0f)
            {
                if (_rider == null) _rider = FindAnyObjectByType<OriMovementController>();
                if (_rider != null && _rider.Body != null && _rider.Motor.Grounded && _rider.Body.Ground == _col)
                {
                    _t = 0f;
                    AudioDirector.PlayAt("platform_crumble", transform.position);
                }
                return;
            }
            _t += Time.deltaTime;
            if (_t < Hold) view.transform.localPosition = _base + new Vector3(Mathf.Sin(_t * 90f) * 0.07f, 0f, 0f);
            else if (_col.enabled && _t < Hold + Gone)
            {
                _col.enabled = false;
                view.enabled = false;
                view.transform.localPosition = _base;
                VfxPool.Play(SpriteBankSO.Fx("shatter_kim"), transform.position);
            }
            else if (_t >= Hold + Gone)
            {
                _col.enabled = true;
                view.enabled = true;
                _t = -1f;
            }
        }
    }
}
