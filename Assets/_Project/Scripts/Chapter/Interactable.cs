using System.Collections.Generic;
using SON.Combat;
using SON.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Vật bấm F để dùng: bảng chỉ dẫn, bia, NPC, lò rèn, bệ ấn, đài hoa... GameFlow gọi <see cref="Tick"/> mỗi khung.</summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public abstract class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> s_all = new List<Interactable>(32);
        public static IReadOnlyList<Interactable> All => s_all;
        [SerializeField] protected Vector2 range = new Vector2(5f, 6f);
        [SerializeField] protected float promptHeight = 5f;

        public abstract string Prompt { get; }
        public virtual bool Available => true;
        public abstract void Interact();
        public Vector3 PromptPosition => transform.position + Vector3.up * promptHeight;
        public void SetRange(Vector2 r, float height) { range = r; promptHeight = height; }

        protected virtual void OnEnable() => s_all.Add(this);
        protected virtual void OnDisable() => s_all.Remove(this);

        /// <summary>Tìm vật gần nhất dùng được, hiện lời nhắc và nhận phím F.</summary>
        public static void Tick()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.IsDead || PlayerControl.Blocked || SiegeCore.Running) { ChapterUI.HidePrompt(); return; }
            Interactable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < s_all.Count; i++)
            {
                Interactable x = s_all[i];
                Vector2 d = p.Center - (Vector2)x.transform.position;
                if (Mathf.Abs(d.x) > x.range.x * 0.5f || d.y < -1f || d.y > x.range.y || !x.Available) continue;
                float q = Mathf.Abs(d.x);
                if (q < bestD) { bestD = q; best = x; }
            }
            if (best == null) { ChapterUI.HidePrompt(); return; }
            ChapterUI.ShowPrompt(best.Prompt, best.PromptPosition);
            if (GameInput.Interact) { ChapterUI.HidePrompt(); best.Interact(); }
        }
    }
}
