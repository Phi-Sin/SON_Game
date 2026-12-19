using SON.Core;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Hiển thị giữ chỗ cho chiến đấu Ngũ Hành (chỉ Editor / bản debug), vẽ bằng IMGUI cho tới khi có HUD Đóa Hoa (P4-06).
    /// Số sát thương đã là chữ pixel có pool (<see cref="SON.VFX.DamageNumbers"/>); ở đây chỉ còn chữ giải thích:
    /// - góc phải: hệ đang cầm, 5 ô phím 1–5, gợi ý E → hệ Tương Sinh kế tiếp, cửa sổ 4 s, máu / lá chắn / Spirit / Nộ Hoa,
    ///   hồi chiêu kỹ năng; F3 nạp đầy Spirit + Nộ Hoa;
    /// - trên đầu mỗi mục tiêu: thanh giáp màu hệ + thanh máu lõi, CHOÁNG / LÕI TRẦN, dấu ◆ vàng nhấp nháy khi đang cầm hệ khắc;
    /// - chữ bay: số sát thương, HẤP THỤ, DỘI BẬT, KÍCH HỆ PHÁ GIÁP!, tên phản ứng;
    /// - bánh xe Ngũ Hành khi giữ Tab / LT.
    /// </summary>
    public class CombatDebugView : MonoBehaviour
    {
        [SerializeField] PlayerCombat player;
        [SerializeField] bool visible = true;

        const float FeedLife = 1.1f;
        const float CalloutLife = 1.8f; // chữ lớn: KÍCH HỆ PHÁ GIÁP!, tên phản ứng
        GUIStyle _label, _small, _big, _center;
        Camera _cam;

        void Awake()
        {
            if (player == null) player = GetComponent<PlayerCombat>();
            if (!Application.isEditor && !Debug.isDebugBuild) enabled = false;
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (kb.f2Key.wasPressedThisFrame) visible = !visible;
            if (kb.f3Key.wasPressedThisFrame && player != null) player.DebugFillMeters();
            if (kb.f4Key.wasPressedThisFrame && player != null && player.Stance != null) ToggleFireLock();
        }

        /// <summary>F4: khóa / mở hệ Hỏa để thử luật chống ức chế trên quái Kim (spec §5.2).</summary>
        void ToggleFireLock()
        {
            ElementalStance st = player.Stance;
            bool locked = st.IsUnlocked(ElementType.Hoa);
            st.SetUnlocked(locked ? st.UnlockedMask & ~Elements.Bit(ElementType.Hoa) : st.UnlockedMask | Elements.Bit(ElementType.Hoa));
            CombatFeed.Push(new FeedEntry
            {
                Position = player.transform.position + Vector3.up * 4f, Kind = FeedKind.Notice,
                Label = locked ? "Khóa hệ Hỏa (F4 mở lại)" : "Mở lại hệ Hỏa", Time = Time.time,
            });
        }

        void OnGUI()
        {
            if (!visible || player == null || player.Stance == null) return;
            if (_cam == null) _cam = Camera.main;
            EnsureStyles();
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float vw = Screen.width / s;

            DrawTargets(s);
            DrawBoss(vw, Screen.height / s);
            DrawFeed(s);
            DrawPanel(vw);
            if (player.WheelOpen) DrawWheel(vw);
            GUI.color = Color.white;
        }

        void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, richText = true };
            _small = new GUIStyle(_label) { fontSize = 18, fontStyle = FontStyle.Normal };
            _big = new GUIStyle(_label) { fontSize = 34, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
        }

        bool ToGui(Vector3 world, float s, out Vector2 p)
        {
            p = default;
            if (_cam == null) return false;
            Vector3 sp = _cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) return false;
            p = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
            return true;
        }

        static void Bar(Rect r, float fraction, Color fill)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(fraction), r.height - 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        /// <summary>Ổ khóa 20×24: quai + thân màu hệ + lỗ khóa.</summary>
        static void DrawLock(Vector2 at, ElementType e)
        {
            Color c = Elements.Color(e);
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(new Rect(at.x - 2f, at.y - 2f, 24f, 28f), Texture2D.whiteTexture);
            GUI.color = c;
            GUI.DrawTexture(new Rect(at.x + 4f, at.y, 12f, 3f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(at.x + 4f, at.y, 3f, 10f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(at.x + 13f, at.y, 3f, 10f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(at.x, at.y + 9f, 20f, 15f), Texture2D.whiteTexture);
            GUI.color = new Color(0.08f, 0.07f, 0.2f);
            GUI.DrawTexture(new Rect(at.x + 8f, at.y + 13f, 4f, 7f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawTargets(float s)
        {
            ElementType mine = player.Stance.Current;
            var all = CombatTarget.Active;
            for (int i = 0; i < all.Count; i++)
            {
                CombatTarget t = all[i];
                ElementalArmor a = t.Armor;
                if (a == null || !t.IsAlive) continue;
                if (SON.Enemies.BossPhaseController.Current != null && SON.Enemies.BossPhaseController.Current.Target == t) continue; // Boss có thanh riêng
                if (!ToGui(t.transform.position + Vector3.up * (t.Size.y + 0.6f), s, out Vector2 p)) continue;

                const float w = 96f;
                var armorRect = new Rect(p.x - w * 0.5f, p.y - 34f, w, 16f);
                if (a.HasArmor) Bar(armorRect, a.ArmorFraction, Elements.Color(t.Element));
                // spec §5.2 luật chống ức chế: ổ khóa màu hệ khắc chế nhấp nháy ở góc thanh giáp
                if (t.LockHint != ElementType.None && Mathf.Repeat(Time.unscaledTime * 4f, 1f) < 0.65f)
                    DrawLock(new Vector2(armorRect.x - 24f, armorRect.y - 6f), t.LockHint);
                Bar(new Rect(p.x - w * 0.5f, p.y - 16f, w, 12f), a.HpFraction, new Color(0.9f, 0.25f, 0.3f));

                Color ec = Elements.Color(t.Element);
                var enemy = t.GetComponent<SON.Enemies.EnemyController>();
                string name = enemy != null && enemy.Definition != null
                    ? $"<color=#{Hex(ec)}>{enemy.Definition.displayName}</color>"
                    : $"<color=#{Hex(ec)}>{Elements.DisplayName(t.Element)}</color>";
                // spec §10: đang cầm đúng hệ khắc → ◆ vàng nhấp nháy
                bool vulnerable = Elements.Evaluate(mine, t.Element) == ElementRelation.Counter;
                if (vulnerable && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.7f) name = "<color=#ffd36a>◆</color> " + name;
                GUI.Label(new Rect(p.x - w * 0.5f, p.y - 64f, 360f, 30f), name, _label);

                string status = "";
                if (a.IsStunned) status += $"<color=#ffd36a>CHOÁNG {a.StunRemaining:0.0}s</color> ";
                if (a.IsBroken) status += "<color=#f48cbf>LÕI TRẦN ×1.75</color> ";
                if (t.BurnRemaining > 0f) status += "<color=#f48a22>cháy</color> ";
                if (t.SlowRemaining > 0f) status += "<color=#d6a35c>chậm</color> ";
                if (t.RootRemaining > 0f) status += "<color=#5db536>trói</color> ";
                if (t.LockHint != ElementType.None) status += $"<color=#{Hex(Elements.Color(t.LockHint))}>cần hệ {Elements.DisplayName(t.LockHint)}</color> ";
                if (enemy != null)
                {
                    var shell = enemy.GetComponent<SON.Enemies.EnemyShell>();
                    if (shell != null && shell.Enabled)
                        status += shell.Intact ? (shell.Guarding ? "<color=#c8d0e0>VỎ CHẮN trước</color> " : "<color=#8a93a6>vỏ hạ</color> ")
                                               : $"<color=#ffd36a>VỠ VỎ {shell.BrokenRemaining:0.0}s</color> ";
                    if (enemy.Definition != null && enemy.Definition.IsMutant)
                    {
                        ElementType nx = enemy.NextElement;
                        status += enemy.State == SON.Enemies.EnemyState.Shift
                            ? $"<color=#{Hex(Elements.Color(nx))}>ĐỔI HỆ → {Elements.DisplayName(nx)}</color> "
                            : $"<color=#9aa3b5>đổi hệ sau {Mathf.Max(0f, enemy.ShiftTimer):0}s</color> ";
                    }
                }
                if (status.Length > 0) GUI.Label(new Rect(p.x - w * 0.5f, p.y - 2f, 320f, 28f), status, _small);
            }
        }

        /// <summary>P2-14 thanh máu Boss ở đỉnh màn hình: vạch ngưỡng phase 65% / 30%, giáp, phase hiện tại.</summary>
        void DrawBoss(float vw, float vh)
        {
            var boss = SON.Enemies.BossPhaseController.Current;
            if (boss == null || boss.Phases == null || boss.Target == null || boss.Target.Armor == null) return;
            if (!boss.Engaged && !boss.Defeated) return;
            ElementalArmor a = boss.Target.Armor;
            const float w = 760f;
            float x = vw * 0.5f - w * 0.5f, y = vh - 118f; // đáy màn hình, không đè bảng phím
            Color ec = Elements.Color(boss.Target.Element);
            string tag = boss.Defeated ? "ĐÃ HẠ" : boss.InTransition ? "MIỄN NHIỄM" : boss.CounterOpen ? $"SƠ HỞ {boss.CounterRemaining:0.0}s — Bash vào lõi!" : "";
            GUI.Label(new Rect(x, y, w, 30f), $"<color=#{Hex(ec)}>{boss.Phases.displayName}</color>   Phase {boss.Phase}/3   <color=#ffd36a>{tag}</color>", _label);
            y += 32f;
            Bar(new Rect(x, y, w, 22f), a.HpFraction, new Color(0.9f, 0.25f, 0.3f));
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(x + w * boss.Phases.phase2At - 1f, y - 4f, 3f, 30f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + w * boss.Phases.phase3At - 1f, y - 4f, 3f, 30f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            y += 26f;
            if (a.HasArmor) Bar(new Rect(x, y, w, 10f), a.ArmorFraction, ec);
            else if (a.IsStunned) GUI.Label(new Rect(x, y - 6f, w, 26f), $"<color=#ffd36a>CHOÁNG {a.StunRemaining:0.0}s</color>", _small);
            if (boss.Target.LockHint != ElementType.None && Mathf.Repeat(Time.unscaledTime * 4f, 1f) < 0.65f)
                DrawLock(new Vector2(x - 26f, y - 8f), boss.Target.LockHint);
        }

        void DrawFeed(float s)
        {
            float now = Time.time;
            int callouts = 0;
            bool pixelNumbers = CombatFx.Library != null && CombatFx.Library.digits != null;
            for (int i = 0; i < CombatFeed.Count; i++)
            {
                ref readonly FeedEntry e = ref CombatFeed.Get(i);
                // số đã có chữ pixel bay lên
                if ((e.Kind == FeedKind.Damage || e.Kind == FeedKind.Burn) && pixelNumbers) continue;
                bool callout = e.Kind == FeedKind.Shatter || e.Kind == FeedKind.Reaction || e.Kind == FeedKind.Ability || e.Kind == FeedKind.Notice;
                float life = callout ? CalloutLife : FeedLife;
                float age = now - e.Time;
                if (age < 0f || age > life) continue;
                // chữ lớn: chỉ 2 dòng mới nhất, xếp chồng (mới nhất ở dưới) để không đè nhau
                if (callout && callouts++ >= 2) continue;
                float rise = callout ? 0.6f * age + (callouts - 1) * 1.1f : 1.6f * age;
                // số nhỏ lệch ngang theo thứ tự để không đè nhau
                float dx = callout ? 0f : ((i % 5) - 2) * 0.35f;
                Vector3 pos = e.Position + new Vector3(dx, 1.2f + rise, 0f);
                if (!ToGui(pos, s, out Vector2 p)) continue;

                string text;
                GUIStyle style = _center;
                Color c;
                switch (e.Kind)
                {
                    case FeedKind.Shatter:
                        text = "KÍCH HỆ PHÁ GIÁP!"; c = new Color(1f, 0.83f, 0.42f); style = _big; break;
                    case FeedKind.Reaction:
                        text = SynergyTracker.DisplayName(e.Reaction) + "!"; c = new Color(0.96f, 0.55f, 0.75f); style = _big; break;
                    case FeedKind.Ability:
                        text = e.Label; c = Elements.Color(player.Stance.Current); style = _big; break;
                    case FeedKind.Notice:
                        text = e.Label; c = new Color(1f, 0.83f, 0.42f); style = _big; break;
                    case FeedKind.Blocked:
                        text = e.Label; c = new Color(0.75f, 0.78f, 0.85f); break;
                    case FeedKind.Pickup:
                        text = $"+{e.Value:0} {e.Label}"; c = new Color(0.87f, 0.89f, 0.92f); break;
                    case FeedKind.Denied:
                        text = e.Label; c = new Color(1f, 0.45f, 0.45f); break;
                    case FeedKind.Absorb:
                        text = pixelNumbers ? "HẤP THỤ" : $"HẤP THỤ +{e.Value:0}"; c = Elements.Color(e.Element); break;
                    case FeedKind.Recoil:
                        text = pixelNumbers ? "DỘI BẬT" : $"DỘI BẬT {e.Value:0}"; c = new Color(0.6f, 0.6f, 0.65f); break;
                    case FeedKind.Burn:
                        text = $"{e.Value:0}"; c = Elements.Color(ElementType.Hoa); break;
                    case FeedKind.Heal:
                        text = $"+{e.Value:0} máu"; c = new Color(0.55f, 0.9f, 0.45f); break;
                    case FeedKind.Shield:
                        text = $"+{e.Value:0} khiên"; c = Elements.Color(ElementType.Tho); break;
                    case FeedKind.Spirit:
                        text = $"+{e.Value:0} Spirit"; c = Elements.Color(ElementType.Thuy); break;
                    default:
                        text = e.Value.ToString("0") + (e.Critical ? "!" : "");
                        c = e.BareCore ? new Color(0.96f, 0.55f, 0.75f)
                            : e.Relation == ElementRelation.Counter ? new Color(1f, 0.83f, 0.42f)
                            : new Color(0.85f, 0.85f, 0.9f);
                        break;
                }
                c.a = 1f - Mathf.Clamp01((age - life * 0.6f) / (life * 0.4f));
                GUI.color = new Color(0f, 0f, 0f, c.a * 0.8f);
                GUI.Label(new Rect(p.x - 299f, p.y - 19f, 600f, 44f), text, style);
                GUI.color = c;
                GUI.Label(new Rect(p.x - 300f, p.y - 20f, 600f, 44f), text, style);
            }
            GUI.color = Color.white;
        }

        void DrawPanel(float vw)
        {
            ElementalStance st = player.Stance;
            SynergyTracker sy = player.Synergy;
            PlayerVitals v = player.Vitals;
            const float w = 560f;
            float x = vw - w - 16f, y = 16f;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x, y, w, 420f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            x += 12f; y += 8f;

            ElementType cur = st.Current;
            GUI.Label(new Rect(x, y, w, 30f), $"HỆ: <color=#{Hex(Elements.Color(cur))}>{Elements.DisplayName(cur).ToUpper()}</color>   (F2 ẩn/hiện)", _label);
            y += 34f;

            // 5 ô phím theo vòng Tương Sinh
            for (int i = 0; i < Elements.Count; i++)
            {
                ElementType e = Elements.FromSynergyIndex(i);
                var r = new Rect(x + i * 106f, y, 100f, 34f);
                Color ec = Elements.Color(e);
                GUI.color = e == cur ? ec : new Color(ec.r, ec.g, ec.b, 0.25f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = e == cur ? Color.black : Color.white;
                GUI.Label(r, $"{i + 1} {Elements.DisplayName(e)}", _center);
            }
            GUI.color = Color.white;
            y += 42f;

            float now = Time.time;
            ElementType next = Elements.SynergyNext(cur);
            string nextName = SynergyTracker.DisplayName(SynergyTracker.ReactionFor(cur, next));
            GUI.Label(new Rect(x, y, w, 28f), $"E → <color=#{Hex(Elements.Color(next))}>{Elements.DisplayName(next)}</color>: {nextName}", _small);
            y += 28f;

            float win = sy.WindowRemaining(now);
            GUI.Label(new Rect(x, y, 200f, 26f), $"Tương Sinh {win:0.0}s", _small);
            Bar(new Rect(x + 170f, y + 5f, w - 200f, 16f), win / player.Tuning.synergyWindow, Elements.Color(sy.LastElement));
            y += 28f;
            string chain = sy.ChainLength > 0 ? $"Chuỗi ×{sy.ChainLength}" : "Chuỗi —";
            string last = now - sy.LastReactionTime < 3f ? "  ·  " + SynergyTracker.DisplayName(sy.LastReaction) : "";
            string edge = player.TemperedEdgeReady ? "  ·  <color=#dde3ea>Kim kế tiếp: +40% chí mạng, chém xuyên</color>" : "";
            GUI.Label(new Rect(x, y, w, 26f), chain + last + edge, _small);
            y += 32f;

            GUI.Label(new Rect(x, y, 90f, 24f), "Máu", _small);
            Bar(new Rect(x + 90f, y + 4f, w - 120f, 16f), v.Hp / v.MaxHp, new Color(0.9f, 0.25f, 0.3f));
            y += 24f;
            GUI.Label(new Rect(x, y, 90f, 24f), "Khiên", _small);
            Bar(new Rect(x + 90f, y + 4f, w - 120f, 16f), v.Shield / v.MaxHp, Elements.Color(ElementType.Tho));
            y += 24f;
            GUI.Label(new Rect(x, y, 90f, 24f), "Spirit", _small);
            Bar(new Rect(x + 90f, y + 4f, w - 120f, 16f), v.Spirit / v.MaxSpirit, Elements.Color(ElementType.Thuy));
            y += 24f;
            GUI.Label(new Rect(x, y, 90f, 24f), "Nộ Hoa", _small);
            Bar(new Rect(x + 90f, y + 4f, w - 120f, 16f), v.Bloom / v.MaxBloom, v.BloomFull ? new Color(1f, 0.83f, 0.42f) : new Color(0.96f, 0.55f, 0.75f));
            y += 28f;

            ElementMovesetSO set = player.Moveset(cur);
            string skillName = set != null ? set.skill.displayName : "—";
            string ultName = set != null ? set.ultimate.displayName : "—";
            string cd = player.SkillCooldown > 0f ? $" <color=#ff8080>{player.SkillCooldown:0.0}s</color>" : "";
            string full = v.BloomFull ? " <color=#ffd36a>SẴN SÀNG</color>" : "";
            GUI.Label(new Rect(x, y, w, 24f), $"K {skillName}{cd}   ·   U {ultName}{full}", _small);
            y += 22f;
            string storm = player.BladeStormRemaining > 0f ? $"   ·   Bão kiếm {player.BladeStormRemaining:0.0}s" : "";
            GUI.Label(new Rect(x, y, w, 24f), $"Combo nhịp {player.ComboIndex + 1}/3   ·   F3 nạp đầy   ·   F4 khóa Hỏa{storm}", _small);
            y += 22f;
            DrawInventory(x, y, w);
        }

        void DrawInventory(float x, float y, float w)
        {
            var inv = SON.Progression.PlayerInventory.Current;
            var health = PlayerHealth.Current;
            string text = health != null && health.Invulnerable && !health.IsDead ? $"<color=#f48cbf>Bất tử {health.InvulnerableRemaining:0.0}s</color>   " : "";
            if (inv == null || inv.KindCount == 0) text += "Túi: trống";
            else
            {
                text += "Túi:";
                for (int i = 0; i < inv.KindCount; i++)
                    text += $"  <color=#{Hex(inv.KindAt(i).color)}>{inv.KindAt(i).displayName} ×{inv.CountAt(i)}</color>";
            }
            GUI.Label(new Rect(x, y, w, 24f), text, _small);
        }

        void DrawWheel(float vw)
        {
            Vector2 c = new Vector2(vw * 0.5f, 540f);
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(c.x - 220f, c.y - 220f, 440f, 440f), Texture2D.whiteTexture);
            for (int i = 0; i < Elements.Count; i++)
            {
                ElementType e = Elements.FromSynergyIndex(i);
                Vector2 d = ElementWheel.SlotDirection(i);
                var r = new Rect(c.x + d.x * 150f - 70f, c.y - d.y * 150f - 26f, 140f, 52f);
                bool picked = e == player.WheelPick;
                bool current = e == player.Stance.Current;
                Color ec = Elements.Color(e);
                GUI.color = picked ? ec : new Color(ec.r, ec.g, ec.b, current ? 0.6f : 0.3f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = picked ? Color.black : Color.white;
                GUI.Label(r, Elements.DisplayName(e), _center);
            }
            GUI.color = Color.white;
            GUI.Label(new Rect(c.x - 200f, c.y - 20f, 400f, 40f), "Chọn hướng · thả để đổi hệ", _center);
        }
    }
}
