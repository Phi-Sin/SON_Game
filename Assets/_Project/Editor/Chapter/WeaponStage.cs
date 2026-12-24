using System.IO;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using SON.Traversal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Sân khấu xem vũ khí: vào chơi thật, cho SON đánh / tráo / tung chiêu theo kịch bản ở nhịp 60 khung/giây cố định rồi ghép các khung
    /// thành một tấm ảnh. Dùng save tạm nên không đụng save của người chơi.
    /// Kịch bản: chuỗi ký tự a = đánh, q = đổi vũ khí, k = kỹ năng 1, u = kỹ năng 2, . = nghỉ 6 khung.
    /// </summary>
    public static class WeaponStage
    {
        const int W = 260, H = 200, Columns = 9, Every = 3;

        static string s_out, s_script;
        static int s_i, s_wait, s_frame, s_shot, s_max;
        static RenderTexture s_rt;
        static Texture2D s_sheet, s_cell;
        static CombatTarget s_dummy;
        static bool s_running;
        public static string Status { get; private set; } = "";

        /// <summary>Vào play mode từ PersistentCore rồi tự đứng vào khu Vùng Đất Hoang.</summary>
        public static void Enter()
        {
            EditorSceneManager.OpenScene(SON.EditorTools.World.GreyboxRoomsBuilder.CorePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        public static void Prepare(string area)
        {
            WorldState.PathOverride = Path.Combine(Application.temporaryCachePath, "son_stage_save.json");
            GameFlow.SkipCutscenes = true;
            EditorApplication.playModeStateChanged -= OnMode;
            EditorApplication.playModeStateChanged += OnMode;
            foreach (var t in GameFlow.TestStarts) if (t.Area == area || t.Label == area) { GameFlow.StartAt(t); return; }
        }

        /// <summary>Rời play mode thì trả lại chỗ lưu thật cho người chơi.</summary>
        static void OnMode(PlayModeStateChange c)
        {
            if (c != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= OnMode;
            WorldState.PathOverride = null;
            GameFlow.SkipCutscenes = false;
        }

        public static void Play(string outPng, string melee, string ranged, int tier, ElementType a, ElementType b, string script, int cells = 54)
        {
            if (s_running) return;
            PlayerHealth p = PlayerHealth.Current;
            PlayerCombat c = p.GetComponent<PlayerCombat>();
            CraftingSO craft = CraftingSO.Current;
            WeaponSlot Slot(string id, ElementType e) => new WeaponSlot { weapon = craft.Weapon(id), tier = tier, element = e, power = 1f, speed = craft.weaponSpeed[tier - 1] };
            c.Interrupt();
            if (c.HeldIndex == 1) { c.Swap(); c.Interrupt(); }
            c.RefreshSkills();
            c.Equip(0, Slot(melee, a));
            c.Equip(1, Slot(ranged, b));
            p.Vitals.RestoreAll();
            p.Vitals.GainBloom(100f);
            if (s_dummy == null)
            {
                var g = new GameObject("StageDummy");
                s_dummy = g.AddComponent<CombatTarget>();
                s_dummy.SetSize(new Vector2(1.6f, 3f));
                s_dummy.TrainingDummy = true;
                s_dummy.Configure(c.Tuning, ElementType.Moc, 0f, 99999f);
            }
            s_dummy.transform.position = p.transform.position + Vector3.right * c.Facing * 4f;
            s_out = outPng; s_script = script; s_i = 0; s_wait = 0; s_frame = 0; s_shot = 0; s_max = cells;
            s_rt = new RenderTexture(W * 2, H * 2, 24, RenderTextureFormat.ARGB32);
            s_cell = new Texture2D(W * 2, H * 2, TextureFormat.RGBA32, false);
            s_sheet = new Texture2D(W * Columns, H * Mathf.CeilToInt(cells / (float)Columns), TextureFormat.RGBA32, false);
            Time.captureDeltaTime = 1f / 60f;
            s_running = true;
            Status = "chạy";
            EditorApplication.update += Tick;
        }

        static int s_last;
        static void Tick()
        {
            if (!Application.isPlaying) { End(); return; }
            if (Time.frameCount == s_last) return;
            s_last = Time.frameCount;
            PlayerHealth p = PlayerHealth.Current;
            PlayerCombat c = p.GetComponent<PlayerCombat>();
            p.Vitals.RestoreAll();
            if (s_wait > 0) s_wait--;
            else if (s_i < s_script.Length && (c.BeatOpen || s_script[s_i] == 'f'))
            {
                bool done = true;
                switch (s_script[s_i])
                {
                    case 'a': { int n = c.Chain; c.Attack(); done = c.Chain != n; break; }
                    case 'f': done = c.InFlow; break;
                    case 'q': done = c.Swap(); break;
                    case 'k': done = c.CastWeapon(false); break;
                    case 'u': p.Vitals.GainBloom(100f); done = c.CastWeapon(true); break;
                    default: s_wait = 6; break;
                }
                if (done) s_i++;
            }
            if (s_frame++ % Every == 0) Shoot(p);
            if (s_shot >= s_max) End();
        }

        static void Shoot(PlayerHealth p)
        {
            Camera cam = Camera.main;
            Vector3 at = cam.transform.position; float size = cam.orthographicSize; bool ortho = cam.orthographic; float aspect = cam.aspect;
            cam.orthographic = true;
            cam.orthographicSize = 4.4f;
            cam.aspect = W / (float)H;
            cam.transform.position = new Vector3(p.transform.position.x + 1.2f * p.GetComponent<PlayerCombat>().Facing, p.transform.position.y + 2.6f, at.z);
            var req = new UniversalRenderPipeline.SingleCameraRequest { destination = s_rt };
            RenderPipeline.SubmitRenderRequest(cam, req);
            cam.transform.position = at; cam.orthographicSize = size; cam.orthographic = ortho; cam.aspect = aspect;
            cam.ResetAspect();
            RenderTexture old = RenderTexture.active;
            RenderTexture.active = s_rt;
            s_cell.ReadPixels(new Rect(0, 0, W * 2, H * 2), 0, 0);
            RenderTexture.active = old;
            Color32[] src = s_cell.GetPixels32();
            var dst = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) dst[y * W + x] = src[y * 2 * W * 2 + x * 2];
            int col = s_shot % Columns, row = s_shot / Columns;
            s_sheet.SetPixels32(col * W, s_sheet.height - (row + 1) * H, W, H, dst);
            s_shot++;
        }

        static void End()
        {
            EditorApplication.update -= Tick;
            s_running = false;
            Time.captureDeltaTime = 0f;
            File.WriteAllBytes(s_out, s_sheet.EncodeToPNG());
            Object.DestroyImmediate(s_rt); Object.DestroyImmediate(s_sheet); Object.DestroyImmediate(s_cell);
            Status = $"xong {s_shot} khung, kịch bản {s_i}/{s_script.Length}";
        }
    }
}
