using System;
using System.Collections;
using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Player;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Diễn các phân cảnh viết trong <c>chapter1.json</c> (mục scenes): khóa điều khiển, dẫn máy quay, cho SON tự đi, thoại, hiệu ứng, đàn đốm sáng, QTE.
    /// Mỗi nhịp là một <see cref="StoryBeat"/>. who chọn mốc: rỗng = chỗ kích hoạt, son, head / core của boss, hoặc id một NPC; x, y cộng thêm vào mốc.
    /// <list type="bullet">
    /// <item>look: máy quay tới mốc, lùi k lần, trôi trong t giây. back: máy quay về SON.</item>
    /// <item>wait t. walk x: SON tự đi tới mốc. face: SON quay mặt về mốc. dash, jump, strike: SON lướt / nhảy / vung vũ khí.</item>
    /// <item>say key: hội thoại. title text ("tên|phụ đề"). flag key. sound key. music key. fx key. shake k.</item>
    /// <item>swarm key: đốm sáng xếp hình (cỡ k, màu text); disperse: tan đi. reveal who: NPC hiện ra.</item>
    /// <item>qte key (J, SPACE, SHIFT, MASH) text: nút bấm nhanh. boss key: raise, drop, roar, rest.</item>
    /// </list>
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class StoryDirector : MonoBehaviour
    {
        const int MissLimit = 3;
        const float SkipHold = 0.7f;
        static StoryDirector s_current;

        Transform _at;
        bool _playing, _skip;
        float _skipTime;
        Coroutine _run;
        LightSwarm _swarm;

        public static bool Playing => s_current != null && s_current._playing;
        /// <summary>Tên phân cảnh đang diễn (rỗng = không có).</summary>
        public static string Now { get; private set; } = "";

        void OnEnable() => s_current = this;
        void OnDisable() { if (s_current == this) { s_current = null; Now = ""; } }

        /// <summary>Diễn một phân cảnh; không có cảnh đó, đang bận hoặc test bỏ qua cutscene thì chỉ bật cờ rồi gọi <paramref name="done"/> ngay.</summary>
        public static void Play(string id, Transform at, Action done)
        {
            StoryScene s = Story.Scene(id);
            StoryDirector d = s_current;
            if (s == null) { done?.Invoke(); return; }
            if (d == null || d._playing || GameFlow.SkipCutscenes)
            {
                foreach (StoryBeat b in s.beats) Quick(b);
                WorldState.Set("scene_" + id);
                done?.Invoke();
                return;
            }
            d._at = at;
            d._run = d.StartCoroutine(d.Run(s, done));
        }

        /// <summary>Đổi khu giữa chừng: dừng hẳn, trả mọi thứ về như cũ.</summary>
        public static void Abort()
        {
            StoryDirector d = s_current;
            if (d == null || !d._playing) return;
            if (d._run != null) d.StopCoroutine(d._run);
            d.End();
            if (CameraDirector.Current != null) CameraDirector.Current.Release(true);
        }

        /// <summary>Phần còn lại khi bỏ qua: chỉ giữ những gì đổi trạng thái.</summary>
        static void Quick(StoryBeat b)
        {
            if (b.act == "flag") WorldState.Set(b.key);
            else if (b.act == "reveal") { NpcTalker n = NpcTalker.Find(b.who); if (n != null) n.Reveal(false); }
        }

        IEnumerator Run(StoryScene s, Action done)
        {
            _playing = true;
            _skip = false;
            _skipTime = 0f;
            Now = s.id;
            PlayerControl.Script = MotorInput.None;
            PlayerControl.Set(ControlLock.Cutscene, true);
            PlayerHealth p = PlayerHealth.Current;
            if (p != null) p.GetComponent<PlayerCombat>().Interrupt();
            ChapterUI.HidePrompt();
            ChapterUI.HudVisible(false);
            ChapterUI.Letterbox(true);
            foreach (StoryBeat b in s.beats)
            {
                if (_skip) Quick(b);
                else yield return Beat(b);
            }
            End();
            WorldState.Set("scene_" + s.id);
            done?.Invoke();
            GameFlow.SaveHere();
        }

        void End()
        {
            _playing = false;
            Now = "";
            _run = null;
            PlayerControl.Script = MotorInput.None;
            PlayerControl.Set(ControlLock.Cutscene, false);
            Qte.Cancel();
            TimeScaleService.ClearSlowMotion();
            if (_swarm != null) _swarm.Disperse();
            if (ColossusBoss.Current != null) ColossusBoss.Current.Perform("rest");
            if (CameraDirector.Current != null) CameraDirector.Current.Release();
            ChapterUI.Letterbox(false);
            if (!ChapterUI.Talking) ChapterUI.HudVisible(true);
        }

        void Update()
        {
            if (!_playing || _skip || ChapterUI.Talking || Qte.Current != null) { _skipTime = 0f; ChapterUI.SkipProgress(0f); return; }
            _skipTime = GameInput.SkipHeld ? _skipTime + Time.unscaledDeltaTime : 0f;
            ChapterUI.SkipProgress(_skipTime / SkipHold);
            if (_skipTime < SkipHold) return;
            _skip = true;
            ChapterUI.SkipProgress(0f);
        }

        Vector2 Point(StoryBeat b)
        {
            Vector2 o = new Vector2(b.x, b.y);
            PlayerHealth p = PlayerHealth.Current;
            if (b.who == "son" && p != null) return p.Center + o;
            ColossusBoss boss = ColossusBoss.Current;
            if (boss != null && b.who == "head") return boss.HeadPoint + o;
            if (boss != null && b.who == "core") return boss.CorePoint + o;
            NpcTalker n = string.IsNullOrEmpty(b.who) ? null : NpcTalker.Find(b.who);
            Transform t = n != null ? n.transform : _at;
            return (t != null ? (Vector2)t.position : p != null ? (Vector2)p.transform.position : Vector2.zero) + o;
        }

        IEnumerator Hold(float seconds)
        {
            for (float t = 0f; t < seconds && !_skip; t += Mathf.Min(0.05f, Time.unscaledDeltaTime)) yield return null;
        }

        IEnumerator Beat(StoryBeat b)
        {
            PlayerHealth p = PlayerHealth.Current;
            Vector2 at = Point(b);
            switch (b.act)
            {
                case "look":
                    if (CameraDirector.Current != null) CameraDirector.Current.Focus(at, b.k, b.t > 0f ? b.t * 0.45f : StoryTuningSO.Current.cameraSmooth);
                    yield return Hold(b.t > 0f ? b.t : 1f);
                    break;
                case "back":
                    if (CameraDirector.Current != null) CameraDirector.Current.Release();
                    yield return Hold(b.t > 0f ? b.t : 0.8f);
                    break;
                case "wait": yield return Hold(b.t); break;
                case "say":
                {
                    bool over = false;
                    StoryDialog d = Story.Dialog(b.key);
                    ChapterUI.Talk(d, () => over = true);
                    while (!over) yield return null;
                    break;
                }
                case "walk":
                {
                    float limit = b.t > 0f ? b.t : 3f;
                    for (float t = 0f; t < limit && !_skip && p != null; t += Time.deltaTime)
                    {
                        float dx = at.x - p.Center.x;
                        if (Mathf.Abs(dx) < 0.5f) break;
                        PlayerControl.Script.MoveX = Mathf.Sign(dx) * (Mathf.Abs(dx) < 2f ? 0.45f : 0.75f);
                        yield return null;
                    }
                    PlayerControl.Script = MotorInput.None;
                    break;
                }
                case "face": if (p != null && p.Motor != null) p.Motor.Face(at.x >= p.Center.x ? 1 : -1); break;
                case "dash":
                    // lướt tránh: k là hướng, 0 = ra xa mốc
                    PlayerControl.Script = new MotorInput { MoveX = b.k != 0f ? Mathf.Sign(b.k) : p.Center.x >= at.x ? 1f : -1f, DashPressed = true };
                    yield return Hold(0.3f);
                    PlayerControl.Script = MotorInput.None;
                    break;
                case "jump":
                    PlayerControl.Script = new MotorInput { JumpPressed = true, JumpHeld = true };
                    yield return Hold(0.35f);
                    PlayerControl.Script = MotorInput.None;
                    break;
                case "strike": if (p != null) p.GetComponent<PlayerCombat>().Attack(); break;
                case "sound": AudioDirector.Play(b.key, b.k > 0f ? b.k : 1f); break;
                case "music": AudioDirector.PlayMusic(b.key); break;
                case "fx": VfxPool.Play(SpriteBankSO.Fx(b.key), new Vector3(at.x, at.y, 0f)); break;
                case "shake": ScreenShake.Kick(b.k > 0f ? b.k : 0.5f); break;
                case "title":
                {
                    int cut = b.text.IndexOf('|');
                    ChapterUI.SceneTitle(cut < 0 ? b.text : b.text.Substring(0, cut), cut < 0 ? "" : b.text.Substring(cut + 1));
                    break;
                }
                case "flag": WorldState.Set(b.key); break;
                case "reveal": { NpcTalker n = NpcTalker.Find(b.who); if (n != null) n.Reveal(true); break; }
                case "swarm":
                    if (_swarm == null) _swarm = LightSwarm.Create(transform);
                    ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(b.text) ? "#ffd890" : b.text, out Color c);
                    _swarm.Form(b.key, at, b.k > 0f ? b.k : 8f, c);
                    AudioDirector.Play("scene_wonder", 0.8f, 0f);
                    yield return Hold(b.t);
                    break;
                case "disperse": if (_swarm != null) _swarm.Disperse(); yield return Hold(b.t); break;
                case "boss": if (ColossusBoss.Current != null) ColossusBoss.Current.Perform(b.key); break;
                case "qte": yield return Quick(b, p); break;
                default: Debug.LogError($"[SON] Phân cảnh '{Now}' có nhịp lạ '{b.act}'"); break;
            }
        }

        /// <summary>Nút bấm nhanh: hụt thì mất ít máu rồi bấm lại; hụt đủ ba lần thì cảnh vẫn đi tiếp, không ai bị kẹt.</summary>
        IEnumerator Quick(StoryBeat b, PlayerHealth p)
        {
            for (int miss = 0; miss < MissLimit; miss++)
            {
                int result = -1;
                Qte.Begin(b.key, b.text, ok => result = ok ? 1 : 0);
                while (result < 0) yield return null;
                if (result == 1) break;
                if (p != null && p.Vitals != null)
                {
                    float hurt = Mathf.Min(p.Vitals.MaxHp * StoryTuningSO.Current.qteDamage, p.Vitals.Hp - 1f);
                    if (hurt > 0f) p.Vitals.TakeDamage(hurt);
                    VfxPool.Play(SpriteBankSO.Fx("guard_block"), p.Center);
                }
                ScreenShake.Kick(0.6f);
                yield return Hold(0.35f);
            }
        }

        /// <summary>Có quái còn sống quanh đây: chưa phải lúc diễn.</summary>
        public static bool Quiet(Vector2 at)
        {
            float r = StoryTuningSO.Current.sceneClear;
            var all = EnemyController.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].isActiveAndEnabled && all[i].Target != null && all[i].Target.IsAlive && ((Vector2)all[i].transform.position - at).sqrMagnitude < r * r) return false;
            return true;
        }
    }
}
