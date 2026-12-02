using Reclaim.Calendar;
using Reclaim.Flow;
using Reclaim.Gameplay;
using Reclaim.Input;
using Reclaim.UI.Menus;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Reclaim.UI.Hud
{
    /// <summary>
    /// Menu de pausa do Figma (05a) e o diálogo de sair (05e). Abre com Esc ou com o ◆ Menu da doca e
    /// para o tempo; Continuar ou Esc voltam na velocidade de antes. Salvar, Carregar, Opções e Controles
    /// ficam apagados enquanto o jogo não tem save nem tela de opções.
    /// O Esc só abre a pausa se nenhum painel aberto nem o modo de construção usou o aperto antes
    /// (PointerInput.ConsumeEscape). Por isso a abertura fica no LateUpdate, depois de todos.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class PauseMenuView : MonoBehaviour
    {
        private enum ExitTarget
        {
            Menu,
            Desktop
        }

        public static PauseMenuView Instance { get; private set; }

        [SerializeField] private SimulationClock clock;
        [SerializeField] private ToolModeController tools;
        [SerializeField] private GameObject window;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private TMP_Text saveNote;
        [SerializeField] private Button menuButton;
        [SerializeField] private string menuSceneName = "Menu";

        [Header("Itens, de cima para baixo")]
        [SerializeField] private MenuItemView continueItem;
        [SerializeField] private MenuItemView saveItem;
        [SerializeField] private MenuItemView loadItem;
        [SerializeField] private MenuItemView optionsItem;
        [SerializeField] private MenuItemView controlsItem;
        [SerializeField] private MenuItemView exitToMenuItem;
        [SerializeField] private MenuItemView exitGameItem;

        [Header("Diálogo de confirmação")]
        [SerializeField] private GameObject dialog;
        [SerializeField] private TMP_Text dialogTitle;
        [SerializeField] private TMP_Text dialogText;
        [SerializeField] private Button dialogCancel;
        [SerializeField] private Button dialogSaveAndExit;
        [SerializeField] private Button dialogConfirm;
        [SerializeField] private TMP_Text dialogConfirmLabel;

        private MenuItemView[] _items;
        private int _activeIndex = -1;
        private bool _pausedHere;
        private ExitTarget _exitTarget;
        private Behaviour[] _blockedWhileOpen;

        public bool IsOpen => window != null && window.activeSelf;

        private bool IsDialogOpen => dialog != null && dialog.activeSelf;

        private void Awake()
        {
            Instance = this;
            _items = new[] { continueItem, saveItem, loadItem, optionsItem, controlsItem, exitToMenuItem, exitGameItem };
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].Hovered += Activate;
                _items[i].Clicked += Confirm;
            }

            // Sem save em arquivo nem tela de opções no alpha.
            saveItem.SetInteractable(false);
            loadItem.SetInteractable(false);
            optionsItem.SetInteractable(false);
            controlsItem.SetInteractable(false);

            if (menuButton != null)
            {
                menuButton.interactable = true;
                menuButton.onClick.AddListener(Toggle);
            }

            dialogCancel.onClick.AddListener(CloseDialog);
            dialogConfirm.onClick.AddListener(ConfirmExit);
            dialogSaveAndExit.interactable = false;

            _blockedWhileOpen = new Behaviour[]
            {
                FindAnyObjectByType<CameraController>(),
                FindAnyObjectByType<InputHandler>()
            };

            dialog.SetActive(false);
            window.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            if (PointerInput.ConsumeEscape())
            {
                if (IsDialogOpen)
                {
                    CloseDialog();
                }
                else
                {
                    Close();
                }

                return;
            }

            bool enter = PointerInput.KeyPressedThisFrame(Key.Enter) || PointerInput.KeyPressedThisFrame(Key.NumpadEnter);
            if (IsDialogOpen)
            {
                if (enter)
                {
                    ConfirmExit();
                }

                return;
            }

            if (PointerInput.KeyPressedThisFrame(Key.DownArrow) || PointerInput.KeyPressedThisFrame(Key.S))
            {
                SetActive(NextInteractable(_activeIndex, 1));
            }
            else if (PointerInput.KeyPressedThisFrame(Key.UpArrow) || PointerInput.KeyPressedThisFrame(Key.W))
            {
                SetActive(NextInteractable(_activeIndex, -1));
            }
            else if (enter && _activeIndex >= 0)
            {
                Run(_items[_activeIndex]);
            }
        }

        private void LateUpdate()
        {
            if (IsOpen || !PointerInput.ConsumeEscape())
            {
                return;
            }

            // Com uma construção ou estrada na mão, o primeiro Esc só larga a ferramenta.
            if (tools != null && tools.CurrentMode != GameMode.None)
            {
                tools.EnterIdleMode();
                return;
            }

            Open();
        }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            _pausedHere = clock != null && !clock.IsPaused;
            if (_pausedHere)
            {
                clock.Pause();
            }

            subtitle.text = BuildSubtitle();
            saveNote.text = "Ainda não há save neste alpha: sair perde o progresso";
            dialog.SetActive(false);
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            SetBlocked(true);
            SetActive(0);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            dialog.SetActive(false);
            window.SetActive(false);
            SetBlocked(false);
            if (_pausedHere && clock != null && clock.IsPaused)
            {
                clock.Resume();
            }

            _pausedHere = false;
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private string BuildSubtitle()
        {
            string city = NewGameSettings.CityName;
            if (clock == null)
            {
                return city;
            }

            CalendarDate date = clock.CurrentDate;
            return $"{city}{HudFormat.Separator}{HudFormat.Date(date)}{HudFormat.Separator}{HudFormat.SeasonName(date.Season)}";
        }

        private void Activate(MenuItemView item) => SetActive(System.Array.IndexOf(_items, item));

        private void Confirm(MenuItemView item)
        {
            Activate(item);
            Run(item);
        }

        private void Run(MenuItemView item)
        {
            if (!item.Interactable)
            {
                return;
            }

            if (item == continueItem)
            {
                Close();
            }
            else if (item == exitToMenuItem)
            {
                OpenDialog(ExitTarget.Menu);
            }
            else if (item == exitGameItem)
            {
                OpenDialog(ExitTarget.Desktop);
            }
        }

        private void OpenDialog(ExitTarget target)
        {
            _exitTarget = target;
            dialogTitle.text = target == ExitTarget.Menu ? "Sair sem salvar?" : "Fechar o jogo sem salvar?";
            dialogText.text = "O jogo ainda não tem save. Tudo o que aconteceu nesta colônia será perdido.";
            dialogConfirmLabel.text = target == ExitTarget.Menu ? "Sair sem salvar" : "Fechar sem salvar";
            dialog.SetActive(true);
            dialog.transform.SetAsLastSibling();
        }

        private void CloseDialog() => dialog.SetActive(false);

        private void ConfirmExit()
        {
            dialog.SetActive(false);
            if (_exitTarget == ExitTarget.Menu)
            {
                // O SimulationClock volta o timeScale para 1 quando a cena é descarregada.
                SceneManager.LoadScene(menuSceneName);
                return;
            }

            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void SetActive(int index)
        {
            if (index < 0)
            {
                return;
            }

            _activeIndex = index;
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].SetActive(i == _activeIndex);
            }
        }

        private int NextInteractable(int from, int direction)
        {
            for (int step = 1; step <= _items.Length; step++)
            {
                int index = ((from + direction * step) % _items.Length + _items.Length) % _items.Length;
                if (_items[index].Interactable)
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>Câmera e atalhos do mapa (girar, desfazer) param enquanto o menu está aberto.</summary>
        private void SetBlocked(bool blocked)
        {
            for (int i = 0; i < _blockedWhileOpen.Length; i++)
            {
                if (_blockedWhileOpen[i] != null)
                {
                    _blockedWhileOpen[i].enabled = !blocked;
                }
            }
        }
    }
}
