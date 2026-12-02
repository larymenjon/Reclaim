using System.Collections.Generic;
using Reclaim.Calendar;
using Reclaim.Construction;
using Reclaim.Economy;
using Reclaim.Flow;
using Reclaim.Gameplay;
using Reclaim.Road;
using Reclaim.Simulation;
using Reclaim.UI.Hud;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Menu Reclaim > Criar HUD do redesign. Monta na cena aberta o Canvas da HUD do Figma
    /// (barra superior, cartão de evento, notificações, dia e noite, estação, calendário, aviso rápido
    /// e doca de construção), liga todas as referências e desliga a HUD antiga sem apagá-la.
    /// Rodar de novo recria a HUD do zero.
    /// </summary>
    public static class HudRedesignBuilder
    {
        private const string RootName = "HUD Redesign";
        private const float TopBarHeight = 76f;

        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 BottomLeft = Vector2.zero;
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Reclaim/Criar HUD do redesign")]
        public static void Build()
        {
            ColonySimulation simulation = Find<ColonySimulation>();
            if (simulation == null)
            {
                EditorUtility.DisplayDialog("Reclaim", "Esta cena não tem ColonySimulation. Rode Reclaim > Configurar cena de jogo antes.", "OK");
                return;
            }

            GameObject previous = FindRoot();
            if (previous != null)
            {
                if (!EditorUtility.DisplayDialog("Reclaim", "Já existe uma HUD do redesign nesta cena. Recriar do zero?", "Recriar", "Cancelar"))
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

            AssignResourceIcons(kit);
            List<BuildingData> buildings = LoadBuildings(kit);

            var context = new SceneRefs
            {
                Simulation = simulation,
                Clock = Find<SimulationClock>(),
                DayNight = Find<DayNightCycle>(),
                Climate = simulation.Climate,
                Buildings = Find<BuildingSystem>(),
                Tools = Find<ToolModeController>()
            };

            RectTransform root = CreateCanvas();
            // Ponte própria com o ToolModeController, para não depender de nada dentro da HUD antiga.
            context.BuildHud = root.gameObject.AddComponent<BuildHudController>();
            Set(context.BuildHud, "toolModeController", context.Tools);

            BuildTopBar(kit, root, context);
            BuildHangingTabs(kit, root);
            BuildLeaderPanel(kit, root, context);
            EventCardView eventCard = BuildEventCard(kit, root, context);
            NotificationFeedView feed = BuildNotifications(kit, root);
            BuildDayNight(kit, root, context);
            BuildSeason(kit, root, context);
            BuildCalendar(kit, root, context);
            ToastView toast = BuildToast(kit, root, context);
            BuildDock(kit, root, context, buildings);
            BuildFeedbackRouter(kit, root, context, feed, toast);
            eventCard.transform.SetAsLastSibling();

            Undo.RegisterCreatedObjectUndo(root.gameObject, "Criar HUD do redesign");
            DisableLegacyHud();
            AssetDatabase.SaveAssets();

            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            Selection.activeGameObject = root.gameObject;
            ReportMissing(context);
            Debug.Log("[Reclaim] HUD do redesign criada. A HUD antiga foi desligada, não apagada.");
        }

        private sealed class SceneRefs
        {
            public ColonySimulation Simulation;
            public SimulationClock Clock;
            public DayNightCycle DayNight;
            public Reclaim.Climate.ClimateSystem Climate;
            public BuildingSystem Buildings;
            public ToolModeController Tools;
            public BuildHudController BuildHud;
        }

        // ---------- Canvas ----------

        private static RectTransform CreateCanvas()
        {
            RectTransform root = HudKit.Rect(RootName, null);
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.gameObject.AddComponent<GraphicRaycaster>();
            return root;
        }

        // ---------- Barra superior ----------

        private static void BuildTopBar(HudKit kit, RectTransform root, SceneRefs refs)
        {
            RectTransform bar = HudKit.Place(HudKit.Rect("Barra superior", root), TopCenter, TopCenter, Vector2.zero, new Vector2(1500f, TopBarHeight));
            TopBarView view = bar.gameObject.AddComponent<TopBarView>();

            Image left = kit.Image(bar, "Fundo esquerdo", kit.Shape("BarraSuperior_Esquerda"), Color.white, raycast: true);
            HudKit.Place(left.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(585f, 66f));
            left.preserveAspect = false;
            Image right = kit.Image(bar, "Fundo direito", kit.Shape("BarraSuperior_Direita"), Color.white, raycast: true);
            HudKit.Place(right.rectTransform, TopLeft, TopLeft, new Vector2(915f, 0f), new Vector2(585f, 66f));
            right.preserveAspect = false;

            RectTransform leftGroup = CounterGroup(bar, "Recursos esquerda", 40f);
            RectTransform rightGroup = CounterGroup(bar, "Recursos direita", 950f);

            TMP_Text cityName = BuildNamePlate(kit, bar);

            Set(view, "simulation", refs.Simulation);
            Set(view, "buildingSystem", refs.Buildings);
            Set(view, "theme", kit.Theme);
            Set(view, "cityNameText", cityName);
            Set(view, "houses", Counter(kit, leftGroup, "Casas", "construcao_moradia", false));
            Set(view, "population", Counter(kit, leftGroup, "População", "recurso_populacao", true));
            Set(view, "food", Counter(kit, leftGroup, "Comida", "recurso_comida", true));
            Set(view, "water", Counter(kit, leftGroup, "Água", "recurso_agua", true));
            Set(view, "medicine", Counter(kit, leftGroup, "Remédios", "recurso_remedios", true));
            Set(view, "wood", Counter(kit, rightGroup, "Madeira", "recurso_madeira", false));
            Set(view, "scrap", Counter(kit, rightGroup, "Sucata", "recurso_sucata", true));
            Set(view, "fuel", Counter(kit, rightGroup, "Combustível", "recurso_combustivel", true));

            // Noites até a próxima horda. O jogo ainda não tem horda; o contador fica com traço até ela existir.
            ResourceCounterView nights = Counter(kit, rightGroup, "Noites", "construcao_muro", true);
            nights.transform.Find("Valor").GetComponent<TMP_Text>().text = "—";
            nights.transform.Find("Unidade").GetComponent<TMP_Text>().text = "noites";
            Object.DestroyImmediate(nights);
        }

        // ---------- Abas penduradas e painel do líder ----------

        /// <summary>Abas penduradas embaixo da placa do nome: ajuda e aviso de horda.</summary>
        private static void BuildHangingTabs(HudKit kit, RectTransform root)
        {
            HudTheme theme = kit.Theme;
            RectTransform tabs = HudKit.Place(HudKit.Rect("Abas penduradas", root), TopCenter, TopCenter, new Vector2(0f, -TopBarHeight), new Vector2(96f, 68f));

            Image help = kit.Image(tabs, "Aba ajuda", kit.Shape("AbaPendurada"), theme.Border, raycast: true);
            help.preserveAspect = false;
            HudKit.Place(help.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(44f, 68f));
            help.gameObject.AddComponent<Button>().targetGraphic = help;
            TextMeshProUGUI question = kit.Text(help.transform, "Texto", "?", kit.ExtraBold, 28f, theme.TextPrimary, TextAlignmentOptions.Top);
            HudKit.Place(question.rectTransform, TopCenter, TopCenter, new Vector2(0f, -8f), new Vector2(44f, 32f));

            // O jogo ainda não tem horda; a aba mostra traço até existir uma contagem de noites.
            Image horde = kit.Image(tabs, "Aba horda", kit.Shape("AbaPendurada"), theme.CriticalDark, raycast: true);
            horde.preserveAspect = false;
            HudKit.Place(horde.rectTransform, TopLeft, TopLeft, new Vector2(52f, 0f), new Vector2(44f, 68f));
            Image hordeIcon = kit.Image(horde.transform, "Ícone", kit.Icon("ameaca_horda"), theme.TextPrimary);
            HudKit.Place(hordeIcon.rectTransform, TopCenter, TopCenter, new Vector2(0f, -8f), new Vector2(24f, 24f));
            TextMeshProUGUI nights = kit.Text(horde.transform, "Noites", "—", kit.SemiBold, 12f, theme.TextPrimary, TextAlignmentOptions.Top, 8f, upperCase: true);
            HudKit.Place(nights.rectTransform, TopCenter, TopCenter, new Vector2(0f, -34f), new Vector2(44f, 15f));
        }

        private static void BuildLeaderPanel(HudKit kit, RectTransform root, SceneRefs refs)
        {
            HudTheme theme = kit.Theme;
            Vector2 topRight = new Vector2(1f, 1f);
            RectTransform panel = HudKit.Place(HudKit.Rect("Painel do líder", root), topRight, topRight, new Vector2(-28f, -92f), new Vector2(330f, 190f));
            LeaderPanelView view = panel.gameObject.AddComponent<LeaderPanelView>();

            // Cartão com as barras. O Figma tem ainda defesa e moedas no topo; o jogo não tem esses dados, então ficam de fora.
            Image card = kit.Image(panel, "Cartão", null, theme.PanelRaised, raycast: true);
            HudKit.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(60f, -42f), new Vector2(270f, 98f));
            kit.Border(card.transform, theme.Border);
            Shadow shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(0f, -6f);

            Image health = LeaderBar(kit, card.transform, "Saúde", 0, theme.Good);
            Image hunger = LeaderBar(kit, card.transform, "Fome", 1, theme.Warning);
            Image hope = LeaderBar(kit, card.transform, "Esperança", 2, theme.Moss);

            // Retrato redondo com anel laranja; a máscara recorta a imagem no círculo.
            Image ring = Disc(kit, panel, "Retrato", 132f, theme.Accent);
            HudKit.Place(ring.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(132f, 132f));
            Image cutout = Disc(kit, ring.transform, "Recorte", 120f, theme.PanelSunken);
            cutout.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Image portrait = kit.Image(cutout.transform, "Imagem", null, Color.white);
            portrait.preserveAspect = false;
            HudKit.Place(portrait.rectTransform, TopCenter, TopCenter, new Vector2(0f, 8f), new Vector2(120f, 152f));

            Image seal = kit.Image(panel, "Selo", null, theme.PanelSunken);
            HudKit.Place(seal.rectTransform, TopLeft, TopLeft, new Vector2(38f, -122f), new Vector2(56f, 17f));
            kit.Border(seal.transform, theme.Accent);
            TextMeshProUGUI ready = kit.Text(seal.transform, "Texto", "Pronta", kit.SemiBold, 12f, theme.Selected, TextAlignmentOptions.Center, 8f, upperCase: true);
            HudKit.Stretch(ready.rectTransform);

            NewGameCatalog catalog = AssetDatabase.LoadAssetAtPath<NewGameCatalog>("Assets/Data/NovoJogo/CatalogoNovoJogo.asset");
            Set(view, "simulation", refs.Simulation);
            Set(view, "catalog", catalog);
            Set(view, "portrait", portrait);
            Set(view, "healthFill", health);
            Set(view, "hungerFill", hunger);
            Set(view, "hopeFill", hope);
        }

        private static Image LeaderBar(HudKit kit, Transform card, string label, int row, Color color)
        {
            HudTheme theme = kit.Theme;
            float y = -(16f + row * 24f);
            TextMeshProUGUI text = kit.Text(card, label, label, kit.SemiBold, 12f, theme.TextSecondary, TextAlignmentOptions.MidlineLeft, 8f, upperCase: true);
            HudKit.Place(text.rectTransform, TopLeft, TopLeft, new Vector2(92f, y), new Vector2(64f, 14f));

            Image track = kit.Image(card, "Barra " + label, null, theme.PanelSunken);
            HudKit.Place(track.rectTransform, TopLeft, TopLeft, new Vector2(166f, y - 3f), new Vector2(86f, 8f));
            Image fill = kit.Image(track.transform, "Preenchimento", kit.Shape("Branco"), color);
            fill.preserveAspect = false;
            HudKit.Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0.8f;
            kit.Border(track.transform, theme.Border);
            return fill;
        }

        private static Image Disc(HudKit kit, Transform parent, string name, float size, Color color)
        {
            Image disc = kit.Image(parent, name, kit.Shape("Circulo"), color);
            disc.preserveAspect = false;
            HudKit.Place(disc.rectTransform, Center, Center, Vector2.zero, new Vector2(size, size));
            return disc;
        }

        private static RectTransform CounterGroup(RectTransform bar, string name, float x)
        {
            RectTransform group = HudKit.Place(HudKit.Rect(name, bar), TopLeft, TopLeft, new Vector2(x, 0f), new Vector2(520f, 66f));
            HudKit.Row(group.gameObject, 6f, TextAnchor.MiddleLeft);
            return group;
        }

        private static TMP_Text BuildNamePlate(HudKit kit, RectTransform bar)
        {
            Image plate = kit.Image(bar, "Placa do nome", kit.Shape("PlacaNome"), Color.white, raycast: true);
            plate.preserveAspect = false;
            HudKit.Place(plate.rectTransform, TopLeft, TopLeft, new Vector2(585f, 0f), new Vector2(330f, TopBarHeight));
            Shadow shadow = plate.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(0f, -6f);
            HudKit.Row(plate.gameObject, 20f, TextAnchor.MiddleCenter, new RectOffset(16, 16, 0, 0));

            Color ornament = kit.Theme.TextTertiary;
            HudKit.FixedSize(kit.Image(plate.transform, "Ornamento", kit.Icon("especialidade_bussola"), ornament).gameObject, 24f, 24f);
            TextMeshProUGUI name = kit.Text(plate.transform, "Nome", "Nova Cidade", kit.ExtraBold, 34f, kit.Theme.TextInverse,
                TextAlignmentOptions.Center, 6f, upperCase: true);
            name.rectTransform.sizeDelta = new Vector2(150f, 40f);
            HudKit.FixedSize(kit.Image(plate.transform, "Ornamento", kit.Icon("especialidade_bussola"), ornament).gameObject, 24f, 24f);
            return name;
        }

        private static ResourceCounterView Counter(HudKit kit, Transform parent, string name, string icon, bool separator)
        {
            RectTransform rect = HudKit.Rect($"Contador {name}", parent);
            rect.sizeDelta = new Vector2(100f, 38f);
            HudKit.Row(rect.gameObject, 8f, TextAnchor.MiddleLeft, new RectOffset(6, 6, 6, 6));

            GameObject diamond = null;
            if (separator)
            {
                diamond = kit.Image(rect, "Losango", kit.Shape("Losango"), kit.Theme.TextTertiary).gameObject;
                HudKit.FixedSize(diamond, 8f, 8f);
            }

            Image iconImage = kit.Image(rect, "Ícone", kit.Icon(icon), kit.Theme.TextPrimary);
            HudKit.FixedSize(iconImage.gameObject, 26f, 26f);
            TextMeshProUGUI value = kit.Text(rect, "Valor", "0", kit.Bold, 24f, kit.Theme.TextPrimary);
            TextMeshProUGUI unit = kit.Text(rect, "Unidade", "un.", kit.SemiBold, 12f, kit.Theme.TextSecondary, letterSpacing: 8f, upperCase: true);

            ResourceCounterView view = rect.gameObject.AddComponent<ResourceCounterView>();
            Set(view, "theme", kit.Theme);
            Set(view, "icon", iconImage);
            Set(view, "valueText", value);
            Set(view, "unitText", unit);
            Set(view, "separator", diamond);
            return view;
        }

        // ---------- Cartão de evento ----------

        private static EventCardView BuildEventCard(HudKit kit, RectTransform root, SceneRefs refs)
        {
            HudTheme theme = kit.Theme;
            RectTransform holder = HudKit.Place(HudKit.Rect("Cartão de evento", root), TopCenter, TopCenter,
                new Vector2(0f, -160f), new Vector2(580f, 164f));
            EventCardView view = holder.gameObject.AddComponent<EventCardView>();

            Image card = kit.Image(holder, "Cartão", null, theme.Panel, raycast: true);
            HudKit.Place(card.rectTransform, TopCenter, TopCenter, Vector2.zero, new Vector2(580f, 164f));
            HudKit.Column(card.gameObject, 14f, TextAnchor.UpperLeft, new RectOffset(20, 20, 22, 18));
            HudKit.Fit(card.gameObject, false, true);
            kit.Border(card.transform, theme.Border);
            Image stripe = kit.Image(card.transform, "Faixa", null, theme.Critical);
            HudKit.Place(stripe.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(0f, 3f));
            stripe.rectTransform.anchorMax = Vector2.one;
            HudKit.IgnoreLayout(stripe.gameObject);

            RectTransform top = HudKit.Rect("Topo", card.transform);
            HudKit.Row(top.gameObject, 16f, TextAnchor.UpperLeft, controlWidth: true, controlHeight: true);
            Image iconBackground = kit.Image(top, "Fundo do ícone", null, theme.CriticalDark);
            HudKit.FixedSize(iconBackground.gameObject, 55f, 55f, 0f);
            Image icon = kit.Image(iconBackground.transform, "Ícone", kit.Icon("ameaca_doenca"), theme.TextPrimary);
            HudKit.Place(icon.rectTransform, Center, Center, Vector2.zero, new Vector2(31f, 31f));

            RectTransform texts = HudKit.Rect("Texto", top);
            HudKit.Column(texts.gameObject, 4f, TextAnchor.UpperLeft);
            HudKit.FixedSize(texts.gameObject, -1f, -1f, 1f);
            TextMeshProUGUI title = kit.Text(texts, "Título", "Evento", kit.ExtraBold, 28f, theme.TextPrimary, TextAlignmentOptions.TopLeft, upperCase: true, wrap: true);
            TextMeshProUGUI description = kit.Text(texts, "Descrição", "", kit.Regular, 18f, theme.TextSecondary, TextAlignmentOptions.TopLeft, wrap: true);

            RectTransform choices = HudKit.Rect("Escolhas", card.transform);
            HudKit.Row(choices.gameObject, 8f, TextAnchor.MiddleCenter, controlWidth: true, controlHeight: true, expandWidth: true, expandHeight: true);
            HudKit.FixedSize(choices.gameObject, -1f, 50f);

            var buttons = new Object[3];
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i] = ChoiceButton(kit, choices, $"Escolha {i + 1}");
            }

            Set(view, "simulation", refs.Simulation);
            Set(view, "theme", theme);
            Set(view, "card", card.gameObject);
            Set(view, "topStripe", stripe);
            Set(view, "iconBackground", iconBackground);
            Set(view, "icon", icon);
            Set(view, "fallbackIcon", kit.Icon("ameaca_doenca"));
            Set(view, "titleText", title);
            Set(view, "descriptionText", description);
            SetArray(view, "choiceButtons", buttons);
            Set(view, "acceptIcon", kit.Icon("acao_aceitar"));
            Set(view, "refuseIcon", kit.Icon("acao_recusar"));

            card.gameObject.SetActive(false);
            return view;
        }

        private static EventChoiceButtonView ChoiceButton(HudKit kit, Transform parent, string name)
        {
            Image background = kit.Image(parent, name, null, kit.Theme.PanelRaised, raycast: true);
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            background.gameObject.AddComponent<CanvasGroup>();
            HudKit.Row(background.gameObject, 8f, TextAnchor.MiddleCenter, new RectOffset(12, 12, 12, 12));

            Image border = kit.Border(background.transform, kit.Theme.Good);
            Image icon = kit.Image(background.transform, "Ícone", kit.Icon("acao_aceitar"), kit.Theme.Good);
            HudKit.FixedSize(icon.gameObject, 24f, 24f);
            TextMeshProUGUI label = kit.Text(background.transform, "Rótulo", "Escolha", kit.ExtraBold, 18f, kit.Theme.Good,
                TextAlignmentOptions.Center, 4f, upperCase: true);

            EventChoiceButtonView view = background.gameObject.AddComponent<EventChoiceButtonView>();
            Set(view, "border", border);
            Set(view, "icon", icon);
            Set(view, "label", label);
            return view;
        }

        // ---------- Notificações ----------

        private static NotificationFeedView BuildNotifications(HudKit kit, RectTransform root)
        {
            RectTransform feedRect = HudKit.Place(HudKit.Rect("Notificações", root), TopLeft, TopLeft,
                new Vector2(28f, -104f), new Vector2(380f, 0f));
            HudKit.Column(feedRect.gameObject, 8f, TextAnchor.UpperLeft);
            HudKit.Fit(feedRect.gameObject, false, true);
            NotificationFeedView feed = feedRect.gameObject.AddComponent<NotificationFeedView>();

            var slots = new Object[4];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = NotificationItem(kit, feedRect, $"Notificação {i + 1}");
            }

            Set(feed, "theme", kit.Theme);
            SetArray(feed, "slots", slots);
            Set(feed, "criticalIcon", kit.Icon("ameaca_morte"));
            Set(feed, "alertIcon", kit.Icon("recurso_agua"));
            Set(feed, "successIcon", kit.Icon("acao_martelo"));
            Set(feed, "radioIcon", kit.Icon("painel_radio"));
            return feed;
        }

        private static NotificationItemView NotificationItem(HudKit kit, Transform parent, string name)
        {
            HudTheme theme = kit.Theme;
            Image background = kit.Image(parent, name, null, theme.PanelRaised, raycast: true);
            background.gameObject.AddComponent<CanvasGroup>();
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            HudKit.FixedSize(background.gameObject, -1f, 60f);
            HudKit.Row(background.gameObject, 12f, TextAnchor.MiddleLeft, new RectOffset(0, 12, 0, 0), true, true, false, true);

            Image stripe = kit.Image(background.transform, "Faixa", null, theme.Critical);
            HudKit.FixedSize(stripe.gameObject, 6f, -1f, 0f);

            RectTransform iconFrame = HudKit.Rect("Ícone", background.transform);
            HudKit.FixedSize(iconFrame.gameObject, 24f, -1f, 0f);
            Image icon = kit.Image(iconFrame, "Imagem", kit.Icon("ameaca_morte"), theme.Critical);
            HudKit.Place(icon.rectTransform, Center, Center, Vector2.zero, new Vector2(24f, 24f));

            RectTransform texts = HudKit.Rect("Texto", background.transform);
            HudKit.Column(texts.gameObject, 2f, TextAnchor.MiddleLeft, new RectOffset(0, 0, 10, 10));
            HudKit.FixedSize(texts.gameObject, -1f, -1f, 1f);

            RectTransform line = HudKit.Rect("Linha", texts);
            HudKit.Row(line.gameObject, 6f, TextAnchor.MiddleLeft, controlWidth: true, controlHeight: true);
            TextMeshProUGUI title = kit.Text(line, "Título", "Título", kit.Bold, 14f, theme.Critical, letterSpacing: 4f, upperCase: true);
            TextMeshProUGUI message = kit.Text(line, "Mensagem", "", kit.Regular, 14f, theme.TextPrimary);
            HudKit.FixedSize(message.gameObject, -1f, -1f, 1f);
            TextMeshProUGUI detail = kit.Text(texts, "Detalhe", "", kit.Regular, 14f, theme.TextTertiary);

            NotificationItemView view = background.gameObject.AddComponent<NotificationItemView>();
            Set(view, "stripe", stripe);
            Set(view, "icon", icon);
            Set(view, "titleText", title);
            Set(view, "messageText", message);
            Set(view, "detailText", detail);
            Set(view, "button", button);
            return view;
        }

        // ---------- Dia e noite, estação, calendário ----------

        private static void BuildDayNight(HudKit kit, RectTransform root, SceneRefs refs)
        {
            RectTransform panel = HudKit.Place(HudKit.Rect("Dia e noite", root), BottomLeft, BottomLeft, new Vector2(28f, 32f), new Vector2(190f, 110f));
            DayNightView view = panel.gameObject.AddComponent<DayNightView>();
            Orb(kit, panel, view, "night", "Noite", "tempo_noite", 0f);
            Orb(kit, panel, view, "day", "Dia", "tempo_dia", 100f);
            Set(view, "dayNightCycle", refs.DayNight);
            Set(view, "theme", kit.Theme);
        }

        private static void Orb(HudKit kit, RectTransform parent, DayNightView view, string field, string label, string icon, float x)
        {
            RectTransform frame = HudKit.Place(HudKit.Rect(label, parent), TopLeft, TopLeft, new Vector2(x, 0f), new Vector2(90f, 110f));
            CanvasGroup group = frame.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            Image orb = kit.Image(frame, "Orbe", kit.Shape("Orbe"), Color.white);
            HudKit.Place(orb.rectTransform, TopCenter, TopCenter, Vector2.zero, new Vector2(90f, 90f));
            Image ring = kit.Image(frame, "Anel", kit.Shape("OrbeAnel"), kit.Theme.TextPrimary);
            HudKit.Place(ring.rectTransform, TopCenter, TopCenter, Vector2.zero, new Vector2(90f, 90f));
            Image glyph = kit.Image(frame, "Ícone", kit.Icon(icon), kit.Theme.TextPrimary);
            HudKit.Place(glyph.rectTransform, TopCenter, TopCenter, new Vector2(0f, -26f), new Vector2(38f, 38f));
            TextMeshProUGUI text = kit.Text(frame, "Rótulo", label, kit.SemiBold, 12f, kit.Theme.TextPrimary, TextAlignmentOptions.Center, 8f, upperCase: true);
            HudKit.Place(text.rectTransform, BottomCenter, BottomCenter, Vector2.zero, new Vector2(90f, 14f));

            Set(view, field + ".group", group);
            Set(view, field + ".ring", ring);
            Set(view, field + ".label", text);
        }

        private static void BuildSeason(HudKit kit, RectTransform root, SceneRefs refs)
        {
            HudTheme theme = kit.Theme;
            RectTransform panel = HudKit.Place(HudKit.Rect("Estação", root), BottomLeft, BottomLeft,
                new Vector2(254f, 32f), new Vector2(240f, 79f));
            SeasonView view = panel.gameObject.AddComponent<SeasonView>();

            TextMeshProUGUI seasonName = kit.Text(panel, "Nome", "Inverno", kit.Bold, 14f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft, 4f, upperCase: true);
            HudKit.Place(seasonName.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(140f, 17f));
            TextMeshProUGUI day = kit.Text(panel, "Dia", "Dia 1/20", kit.SemiBold, 12f, theme.TextTertiary, TextAlignmentOptions.MidlineRight, 4f, upperCase: true);
            HudKit.Place(day.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(100f, 17f));

            string[] icons = { "tempo_inverno", "tempo_primavera", "tempo_verao", "tempo_outono" };
            var images = new Object[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                RectTransform slot = HudKit.Place(HudKit.Rect($"Estação {i + 1}", panel), TopLeft, TopLeft, new Vector2(i * 60f, -25f), new Vector2(60f, 36f));
                Image image = kit.Image(slot, "Ícone", kit.Icon(icons[i]), theme.TextTertiary);
                HudKit.Place(image.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
                images[i] = image;
            }

            Image track = kit.Image(panel, "Barra", null, theme.PanelSunken);
            HudKit.Place(track.rectTransform, BottomLeft, BottomLeft, Vector2.zero, new Vector2(240f, 10f));
            Image fill = kit.Image(track.transform, "Preenchimento", kit.Shape("Branco"), theme.Progress);
            fill.preserveAspect = false;
            HudKit.Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            kit.Border(track.transform, theme.Border);

            Set(view, "clock", refs.Clock);
            Set(view, "theme", theme);
            Set(view, "seasonNameText", seasonName);
            Set(view, "dayOfSeasonText", day);
            Set(view, "yearFill", fill);
            SetArray(view, "seasonIcons", images);
        }

        private static void BuildCalendar(HudKit kit, RectTransform root, SceneRefs refs)
        {
            HudTheme theme = kit.Theme;
            RectTransform panel = HudKit.Place(HudKit.Rect("Calendário", root), BottomRight, BottomRight, new Vector2(-36f, 32f), new Vector2(240f, 117f));
            CalendarView view = panel.gameObject.AddComponent<CalendarView>();

            string[] fields = { "pauseButton", "normalButton", "fastButton", "fastestButton" };
            string[] icons = { "tempo_pausa", "tempo_1x", "tempo_2x", "tempo_4x" };
            string[] names = { "Pausar", "1×", "2×", "4×" };
            for (int i = 0; i < fields.Length; i++)
            {
                Image hitArea = kit.Image(panel, names[i], null, Color.clear, raycast: true);
                HudKit.Place(hitArea.rectTransform, TopLeft, TopLeft, new Vector2(i * 64f, 0f), new Vector2(48f, 48f));
                Image icon = kit.Image(hitArea.transform, "Ícone", kit.Icon(icons[i]), theme.TextTertiary);
                HudKit.Place(icon.rectTransform, Center, Center, Vector2.zero, new Vector2(36f, 36f));
                Button button = hitArea.gameObject.AddComponent<Button>();
                button.targetGraphic = icon;
                Set(view, fields[i], button);
            }

            TextMeshProUGUI date = kit.Text(panel, "Data", "Ano 1 · Dia 1", kit.Bold, 22f, theme.TextPrimary, TextAlignmentOptions.MidlineRight, 2f, upperCase: true);
            HudKit.Place(date.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -58f), new Vector2(240f, 25f));

            RectTransform hourRow = HudKit.Place(HudKit.Rect("Hora", panel), BottomRight, BottomRight, Vector2.zero, new Vector2(240f, 24f));
            HudKit.Row(hourRow.gameObject, 6f, TextAnchor.MiddleRight);
            TextMeshProUGUI time = kit.Text(hourRow, "Hora", "Manhã 07:00", kit.Bold, 14f, theme.TextSecondary, letterSpacing: 4f, upperCase: true);
            Image thermometer = kit.Image(hourRow, "Ícone temperatura", kit.Icon("status_temperatura"), theme.Info);
            HudKit.FixedSize(thermometer.gameObject, 24f, 24f);
            TextMeshProUGUI temperature = kit.Text(hourRow, "Temperatura", "0°C", kit.Bold, 14f, theme.Info);

            Set(view, "clock", refs.Clock);
            Set(view, "climate", refs.Climate);
            Set(view, "theme", theme);
            Set(view, "dateText", date);
            Set(view, "timeText", time);
            Set(view, "temperatureText", temperature);
            Set(view, "temperatureIcon", thermometer);
        }

        // ---------- Aviso rápido e doca ----------

        private static ToastView BuildToast(HudKit kit, RectTransform root, SceneRefs refs)
        {
            HudTheme theme = kit.Theme;
            // Acima da fileira de cartões, para não cobrir o cartão bloqueado que gerou o aviso.
            RectTransform holder = HudKit.Place(HudKit.Rect("Aviso rápido", root), BottomCenter, BottomCenter,
                new Vector2(0f, CardsBottom + 186f + 12f), new Vector2(600f, 39f));
            ToastView view = holder.gameObject.AddComponent<ToastView>();

            Image info = kit.Image(holder, "Info", null, theme.PanelSunken);
            HudKit.Place(info.rectTransform, BottomCenter, BottomCenter, Vector2.zero, new Vector2(318f, 39f));
            HudKit.Row(info.gameObject, 0f, TextAnchor.MiddleCenter, new RectOffset(20, 20, 10, 10), true, true);
            HudKit.Fit(info.gameObject, true, true);
            kit.Border(info.transform, theme.Border);
            TextMeshProUGUI message = kit.Text(info.transform, "Mensagem", "", kit.Bold, 14f, theme.TextPrimary, TextAlignmentOptions.Center, 6f, upperCase: true);

            // No Figma o "Pausado" fica no canto direito, logo acima do calendário.
            TextMeshProUGUI paused = kit.Text(root, "Pausado", "Pausado", kit.Bold, 14f, theme.Warning, TextAlignmentOptions.Center, 40f, upperCase: true);
            HudKit.Place(paused.rectTransform, BottomRight, BottomRight, new Vector2(-36f, 157f), new Vector2(120f, 37f));

            Set(view, "clock", refs.Clock);
            Set(view, "infoRoot", info.gameObject);
            Set(view, "infoText", message);
            Set(view, "pausedRoot", paused.gameObject);
            return view;
        }

        private const float DockBottom = 28f;
        private const float DockHeight = 124f;
        private const float CardsBottom = DockBottom + DockHeight + 16f;

        /// <summary>Um botão redondo da doca, na ordem do Figma.</summary>
        private sealed class DockSlotSpec
        {
            public string Label;
            public string Icon;
            public string Hotkey;
            public float X;
            public BuildDockView.SlotKind Kind;
            public BuildingCategory[] Categories = new BuildingCategory[0];
            public bool OpensResearch;
        }

        private static void BuildDock(HudKit kit, RectTransform root, SceneRefs refs, List<BuildingData> buildings)
        {
            RectTransform dock = HudKit.Place(HudKit.Rect("Doca de construção", root), BottomCenter, BottomCenter, new Vector2(0f, DockBottom), new Vector2(924f, DockHeight));
            BuildDockView view = dock.gameObject.AddComponent<BuildDockView>();

            // Cartões abertos ficam numa fileira acima da doca.
            RectTransform cards = HudKit.Place(HudKit.Rect("Cartões de construção", root), BottomCenter, BottomCenter, new Vector2(0f, CardsBottom), new Vector2(0f, 186f));
            HudKit.Row(cards.gameObject, 8f, TextAnchor.LowerCenter, controlWidth: false);
            HudKit.Fit(cards.gameObject, true, false);
            BuildCardView template = BuildCard(kit, cards);

            DiamondButton(kit, dock, "Demolir", "acao_demolir", 0f, false);
            Button undo = DiamondButton(kit, dock, "Desfazer", "acao_desfazer", 62f, true);
            DiamondButton(kit, dock, "Sobreposições", "acao_sobreposicoes", 822f, false);
            DiamondButton(kit, dock, "Menu", "acao_menu", 884f, false);
            QuickActionButton(kit, dock);

            // Os 8 tipos de construção do jogo cabem nos 6 grupos do Figma. Defesa ainda não tem construção.
            var specs = new[]
            {
                new DockSlotSpec { Label = "Estradas", Icon = "construcao_estrada", Hotkey = "Z", X = 124f, Kind = BuildDockView.SlotKind.Road },
                new DockSlotSpec { Label = "Moradia", Icon = "construcao_moradia", Hotkey = "X", X = 216f, Categories = new[] { BuildingCategory.Housing, BuildingCategory.Decoration } },
                new DockSlotSpec { Label = "Produção", Icon = "construcao_producao", Hotkey = "C", X = 308f, Categories = new[] { BuildingCategory.Production, BuildingCategory.Energy } },
                new DockSlotSpec { Label = "Armazém", Icon = "construcao_armazem", Hotkey = "V", X = 546f, Categories = new[] { BuildingCategory.Logistics, BuildingCategory.Commerce } },
                new DockSlotSpec { Label = "Defesa", Icon = "status_defesa", Hotkey = "B", X = 638f },
                new DockSlotSpec { Label = "Ciência", Icon = "construcao_ciencia", Hotkey = "N", X = 730f, Categories = new[] { BuildingCategory.Education, BuildingCategory.Health }, OpensResearch = true }
            };

            var serialized = new SerializedObject(view);
            SerializedProperty slots = serialized.FindProperty("slots");
            slots.arraySize = specs.Length;
            for (int i = 0; i < specs.Length; i++)
            {
                DockSlotSpec spec = specs[i];
                CategoryButton(kit, dock, spec, out Button button, out Image ring, out Image icon, out TMP_Text label);

                SerializedProperty slot = slots.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("Kind").enumValueIndex = (int)spec.Kind;
                slot.FindPropertyRelative("OpensResearch").boolValue = spec.OpensResearch;
                SerializedProperty categories = slot.FindPropertyRelative("Categories");
                categories.arraySize = spec.Categories.Length;
                for (int c = 0; c < spec.Categories.Length; c++)
                {
                    categories.GetArrayElementAtIndex(c).intValue = (int)spec.Categories[c];
                }

                slot.FindPropertyRelative("Button").objectReferenceValue = button;
                slot.FindPropertyRelative("Ring").objectReferenceValue = ring;
                slot.FindPropertyRelative("Icon").objectReferenceValue = icon;
                slot.FindPropertyRelative("Label").objectReferenceValue = label;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            Set(view, "simulation", refs.Simulation);
            Set(view, "buildingSystem", refs.Buildings);
            Set(view, "toolModeController", refs.Tools);
            Set(view, "buildHudController", refs.BuildHud);
            Set(view, "cardTemplate", template);
            Set(view, "cardsParent", cards);
            SetArray(view, "buildings", buildings.ToArray());
            Set(view, "fallbackArt", kit.Icon("acao_martelo"));
            Set(view, "roadArt", kit.Icon("construcao_estrada"));
            Set(view, "undoButton", undo);
            template.gameObject.SetActive(false);
        }

        /// <summary>Botão redondo 70×90: anel, ícone, rótulo embaixo e o selo do atalho no canto.</summary>
        private static void CategoryButton(HudKit kit, RectTransform dock, DockSlotSpec spec, out Button button, out Image ring, out Image icon, out TMP_Text label)
        {
            HudTheme theme = kit.Theme;
            RectTransform frame = HudKit.Place(HudKit.Rect(spec.Label, dock), TopLeft, TopLeft, new Vector2(spec.X, -17f), new Vector2(70f, 90f));

            ring = Disc(kit, frame, "Anel", 70f, theme.TextTertiary);
            HudKit.Place(ring.rectTransform, TopCenter, TopCenter, Vector2.zero, new Vector2(70f, 70f));
            ring.raycastTarget = true;
            Image inside = Disc(kit, ring.transform, "Fundo", 64f, theme.Panel);
            icon = kit.Image(inside.transform, "Ícone", kit.Icon(spec.Icon), theme.TextPrimary);
            HudKit.Place(icon.rectTransform, Center, Center, Vector2.zero, new Vector2(33.6f, 33.6f));

            button = ring.gameObject.AddComponent<Button>();
            button.targetGraphic = inside;
            // Desligado, o fundo fica igual; quem apaga é o ícone (BuildDockView). O padrão deixaria o fundo meio transparente.
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;

            label = kit.Text(frame, "Rótulo", spec.Label, kit.SemiBold, 12f, theme.TextSecondary, TextAlignmentOptions.Center, 8f, upperCase: true);
            HudKit.Place(label.rectTransform, BottomCenter, BottomCenter, Vector2.zero, new Vector2(90f, 14f));

            Image badge = kit.Image(frame, "Atalho", null, theme.PanelSunken);
            HudKit.Place(badge.rectTransform, TopLeft, TopLeft, new Vector2(56f, 6f), new Vector2(17f, 17f));
            kit.Border(badge.transform, theme.Border);
            TextMeshProUGUI key = kit.Text(badge.transform, "Tecla", spec.Hotkey, kit.SemiBold, 12f, theme.TextSecondary, TextAlignmentOptions.Center);
            HudKit.Stretch(key.rectTransform);
        }

        /// <summary>Losango 40×40 com ícone escuro. Sem ação no jogo, fica desligado (apagado).</summary>
        private static Button DiamondButton(HudKit kit, RectTransform dock, string name, string iconName, float x, bool interactable)
        {
            HudTheme theme = kit.Theme;
            Image diamond = kit.Image(dock, name, kit.Shape("LosangoCheio"), theme.TextTertiary, raycast: true);
            diamond.preserveAspect = false;
            HudKit.Place(diamond.rectTransform, TopLeft, TopLeft, new Vector2(x, -42f), new Vector2(40f, 40f));
            Image icon = kit.Image(diamond.transform, "Ícone", kit.Icon(iconName), theme.TextInverse);
            HudKit.Place(icon.rectTransform, Center, Center, Vector2.zero, new Vector2(18f, 18f));

            Button button = diamond.gameObject.AddComponent<Button>();
            button.targetGraphic = diamond;
            button.interactable = interactable;
            return button;
        }

        /// <summary>Círculo central "Ação rápida" (habilidade ativa do líder, ainda sem ação no jogo).</summary>
        private static void QuickActionButton(HudKit kit, RectTransform dock)
        {
            HudTheme theme = kit.Theme;
            Image ring = Disc(kit, dock, "Ação rápida", 124f, theme.TextPrimary);
            HudKit.Place(ring.rectTransform, TopLeft, TopLeft, new Vector2(400f, 0f), new Vector2(124f, 124f));
            Image inside = Disc(kit, ring.transform, "Fundo", 116f, theme.Panel);
            TextMeshProUGUI text = kit.Text(inside.transform, "Texto", "Ação\nrápida", kit.ExtraBold, 18f, theme.TextPrimary, TextAlignmentOptions.Center, 10f, upperCase: true);
            text.lineSpacing = -20f;
            HudKit.Stretch(text.rectTransform);
        }

        private static BuildCardView BuildCard(HudKit kit, Transform parent)
        {
            HudTheme theme = kit.Theme;
            Image background = kit.Image(parent, "Cartão modelo", null, theme.PanelRaised, raycast: true);
            background.rectTransform.sizeDelta = new Vector2(172f, 186f);
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            HudKit.Column(background.gameObject, 8f, TextAnchor.UpperLeft, new RectOffset(12, 12, 12, 12));
            Image border = kit.Border(background.transform, theme.Border);

            Image artFrame = kit.Image(background.transform, "Arte", null, theme.Panel);
            HudKit.FixedSize(artFrame.gameObject, -1f, 70f);
            Image art = kit.Image(artFrame.transform, "Ícone", kit.Icon("construcao_moradia"), theme.TextPrimary);
            HudKit.Place(art.rectTransform, Center, Center, Vector2.zero, new Vector2(38f, 38f));
            TextMeshProUGUI size = kit.Text(artFrame.transform, "Tamanho", "2×2", kit.SemiBold, 12f, theme.TextTertiary, TextAlignmentOptions.TopRight);
            HudKit.Place(size.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(40f, 14f));

            TextMeshProUGUI name = kit.Text(background.transform, "Nome", "Construção", kit.Bold, 22f, theme.TextPrimary, TextAlignmentOptions.TopLeft, wrap: true);
            HudKit.FixedSize(name.gameObject, -1f, 50f);

            RectTransform costs = HudKit.Rect("Custo", background.transform);
            HudKit.Row(costs.gameObject, 12f, TextAnchor.MiddleLeft);
            HudKit.FixedSize(costs.gameObject, -1f, 24f);

            BuildCardView view = background.gameObject.AddComponent<BuildCardView>();
            for (int i = 0; i < 2; i++)
            {
                RectTransform slot = HudKit.Rect($"Custo {i + 1}", costs);
                slot.sizeDelta = new Vector2(50f, 24f);
                HudKit.Row(slot.gameObject, 4f, TextAnchor.MiddleLeft);
                Image icon = kit.Image(slot, "Ícone", null, theme.TextPrimary);
                HudKit.FixedSize(icon.gameObject, 24f, 24f);
                TextMeshProUGUI amount = kit.Text(slot, "Quantidade", "0", kit.Bold, 18f, theme.TextPrimary);

                Set(view, $"costSlots.Array.data[{i}].root", slot.gameObject);
                Set(view, $"costSlots.Array.data[{i}].icon", icon);
                Set(view, $"costSlots.Array.data[{i}].amount", amount);
            }

            Set(view, "theme", theme);
            Set(view, "border", border);
            Set(view, "borderNormal", kit.Shape("Borda1px_9s"));
            Set(view, "borderSelected", kit.Shape("Borda2px_9s"));
            Set(view, "art", art);
            Set(view, "sizeText", size);
            Set(view, "nameText", name);
            return view;
        }

        private static void BuildFeedbackRouter(HudKit kit, RectTransform root, SceneRefs refs, NotificationFeedView feed, ToastView toast)
        {
            HudFeedbackRouter router = root.gameObject.AddComponent<HudFeedbackRouter>();
            Set(router, "simulation", refs.Simulation);
            Set(router, "buildingSystem", refs.Buildings);
            Set(router, "toolModeController", refs.Tools);
            Set(router, "theme", kit.Theme);
            Set(router, "notifications", feed);
            Set(router, "toast", toast);
        }

        // ---------- Dados ----------

        /// <summary>Recursos sem ícone recebem o do redesign. Ícones já escolhidos não são trocados.</summary>
        private static void AssignResourceIcons(HudKit kit)
        {
            var iconByType = new Dictionary<ResourceType, string>
            {
                { ResourceType.Food, "recurso_comida" },
                { ResourceType.Water, "recurso_agua" },
                { ResourceType.Wood, "recurso_madeira" },
                { ResourceType.Scrap, "recurso_sucata" },
                { ResourceType.Fuel, "recurso_combustivel" },
                { ResourceType.Medicine, "recurso_remedios" }
            };

            foreach (ResourceDefinition definition in LoadAll<ResourceDefinition>())
            {
                if (definition.Icon == null && iconByType.TryGetValue(definition.ResourceType, out string icon))
                {
                    Set(definition, "icon", kit.Icon(icon));
                }
            }
        }

        /// <summary>Todas as BuildingData com prefab, por nome. As que não têm ícone recebem um do redesign.</summary>
        private static List<BuildingData> LoadBuildings(HudKit kit)
        {
            var buildings = new List<BuildingData>();
            foreach (BuildingData data in LoadAll<BuildingData>())
            {
                if (data.Prefab == null)
                {
                    Debug.LogWarning($"[Reclaim] '{data.name}' não tem prefab e ficou fora da doca.", data);
                    continue;
                }

                if (data.Icon == null)
                {
                    Set(data, "icon", kit.Icon(GuessBuildingIcon(data)));
                }

                buildings.Add(data);
            }

            buildings.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return buildings;
        }

        private static string GuessBuildingIcon(BuildingData data)
        {
            string id = data.Id.ToLowerInvariant();
            if (data.CountsAsHouse || id.Contains("house") || id.Contains("casa")) return "construcao_moradia";
            if (id.Contains("storage") || id.Contains("armaz")) return "construcao_armazem";
            if (id.Contains("industry") || id.Contains("oficina")) return "construcao_producao";
            return "acao_martelo";
        }

        /// <summary>Desliga a barra e a doca antigas. A confirmação de estrada continua ligada.</summary>
        private static void DisableLegacyHud()
        {
            TopHeaderHudController[] legacy = Object.FindObjectsByType<TopHeaderHudController>(FindObjectsInactive.Include);
            for (int i = 0; i < legacy.Length; i++)
            {
                Undo.RecordObject(legacy[i], "Desligar HUD antiga");
                legacy[i].enabled = false;

                Transform hud = legacy[i].transform;
                for (int c = 0; c < hud.childCount; c++)
                {
                    GameObject child = hud.GetChild(c).gameObject;
                    if (child.GetComponentInChildren<ConfirmBuildUI>(true) != null || !child.activeSelf)
                    {
                        continue;
                    }

                    Undo.RecordObject(child, "Desligar HUD antiga");
                    child.SetActive(false);
                    Debug.Log($"[Reclaim] HUD antiga desligada: {child.name}", child);
                }
            }
        }

        private static void ReportMissing(SceneRefs refs)
        {
            if (refs.Clock == null) Debug.LogWarning("[Reclaim] SimulationClock não encontrado; calendário e estação ficam desligados.");
            if (refs.DayNight == null) Debug.LogWarning("[Reclaim] DayNightCycle não encontrado; dia e noite fica desligado.");
            if (refs.Buildings == null || refs.Tools == null) Debug.LogWarning("[Reclaim] BuildingSystem ou ToolModeController não encontrado; a doca fica desligada.");
        }

        // ---------- Utilitários ----------

        private static GameObject FindRoot()
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (canvas.name == RootName && canvas.transform.parent == null)
                {
                    return canvas.gameObject;
                }
            }

            return null;
        }

        private static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        private static IEnumerable<T> LoadAll<T>() where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets/Data" }))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    yield return asset;
                }
            }
        }

        private static void Set(Object target, string path, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null)
            {
                Debug.LogError($"[Reclaim] Campo '{path}' não existe em {target.GetType().Name}.", target);
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (EditorUtility.IsPersistent(target))
            {
                EditorUtility.SetDirty(target);
            }
        }

        private static void SetArray(Object target, string path, Object[] values)
        {
            var serialized = new SerializedObject(target);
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
    }
}
