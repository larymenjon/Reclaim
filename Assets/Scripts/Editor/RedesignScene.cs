using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Peças comuns dos construtores do Menu e do Novo Jogo do redesign: Canvas, troca da UI antiga,
    /// ligação de referências e os estilos de texto do Figma.
    /// </summary>
    internal static class RedesignScene
    {
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        // ---------- Cena ----------

        /// <summary>Confirma a recriação, prepara formas, sprites e fontes. Devolve null se cancelar.</summary>
        public static HudKit Prepare(string rootName)
        {
            GameObject previous = FindRoot(rootName);
            if (previous != null)
            {
                if (!EditorUtility.DisplayDialog("Reclaim", $"Já existe \"{rootName}\" nesta cena. Recriar do zero?", "Recriar", "Cancelar"))
                {
                    return null;
                }

                Undo.DestroyObjectImmediate(previous);
            }

            RedesignShapes.EnsureAll();
            HudKit.EnsureSpriteImportSettings();
            return HudKit.Load();
        }

        public static RectTransform CreateCanvas(string name)
        {
            RectTransform root = HudKit.Rect(name, null);
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.gameObject.AddComponent<GraphicRaycaster>();
            return root;
        }

        /// <summary>Registra o Undo, desliga a UI antiga (sem apagar), garante o EventSystem e salva.</summary>
        public static void Finish(RectTransform root, string undoName, params System.Type[] legacyScripts)
        {
            Undo.RegisterCreatedObjectUndo(root.gameObject, undoName);
            List<string> disabled = DisableLegacy(root.gameObject, legacyScripts);
            EnsureEventSystem();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            Selection.activeGameObject = root.gameObject;

            string list = disabled.Count > 0 ? string.Join(", ", disabled) : "nada";
            Debug.Log($"[Reclaim] {root.name} criado. Desligado (não apagado): {list}.");
        }

        private static GameObject FindRoot(string name)
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        /// <summary>
        /// Desliga as raízes com Canvas que não são a nova tela (câmera e EventSystem ficam) e os scripts
        /// antigos que rodariam junto, como a seleção de líder por setas.
        /// </summary>
        private static List<string> DisableLegacy(GameObject keep, System.Type[] legacyScripts)
        {
            var disabled = new List<string>();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                bool isUi = root.GetComponentInChildren<Canvas>(true) != null;
                bool hasEssentials = root.GetComponentInChildren<Camera>(true) != null || root.GetComponentInChildren<EventSystem>(true) != null;
                if (root == keep || !root.activeSelf || !isUi || hasEssentials)
                {
                    continue;
                }

                Undo.RecordObject(root, "Desligar UI antiga");
                root.SetActive(false);
                disabled.Add(root.name);
            }

            foreach (System.Type type in legacyScripts)
            {
                foreach (Object found in Object.FindObjectsByType(type, FindObjectsInactive.Include))
                {
                    if (found is Behaviour behaviour && behaviour.enabled && !behaviour.transform.IsChildOf(keep.transform))
                    {
                        Undo.RecordObject(behaviour, "Desligar script antigo");
                        behaviour.enabled = false;
                        disabled.Add($"{type.Name} em {behaviour.name}");
                    }
                }
            }

            return disabled;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Exclude) != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Criar EventSystem");
        }

        // ---------- Referências ----------

        public static void Wire(Object target, params (string path, Object value)[] references)
        {
            var serialized = new SerializedObject(target);
            foreach ((string path, Object value) in references)
            {
                SerializedProperty property = serialized.FindProperty(path);
                if (property == null)
                {
                    Debug.LogError($"[Reclaim] Campo '{path}' não existe em {target.GetType().Name}.", target);
                    continue;
                }

                property.objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void WireArray(Object target, string path, IList<Object> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null || !property.isArray)
            {
                Debug.LogError($"[Reclaim] Lista '{path}' não existe em {target.GetType().Name}.", target);
                return;
            }

            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Resize(Object target, string path, int size)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(path).arraySize = size;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Formas ----------

        /// <summary>Posição e tamanho em pixels do Figma, medidos do canto superior esquerdo do pai.</summary>
        public static RectTransform At(RectTransform rect, float x, float y, float width, float height)
        {
            return HudKit.Place(rect, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
        }

        public static Image Fill(HudKit kit, Transform parent, string name, Color color, bool raycast = false)
        {
            Image image = kit.Image(parent, name, kit.Shape("Branco"), color, raycast);
            image.preserveAspect = false;
            return image;
        }

        /// <summary>Fundo liso no próprio objeto (para virar alvo de clique ou fundo de um layout).</summary>
        public static Image Background(HudKit kit, GameObject go, Color color)
        {
            Image image = go.AddComponent<Image>();
            image.sprite = kit.Shape("Branco");
            image.color = color;
            return image;
        }

        /// <summary>Área clicável invisível no próprio objeto.</summary>
        public static Image HitArea(GameObject go)
        {
            Image image = go.AddComponent<Image>();
            image.color = Color.clear;
            return image;
        }

        /// <summary>Borda 9-slice por cima do pai, fora do layout.</summary>
        public static Image Border(HudKit kit, Transform parent, string shape, Color color)
        {
            Image border = kit.Image(parent, "Borda", kit.Shape(shape), color);
            HudKit.Stretch(border.rectTransform);
            HudKit.IgnoreLayout(border.gameObject);
            return border;
        }

        /// <summary>Linha de 1 px colada a uma borda do pai (y: 1 = topo, 0 = base).</summary>
        public static Image HorizontalLine(HudKit kit, RectTransform parent, float edge, Color color)
        {
            Image line = Fill(kit, parent, "Linha", color);
            RectTransform rect = line.rectTransform;
            rect.anchorMin = new Vector2(0f, edge);
            rect.anchorMax = new Vector2(1f, edge);
            rect.pivot = new Vector2(0.5f, edge);
            rect.sizeDelta = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            HudKit.IgnoreLayout(line.gameObject);
            return line;
        }

        /// <summary>Faixa vertical colada à esquerda do pai, como a barra de cor das habilidades.</summary>
        public static Image LeftBar(HudKit kit, RectTransform parent, float width, Color color)
        {
            Image bar = Fill(kit, parent, "Barra", color);
            RectTransform rect = bar.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = Vector2.zero;
            HudKit.IgnoreLayout(bar.gameObject);
            return bar;
        }

        /// <summary>Imagem que cobre o pai inteiro sem distorcer (o "fill: crop" do Figma).</summary>
        public static Image Cover(HudKit kit, RectTransform parent, string name, Sprite sprite, float aspect)
        {
            Image image = kit.Image(parent, name, sprite, Color.white);
            image.preserveAspect = false;
            HudKit.Stretch(image.rectTransform);
            AspectRatioFitter fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = aspect;
            HudKit.IgnoreLayout(image.gameObject);
            return image;
        }

        public static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // ---------- Estilos de texto do Figma ----------

        /// <summary>Rótulo/Padrão: Bold 14, espaçamento 10, maiúsculas.</summary>
        public static TextMeshProUGUI Label(HudKit kit, Transform parent, string name, string text, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            return kit.Text(parent, name, text, kit.Bold, 14f, color, alignment, 10f, upperCase: true);
        }

        /// <summary>Rótulo/Pequeno: SemiBold 12, espaçamento 8, maiúsculas.</summary>
        public static TextMeshProUGUI SmallLabel(HudKit kit, Transform parent, string name, string text, Color color)
        {
            return kit.Text(parent, name, text, kit.SemiBold, 12f, color, TextAlignmentOptions.MidlineLeft, 8f, upperCase: true);
        }

        /// <summary>Título/H1: Black 44, espaçamento 2, maiúsculas.</summary>
        public static TextMeshProUGUI Heading1(HudKit kit, Transform parent, string name, string text)
        {
            return kit.Text(parent, name, text, kit.Black, 44f, kit.Theme.TextPrimary, TextAlignmentOptions.TopLeft, 2f, upperCase: true);
        }

        /// <summary>Título/H2: ExtraBold 28, espaçamento 2, maiúsculas.</summary>
        public static TextMeshProUGUI Heading2(HudKit kit, Transform parent, string name, string text)
        {
            return kit.Text(parent, name, text, kit.ExtraBold, 28f, kit.Theme.TextPrimary, TextAlignmentOptions.TopLeft, 2f, upperCase: true);
        }

        /// <summary>Título/H3: Bold 22, espaçamento 4, maiúsculas.</summary>
        public static TextMeshProUGUI Heading3(HudKit kit, Transform parent, string name, string text, Color color)
        {
            return kit.Text(parent, name, text, kit.Bold, 22f, color, TextAlignmentOptions.TopLeft, 4f, upperCase: true);
        }

        /// <summary>Corpo/Padrão (18) ou Corpo/Pequeno (14): Cuprum Regular, quebra linha.</summary>
        public static TextMeshProUGUI Body(HudKit kit, Transform parent, string name, string text, float size, bool wrap = true)
        {
            TextMeshProUGUI body = kit.Text(parent, name, text, kit.Body, size, kit.Theme.TextSecondary, TextAlignmentOptions.TopLeft, 0f, wrap: wrap);
            body.overflowMode = TextOverflowModes.Overflow;
            return body;
        }
    }
}
