using UnityEngine;

namespace SON.VFX
{
    /// <summary>Một con số đang bay (thuộc <see cref="DamageNumbers"/>).</summary>
    public class DamageNumberView : MonoBehaviour
    {
        readonly SpriteRenderer[] _glyphs = new SpriteRenderer[DamageNumbers.MaxGlyphs];
        readonly int[] _digits = new int[DamageNumbers.MaxGlyphs];
        Vector3 _origin;
        Vector2 _velocity;
        Color _color;
        float _t;
        float _scale;

        internal void Build(Material material)
        {
            for (int i = 0; i < DamageNumbers.MaxGlyphs; i++)
            {
                var g = new GameObject("g");
                g.transform.SetParent(transform, false);
                var r = g.AddComponent<SpriteRenderer>();
                if (material != null) r.sharedMaterial = material;
                r.sortingOrder = 100;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _glyphs[i] = r;
            }
        }

        internal void Show(PixelDigitsSO font, Vector3 position, int value, Color color, bool critical, char prefix)
        {
            // tách chữ số từ hàng đơn vị
            int count = 0;
            do { _digits[count++] = value % 10; value /= 10; } while (value > 0 && count < DamageNumbers.MaxGlyphs - 2);

            int slot = 0;
            float x = 0f;
            if (prefix == '+') x = Place(slot++, font.Plus, x, font.gap);
            else if (prefix == '-') x = Place(slot++, font.Minus, x, font.gap);
            for (int i = count - 1; i >= 0; i--) x = Place(slot++, font.Digit(_digits[i]), x, font.gap);
            if (critical) x = Place(slot++, font.Bang, x, font.gap);
            for (int i = slot; i < DamageNumbers.MaxGlyphs; i++) _glyphs[i].enabled = false;

            // canh giữa theo chiều ngang
            float half = (x - font.gap) * 0.5f / DamageNumbers.PixelsPerUnit;
            for (int i = 0; i < slot; i++)
            {
                Vector3 p = _glyphs[i].transform.localPosition;
                p.x -= half;
                _glyphs[i].transform.localPosition = p;
            }

            _scale = critical ? 3f : 2f;
            _origin = position;
            _origin.z = VfxPool.FrontZ - 0.2f;
            _velocity = new Vector2(Random.Range(-1.2f, 1.2f), critical ? 7.5f : 6f);
            _color = color;
            _t = 0f;
            transform.position = _origin;
            transform.localScale = Vector3.one * _scale;
            gameObject.SetActive(true);
            Tint(1f);
        }

        float Place(int slot, Sprite s, float x, int gap)
        {
            SpriteRenderer r = _glyphs[slot];
            r.sprite = s;
            r.enabled = true;
            r.transform.localPosition = new Vector3(x / DamageNumbers.PixelsPerUnit, 0f, 0f);
            return x + s.rect.width + gap;
        }

        void Tint(float alpha)
        {
            Color c = _color;
            c.a = alpha;
            for (int i = 0; i < DamageNumbers.MaxGlyphs; i++)
                if (_glyphs[i].enabled) _glyphs[i].color = c;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_t >= DamageNumbers.Life)
            {
                gameObject.SetActive(false);
                DamageNumbers.Return(this);
                return;
            }
            // bật lên rồi rơi chậm (trọng lực nhẹ), nảy phóng to 2 khung đầu
            _velocity.y -= 14f * dt;
            _origin.x += _velocity.x * dt;
            _origin.y += Mathf.Max(_velocity.y, 0.6f) * dt;
            transform.position = _origin;
            float pop = _t < 0.06f ? 1.35f : 1f;
            transform.localScale = Vector3.one * (_scale * pop);
            Tint(_t < DamageNumbers.Life * 0.65f ? 1f : 1f - (_t - DamageNumbers.Life * 0.65f) / (DamageNumbers.Life * 0.35f));
        }
    }
}
