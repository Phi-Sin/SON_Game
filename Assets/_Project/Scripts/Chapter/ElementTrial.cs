using System;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Cách chinh phục riêng của một nguyên tố. Bệ ấn gọi <see cref="Begin"/>; vượt qua thì nguyên tố mới được trao.
    /// Kim = rèn theo nhịp búa. Các chương sau thêm lớp con: Mộc gieo trồng, Thổ trụ vững, Thủy thuận dòng, Hỏa chịu lửa.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public abstract class ElementTrial : MonoBehaviour
    {
        Action _won;
        /// <summary>Thử thách đang diễn ra (null = không có).</summary>
        public static ElementTrial Current { get; private set; }
        /// <summary>Ngay lúc này mà bấm thì đúng (máy chơi thử và test dùng).</summary>
        public abstract bool Perfect { get; }

        public void Begin(Action won)
        {
            if (Current != null) return;
            Current = this;
            _won = won;
            PlayerControl.Set(ControlLock.Cutscene, true);
            OnBegin();
        }

        protected abstract void OnBegin();
        protected abstract void OnEnd();

        protected void Finish(bool won)
        {
            if (Current != this) return;
            Current = null;
            PlayerControl.Set(ControlLock.Cutscene, false);
            ChapterUI.Hint(this, null);
            OnEnd();
            Action done = _won;
            _won = null;
            if (won) done?.Invoke();
        }

        protected virtual void OnDisable() => Finish(false);
    }
}
