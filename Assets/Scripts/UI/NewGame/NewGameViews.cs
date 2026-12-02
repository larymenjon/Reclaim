using System;
using System.Collections.Generic;
using Reclaim.UI.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Referências das peças do Novo jogo do redesign. São classes simples serializadas dentro do
    /// NewGameWizard, montadas pela ferramenta Reclaim > Criar Novo jogo do redesign.
    /// </summary>
    [Serializable]
    public class SelectableFrame
    {
        public Button button;
        public Image border;
        [Tooltip("Opcional: imagem que fica a 70% quando não está selecionada (miniatura do líder).")]
        public Image dimmed;
        public Sprite normalBorder;
        public Sprite selectedBorder;

        public void SetSelected(HudTheme theme, bool selected, Color normalColor)
        {
            if (border != null)
            {
                border.sprite = selected ? selectedBorder : normalBorder;
                border.color = selected ? theme.Selected : normalColor;
            }

            if (dimmed != null)
            {
                Color color = dimmed.color;
                color.a = selected ? 1f : 0.7f;
                dimmed.color = color;
            }
        }
    }

    /// <summary>Passo do assistente no topo (Líder, Colônia, Mapa, Dificuldade).</summary>
    [Serializable]
    public class WizardStepView
    {
        public Button button;
        public Image underline;
        public Image numberBorder;
        public TMP_Text number;
        public TMP_Text label;

        public void SetState(HudTheme theme, int stepIndex, int currentIndex)
        {
            bool current = stepIndex == currentIndex;
            bool done = stepIndex < currentIndex;
            if (underline != null) underline.color = current ? theme.Accent : done ? theme.Moss : theme.BorderSubtle;
            if (numberBorder != null) numberBorder.color = current || done ? theme.TextSecondary : theme.Border;
            Color text = current ? theme.TextPrimary : done ? theme.TextSecondary : theme.TextTertiary;
            if (number != null) number.color = text;
            if (label != null) label.color = text;
            if (button != null) button.interactable = done;
        }
    }

    /// <summary>Bloco "Habilidade" do Figma: rótulo, nome e descrição.</summary>
    [Serializable]
    public class AbilityView
    {
        public TMP_Text label;
        public TMP_Text title;
        public TMP_Text description;

        public void Show(string labelText, string titleText, string descriptionText)
        {
            if (label != null) label.text = labelText;
            if (title != null) title.text = titleText;
            if (description != null) description.text = descriptionText;
        }
    }

    /// <summary>Bandeira: tecido na cor escolhida e símbolo por cima.</summary>
    [Serializable]
    public class FlagView
    {
        public Image fabric;
        public Image symbol;

        public void Show(Color fabricColor, Sprite symbolSprite, Color symbolColor)
        {
            if (fabric != null) fabric.color = fabricColor;
            if (symbol == null) return;

            symbol.sprite = symbolSprite;
            symbol.color = symbolColor;
            symbol.enabled = symbolSprite != null;
        }
    }

    [Serializable]
    public class MapCardView
    {
        public SelectableFrame frame;
        public Image art;
        public GameObject badge;
        public TMP_Text badgeText;
        public TMP_Text title;
        public TMP_Text description;
        public TMP_Text wood;
        public TMP_Text scrap;
        public TMP_Text entrances;
        public TMP_Text contamination;

        public void Show(NewGameMapOption option)
        {
            CoverSprite.Apply(art, option.art);

            bool hasBadge = !string.IsNullOrWhiteSpace(option.badge);
            if (badge != null) badge.SetActive(hasBadge);
            if (badgeText != null) badgeText.text = option.badge;
            if (title != null) title.text = option.displayName;
            if (description != null) description.text = option.description;
            if (wood != null) wood.text = NewGameFormat.Multiplier(option.woodMultiplier);
            if (scrap != null) scrap.text = NewGameFormat.Multiplier(option.scrapMultiplier);
            if (entrances != null) entrances.text = option.hordeEntrances.ToString();
            if (contamination != null) contamination.text = $"{option.contaminationPercent}%";
        }
    }

    [Serializable]
    public class DifficultyCardView
    {
        public SelectableFrame frame;
        public Image[] skulls = new Image[3];
        public TMP_Text title;
        public TMP_Text description;
        public TMP_Text rules;

        public void Show(NewGameDifficultyOption option, HudTheme theme)
        {
            for (int i = 0; i < skulls.Length; i++)
            {
                if (skulls[i] != null)
                {
                    skulls[i].color = i < option.skulls ? theme.Critical : theme.TextTertiary;
                }
            }

            if (title != null) title.text = option.displayName;
            if (description != null) description.text = option.description;
            if (rules != null)
            {
                var lines = new List<string>();
                foreach (string rule in option.rules)
                {
                    if (!string.IsNullOrWhiteSpace(rule)) lines.Add($"· {rule}");
                }

                rules.text = string.Join("\n", lines);
            }
        }
    }

    /// <summary>Coluna "Resumo da partida", recalculada a cada escolha.</summary>
    [Serializable]
    public class SummaryView
    {
        public FlagView flag;
        public TMP_Text colonyName;
        public TMP_Text leaderAndMap;
        public TMP_Text families;
        public TMP_Text hope;
        public TMP_Text wood;
        public TMP_Text scrap;
        public TMP_Text foodDays;
        public TMP_Text waterDays;
        public TMP_Text firstHorde;
        public TMP_Text entrances;
        public Image[] riskSegments = new Image[5];
        public TMP_Text riskLabel;
        [Tooltip("Linha das etiquetas de bônus (verdes).")]
        public RectTransform buffRow;
        [Tooltip("Linha das etiquetas de penalidade (vermelhas).")]
        public RectTransform debuffRow;
        [Tooltip("Etiqueta modelo, desligada. É copiada para cada bônus e penalidade do líder.")]
        public Image tagTemplate;

        private readonly List<GameObject> _tags = new List<GameObject>();

        public void ShowRisk(HudTheme theme, int risk, string label)
        {
            Color color = risk <= 2 ? theme.Good : risk == 3 ? theme.Warning : theme.Critical;
            for (int i = 0; i < riskSegments.Length; i++)
            {
                if (riskSegments[i] != null) riskSegments[i].color = i < risk ? color : theme.BorderSubtle;
            }

            if (riskLabel != null)
            {
                riskLabel.text = label;
                riskLabel.color = color;
            }
        }

        public void ShowTags(HudTheme theme, string[] buffs, string[] debuffs)
        {
            for (int i = 0; i < _tags.Count; i++)
            {
                if (_tags[i] != null) UnityEngine.Object.Destroy(_tags[i]);
            }

            _tags.Clear();
            if (tagTemplate == null) return;

            AddTags(buffRow, buffs, theme.Good);
            AddTags(debuffRow, debuffs, theme.Critical);
        }

        private void AddTags(RectTransform row, string[] texts, Color color)
        {
            if (row == null || texts == null) return;

            foreach (string text in texts)
            {
                if (string.IsNullOrWhiteSpace(text)) continue;

                Image tag = UnityEngine.Object.Instantiate(tagTemplate, row);
                tag.gameObject.SetActive(true);
                tag.color = color;
                TMP_Text label = tag.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = text;
                    label.color = color;
                }

                _tags.Add(tag.gameObject);
            }
        }
    }

    /// <summary>Troca o sprite de uma imagem que cobre o quadro, mantendo a proporção da arte.</summary>
    public static class CoverSprite
    {
        public static void Apply(Image image, Sprite sprite)
        {
            if (image == null) return;

            image.sprite = sprite;
            image.enabled = sprite != null;
            AspectRatioFitter fitter = image.GetComponent<AspectRatioFitter>();
            if (fitter != null && sprite != null)
            {
                fitter.aspectRatio = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            }
        }
    }

    public static class NewGameFormat
    {
        public static string Multiplier(float value) =>
            "×" + value.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
