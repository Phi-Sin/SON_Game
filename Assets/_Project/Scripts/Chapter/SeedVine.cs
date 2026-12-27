using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Ụ đất trống: gieo hạt vào thì dây leo mọc lên, xòe từng chiếc lá thành bậc leo. Gieo rồi thì còn mãi.</summary>
    public class SeedVine : Interactable
    {
        const float Rate = 0.16f;
        [SerializeField] string flag, need;
        [SerializeField] GameObject[] leaves = new GameObject[0];
        [SerializeField] SpriteRenderer stem;
        [SerializeField] float height = 12f;
        float _t = -1f;

        public void Configure(string f, string n, GameObject[] l, SpriteRenderer s, float h) { flag = f; need = n; leaves = l; stem = s; height = h; }
        public string Flag => flag;
        public override string Prompt => "Gieo hạt";
        public override bool Available => _t < 0f && !WorldState.Has(flag);

        void Start()
        {
            bool grown = WorldState.Has(flag);
            foreach (GameObject g in leaves) g.SetActive(grown);
            Stem(grown ? 1f : 0f);
            if (grown) _t = 999f;
        }

        void Stem(float k) { stem.enabled = k > 0f; stem.size = new Vector2(stem.size.x, Mathf.Max(0.1f, height * k)); }

        public override void Interact()
        {
            if (!string.IsNullOrEmpty(need) && !WorldState.Has(need)) { ChapterUI.Toast(Story.Text("exit." + need)); return; }
            WorldState.Set(flag);
            _t = 0f;
            AudioDirector.Play("seed_grow");
            VfxPool.Play(SpriteBankSO.Fx("shrine_bloom"), transform.position);
        }

        void Update()
        {
            if (_t < 0f || _t > leaves.Length * Rate + 1f) return;
            _t += Time.deltaTime;
            Stem(Mathf.Clamp01(_t / (leaves.Length * Rate)));
            for (int i = 0; i < leaves.Length; i++)
            {
                float k = Mathf.Clamp01((_t - i * Rate) / 0.35f);
                if (k <= 0f) continue;
                if (!leaves[i].activeSelf) { leaves[i].SetActive(true); AudioDirector.Play("prop_leaves", 0.5f); }
                float s = Mathf.SmoothStep(0.05f, 1f, k);
                leaves[i].transform.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
