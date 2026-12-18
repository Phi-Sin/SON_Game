using NUnit.Framework;
using SON.World;
using UnityEngine;

namespace SON.Tests
{
    public class CameraWorldTests
    {
        [Test]
        public void Framing_Fov30AtDistance63_Shows960x540At16PPU()
        {
            Vector2 half = CameraFraming.HalfExtents(63f, 30f, 16f / 9f);
            Assert.That(half.y * 2f * 16f, Is.EqualTo(540f).Within(1f), "cao ~540 px");
            Assert.That(half.x * 2f * 16f, Is.EqualTo(960f).Within(2f), "rộng ~960 px");
        }

        [Test]
        public void Confine_KeepsViewInsideRoom()
        {
            var room = Rect.MinMaxRect(0f, 0f, 200f, 60f);
            Vector2 half = new Vector2(30f, 17f);
            Rect r = CameraFraming.ConfineRect(room, half);
            Assert.That(r.xMin, Is.EqualTo(30f));
            Assert.That(r.xMax, Is.EqualTo(170f));
            Assert.That(r.yMin, Is.EqualTo(17f));
            Assert.That(r.yMax, Is.EqualTo(43f));
        }

        [Test]
        public void Confine_RoomSmallerThanViewCentersCamera()
        {
            var room = Rect.MinMaxRect(0f, 0f, 40f, 20f);
            Rect r = CameraFraming.ConfineRect(room, new Vector2(30f, 17f));
            Assert.That(r.width, Is.EqualTo(0f));
            Assert.That(r.center, Is.EqualTo(new Vector2(20f, 10f)));
        }

        [Test]
        public void Vista_ZoomOutWithinSpecRange()
        {
            var go = new GameObject("vista");
            var v = go.AddComponent<VistaZoneTrigger>();
            v.Configure(new Rect(0f, 0f, 10f, 10f), 0.5f);
            Assert.That(v.ZoomOut, Is.EqualTo(0.35f), "spec: lùi 25–35%");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void DepthTable_MatchesSpec82()
        {
            var t = ScriptableObject.CreateInstance<ParallaxDepthTableSO>();
            float Z(ParallaxGroup g) { t.TryGet(g, out var e); return e.z; }
            Assert.That(Z(ParallaxGroup.Sky), Is.EqualTo(120f));
            Assert.That(Z(ParallaxGroup.Clouds), Is.EqualTo(95f));
            Assert.That(Z(ParallaxGroup.Far), Is.EqualTo(65f));
            Assert.That(Z(ParallaxGroup.Mid), Is.EqualTo(35f));
            Assert.That(Z(ParallaxGroup.Valley), Is.EqualTo(15f));
            Assert.That(Z(ParallaxGroup.Midwall), Is.InRange(-2f, 6f), "midwall trong dải chơi Z −2 → +6");
            Assert.That(Z(ParallaxGroup.Nearwall), Is.InRange(-10f, -6f));
            Object.DestroyImmediate(t);
        }
    }
}
