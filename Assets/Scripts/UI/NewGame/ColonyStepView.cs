using System;
using Reclaim.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Passo 2 (02b · Colônia): nome da colônia e editor da bandeira, com prévia grande.
    /// O jogador escolhe o formato e o padrão; cada campo do padrão ganha uma cor e cada posição de
    /// símbolo ganha um ícone e uma cor. As abas dizem qual campo ou símbolo a paleta está pintando.
    /// </summary>
    public class ColonyStepView : NewGameStepView
    {
        private const int ThumbnailWidth = 72;

        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private FlagView flagPreview;

        [Header("Formato e padrão, na ordem dos enums")]
        [SerializeField] private ChoiceCardView[] shapeOptions;
        [SerializeField] private RawImage[] shapeThumbnails;
        [SerializeField] private ChoiceCardView[] patternOptions;
        [SerializeField] private RawImage[] patternThumbnails;

        [Header("Cores dos campos")]
        [SerializeField] private ChoiceCardView[] fieldTabs;
        [SerializeField] private TMP_Text[] fieldTabLabels;
        [SerializeField] private ChoiceCardView[] fieldColorOptions;
        [SerializeField] private Image[] fieldColorFills;

        [Header("Símbolos")]
        [SerializeField] private ChoiceCardView[] slotTabs;
        [SerializeField] private ChoiceCardView[] symbolColorOptions;
        [SerializeField] private Image[] symbolColorFills;
        [Tooltip("A primeira opção é \"sem símbolo\"; as outras seguem a ordem do catálogo.")]
        [SerializeField] private ChoiceCardView[] symbolOptions;
        [SerializeField] private Image[] symbolIcons;

        private Texture2D[] _shapeTextures;
        private Texture2D[] _patternTextures;
        private string _paintedThumbnails;
        private int _field;
        private int _slot;

        protected override void OnBind()
        {
            nameInput.characterLimit = NewGameDraft.MaxColonyNameLength;
            nameInput.text = Draft.ColonyName;
            nameInput.onEndEdit.AddListener(Draft.SetColonyName);
            nameInput.onValueChanged.AddListener(PreviewName);

            _shapeTextures = BindThumbnails(shapeOptions, shapeThumbnails, typeof(FlagShape), i => Draft.SetFlagShape((FlagShape)i));
            _patternTextures = BindThumbnails(patternOptions, patternThumbnails, typeof(FlagPattern), i => Draft.SetFlagPattern((FlagPattern)i));

            for (int i = 0; i < fieldTabs.Length; i++)
            {
                int index = i;
                fieldTabs[i].Button.onClick.AddListener(() => SelectField(index));
            }

            for (int i = 0; i < slotTabs.Length; i++)
            {
                int index = i;
                slotTabs[i].Button.onClick.AddListener(() => SelectSlot(index));
            }

            BindPalette(fieldColorOptions, fieldColorFills, color => Draft.SetFlagFieldColor(_field, color));
            BindPalette(symbolColorOptions, symbolColorFills, color => Draft.SetFlagSymbolColor(_slot, color));

            for (int i = 0; i < symbolOptions.Length; i++)
            {
                int symbol = i - 1;
                bool exists = symbol < Draft.Catalog.FlagSymbolCount;
                symbolOptions[i].gameObject.SetActive(exists);
                if (!exists)
                {
                    continue;
                }

                if (symbol >= 0)
                {
                    symbolIcons[i].sprite = Draft.Catalog.FlagSymbol(symbol);
                }

                symbolOptions[i].Button.onClick.AddListener(() => Draft.SetFlagSymbol(_slot, symbol));
            }
        }

        public override void Refresh()
        {
            FlagDesign flag = Draft.Flag;
            flagPreview.Show(Draft);
            PaintThumbnails(flag);

            // Campo ou símbolo que o novo padrão não tem volta para o primeiro.
            _field = Mathf.Min(_field, flag.FieldCount - 1);
            _slot = Mathf.Min(_slot, flag.SymbolCount - 1);

            Select(shapeOptions, (int)flag.Shape);
            Select(patternOptions, (int)flag.Pattern);

            for (int i = 0; i < fieldTabs.Length; i++)
            {
                bool used = i < flag.FieldCount;
                fieldTabs[i].gameObject.SetActive(used);
                fieldTabs[i].SetSelected(i == _field);
                if (used)
                {
                    fieldTabLabels[i].text = FlagPatterns.FieldName(flag.Pattern, i);
                }
            }

            for (int i = 0; i < slotTabs.Length; i++)
            {
                slotTabs[i].gameObject.SetActive(i < flag.SymbolCount && flag.SymbolCount > 1);
                slotTabs[i].SetSelected(i == _slot);
            }

            Select(fieldColorOptions, flag.FieldColors[_field]);
            Select(symbolColorOptions, flag.SymbolColors[_slot]);
            Select(symbolOptions, flag.Symbols[_slot] + 1);

            if (!nameInput.isFocused && nameInput.text != Draft.ColonyName)
            {
                nameInput.SetTextWithoutNotify(Draft.ColonyName);
            }
        }

        private void SelectField(int field)
        {
            _field = field;
            Refresh();
        }

        private void SelectSlot(int slot)
        {
            _slot = slot;
            Refresh();
        }

        private Texture2D[] BindThumbnails(ChoiceCardView[] options, RawImage[] images, Type values, Action<int> choose)
        {
            int count = Enum.GetValues(values).Length;
            var textures = new Texture2D[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                bool exists = i < count;
                options[i].gameObject.SetActive(exists);
                if (!exists)
                {
                    continue;
                }

                textures[i] = FlagPainter.CreateTexture(ThumbnailWidth);
                images[i].texture = textures[i];
                options[i].Button.onClick.AddListener(() => choose(index));
            }

            return textures;
        }

        private void BindPalette(ChoiceCardView[] options, Image[] fills, Action<int> choose)
        {
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                bool exists = i < Draft.Catalog.FlagColorCount;
                options[i].gameObject.SetActive(exists);
                if (exists)
                {
                    fills[i].color = Draft.Catalog.FlagColor(i);
                    options[i].Button.onClick.AddListener(() => choose(index));
                }
            }
        }

        /// <summary>
        /// Cada formato aparece com o padrão e as cores atuais, e cada padrão com o formato atual:
        /// o jogador vê o resultado antes de clicar.
        /// </summary>
        private void PaintThumbnails(FlagDesign flag)
        {
            string key = flag.Serialize();
            if (key == _paintedThumbnails)
            {
                return;
            }

            _paintedThumbnails = key;
            Color[] colors = FlagPainter.FieldColors(flag, Draft.Catalog);
            for (int i = 0; i < _shapeTextures.Length; i++)
            {
                if (_shapeTextures[i] != null)
                {
                    FlagPainter.Paint(_shapeTextures[i], (FlagShape)i, flag.Pattern, colors);
                }
            }

            for (int i = 0; i < _patternTextures.Length; i++)
            {
                if (_patternTextures[i] != null)
                {
                    FlagPainter.Paint(_patternTextures[i], flag.Shape, (FlagPattern)i, colors);
                }
            }
        }

        private static void Select(ChoiceCardView[] options, int selected)
        {
            for (int i = 0; i < options.Length; i++)
            {
                options[i].SetSelected(i == selected);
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

        private void OnDestroy()
        {
            DestroyAll(_shapeTextures);
            DestroyAll(_patternTextures);
        }

        private static void DestroyAll(Texture2D[] textures)
        {
            if (textures == null)
            {
                return;
            }

            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i] != null)
                {
                    Destroy(textures[i]);
                }
            }
        }
    }
}
