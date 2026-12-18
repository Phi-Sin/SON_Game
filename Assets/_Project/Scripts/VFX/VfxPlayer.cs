using UnityEngine;

namespace SON.VFX
{
    /// <summary>
    /// Phát một <see cref="VfxClipSO"/> trên SpriteRenderer, theo thời gian game (chậm lại khi Hitstop / slow-motion).
    /// Thuộc <see cref="VfxPool"/>: hết hiệu ứng thì tự trả về pool. Không cấp phát bộ nhớ khi chạy.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class VfxPlayer : MonoBehaviour
    {
        SpriteRenderer _renderer;
        VfxClipSO _clip;
        Transform _follow;
        Vector3 _followOffset;
        float _time;
        float _loopUntil;
        bool _stopping;
        int _stopCycle;

        /// <summary>Tăng mỗi lần được dùng lại, để <see cref="VfxHandle"/> cũ không dừng nhầm hiệu ứng mới.</summary>
        public int Generation { get; private set; }
        public bool Playing => _clip != null;
        public VfxClipSO Clip => _clip;
        public SpriteRenderer Renderer => Ensure();

        // pool tạo đối tượng ở trạng thái tắt nên Awake chưa chạy lúc Begin: lấy renderer khi cần
        SpriteRenderer Ensure() => _renderer != null ? _renderer : _renderer = GetComponent<SpriteRenderer>();

        internal void Begin(VfxClipSO clip, Vector3 position, bool flip, float loopDuration, Transform follow, Color tint, int sortingOrder)
        {
            Generation++;
            _clip = clip;
            _time = 0f;
            _stopping = false;
            _loopUntil = clip.loop ? (loopDuration > 0f ? loopDuration : float.PositiveInfinity) : 0f;
            _follow = follow;
            _followOffset = follow != null ? position - follow.position : Vector3.zero;
            transform.position = position;
            Ensure().flipX = flip;
            _renderer.color = tint;
            _renderer.sortingOrder = sortingOrder;
            _renderer.sprite = clip.frames[0];
            _renderer.enabled = true;
            gameObject.SetActive(true);
        }

        /// <summary>Dừng: hiệu ứng lặp chạy nốt vòng hiện tại rồi tắt; <paramref name="immediate"/> thì tắt ngay.</summary>
        public void Stop(bool immediate = false)
        {
            if (_clip == null) return;
            if (immediate || !_clip.loop) { Release(); return; }
            if (!_stopping) BeginStop((int)(_time * _clip.fps) / _clip.frames.Length);
        }

        void Update()
        {
            if (_clip == null) return;
            if (_follow != null)
            {
                if (!_follow.gameObject.activeInHierarchy) { Release(); return; }
                transform.position = _follow.position + _followOffset;
            }

            _time += Time.deltaTime;
            int n = _clip.frames.Length;
            int frame = (int)(_time * _clip.fps);
            if (_clip.loop)
            {
                int cycle = frame / n;
                if (!_stopping && _time >= _loopUntil) BeginStop(cycle);
                // dừng ở cuối vòng đang chạy cho khỏi giật
                if (_stopping && cycle > _stopCycle) { Release(); return; }
                frame -= cycle * n;
            }
            else if (frame >= n)
            {
                Release();
                return;
            }
            _renderer.sprite = _clip.frames[frame];
        }

        void BeginStop(int cycle)
        {
            _stopping = true;
            _stopCycle = cycle;
        }

        void Release()
        {
            _clip = null;
            _follow = null;
            _renderer.enabled = false;
            gameObject.SetActive(false);
            VfxPool.Return(this);
        }
    }

    /// <summary>Tham chiếu tới một hiệu ứng đang phát (để dừng hiệu ứng lặp như hào quang, trạng thái cháy).</summary>
    public readonly struct VfxHandle
    {
        readonly VfxPlayer _player;
        readonly int _generation;

        public VfxHandle(VfxPlayer player)
        {
            _player = player;
            _generation = player != null ? player.Generation : 0;
        }

        public bool IsPlaying => _player != null && _player.Playing && _player.Generation == _generation;

        public void Stop(bool immediate = false)
        {
            if (IsPlaying) _player.Stop(immediate);
        }
    }
}
