using System.Reflection;
using Reclaim.UI.Menus;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Reclaim.EditorTools.RedesignScene;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Menu Reclaim > Criar Menu do redesign. Monta na cena Menu a tela "01 · Menu" do Figma
    /// (logo, itens, rodapé e citação sobre a arte de fundo), liga o MenuManager e desliga a UI antiga.
    /// Rodar de novo recria do zero.
    /// </summary>
    public static class MenuRedesignBuilder
    {
        private const string RootName = "Menu Redesign";
        private const string BackgroundPath = "Assets/UI/NewGame_UI/Gemini_Generated_Image_bv0h4ebv0h4ebv0h-Photoroom.png";
        private const float ColumnX = 96f;
        private const float FirstItemY = 357f;
        private const float ItemStep = 68f;

        [MenuItem("Reclaim/Criar Menu do redesign")]
        public static void Build()
        {
            HudKit kit = Prepare(RootName);
            if (kit == null)
            {
                return;
            }

            RectTransform root = CreateCanvas(RootName);
            MenuManager manager = root.gameObject.AddComponent<MenuManager>();

            BuildBackground(kit, root);
            BuildTitle(kit, root);
            BuildItems(kit, root, manager);
            BuildFooter(kit, root);

            Finish(root, "Criar Menu do redesign", typeof(MenuManager));
        }

        private static void BuildBackground(HudKit kit, RectTransform root)
        {
            HudKit.Stretch(Fill(kit, root, "Fundo", kit.Theme.PanelRaised).rectTransform);

            Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            if (art != null)
            {
                Cover(kit, root, "Arte", art, art.rect.width / art.rect.height);
            }
            else
            {
                Debug.LogWarning($"[Reclaim] Arte do menu não encontrada: {BackgroundPath}");
            }

            Image shadow = kit.Image(root, "Sombra lateral", kit.Shape("SombraLateral"), kit.Theme.PanelSunken);
            shadow.preserveAspect = false;
            RectTransform rect = shadow.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(1100f, 0f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void BuildTitle(HudKit kit, RectTransform root)
        {
            TextMeshProUGUI logo = kit.Text(root, "Logo", "Reclaim", kit.Black, 150f, kit.Theme.TextPrimary,
                TextAlignmentOptions.TopLeft, 6f, upperCase: true);
            At(logo.rectTransform, ColumnX, 110f, 700f, 150f);
            // A linha da fonte é mais alta que a caixa do Figma; com reticências o TMP esconderia o texto.
            logo.overflowMode = TextOverflowModes.Overflow;

            TextMeshProUGUI tagline = kit.Text(root, "Lema", "Reconstrua o mundo. Pague o preço.", kit.Bold, 22f,
                kit.Theme.TextSecondary, TextAlignmentOptions.TopLeft, 4f, upperCase: true);
            At(tagline.rectTransform, ColumnX, 272f, 600f, 26f);
            tagline.overflowMode = TextOverflowModes.Overflow;
        }

        private static void BuildItems(HudKit kit, RectTransform root, MenuManager manager)
        {
            RectTransform list = At(HudKit.Rect("Itens", root), 0f, 0f, 700f, 1080f);
            MainMenuView view = list.gameObject.AddComponent<MainMenuView>();

            MenuItemView[] items =
            {
                Item(kit, list, "Continuar", 0, manager.ContinueGame),
                Item(kit, list, "Novo jogo", 1, manager.NewGame),
                Item(kit, list, "Carregar", 2, manager.LoadGame),
                Item(kit, list, "Opções", 3, manager.OpenOptions),
                Item(kit, list, "Créditos", 4, manager.OpenCredits),
                Item(kit, list, "Sair", 5, manager.ExitGame)
            };

            Wire(view, ("manager", manager), ("continueItem", items[0]), ("loadItem", items[2]));
            WireArray(view, "items", items);
        }

        private static MenuItemView Item(HudKit kit, RectTransform parent, string text, int index, UnityAction action)
        {
            RectTransform item = At(HudKit.Rect($"Item {text}", parent), ColumnX, FirstItemY + index * ItemStep, 520f, 64f);
            HitArea(item.gameObject);

            Image highlight = kit.Image(item, "Destaque", kit.Shape("Gradiente"), Alpha(kit.Theme.Accent, 0.28f));
            highlight.preserveAspect = false;
            HudKit.Stretch(highlight.rectTransform);
            Image bar = LeftBar(kit, item, 5f, kit.Theme.Accent);
            // Apagados na cena; o MainMenuView acende só o item ativo ao rodar.
            highlight.enabled = false;
            bar.enabled = false;

            TextMeshProUGUI label = kit.Text(item, "Rótulo", text, kit.Black, 44f, kit.Theme.TextSecondary,
                TextAlignmentOptions.MidlineLeft, 2f, upperCase: true);
            Inset(label.rectTransform);
            TextMeshProUGUI detail = Label(kit, item, "Detalhe", string.Empty, kit.Theme.TextTertiary, TextAlignmentOptions.MidlineRight);
            Inset(detail.rectTransform);

            MenuItemView view = item.gameObject.AddComponent<MenuItemView>();
            AddConfirmListener(view, action);
            Wire(view, ("theme", kit.Theme), ("highlight", highlight), ("accentBar", bar), ("label", label), ("detail", detail));
            return view;
        }

        private static void Inset(RectTransform rect)
        {
            HudKit.Stretch(rect);
            rect.offsetMin = new Vector2(24f, 0f);
            rect.offsetMax = new Vector2(-24f, 0f);
        }

        /// <summary>O evento é privado no MenuItemView; o listener fica salvo na cena como se fosse ligado no Inspector.</summary>
        private static void AddConfirmListener(MenuItemView view, UnityAction action)
        {
            FieldInfo field = typeof(MenuItemView).GetField("onConfirm", BindingFlags.NonPublic | BindingFlags.Instance);
            var onConfirm = (UnityEvent)field.GetValue(view);
            UnityEventTools.AddPersistentListener(onConfirm, action);
            EditorUtility.SetDirty(view);
        }

        private static void BuildFooter(HudKit kit, RectTransform root)
        {
            Color color = kit.Theme.TextTertiary;
            TextMeshProUGUI version = Label(kit, root, "Versão", "v0.3 pré-alpha", color);
            HudKit.Place(version.rectTransform, Vector2.zero, Vector2.zero, new Vector2(ColumnX, 60f), new Vector2(120f, 17f));
            TextMeshProUGUI platform = Label(kit, root, "Plataforma", "Steam · PC", color);
            HudKit.Place(platform.rectTransform, Vector2.zero, Vector2.zero, new Vector2(ColumnX + 132f, 60f), new Vector2(120f, 17f));

            TextMeshProUGUI quote = kit.Text(root, "Citação", "\"Reclamar o mundo das cinzas, uma família de cada vez.\"",
                kit.Medium, 20f, kit.Theme.TextSecondary, TextAlignmentOptions.BottomRight);
            HudKit.Place(quote.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-ColumnX, 60f), new Vector2(600f, 25f));
        }
    }
}
