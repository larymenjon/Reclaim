using Reclaim.UI.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Indicador de um passo no topo do Novo Jogo (componente "Passo do assistente").
    /// Atual tem barra laranja, concluído tem barra musgo e pode ser clicado para voltar, futuro fica apagado.
    /// </summary>
    public class WizardStepView : MonoBehaviour
    {
        public enum State
        {
            Done,
            Current,
            Future
        }

        [SerializeField] private HudTheme theme;
        [SerializeField] private Button button;
        [SerializeField] private Image numberBorder;
        [SerializeField] private TMP_Text number;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image bar;

        public Button Button => button;

        public void SetState(State state)
        {
            bool future = state == State.Future;
            Color text = future ? theme.TextTertiary : theme.TextPrimary;
            number.color = text;
            label.color = text;
            numberBorder.color = future ? theme.Border : theme.TextSecondary;
            bar.color = state == State.Current ? theme.Accent : state == State.Done ? theme.Moss : theme.BorderSubtle;

            if (button != null)
            {
                button.interactable = state == State.Done;
            }
        }
    }
}
