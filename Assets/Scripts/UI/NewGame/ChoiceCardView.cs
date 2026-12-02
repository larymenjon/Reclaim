using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Qualquer opção clicável do Novo Jogo com estados Padrão e Selecionado: cartões de mapa e de
    /// dificuldade, miniaturas de líder, cores e símbolos da bandeira.
    /// </summary>
    public class ChoiceCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image normalBorder;
        [SerializeField] private Image selectedBorder;
        [Tooltip("Brilho laranja em volta do cartão selecionado. Opcional.")]
        [SerializeField] private Image glow;
        [Tooltip("Gráfico que fica apagado quando a opção não está selecionada. Opcional.")]
        [SerializeField] private Graphic dimWhenIdle;
        [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.7f;

        public Button Button => button;

        public void SetSelected(bool selected)
        {
            if (normalBorder != null)
            {
                normalBorder.enabled = !selected;
            }

            if (selectedBorder != null)
            {
                selectedBorder.enabled = selected;
            }

            if (glow != null)
            {
                glow.enabled = selected;
            }

            if (dimWhenIdle != null)
            {
                Color color = dimWhenIdle.color;
                color.a = selected ? 1f : idleAlpha;
                dimWhenIdle.color = color;
            }
        }
    }
}
