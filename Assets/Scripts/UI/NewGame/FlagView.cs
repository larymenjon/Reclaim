using Reclaim.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Desenha uma FlagDesign: o tecido é pintado numa textura (recorte e campos de cor) e os símbolos
    /// são imagens por cima, posicionadas pelas âncoras para acompanhar qualquer tamanho.
    /// Só repinta quando o desenho muda.
    /// </summary>
    public class FlagView : MonoBehaviour
    {
        [SerializeField] private RawImage cloth;
        [Tooltip("Uma imagem por posição de símbolo, até FlagDesign.MaxSymbols.")]
        [SerializeField] private Image[] symbols;
        [Tooltip("Largura da textura do tecido em pixels; a altura segue a proporção 3:2.")]
        [SerializeField, Min(16)] private int textureWidth = 384;

        private Texture2D _texture;
        private string _shown;

        public void Show(NewGameDraft draft) => Show(draft.Flag, draft.Catalog);

        public void Show(FlagDesign design, NewGameCatalog catalog)
        {
            string key = design.Serialize();
            if (key == _shown && _texture != null)
            {
                return;
            }

            _shown = key;
            if (_texture == null)
            {
                _texture = FlagPainter.CreateTexture(textureWidth);
            }

            FlagPainter.Paint(_texture, design.Shape, design.Pattern, FlagPainter.FieldColors(design, catalog));
            cloth.texture = _texture;

            int slots = design.SymbolCount;
            for (int i = 0; i < symbols.Length; i++)
            {
                Image image = symbols[i];
                Sprite sprite = i < slots && i < FlagDesign.MaxSymbols ? catalog.FlagSymbol(design.Symbols[i]) : null;
                image.enabled = sprite != null;
                if (sprite == null)
                {
                    continue;
                }

                Rect box = FlagPatterns.SlotRect(design.Shape, design.Pattern, i);
                RectTransform rect = image.rectTransform;
                rect.anchorMin = box.min;
                rect.anchorMax = box.max;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                image.sprite = sprite;
                image.color = catalog.FlagColor(design.SymbolColors[i]);
            }
        }

        private void OnDestroy()
        {
            if (_texture != null)
            {
                Destroy(_texture);
            }
        }
    }
}
