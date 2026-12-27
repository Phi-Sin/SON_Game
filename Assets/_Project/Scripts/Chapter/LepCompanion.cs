using SON.Combat;
using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Lép, tàn lửa nhỏ đi cùng SON từ Lòng Than. Bay sau vai, tự hỏi thăm khi SON yếu, vừa ngã, đứng lâu hay vừa tới khu mới (mục tips trong chapter1.json),
    /// và trả lời theo nhiệm vụ đang làm khi bấm T. Lời Lép hiện ở góc màn hình, không cướp điều khiển.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class LepCompanion : MonoBehaviour
    {
        public const string Met = "lep_met";
        public static LepCompanion Current { get; private set; }

        SpriteActor _actor;
        SpriteRenderer _glow;
        VfxClipSO _idle, _talk, _glad;
        Vector2 _p, _v;
        float _areaTime, _still, _gap, _longTime, _sinceDeath = 99f, _happy;
        int _deaths, _ask;
        string _area = "";
        float[] _said;
        string _lastTip = "";

        /// <summary>Câu vừa nói (test dùng).</summary>
        public string LastTip => _lastTip;
        public bool Visible => _actor != null && _actor.gameObject.activeSelf;

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        void Start()
        {
            _idle = SpriteBankSO.Get("npc_lep_idle"); _talk = SpriteBankSO.Get("npc_lep_talk"); _glad = SpriteBankSO.Get("npc_lep_glad");
            var g = new GameObject("Lep");
            g.transform.SetParent(transform, false);
            var r = g.AddComponent<SpriteRenderer>();
            if (SpriteBankSO.Current != null) r.sharedMaterial = SpriteBankSO.Current.sprite;
            r.sortingOrder = SortOrder.Player + 1;
            _actor = g.AddComponent<SpriteActor>();
            if (_idle != null) _actor.Configure(_idle);
            var gl = new GameObject("Glow");
            gl.transform.SetParent(g.transform, false);
            _glow = gl.AddComponent<SpriteRenderer>();
            _glow.sprite = SpriteBankSO.Frame("fx_glow");
            if (SpriteBankSO.Current != null) _glow.sharedMaterial = SpriteBankSO.Current.additive;
            _glow.sortingOrder = SortOrder.Player;
            if (_glow.sprite != null) gl.transform.localScale = Vector3.one * (6.5f / Mathf.Max(0.01f, _glow.sprite.bounds.size.x));
            g.SetActive(false);
        }

        void LateUpdate()
        {
            PlayerHealth p = PlayerHealth.Current;
            bool on = p != null && WorldState.Has(Met) && GameFlow.State != GameFlow.Mode.Title && GameFlow.State != GameFlow.Mode.Sandbox && GameFlow.State != GameFlow.Mode.Boot;
            if (_actor.gameObject.activeSelf != on)
            {
                _actor.gameObject.SetActive(on);
                if (on) { _p = p.Center + Vector2.up * 2f; _v = Vector2.zero; _deaths = WorldState.Data.deaths; }
            }
            if (!on) return;
            float dt = Time.unscaledDeltaTime;
            Fly(p, dt);
            if (GameFlow.State == GameFlow.Mode.Playing) Think(p, dt);
        }

        void Fly(PlayerHealth p, float dt)
        {
            StoryTuningSO t = StoryTuningSO.Current;
            int face = p.Motor != null ? p.Motor.Facing : 1;
            float time = Time.unscaledTime;
            Vector2 goal = new Vector2(p.Center.x - face * t.lepOffset.x, p.transform.position.y + t.lepOffset.y) + new Vector2(0.4f * Mathf.Sin(time * 1.3f), 0.35f * Mathf.Sin(time * 2.1f));
            if ((goal - _p).sqrMagnitude > 900f) _p = goal; // đổi khu, dịch chuyển
            else if (dt > 0f) _p = Vector2.SmoothDamp(_p, goal, ref _v, t.lepSmooth, Mathf.Infinity, dt);
            _actor.transform.position = new Vector3(_p.x, _p.y, -0.25f);
            float look = p.Center.x - _p.x;
            _actor.Renderer.flipX = (Mathf.Abs(_v.x) > 2f ? _v.x : look) < 0f;
            _happy -= dt;
            _actor.Play(ChapterUI.Whispering ? _talk : _happy > 0f ? _glad : _idle);
            Color c = new Color(1f, 0.66f, 0.3f, 0.32f + 0.06f * Mathf.Sin(time * 5f));
            _glow.color = c;
        }

        void Think(PlayerHealth p, float dt)
        {
            StoryTip[] tips = Story.File.tips;
            if (tips == null) return;
            if (_said == null || _said.Length != tips.Length) { _said = new float[tips.Length]; for (int i = 0; i < _said.Length; i++) _said[i] = -9999f; }
            string area = Area.Current != null ? Area.Current.areaName : "";
            if (area != _area) { _area = area; _areaTime = 0f; _still = 0f; }
            _gap -= dt;
            if (WorldState.Data.deaths != _deaths) { _deaths = WorldState.Data.deaths; _sinceDeath = 0f; }
            if (p.IsDead) return;
            if (PlayerControl.Blocked) { if (StoryDirector.Playing || ChapterUI.Talking) ChapterUI.HushWhisper(); return; }
            _areaTime += dt; _longTime += dt; _sinceDeath += dt;
            _still = p.Motor != null && p.Motor.Velocity.sqrMagnitude < 0.5f ? _still + dt : 0f;
            if (GameInput.Ask) { Answer(); return; }
            if (_gap > 0f || ChapterUI.Whispering) return;
            float hp = p.Vitals.MaxHp > 0f ? p.Vitals.Hp / p.Vitals.MaxHp : 1f;
            for (int i = 0; i < tips.Length; i++)
            {
                StoryTip t = tips[i];
                if (!Ready(t, hp) || Time.unscaledTime - _said[i] < StoryTuningSO.Current.lepRepeat) continue;
                if (!t.repeat && WorldState.Has("tip_" + t.id)) { _said[i] = float.MaxValue; continue; }
                if (!string.IsNullOrEmpty(t.area) && t.area != _area) continue;
                if (!Story.Match(t.need, t.unless)) { continue; }
                _said[i] = Time.unscaledTime;
                if (!t.repeat) WorldState.Set("tip_" + t.id);
                if (t.when == "long") _longTime = 0f;
                if (t.when == "died") _sinceDeath = 99f;
                if (t.when == "idle") _still = 0f;
                _lastTip = t.id;
                Say(t.text, "tip_" + t.id.ToLowerInvariant());
                return;
            }
        }

        bool Ready(StoryTip t, float hp)
        {
            switch (t.when)
            {
                case "low": return hp < 0.32f;
                case "died": return _sinceDeath > 1.5f && _sinceDeath < 20f;
                case "idle": return _still > (t.wait > 0f ? t.wait : 25f);
                case "long": return _longTime > (t.wait > 0f ? t.wait : 420f);
                default: return _areaTime > (t.wait > 0f ? t.wait : 4f);
            }
        }

        /// <summary>Bấm T: Lép nhắc việc đang làm; bấm nữa thì sang nhiệm vụ kế.</summary>
        public void Answer()
        {
            StoryQuest[] qs = Story.File.quests;
            int live = 0;
            if (qs != null) foreach (StoryQuest q in qs) if (Story.Started(q) && Story.CurrentStep(q) >= 0) live++;
            if (live == 0) { Say(Story.Text("lep.free")); return; }
            int pick = _ask++ % live;
            foreach (StoryQuest q in qs)
            {
                if (!Story.Started(q) || Story.CurrentStep(q) < 0 || pick-- > 0) continue;
                StoryStep s = q.steps[Story.CurrentStep(q)];
                _lastTip = q.id;
                Say(string.IsNullOrEmpty(s.hint) ? s.text : s.hint);
                return;
            }
        }

        public void Say(string text, string voice = null)
        {
            _gap = StoryTuningSO.Current.lepGap;
            AudioDirector.Play("lep_chirp", 0.5f);
            ChapterUI.Whisper(text, voice);
        }

        public void Cheer() => _happy = 3f;
    }
}
