using System;
using System.Linq;
using Reclaim.Flow;
using Reclaim.UI.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>Passo 4 (02d · Dificuldade): um cartão por dificuldade e a caixa do modo Sandbox.</summary>
    public class DifficultyStepView : NewGameStepView
    {
        [Serializable]
        public class DifficultyCard
        {
            public ChoiceCardView choice;
            public Image[] skulls;
            public TMP_Text title;
            public TMP_Text description;
            public TMP_Text rules;

            public void Show(DifficultyDefinition difficulty, HudTheme theme)
            {
                for (int i = 0; i < skulls.Length; i++)
                {
                    skulls[i].color = i < difficulty.Level ? theme.Critical : theme.TextTertiary;
                }

                title.text = difficulty.DisplayName;
                description.text = difficulty.Description;
                string[] lines = (difficulty.Rules ?? string.Empty)
                    .Split('\n')
                    .Where(line => !string.IsNullOrWhiteSpace(line))
                    .Select(line => $"· {line.Trim()}")
                    .ToArray();
                rules.text = string.Join("\n", lines);
            }
        }

        [SerializeField] private HudTheme theme;
        [SerializeField] private DifficultyCard[] cards;
        [SerializeField] private Button sandboxToggle;
        [SerializeField] private Image sandboxCheck;

        protected override void OnBind()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                DifficultyDefinition difficulty = i < Draft.Catalog.DifficultyCount ? Draft.Catalog.Difficulty(i) : null;
                cards[i].choice.gameObject.SetActive(difficulty != null);
                if (difficulty == null)
                {
                    continue;
                }

                cards[i].Show(difficulty, theme);
                cards[i].choice.Button.onClick.AddListener(() => Draft.SetDifficulty(index));
            }

            sandboxToggle.onClick.AddListener(() => Draft.SetSandbox(!Draft.Sandbox));
        }

        public override void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].choice.SetSelected(i == Draft.Difficulty);
            }

            sandboxCheck.enabled = Draft.Sandbox;
        }
    }
}
