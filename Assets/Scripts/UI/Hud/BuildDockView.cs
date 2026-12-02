using System.Collections.Generic;
using Reclaim.Construction;
using Reclaim.Economy;
using Reclaim.Gameplay;
using Reclaim.Settlement;
using Reclaim.Simulation;
using Reclaim.UI.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.Hud
{
    /// <summary>
    /// Doca de construção no estilo Cities: Skylines 2. Embaixo, uma barra de abas por categoria
    /// (Vias, Produção, Moradia, Armazenagem, Educação, Saúde, Comércio, Energia, Decoração) e a aba
    /// Pesquisa. Clicar numa aba abre os cartões daquela categoria acima da barra; clicar de novo fecha.
    /// As construções vêm do BuildingCatalog (Assets/Resources); sem ele, da lista montada pela HUD.
    /// Cartão bloqueado fica apagado e, ao clicar, a HUD avisa o que falta.
    /// </summary>
    public class BuildDockView : MonoBehaviour
    {
        private const float TabBarHeight = 44f;
        private const float TabSpacing = 6f;
        private const float TabGap = 8f;

        private sealed class Tab
        {
            public string Label;
            public BuildingCategory Category;
            public bool IsRoad;
            public bool IsResearch;
            public Image Background;
            public TMP_Text Text;
        }

        [Header("Fonte de dados")]
        [SerializeField] private ColonySimulation simulation;
        [SerializeField] private BuildingSystem buildingSystem;
        [SerializeField] private ToolModeController toolModeController;
        [SerializeField] private BuildHudController buildHudController;

        [Header("Cartões")]
        [Tooltip("Cartão modelo, desligado na cena. Cada construção ganha uma cópia.")]
        [SerializeField] private BuildCardView cardTemplate;
        [SerializeField] private Transform cardsParent;
        [SerializeField] private List<BuildingData> buildings = new List<BuildingData>();
        [Tooltip("Arte usada quando a BuildingData não tem ícone.")]
        [SerializeField] private Sprite fallbackArt;

        [Header("Estrada")]
        [SerializeField] private bool includeRoad = true;
        [SerializeField] private string roadName = "Estrada";
        [SerializeField] private Sprite roadArt;

        [Header("Abas")]
        [Tooltip("Começa com as abas fechadas (só a barra de categorias aparece).")]
        [SerializeField] private bool startCollapsed = true;

        private readonly List<BuildingData> _catalog = new List<BuildingData>();
        private readonly List<BuildCardView> _buildingCards = new List<BuildCardView>();
        private readonly List<Tab> _tabs = new List<Tab>();
        private BuildCardView _roadCard;
        private Tab _openTab;
        private bool _isDirty = true;

        private ResourceStock Stock => simulation.Resources;

        private void Awake()
        {
            if (simulation == null || buildingSystem == null || toolModeController == null || buildHudController == null || cardTemplate == null)
            {
                Debug.LogError("[BuildDockView] Referências incompletas. Rode Reclaim > Criar HUD do redesign de novo.", this);
                enabled = false;
                return;
            }

            cardTemplate.gameObject.SetActive(false);
        }

        private void Start()
        {
            LoadCatalog();
            CreateCards();
            CreateTabBar();
            OpenTab(startCollapsed ? null : FirstBuildingTab());
            _isDirty = true;
        }

        private void OnEnable()
        {
            Stock.OnResourceChanged += HandleResourceChanged;
            buildingSystem.OnSelectedBuildingChanged += HandleSelectionChanged;
            buildingSystem.OnBuildingCompleted += HandleBuildingCompleted;
            toolModeController.OnModeChanged += HandleModeChanged;
            SettlementNotices.Posted += HandleSettlementNotice;
            _isDirty = true;
        }

        private void OnDisable()
        {
            Stock.OnResourceChanged -= HandleResourceChanged;
            buildingSystem.OnSelectedBuildingChanged -= HandleSelectionChanged;
            buildingSystem.OnBuildingCompleted -= HandleBuildingCompleted;
            toolModeController.OnModeChanged -= HandleModeChanged;
            SettlementNotices.Posted -= HandleSettlementNotice;
        }

        private void LateUpdate()
        {
            if (!_isDirty || !Stock.IsInitialized)
            {
                return;
            }

            _isDirty = false;
            RefreshStates();
        }

        /// <summary>Pesquisa concluída e outras novidades da colônia podem liberar cartões.</summary>
        private void HandleSettlementNotice(SettlementNoticeKind kind, string title, string message) => _isDirty = true;

        private void HandleResourceChanged(ResourceType type, float amount, float capacity) => _isDirty = true;

        private void HandleSelectionChanged(BuildingData data) => _isDirty = true;

        private void HandleBuildingCompleted(Building building) => _isDirty = true;

        private void HandleModeChanged(GameMode mode) => _isDirty = true;

        // ---------- Cartões ----------

        private void LoadCatalog()
        {
            _catalog.Clear();
            BuildingCatalog catalog = BuildingCatalog.Load();
            IReadOnlyList<BuildingData> source = catalog != null && catalog.Buildings.Count > 0 ? catalog.Buildings : buildings;
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] != null && source[i].Prefab != null)
                {
                    _catalog.Add(source[i]);
                }
            }
        }

        private void CreateCards()
        {
            for (int i = 0; i < _catalog.Count; i++)
            {
                BuildingData data = _catalog[i];
                BuildCardView card = Instantiate(cardTemplate, cardsParent);
                card.name = $"Cartão {data.DisplayName}";
                bool hasIcon = data.Icon != null;
                card.Bind(data.DisplayName, hasIcon ? data.Icon : fallbackArt, !hasIcon, data.Size, data.Costs, Stock, () => ToggleBuilding(data));
                _buildingCards.Add(card);
            }

            if (includeRoad)
            {
                _roadCard = Instantiate(cardTemplate, cardsParent);
                _roadCard.name = "Cartão Estrada";
                _roadCard.Bind(roadName, roadArt, true, Vector2Int.zero, null, Stock, ToggleRoad);
            }
        }

        private void RefreshStates()
        {
            bool inBuildMode = toolModeController.CurrentMode == GameMode.Build;
            for (int i = 0; i < _catalog.Count; i++)
            {
                BuildingData data = _catalog[i];
                BuildCardState state = inBuildMode && buildingSystem.SelectedBuilding == data ? BuildCardState.Selected
                    : !buildingSystem.IsUnlocked(data, out _) ? BuildCardState.Locked
                    : buildingSystem.CanAfford(data) ? BuildCardState.Available
                    : BuildCardState.Insufficient;
                _buildingCards[i].SetState(state, Stock);
            }

            if (_roadCard != null)
            {
                bool roadSelected = toolModeController.CurrentMode == GameMode.Road;
                _roadCard.SetState(roadSelected ? BuildCardState.Selected : BuildCardState.Available, Stock);
            }

            RefreshTabColors();
        }

        private void ToggleBuilding(BuildingData data)
        {
            bool alreadySelected = toolModeController.CurrentMode == GameMode.Build && buildingSystem.SelectedBuilding == data;
            if (alreadySelected)
            {
                buildHudController.SelectIdleTool();
            }
            else
            {
                // Se estiver bloqueada, o BuildingSystem recusa e avisa o motivo (a HUD mostra no aviso rápido).
                buildHudController.SelectBuildingTool(data);
            }
        }

        private void ToggleRoad()
        {
            if (toolModeController.CurrentMode == GameMode.Road)
            {
                buildHudController.SelectIdleTool();
            }
            else
            {
                buildHudController.SelectRoadTool();
            }
        }

        // ---------- Abas ----------

        /// <summary>Barra de abas criada por código embaixo da doca; a doca sobe para dar lugar a ela.</summary>
        private void CreateTabBar()
        {
            RectTransform dock = (RectTransform)transform;
            RectTransform bar = new GameObject("Abas de construção", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(dock.parent, false);
            bar.anchorMin = dock.anchorMin;
            bar.anchorMax = dock.anchorMax;
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(dock.anchoredPosition.x, dock.anchoredPosition.y);
            bar.sizeDelta = new Vector2(0f, TabBarHeight);
            HorizontalLayoutGroup layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = TabSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.childAlignment = TextAnchor.MiddleCenter;
            ContentSizeFitter fitter = bar.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            dock.anchoredPosition += new Vector2(0f, TabBarHeight + TabGap);

            if (includeRoad)
            {
                AddTab(bar, new Tab { Label = "Vias", IsRoad = true });
            }

            foreach (BuildingCategory category in System.Enum.GetValues(typeof(BuildingCategory)))
            {
                if (HasCategory(category))
                {
                    AddTab(bar, new Tab { Label = BuildingCategoryNames.Display(category), Category = category });
                }
            }

            AddTab(bar, new Tab { Label = "Pesquisa", IsResearch = true });
        }

        private void AddTab(RectTransform bar, Tab tab)
        {
            HudTheme theme = cardTemplate.Theme;
            GameObject go = new GameObject("Aba " + tab.Label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(bar, false);
            tab.Background = go.GetComponent<Image>();
            tab.Background.color = theme.Panel;
            go.GetComponent<Button>().targetGraphic = tab.Background;
            go.GetComponent<Button>().onClick.AddListener(() => HandleTabClicked(tab));
            LayoutElement element = go.GetComponent<LayoutElement>();
            element.minWidth = 118f;
            element.preferredWidth = 118f;

            GameObject textObject = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(go.transform, false);
            RectTransform textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            tab.Text = textObject.GetComponent<TextMeshProUGUI>();
            if (cardTemplate.Font != null)
            {
                tab.Text.font = cardTemplate.Font;
            }

            tab.Text.text = tab.Label.ToUpperInvariant();
            tab.Text.fontSize = 17f;
            tab.Text.fontStyle = FontStyles.Bold;
            tab.Text.alignment = TextAlignmentOptions.Center;
            tab.Text.raycastTarget = false;
            _tabs.Add(tab);
        }

        private void HandleTabClicked(Tab tab)
        {
            if (tab.IsResearch)
            {
                ResearchPanel panel = FindAnyObjectByType<ResearchPanel>();
                if (panel != null)
                {
                    panel.Toggle();
                }

                return;
            }

            OpenTab(_openTab == tab ? null : tab);
        }

        private void OpenTab(Tab tab)
        {
            _openTab = tab;
            for (int i = 0; i < _catalog.Count; i++)
            {
                _buildingCards[i].gameObject.SetActive(tab != null && !tab.IsRoad && _catalog[i].Category == tab.Category);
            }

            if (_roadCard != null)
            {
                _roadCard.gameObject.SetActive(tab != null && tab.IsRoad);
            }

            RefreshTabColors();
        }

        private void RefreshTabColors()
        {
            HudTheme theme = cardTemplate.Theme;
            for (int i = 0; i < _tabs.Count; i++)
            {
                Tab tab = _tabs[i];
                bool open = tab == _openTab;
                tab.Background.color = open ? theme.Selected : theme.Panel;
                tab.Text.color = open ? theme.TextInverse : AllLocked(tab) ? theme.TextTertiary : theme.TextPrimary;
            }
        }

        /// <summary>Categoria sem nenhuma construção liberada aparece apagada na barra.</summary>
        private bool AllLocked(Tab tab)
        {
            if (tab.IsRoad || tab.IsResearch)
            {
                return false;
            }

            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i].Category == tab.Category && buildingSystem.IsUnlocked(_catalog[i], out _))
                {
                    return false;
                }
            }

            return true;
        }

        private bool HasCategory(BuildingCategory category)
        {
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (_catalog[i].Category == category)
                {
                    return true;
                }
            }

            return false;
        }

        private Tab FirstBuildingTab()
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                if (!_tabs[i].IsRoad && !_tabs[i].IsResearch)
                {
                    return _tabs[i];
                }
            }

            return null;
        }
    }
}
