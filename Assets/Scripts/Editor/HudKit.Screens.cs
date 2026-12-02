using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Peças das telas cheias do redesign (menu e Novo jogo): canvas, botão chanfrado,
    /// conversão de espaçamento do Figma e ligação de campos serializados.
    /// </summary>
    internal sealed partial class HudKit
    {
        public static readonly Vector2 AnchorTopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 AnchorTopRight = new Vector2(1f, 1f);
        public static readonly Vector2 AnchorBottomLeft = Vector2.zero;
        public static readonly Vector2 AnchorBottomRight = new Vector2(1f, 0f);

        /// <summary>Espaçamento de letra do Figma (px) para o TMP (centésimos de em).</summary>
        public static float Track(float pixels, float fontSize) => fontSize <= 0f ? 0f : pixels / fontSize * 100f;

        /// <summary>Canvas de tela cheia na referência 1920×1080 do Figma.</summary>
        public static RectTransform ScreenCanvas(string name, int sortingOrder)
        {
            RectTransform root = Rect(name, null);
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.gameObject.AddComponent<GraphicRaycaster>();
            return root;
        }

        /// <summary>Retângulo de cor sólida.</summary>
        public Image Fill(Transform parent, string name, Color color, bool raycast = false)
        {
            Image image = Image(parent, name, Shape("Branco"), color, raycast);
            image.preserveAspect = false;
            return image;
        }

        /// <summary>Topo-esquerda em pixels do Figma, como as coordenadas x e y do frame.</summary>
        public static RectTransform PlaceTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            return Place(rect, AnchorTopLeft, AnchorTopLeft, new Vector2(x, -y), new Vector2(width, height));
        }

        /// <summary>
        /// Botão do Figma: chanfro no canto superior esquerdo e no inferior direito, 48 px de altura.
        /// Primário em laranja com texto escuro; secundário em cinza elevado com texto claro.
        /// </summary>
        public Button BeveledButton(Transform parent, string name, string text, bool primary, out TMP_Text label)
        {
            Image fill = Image(parent, name, Shape("Botao_9s"), primary ? Theme.Accent : Theme.PanelRaised, raycast: true);
            Row(fill.gameObject, 8f, TextAnchor.MiddleCenter, new RectOffset(24, 24, 0, 0), controlWidth: true, controlHeight: false);
            Fit(fill.gameObject, true, false);
            fill.rectTransform.sizeDelta = new Vector2(120f, 48f);

            Image border = Image(fill.transform, "Borda", Shape("BotaoBorda_9s"), primary ? Theme.Selected : Theme.Border);
            Stretch(border.rectTransform);
            IgnoreLayout(border.gameObject);

            label = Text(fill.transform, "Rótulo", text, ExtraBold, 18f, primary ? Theme.TextInverse : Theme.TextPrimary,
                TextAlignmentOptions.Center, Track(1.8f, 18f), upperCase: true);

            Button button = fill.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            button.colors = colors;
            return button;
        }

        /// <summary>Imagem que cobre o pai inteiro sem distorcer (como o fill "Cover" do Figma).</summary>
        public Image CoverImage(Transform parent, string name, Sprite sprite)
        {
            RectTransform clip = Stretch(Rect(name, parent));
            clip.gameObject.AddComponent<RectMask2D>();

            Image image = Image(clip, "Imagem", sprite, Color.white);
            image.preserveAspect = false;
            Stretch(image.rectTransform);

            // A proporção é refeita em tempo de jogo quando o sprite muda (CoverSprite.Apply).
            AspectRatioFitter fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite != null ? sprite.rect.width / Mathf.Max(1f, sprite.rect.height) : 1f;

            return image;
        }

        public static Sprite LoadAnySprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"[Reclaim] Sprite não encontrado: {path}");
            }

            return sprite;
        }

        // ---------- Ligação de campos serializados ----------

        public static void Set(Object target, string path, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null)
            {
                Debug.LogError($"[Reclaim] Campo '{path}' não existe em {target.GetType().Name}.", target);
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string path, Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null || !property.isArray)
            {
                Debug.LogError($"[Reclaim] Lista '{path}' não existe em {target.GetType().Name}.", target);
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Campo de referência dentro de um item de lista serializada: path "lista", índice, "campo".</summary>
        public static void SetInArray(Object target, string arrayPath, int index, string field, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(arrayPath);
            if (array == null || !array.isArray)
            {
                Debug.LogError($"[Reclaim] Lista '{arrayPath}' não existe em {target.GetType().Name}.", target);
                return;
            }

            if (array.arraySize <= index)
            {
                array.arraySize = index + 1;
            }

            SerializedProperty property = array.GetArrayElementAtIndex(index).FindPropertyRelative(field);
            if (property == null)
            {
                Debug.LogError($"[Reclaim] Campo '{field}' não existe em '{arrayPath}' de {target.GetType().Name}.", target);
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
