using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Reclaim.UI.Menus
{
    /// <summary>
    /// Ações do menu principal. "Carregar" fica desabilitado enquanto não houver save:
    /// o sistema de save em arquivo ainda não existe no alpha.
    /// </summary>
    public class MenuManager : MonoBehaviour
    {
        [Header("Scenes")]
        [SerializeField] private string newGameSceneName = "NewGameSetup";
        [SerializeField] private string loadGameSceneName = "Loading";

        [Header("Load Game")]
        [SerializeField] private string saveExistsPlayerPrefsKey = "reclaim.save.exists";
        [Tooltip("Texto curto do último save, como \"Greenday · Dia 32\". Vazio esconde o detalhe do Continuar.")]
        [SerializeField] private string saveSummaryPlayerPrefsKey = "reclaim.save.summary";
        [SerializeField] private Button loadGameButton;

        [Header("Options")]
        [SerializeField] private GameObject optionsPanel;

        [Header("Credits")]
        [SerializeField] private GameObject creditsPanel;

        public bool HasSaveData => PlayerPrefs.GetInt(saveExistsPlayerPrefsKey, 0) == 1;

        public string SaveSummary => HasSaveData ? PlayerPrefs.GetString(saveSummaryPlayerPrefsKey, string.Empty) : string.Empty;

        private void Start()
        {
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }

            if (creditsPanel != null)
            {
                creditsPanel.SetActive(false);
            }

            if (loadGameButton != null)
            {
                loadGameButton.interactable = HasSaveData;
            }
        }

        public void NewGame()
        {
            SceneManager.LoadScene(newGameSceneName);
        }

        public void LoadGame()
        {
            if (!HasSaveData)
            {
                Debug.LogWarning("[MenuManager] Nenhum save encontrado.", this);
                return;
            }

            SceneManager.LoadScene(loadGameSceneName);
        }

        /// <summary>Continua o último save. Enquanto não existe save em arquivo, faz o mesmo que Carregar.</summary>
        public void ContinueGame()
        {
            LoadGame();
        }

        public void OpenCredits()
        {
            if (creditsPanel == null)
            {
                Debug.LogWarning("[MenuManager] Painel de créditos não configurado.", this);
                return;
            }

            creditsPanel.SetActive(true);
        }

        public void OpenOptions()
        {
            if (optionsPanel == null)
            {
                Debug.LogWarning("[MenuManager] Painel de opções não configurado.", this);
                return;
            }

            SetOptionsVisible(true);
        }

        public void CloseOptions()
        {
            SetOptionsVisible(false);
        }

        public void ToggleOptions()
        {
            if (optionsPanel == null)
            {
                return;
            }

            optionsPanel.SetActive(!optionsPanel.activeSelf);
        }

        public void ExitGame()
        {
            Application.Quit();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void SetOptionsVisible(bool isVisible)
        {
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(isVisible);
            }
        }
    }
}
