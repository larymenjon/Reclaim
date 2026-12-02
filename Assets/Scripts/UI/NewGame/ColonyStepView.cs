using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Passo 2 (02b · Colônia): nome da colônia, cor e símbolo da bandeira, com prévia grande.
    /// </summary>
    public class ColonyStepView : NewGameStepView
    {
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private FlagView flagPreview;

        [Header("Opções, na ordem do catálogo")]
        [SerializeField] private ChoiceCardView[] colorOptions;
        [SerializeField] private Image[] colorFills;
        [SerializeField] private ChoiceCardView[] symbolOptions;
        [SerializeField] private Image[] symbolIcons;

        protected override void OnBind()
        {
            nameInput.characterLimit = NewGameDraft.MaxColonyNameLength;
            nameInput.text = Draft.ColonyName;
            nameInput.onEndEdit.AddListener(Draft.SetColonyName);
            nameInput.onValueChanged.AddListener(PreviewName);

            for (int i = 0; i < colorOptions.Length; i++)
            {
                int index = i;
                bool exists = i < Draft.Catalog.FlagColorCount;
                colorOptions[i].gameObject.SetActive(exists);
                if (exists)
                {
                    colorFills[i].color = Draft.Catalog.FlagColor(i);
                    colorOptions[i].Button.onClick.AddListener(() => Draft.SetFlagColor(index));
                }
            }

            for (int i = 0; i < symbolOptions.Length; i++)
            {
                int index = i;
                bool exists = i < Draft.Catalog.FlagSymbolCount;
                symbolOptions[i].gameObject.SetActive(exists);
                if (exists)
                {
                    symbolIcons[i].sprite = Draft.Catalog.FlagSymbol(i);
                    symbolOptions[i].Button.onClick.AddListener(() => Draft.SetFlagSymbol(index));
                }
            }
        }

        public override void Refresh()
        {
            flagPreview.Show(Draft);

            for (int i = 0; i < colorOptions.Length; i++)
            {
                colorOptions[i].SetSelected(i == Draft.FlagColor);
            }

            for (int i = 0; i < symbolOptions.Length; i++)
            {
                symbolOptions[i].SetSelected(i == Draft.FlagSymbol);
            }

            if (!nameInput.isFocused && nameInput.text != Draft.ColonyName)
            {
                nameInput.SetTextWithoutNotify(Draft.ColonyName);
            }
        }

        /// <summary>O resumo acompanha a digitação sem esperar o campo perder o foco.</summary>
        private void PreviewName(string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                Draft.SetColonyName(value);
            }
        }
    }
}
