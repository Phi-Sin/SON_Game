using UnityEngine;

namespace SON.Player
{
    /// <summary>Mũi tên định hướng 360° khi ngắm Tidal Bash (bản greybox: LineRenderer).</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class TidalBashView : MonoBehaviour
    {
        [SerializeField] OriMovementController controller;
        [Tooltip("Chiều dài mũi tên (u).")]
        [SerializeField, Min(0.1f)] float arrowLength = 3f;

        LineRenderer _line;

        void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.positionCount = 5;
            _line.useWorldSpace = true;
            _line.enabled = false;
            if (controller == null) controller = GetComponentInParent<OriMovementController>();
        }

        void LateUpdate()
        {
            TidalBash bash = controller != null ? controller.Bash : null;
            bool show = bash != null && bash.IsAiming && bash.Target != null;
            _line.enabled = show;
            if (!show) return;

            Vector3 origin = bash.Target.Position;
            Vector3 dir = bash.AimDirection;
            Vector3 tip = origin + dir * arrowLength;
            Vector3 side = new Vector3(-dir.y, dir.x, 0f) * 0.45f;
            Vector3 back = tip - dir * 0.6f;
            _line.SetPosition(0, origin);
            _line.SetPosition(1, tip);
            _line.SetPosition(2, back + side);
            _line.SetPosition(3, back - side);
            _line.SetPosition(4, tip);
        }
    }
}
