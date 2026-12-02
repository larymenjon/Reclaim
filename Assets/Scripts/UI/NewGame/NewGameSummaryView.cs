using System.Collections.Generic;
using Reclaim.Flow;
using Reclaim.Leaders;
using Reclaim.UI.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Coluna "Resumo da partida". Estoques = dificuldade × mapa, etiquetas = efeitos do líder,
    /// risco = 1 + risco da dificuldade + risco do mapa.
    /// </summary>
    public class NewGameSummaryView : MonoBehaviour
    {
        [SerializeField] private HudTheme theme;

        [Header("Colônia")]
        [SerializeField] private FlagView flag;
        [SerializeField] private TMP_Text colonyName;
        [SerializeField] private TMP_Text leaderAndMap;

        [Header("Valores iniciais")]
        [SerializeField] private TMP_Text families;
        [SerializeField] private TMP_Text hope;
        [SerializeField] private TMP_Text wood;
        [SerializeField] private TMP_Text scrap;
        [SerializeField] private TMP_Text foodDays;
        [SerializeField] private TMP_Text waterDays;
        [SerializeField] private TMP_Text firstHorde;
        [SerializeField] private TMP_Text entrances;

        [Header("Risco")]
        [SerializeField] private Image[] riskMarks;
        [SerializeField] private TMP_Text riskLabel;

        [Header("Efeitos do líder")]
        [Tooltip("Etiqueta modelo, desligada; uma cópia é feita para cada efeito.")]
        [SerializeField] private TagView tagTemplate;
        [SerializeField] private Transform tagContainer;

        private static readonly string[] RiskNames = { "Tranquilo", "Exigente", "Duro", "Brutal", "Impiedoso" };

        private readonly List<TagView> _tags = new List<TagView>();

        public void Show(NewGameDraft draft)
        {
            LeaderData leader = draft.LeaderData;
            NewGameMap map = draft.MapData;
            DifficultyDefinition difficulty = draft.DifficultyData;

            flag.Show(draft);
            colonyName.text = draft.ColonyName;
            leaderAndMap.text = $"{(leader != null ? leader.LeaderName : "?")} · {(map != null ? map.DisplayName : "?")}";

            if (difficulty != null && map != null)
            {
                families.text = difficulty.StartingFamilies.ToString();
                hope.text = difficulty.StartingHope.ToString();
                wood.text = Mathf.RoundToInt(difficulty.StartingWood * map.WoodMultiplier).ToString();
                scrap.text = Mathf.RoundToInt(difficulty.StartingScrap * map.ScrapMultiplier).ToString();
                foodDays.text = difficulty.FoodDays.ToString();
                waterDays.text = difficulty.WaterDays.ToString();
                firstHorde.text = difficulty.FirstHordeNight.ToString();
                entrances.text = map.HordeEntrances.ToString();
            }

            ShowRisk(draft.Risk);
            ShowTags(leader != null ? leader.Effects : System.Array.Empty<LeaderEffect>());
        }

        private void ShowRisk(int risk)
        {
            Color color = risk <= 2 ? theme.Good : risk == 3 ? theme.Warning : theme.Critical;
            for (int i = 0; i < riskMarks.Length; i++)
            {
                riskMarks[i].color = i < risk ? color : theme.BorderSubtle;
            }

            riskLabel.text = RiskNames[Mathf.Clamp(risk - 1, 0, RiskNames.Length - 1)];
            riskLabel.color = color;
        }

        private void ShowTags(LeaderEffect[] effects)
        {
            while (_tags.Count < effects.Length)
            {
                _tags.Add(Instantiate(tagTemplate, tagContainer));
            }

            for (int i = 0; i < _tags.Count; i++)
            {
                bool used = i < effects.Length;
                _tags[i].gameObject.SetActive(used);
                if (used)
                {
                    _tags[i].Show(effects[i].AsTag, effects[i].IsPenalty ? theme.Critical : theme.Good);
                }
            }
        }
    }
}
