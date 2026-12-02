using Reclaim.Flow;
using Reclaim.Leaders;
using Reclaim.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.Hud
{
    /// <summary>
    /// "Painel do líder" do Figma: retrato do líder escolhido no Novo Jogo e as barras de saúde, fome e esperança
    /// da colônia. A fome aparece como barriga cheia (barra cheia = ninguém com fome). Só exibe dados.
    /// </summary>
    public class LeaderPanelView : MonoBehaviour
    {
        [SerializeField] private ColonySimulation simulation;
        [SerializeField] private NewGameCatalog catalog;

        [Header("Retrato")]
        [SerializeField] private Image portrait;

        [Header("Barras (Image Filled)")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Image hungerFill;
        [SerializeField] private Image hopeFill;

        private void Awake()
        {
            if (simulation == null)
            {
                Debug.LogError("[LeaderPanelView] ColonySimulation não configurada.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            LeaderData leader = catalog != null ? catalog.Leader(NewGameSettings.GetLeaderIndex(catalog.DefaultLeader)) : null;
            bool hasPortrait = leader != null && leader.Portrait != null;
            portrait.enabled = hasPortrait;
            if (hasPortrait)
            {
                portrait.sprite = leader.Portrait;
            }
        }

        private void OnEnable()
        {
            simulation.OnStateUpdated += HandleStateUpdated;
        }

        private void OnDisable()
        {
            simulation.OnStateUpdated -= HandleStateUpdated;
        }

        private void HandleStateUpdated(ColonySnapshot snapshot)
        {
            healthFill.fillAmount = Mathf.Clamp01(snapshot.AverageFamilyHealth / 100f);
            hungerFill.fillAmount = Mathf.Clamp01(1f - simulation.Families.GetAverageHunger() / 100f);
            hopeFill.fillAmount = Mathf.Clamp01(snapshot.GlobalHope / 100f);
        }
    }
}
