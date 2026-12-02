using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.Layout
{
    /// <summary>
    /// Filhos lado a lado, da esquerda para a direita, quebrando linha quando acaba a largura
    /// (o "flex-wrap" do Figma). Cada filho usa a própria largura e altura preferidas.
    /// </summary>
    [AddComponentMenu("Layout/Flow Layout Group")]
    public class FlowLayoutGroup : LayoutGroup
    {
        [SerializeField] private float spacingX = 8f;
        [SerializeField] private float spacingY = 8f;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(padding.horizontal, LayoutUtility.DefaultMaxSize, padding.horizontal, -1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            float height = Arrange(false);
            SetLayoutInputForAxis(height, LayoutUtility.DefaultMaxSize, height, -1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
            Arrange(true);
        }

        public override void SetLayoutVertical()
        {
            Arrange(true);
        }

        /// <summary>Posiciona os filhos (se apply) e devolve a altura total ocupada.</summary>
        private float Arrange(bool apply)
        {
            float maxWidth = rectTransform.rect.width - padding.horizontal;
            float x = 0f;
            float y = 0f;
            float rowHeight = 0f;

            for (int i = 0; i < rectChildren.Count; i++)
            {
                RectTransform child = rectChildren[i];
                float width = Mathf.Min(LayoutUtility.GetPreferredWidth(child), maxWidth);
                float height = LayoutUtility.GetPreferredHeight(child);

                if (x > 0f && x + width > maxWidth)
                {
                    x = 0f;
                    y += rowHeight + spacingY;
                    rowHeight = 0f;
                }

                if (apply)
                {
                    SetChildAlongAxis(child, 0, padding.left + x, width);
                    SetChildAlongAxis(child, 1, padding.top + y, height);
                }

                x += width + spacingX;
                rowHeight = Mathf.Max(rowHeight, height);
            }

            return padding.vertical + y + rowHeight;
        }
    }
}
