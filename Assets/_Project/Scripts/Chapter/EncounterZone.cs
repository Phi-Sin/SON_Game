using System;
using SON.Combat;
using SON.Enemies;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Phòng khóa: SON vào giữa thì hai cửa sập xuống, quái ra theo đợt; dọn sạch thì cửa mở và bật cờ xong.
    /// Quái tạo sẵn lúc nạp khu nên không cấp phát giữa trận.
    /// </summary>
    public class EncounterZone : MonoBehaviour
    {
        [Serializable] public struct Spawn { public string kind; public Vector2 position; }
        [Serializable] public struct Wave { public Spawn[] spawns; }

        [SerializeField] Rect area;
        [SerializeField] Wave[] waves = Array.Empty<Wave>();
        [SerializeField] string doneFlag;
        [SerializeField] Transform[] gates;
        [SerializeField] string title;
        [SerializeField] string need;      // chỉ có mặt khi đủ các cờ này
        [SerializeField] bool byHand;      // không tự bắt đầu, chờ gọi Begin (trận giữ thung lũng)

        EnemyController[][] _units;
        int _wave = -1;
        float _delay;
        bool _active;
        float[] _gateY;
        const float GateLift = 14f;

        public Rect Bounds => area;
        public string Need => need;
        /// <summary>Đợt đang đánh (0..), -1 khi chưa bắt đầu.</summary>
        public int Turn => _wave;
        public int Count => _active && _wave >= 0 ? _units[_wave].Length : 0;
        /// <summary>Con thứ i của đợt này nếu còn sống.</summary>
        public CombatTarget Living(int i) { EnemyController e = _units[_wave][i]; return e != null && e.isActiveAndEnabled && e.Target.IsAlive ? e.Target : null; }
        public void Gate(string needFlags, bool manual) { need = needFlags; byHand = manual; }
        public void Configure(Rect r, Wave[] w, string flag, Transform[] g, string t) { area = r; waves = w; doneFlag = flag; gates = g; title = t; }

        void Awake()
        {
            _gateY = new float[gates.Length];
            for (int i = 0; i < gates.Length; i++) { _gateY[i] = gates[i].position.y; SetGate(i, 1f); }
            if (WorldState.Has(doneFlag)) { enabled = false; return; }
            if (byHand) return; // quái của trận giữ thung lũng chỉ tạo khi đánh chuông
            if (!Story.Match(need, null)) { enabled = false; return; }
            Prepare();
        }

        void Prepare()
        {
            _units = new EnemyController[waves.Length][];
            for (int w = 0; w < waves.Length; w++)
            {
                _units[w] = new EnemyController[waves[w].spawns.Length];
                for (int i = 0; i < _units[w].Length; i++)
                {
                    Spawn s = waves[w].spawns[i];
                    GameObject prefab = ChapterContentSO.Current.EnemyPrefab(s.kind);
                    if (prefab == null) { Debug.LogError($"[SON] Thiếu quái '{s.kind}'"); continue; }
                    GameObject go = Instantiate(prefab, new Vector3(s.position.x, s.position.y, 0f), Quaternion.identity, transform);
                    go.SetActive(false);
                    _units[w][i] = go.GetComponent<EnemyController>();
                    _units[w][i].AlwaysHunts = true;
                }
            }
        }

        /// <summary>Bắt đầu ngay, không cần SON bước vào giữa phòng.</summary>
        public bool Begin()
        {
            if (_active || WorldState.Has(doneFlag)) return false;
            if (_units == null) Prepare();
            _wave = -1;
            _active = true;
            _delay = 1.6f;
            ChapterUI.Toast(title);
            return true;
        }

        void SetGate(int i, float lifted)
        {
            Vector3 p = gates[i].position;
            p.y = _gateY[i] + GateLift * lifted;
            gates[i].position = p;
            gates[i].gameObject.SetActive(lifted < 0.99f);
        }

        float _gate = 1f;

        void Update()
        {
            float target = _active ? 0f : 1f;
            if (_gate != target)
            {
                _gate = Mathf.MoveTowards(_gate, target, Time.deltaTime * (_active ? 5f : 1.6f));
                for (int i = 0; i < gates.Length; i++) SetGate(i, _gate);
                if (_gate == 0f) { ScreenShake.Kick(0.4f); AudioDirector.Play("arena_gate"); }
            }
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.IsDead) return;
            if (!_active)
            {
                if (!byHand && _wave < 0 && !WorldState.Has(doneFlag) && !Player.PlayerControl.Blocked &&
                    p.Center.x > area.xMin + 4.5f && p.Center.x < area.xMax - 4.5f && p.Center.y > area.yMin && p.Center.y < area.yMax)
                {
                    _active = true;
                    _delay = 0.9f;
                    AudioDirector.Play("encounter_start");
                    ChapterUI.Toast(title);
                }
                return;
            }
            AudioDirector.Threat();
            if (_delay > 0f)
            {
                if ((_delay -= Time.deltaTime) <= 0f) Next();
                return;
            }
            EnemyController[] u = _units[_wave];
            for (int i = 0; i < u.Length; i++) if (u[i] != null && u[i].Target.IsAlive) return;
            if (_wave + 1 < _units.Length) { _delay = 0.8f; return; }
            _active = false;
            AudioDirector.Play("encounter_clear");
            WorldState.Set(doneFlag);
            GameFlow.SaveHere();
        }

        void Next()
        {
            _wave++;
            EnemyController[] u = _units[_wave];
            for (int i = 0; i < u.Length; i++)
            {
                if (u[i] == null) continue;
                u[i].gameObject.SetActive(true);
                VfxPool.Play(SpriteBankSO.Fx("enemy_poof"), u[i].Target.Center);
            }
        }

        void OnDrawGizmos() { Gizmos.color = Color.magenta; Gizmos.DrawWireCube(area.center, area.size); }
    }
}
