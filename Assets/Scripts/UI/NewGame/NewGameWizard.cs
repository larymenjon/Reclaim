using Reclaim.Flow;
using Reclaim.Input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Assistente de Novo Jogo do redesign: Líder, Colônia, Mapa e Dificuldade, com o resumo à direita.
    /// Voltar no primeiro passo vai ao Menu; Começar no último salva as escolhas e abre o Loading.
    /// Esc volta um passo.
    /// </summary>
    public class NewGameWizard : MonoBehaviour
    {
        [SerializeField] private NewGameCatalog catalog;
        [SerializeField] private NewGameStepView[] steps;
        [SerializeField] private WizardStepView[] indicators;
        [SerializeField] private NewGameSummaryView summary;

        [Header("Rodapé")]
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backLabel;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;

        [Header("Cenas")]
        [SerializeField] private string menuSceneName = "Menu";
        [SerializeField] private string startSceneName = "Loading";

        private NewGameDraft _draft;
        private int _current;

        private void Start()
        {
            if (catalog == null || steps == null || steps.Length == 0)
            {
                Debug.LogError("[NewGameWizard] Catálogo ou passos não configurados.", this);
                enabled = false;
                return;
            }

            _draft = new NewGameDraft(catalog);
            foreach (NewGameStepView step in steps)
            {
                step.Bind(_draft);
            }

            _draft.Changed += Redraw;
            backButton.onClick.AddListener(Back);
            nextButton.onClick.AddListener(Next);
            for (int i = 0; i < indicators.Length; i++)
            {
                int index = i;
                if (indicators[i].Button != null)
                {
                    indicators[i].Button.onClick.AddListener(() => GoTo(index));
                }
            }

            GoTo(0);
        }

        private void OnDestroy()
        {
            if (_draft != null)
            {
                _draft.Changed -= Redraw;
            }
        }

        private void Update()
        {
            if (IsTyping())
            {
                return;
            }

            if (PointerInput.KeyPressedThisFrame(Key.Escape))
            {
                Back();
                return;
            }

            steps[_current].HandleKeyboard();
        }

        public void Back()
        {
            if (_current == 0)
            {
                SceneManager.LoadScene(menuSceneName);
                return;
            }

            GoTo(_current - 1);
        }

        public void Next()
        {
            if (_current < steps.Length - 1)
            {
                GoTo(_current + 1);
                return;
            }

            _draft.Save();
            SceneManager.LoadScene(startSceneName);
        }

        private void GoTo(int index)
        {
            _current = Mathf.Clamp(index, 0, steps.Length - 1);
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i].gameObject.SetActive(i == _current);
            }

            for (int i = 0; i < indicators.Length; i++)
            {
                indicators[i].SetState(i < _current ? WizardStepView.State.Done
                    : i == _current ? WizardStepView.State.Current : WizardStepView.State.Future);
            }

            backLabel.text = _current == 0 ? "Menu" : "Voltar";
            nextLabel.text = _current == steps.Length - 1 ? "Começar" : "Próximo";
            Redraw();
        }

        private static bool IsTyping()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
        }

        private void Redraw()
        {
            steps[_current].Refresh();
            summary.Show(_draft);
        }
    }
}
