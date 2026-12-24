using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Một cánh tay của boss: hai khúc gập theo vị trí cổ tay (IK hai khớp), đầu tay là nắm đấm hoặc bàn tay xòe.
    /// Boss chỉ đặt <see cref="Wrist"/>; tay dài hơn tầm với một chút thì giãn ra. Nắm đấm nằm yên trên sàn là một bệ đứng được.
    /// </summary>
    public class ColossusArm : MonoBehaviour
    {
        [SerializeField] int side = 1;
        [SerializeField] Transform shoulder, upper, fore, fist, palm;
        [SerializeField] SpriteRenderer[] hands;
        [SerializeField] BoxCollider top;
        [SerializeField] Transform grip;
        [SerializeField] float upperLength = 10.6f, foreLength = 12.6f;

        /// <summary>Cổ tay, tọa độ thế giới.</summary>
        public Vector2 Wrist { get; set; }
        public float HandTilt { get; set; }
        public int Side => side;
        public Vector2 Shoulder => shoulder.position;
        public float Reach => upperLength + foreLength;
        int _order;

        public void Configure(int s, Transform sh, Transform u, Transform f, Transform fi, Transform pa, SpriteRenderer[] h, BoxCollider t, Transform g) { side = s; shoulder = sh; upper = u; fore = f; fist = fi; palm = pa; hands = h; top = t; grip = g; }

        void Awake() { _order = hands[0].sortingOrder; Open(false); Ride(false); }

        public void Open(bool on) { fist.gameObject.SetActive(!on); palm.gameObject.SetActive(on); }

        /// <summary>Cho đứng lên mu nắm đấm (chỉ lúc nắm đấm nằm yên).</summary>
        public void Ride(bool on) { if (top.enabled != on) top.enabled = on; }

        /// <summary>Bàn tay cày dưới mặt sàn thì vẽ sau lớp đất.</summary>
        public void Behind(bool on) { for (int i = 0; i < hands.Length; i++) hands[i].sortingOrder = on ? SortOrder.Terrain - 2 : _order; }

        public void Pose()
        {
            Vector2 s = shoulder.position, d = Wrist - s;
            float len = Mathf.Max(d.magnitude, 0.5f), full = (upperLength + foreLength) * 0.995f, stretch = Mathf.Max(1f, len / full);
            float a = upperLength * stretch, b = foreLength * stretch;
            d /= len;
            len = Mathf.Clamp(len, Mathf.Abs(a - b) + 0.1f, a + b);
            float along = (a * a - b * b + len * len) / (2f * len), out_ = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector2 n = new Vector2(-d.y, d.x) * side;   // khuỷu tay luôn gập ra ngoài và lên trên
            Vector2 e = s + d * along + n * out_;
            Aim(upper, s, e - s, stretch);
            Aim(fore, e, Wrist - e, stretch);
            Transform hand = fist.gameObject.activeSelf ? fist : palm;
            hand.SetPositionAndRotation(new Vector3(Wrist.x, Wrist.y, hand.position.z), Quaternion.Euler(0f, 0f, HandTilt));
            // chỗ gắn điểm yếu trên mu bàn tay, đi theo cả nắm đấm lẫn bàn tay xòe
            grip.position = hand.TransformPoint(new Vector3(0f, hand == fist ? -4.4f : -4.8f, -0.3f));
        }

        void Aim(Transform t, Vector2 at, Vector2 dir, float stretch)
        {
            t.SetPositionAndRotation(new Vector3(at.x, at.y, t.position.z), Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f));
            t.localScale = new Vector3(side, stretch, 1f);
        }
    }
}
