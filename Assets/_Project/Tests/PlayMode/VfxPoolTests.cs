using System.Collections;
using NUnit.Framework;
using SON.VFX;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P2-09: pool hiệu ứng phát đủ khung rồi tự trả về; hiệu ứng lặp dừng được; số sát thương không tạo thêm khi đủ pool.</summary>
    public class VfxPoolTests
    {
        Texture2D _tex;
        VfxClipSO _clip;

        [SetUp]
        public void SetUp()
        {
            _tex = new Texture2D(8, 8);
            _clip = ScriptableObject.CreateInstance<VfxClipSO>();
            _clip.frames = new Sprite[4];
            for (int i = 0; i < 4; i++) _clip.frames[i] = Sprite.Create(_tex, new Rect(0, 0, 8, 8), Vector2.zero, 16f);
            _clip.fps = 20f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var s in _clip.frames) Object.Destroy(s);
            Object.Destroy(_clip);
            Object.Destroy(_tex);
        }

        [UnityTest]
        public IEnumerator OneShot_PlaysThenReturnsToPool()
        {
            VfxHandle h = VfxPool.Play(_clip, new Vector3(1f, 2f, 0f), true);
            Assert.That(h.IsPlaying, Is.True);
            int free = VfxPool.Free;
            yield return new WaitForSeconds(_clip.Duration + 0.1f);
            Assert.That(h.IsPlaying, Is.False, "4 khung @20 fps = 0.2 s");
            Assert.That(VfxPool.Free, Is.EqualTo(free + 1));
        }

        [UnityTest]
        public IEnumerator Loop_RunsUntilStoppedAndReusesPlayers()
        {
            _clip.loop = true;
            VfxHandle h = VfxPool.Play(_clip, Vector3.zero);
            yield return new WaitForSeconds(0.5f);
            Assert.That(h.IsPlaying, Is.True, "lặp tới khi dừng");
            h.Stop(true);
            Assert.That(h.IsPlaying, Is.False);
            int created = VfxPool.Created;
            for (int i = 0; i < 10; i++) VfxPool.Play(_clip, Vector3.zero, false, 0.1f);
            Assert.That(VfxPool.Created, Is.EqualTo(created), "dùng lại đối tượng có sẵn trong pool");
            yield return new WaitForSeconds(0.5f);
        }
    }
}
