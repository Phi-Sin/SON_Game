using SON.Core;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// P2-01: ma trận Ngũ Hành theo đúng code mẫu spec §9.3. Luật nằm ở <see cref="Elements"/> (hàm thuần, O(1));
    /// asset này là điểm tham chiếu để thiết kế gắn vào quái/kỹ năng và để sau này có thể thay luật theo chế độ chơi.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Combat/ElementalMatrix")]
    public class ElementalMatrixSO : ScriptableObject
    {
        // Kiểm tra quan hệ Ngũ Hành tại runtime (O(1))
        public ElementRelation EvaluateAttack(ElementType attacker, ElementType defender) =>
            Elements.Evaluate(attacker, defender);

        // Vòng tròn Tương Sinh: Mộc->Hỏa->Thổ->Kim->Thủy->Mộc
        public bool IsSynergyTransition(ElementType previous, ElementType next) =>
            Elements.IsSynergyTransition(previous, next);
    }
}
