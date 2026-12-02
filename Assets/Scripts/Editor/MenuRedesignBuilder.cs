using Reclaim.UI.Menus;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Menu Reclaim > Criar menu principal do redesign. Com a cena Menu aberta, monta o Canvas
    /// da tela "01 · Menu" do Figma, liga os itens ao MenuManager e desliga o Canvas antigo sem apagá-lo.
    /// Rodar de novo recria o menu do zero.
    /// </summary>
    public static class MenuRedesignBuilder
    {
        private const string RootName = "Menu Redesign";
        private const string BackgroundPath = "Assets/UI/NewGame_UI/Gemini_Generated_Image_bv0h4ebv0h4ebv0h-Photoroom.png";
        private const float ColumnLeft = 96f;
        private const float ItemWidth = 520f;
        private const float ItemHeight = 64f;

        [MenuItem("Reclaim/Criar menu principal do redesign")]
        public static void Build()
        {
            MenuManager manager = Object.FindAnyObjectByType<MenuManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                EditorUtility.DisplayDialog("Reclaim", "Esta cena não tem MenuManager. Abra a cena Menu antes.", "OK");
                return;
            }

            GameObject previous = GameObject.Find(RootName);
            if (previous != null)
            {
                if (!EditorUtility.DisplayDialog("Reclaim", "Já existe um menu do redesign nesta cena. Recriar do zero?", "Recriar", "Cancelar"))
                {
                    return;
                }

                Undo.DestroyObjectImmediate(previous);
            }

            HudKit.EnsureSpriteImportSettings();
            HudKit kit = HudKit.Load();
            if (kit == null)
            {
                return;
            }

            RectTransform root = HudKit.ScreenCanvas(RootName, 10);
            BuildBackground(kit, root);
            MainMenuView view = root.gameObject.AddComponent<MainMenuView>();
            HudKit.Set(view, "menuManager", manager);
            BuildColumn(kit, root, view);
            BuildFooter(kit, root);

            DisableLegacyCanvas(root.gameObject);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Criar menu do redesign");
            Selection.activeGameObject = root.gameObject;
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            Debug.Log("[Reclaim] Menu do redesign criado. Salve a cena para manter.", root);
        }

        private static void BuildBackground(HudKit kit, RectTransform root)
        {
            HudKit.Stretch(kit.Fill(root, "Fundo da tela", kit.Theme.PanelSunken).rectTransform);
            HudKit.Stretch(kit.Fill(root, "Fundo elevado", kit.Theme.PanelRaised).rectTransform);
            kit.CoverImage(root, "Fundo", HudKit.LoadAnySprite(BackgroundPath));

            Image shadow = kit.Image(root, "Sombra lateral", kit.Shape("SombraLateral"), kit.Theme.PanelSunken);
            shadow.preserveAspect = false;
            RectTransform rect = shadow.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(1100f, 0f);
        }

        private static void BuildColumn(HudKit kit, RectTransform root, MainMenuView view)
        {
            TMP_Text logo = kit.Text(root, "Logo", "Reclaim", kit.Black, 150f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, HudKit.Track(9f, 150f), upperCase: true);
            HudKit.PlaceTopLeft(logo.rectTransform, ColumnLeft, 110f, 700f, 150f);

            TMP_Text tagline = kit.Text(root, "Frase", "Reconstrua o mundo. Pague o preço.", kit.Bold, 22f, kit.Theme.TextSecondary,
                TextAlignmentOptions.TopLeft, HudKit.Track(0.88f, 22f), upperCase: true);
            HudKit.PlaceTopLeft(tagline.rectTransform, ColumnLeft, 272f, 600f, 26f);

            RectTransform items = HudKit.PlaceTopLeft(HudKit.Rect("Itens", root), ColumnLeft, 357f, ItemWidth, 6f * ItemHeight + 5f * 4f);
            HudKit.Column(items.gameObject, 4f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: false, expandWidth: true);

            HudKit.Set(view, "continueItem", Item(kit, items, "Continuar", withDetail: true));
            HudKit.Set(view, "newGameItem", Item(kit, items, "Novo jogo"));
            HudKit.Set(view, "loadItem", Item(kit, items, "Carregar"));
            HudKit.Set(view, "optionsItem", Item(kit, items, "Opções"));
            HudKit.Set(view, "creditsItem", Item(kit, items, "Créditos"));
            HudKit.Set(view, "exitItem", Item(kit, items, "Sair"));
        }

        private static MenuItemView Item(HudKit kit, RectTransform parent, string text, bool withDetail = false)
        {
            RectTransform item = HudKit.Rect(text, parent);
            HudKit.FixedSize(item.gameObject, ItemWidth, ItemHeight);

            // Alvo de clique transparente que cobre o item todo.
            Image hit = kit.Fill(item, "Área de clique", new Color(0f, 0f, 0f, 0f), raycast: true);
            HudKit.Stretch(hit.rectTransform);

            Image highlight = kit.Image(item, "Destaque", kit.Shape("GradienteHorizontal"), WithAlpha(kit.Theme.Accent, 0.28f));
            highlight.preserveAspect = false;
            HudKit.Stretch(highlight.rectTransform);

            Image bar = kit.Fill(item, "Barra", kit.Theme.Accent);
            RectTransform barRect = bar.rectTransform;
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.offsetMin = Vector2.zero;
            barRect.offsetMax = new Vector2(5f, 0f);

            TMP_Text label = kit.Text(item, "Rótulo", text, kit.Black, 44f, kit.Theme.TextSecondary,
                TextAlignmentOptions.MidlineLeft, HudKit.Track(0.88f, 44f), upperCase: true);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(24f, 0f);
            labelRect.offsetMax = new Vector2(-24f, 0f);

            TMP_Text detail = null;
            if (withDetail)
            {
                detail = kit.Text(item, "Detalhe", string.Empty, kit.Bold, 14f, kit.Theme.TextTertiary,
                    TextAlignmentOptions.MidlineRight, HudKit.Track(1.4f, 14f), upperCase: true);
                RectTransform detailRect = detail.rectTransform;
                detailRect.anchorMin = Vector2.zero;
                detailRect.anchorMax = Vector2.one;
                detailRect.offsetMin = new Vector2(24f, 0f);
                detailRect.offsetMax = new Vector2(-24f, 0f);
            }

            Button button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            MenuItemView view = item.gameObject.AddComponent<MenuItemView>();
            HudKit.Set(view, "button", button);
            HudKit.Set(view, "label", label);
            HudKit.Set(view, "detail", detail);
            HudKit.Set(view, "accentBar", bar);
            HudKit.Set(view, "highlight", highlight);
            HudKit.Set(view, "theme", kit.Theme);
            return view;
        }

        private static void BuildFooter(HudKit kit, RectTransform root)
        {
            RectTransform footer = HudKit.Place(HudKit.Rect("Rodapé", root), HudKit.AnchorBottomLeft, HudKit.AnchorBottomLeft,
                new Vector2(ColumnLeft, 60f), new Vector2(400f, 17f));
            HudKit.Row(footer.gameObject, 32f, TextAnchor.LowerLeft, controlWidth: true, controlHeight: true);
            HudKit.Fit(footer.gameObject, true, false);
            FooterText(kit, footer, "Versão", $"v{Application.version} pré-alpha");
            FooterText(kit, footer, "Plataforma", "Steam · PC");

            TMP_Text quote = kit.Text(root, "Citação", "\"Reclamar o mundo das cinzas, uma família de cada vez.\"", kit.Medium, 20f,
                kit.Theme.TextSecondary, TextAlignmentOptions.BottomRight);
            HudKit.Place(quote.rectTransform, HudKit.AnchorBottomRight, HudKit.AnchorBottomRight, new Vector2(-96f, 60f), new Vector2(700f, 25f));
        }

        private static void FooterText(HudKit kit, Transform parent, string name, string text)
        {
            kit.Text(parent, name, text, kit.Bold, 14f, kit.Theme.TextTertiary,
                TextAlignmentOptions.BottomLeft, HudKit.Track(1.4f, 14f), upperCase: true);
        }

        /// <summary>Desliga todo Canvas raiz da cena que não seja o novo. Nada é apagado.</summary>
        private static void DisableLegacyCanvas(GameObject keep)
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (canvas.transform.parent != null || canvas.gameObject == keep)
                {
                    continue;
                }

                Undo.RecordObject(canvas.gameObject, "Desligar menu antigo");
                canvas.gameObject.SetActive(false);
                Debug.Log($"[Reclaim] Canvas antigo desligado: {canvas.name}", canvas);
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
