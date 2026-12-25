using System;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Nút bấm nhanh giữa phân cảnh. Game chậm lại, một vòng khép dần quanh nút: bấm đúng nút trước khi vòng khép hết là được.
    /// MASH = bấm dồn J cho đầy vòng. Đếm theo thời gian thật.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class Qte : MonoBehaviour
    {
        static Qte s_host;
        Action<bool> _done;
        float _left, _total;
        int _count;
        bool _live;

        /// <summary>Nút đang chờ bấm (null = không có).</summary>
        public static Qte Current => s_host != null && s_host._live ? s_host : null;
        public string Key { get; private set; }
        public string Label { get; private set; }
        public bool Mash => Key == "MASH";
        /// <summary>Thời gian còn lại 1..0.</summary>
        public float Remaining => _total > 0f ? Mathf.Clamp01(_left / _total) : 0f;
        /// <summary>Đã bấm dồn được bao nhiêu 0..1.</summary>
        public float Filled => Mathf.Clamp01(_count / (float)StoryTuningSO.Current.mashCount);

        void OnEnable() => s_host = this;
        void OnDisable() { Cancel(); if (s_host == this) s_host = null; }

        public static void Begin(string key, string label, Action<bool> done)
        {
            Qte q = s_host;
            if (q == null) { done?.Invoke(true); return; }
            StoryTuningSO t = StoryTuningSO.Current;
            q.Key = key;
            q.Label = label;
            q._done = done;
            q._count = 0;
            q._total = q._left = q.Mash ? t.mashTime : t.qteTime;
            q._live = true;
            TimeScaleService.SetSlowMotion(t.qteSlow);
            AudioDirector.Play("qte_show", 0.8f, 0f);
        }

        public static void Cancel()
        {
            if (s_host == null || !s_host._live) return;
            s_host._live = false;
            s_host._done = null;
            TimeScaleService.ClearSlowMotion();
        }

        /// <summary>Bấm đúng nút (máy chơi thử và test gọi thẳng).</summary>
        public void Press()
        {
            if (!_live) return;
            _count++;
            if (Mash && _count < StoryTuningSO.Current.mashCount) { AudioDirector.Tone("qte_show", 1f + 0.09f * _count, 0.6f); return; }
            Finish(true);
        }

        void Update()
        {
            if (!_live || TimeScaleService.Paused) return;
            _left -= Mathf.Min(0.05f, Time.unscaledDeltaTime);
            bool hit = Key == "SPACE" ? GameInput.JumpPressed : Key == "SHIFT" ? GameInput.DashPressed : GameInput.Strike;
            if (hit) Press();
            else if (_left <= 0f) Finish(false);
        }

        void Finish(bool ok)
        {
            _live = false;
            TimeScaleService.ClearSlowMotion();
            AudioDirector.Play(ok ? "qte_hit" : "qte_miss", 0.9f, 0f);
            ChapterUI.QteResult(ok);
            Action<bool> d = _done;
            _done = null;
            d?.Invoke(ok);
        }
    }
}
