using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.World
{
    /// <summary>
    /// Peças de UI montadas por código para os painéis do mundo (construção, pesquisa, morador),
    /// nas cores do design system do Figma e com a fonte Barlow da HUD quando ela está carregada.
    /// </summary>
    public static class RuntimeUiKit
    {
        public static readonly Color Panel = new Color32(0x19, 0x1A, 0x17, 0xF2);
        public static readonly Color PanelRaised = new Color32(0x24, 0x25, 0x21, 0xFF);
        public static readonly Color Border = new Color32(0x44, 0x45, 0x3E, 0xFF);
        public static readonly Color TextPrimary = new Color32(0xEC, 0xE7, 0xDA, 0xFF);
        public static readonly Color TextSecondary = new Color32(0xB3, 0xAE, 0x9F, 0xFF);
        public static readonly Color TextTertiary = new Color32(0x8D, 0x8A, 0x7E, 0xFF);
        public static readonly Color Good = new Color32(0x67, 0xA8, 0x52, 0xFF);
        public static readonly Color Warning = new Color32(0xE0, 0xA8, 0x3A, 0xFF);
        public static readonly Color Critical = new Color32(0xCF, 0x4A, 0x3C, 0xFF);

        private static TMP_FontAsset _font;
        private static bool _fontSearched;

        public static Canvas CreateCanvas(Transform parent, string name, int sortingOrder)
        {
            GameObject canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Painel com borda de 2 px e coluna automática por dentro (cresce com o conteúdo).</summary>
        public static RectTransform ColumnPanel(string name, Transform parent, float width, float spacing, int padding)
        {
            RectTransform border = Rect(name, parent);
            border.sizeDelta = new Vector2(width, 100f);
            border.gameObject.AddComponent<Image>().color = Border;
            VerticalLayoutGroup outer = border.gameObject.AddComponent<VerticalLayoutGroup>();
            outer.padding = new RectOffset(2, 2, 2, 2);
            outer.childControlWidth = true;
            outer.childControlHeight = true;
            outer.childForceExpandWidth = true;
            outer.childForceExpandHeight = false;
            ContentSizeFitter fitter = border.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform body = Rect("Body", border);
            body.gameObject.AddComponent<Image>().color = Panel;
            Column(body.gameObject, spacing, padding);
            return body;
        }

        public static VerticalLayoutGroup Column(GameObject target, float spacing, int padding)
        {
            VerticalLayoutGroup column = target.AddComponent<VerticalLayoutGroup>();
            column.spacing = spacing;
            column.padding = new RectOffset(padding, padding, padding, padding);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            return column;
        }

        public static RectTransform Row(string name, Transform parent, float spacing, float height)
        {
            RectTransform row = Rect(name, parent);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Size(row.gameObject, -1f, height);
            return row;
        }

        public static TMP_Text Text(Transform parent, string text, float size, FontStyles style, Color color)
        {
            RectTransform rect = Rect("Text", parent);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Font;
            if (font != null)
            {
                label.font = font;
            }

            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            return label;
        }

        public static Button Button(Transform parent, string label, float width, float height, Action onClick, out TMP_Text text)
        {
            RectTransform rect = Rect("Botão " + label, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = Border;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());
            Size(rect.gameObject, width, height);

            text = Text(rect, label, 18f, FontStyles.Bold, TextPrimary);
            text.alignment = TextAlignmentOptions.Center;
            Stretch(text.rectTransform);
            return button;
        }

        /// <summary>Barra de progresso fina. Devolve o retângulo de preenchimento (mexa no anchorMax.x).</summary>
        public static RectTransform ProgressBar(Transform parent, float height, out Image fill)
        {
            RectTransform track = Rect("Barra", parent);
            track.gameObject.AddComponent<Image>().color = Border;
            Size(track.gameObject, -1f, height);

            RectTransform fillRect = Rect("Preenchimento", track);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fill = fillRect.gameObject.AddComponent<Image>();
            fill.color = Good;
            return fillRect;
        }

        public static void SetProgress(RectTransform fill, float progress01)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(progress01), 1f);
        }

        /// <summary>Largura e altura preferidas para o layout. Valor negativo deixa livre.</summary>
        public static LayoutElement Size(GameObject target, float width, float height)
        {
            LayoutElement element = target.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = target.AddComponent<LayoutElement>();
            }

            if (width >= 0f)
            {
                element.preferredWidth = width;
                element.minWidth = width;
            }

            if (height >= 0f)
            {
                element.preferredHeight = height;
                element.minHeight = height;
            }

            return element;
        }

        public static void Flexible(GameObject target)
        {
            Size(target, -1f, -1f).flexibleWidth = 1f;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            }
        }

        /// <summary>
        /// Fonte Barlow da HUD do redesign, se carregada. As fontes SDF antigas só têm ASCII e não
        /// desenham acentos.
        /// </summary>
        public static TMP_FontAsset Font
        {
            get
            {
                if (_font != null || _fontSearched)
                {
                    return _font;
                }

                _fontSearched = true;
                foreach (TMP_FontAsset candidate in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                {
                    if (candidate == null || candidate.name.IndexOf("Barlow", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    _font ??= candidate;
                    if (candidate.name.IndexOf("SemiBold", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _font = candidate;
                        break;
                    }
                }

                return _font;
            }
        }
    }
}
