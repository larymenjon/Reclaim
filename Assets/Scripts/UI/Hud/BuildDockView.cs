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
    /// "Doca" do Figma: botões redondos por grupo (Estradas, Moradia, Produção, Armazém, Defesa, Ciência),
    /// o botão central de ação rápida e os losangos de ação (Demolir, Desfazer, Sobreposições, Menu).
    /// Clicar num grupo abre os cartões daquelas construções acima da doca; clicar de novo fecha.
    /// As construções vêm do BuildingCatalog (Assets/Resources); sem ele, da lista montada pela HUD.
    /// Cartão bloqueado fica apagado e, ao clicar, a HUD avisa o que falta.
    /// </summary>
    public class BuildDockView : MonoBehaviour
    {
        public enum SlotKind
        {
            Buildings = 0,
            Road = 1
        }

        /// <summary>Um botão redondo da doca. Os componentes são ligados pelo construtor da HUD.</summary>
        [System.Serializable]
        public sealed class Slot
        {
            public SlotKind Kind;
            [Tooltip("Categorias de construção que este botão mostra.")]
            public BuildingCategory[] Categories = new BuildingCategory[0];
            [Tooltip("Também abre o painel de pesquisa.")]
            public bool OpensResearch;
            public Button Button;
            public Image Ring;
            public Image Icon;
            public TMP_Text Label;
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

        [Header("Botões")]
        [SerializeField] private Slot[] slots = new Slot[0];
        [SerializeField] private Button undoButton;

        [Header("Painel dos cartões e informação")]
        [Tooltip("Moldura atrás da fileira de cartões; aparece junto com eles.")]
        [SerializeField] private GameObject cardsPanel;
        [Tooltip("Faixa com nome, tamanho e descrição da construção escolhida.")]
        [SerializeField] private GameObject infoRoot;
        [SerializeField] private TMP_Text infoName;
        [SerializeField] private TMP_Text infoDescription;

        [Header("Ação rápida")]
        [SerializeField] private Button quickButton;
        [SerializeField] private Image quickRing;
        [SerializeField] private TMP_Text quickLabel;
        [SerializeField] private GameObject quickMenu;
        [SerializeField] private Button researchButton;

        private bool _quickOpen;

        private readonly List<BuildingData> _catalog = new List<BuildingData>();
        private readonly List<BuildCardView> _buildingCards = new List<BuildCardView>();
        private BuildCardView _roadCard;
        private Slot _openSlot;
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
            BindSlots();
            SetQuickMenu(false);
            OpenSlot(null);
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

            RefreshSlotColors();
            RefreshInfo();
        }

        private bool HasVisibleCard()
        {
            for (int i = 0; i < _buildingCards.Count; i++)
            {
                if (_buildingCards[i].gameObject.activeSelf)
                {
                    return true;
                }
            }

            return _roadCard != null && _roadCard.gameObject.activeSelf;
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

        // ---------- Botões redondos ----------

        private void BindSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                if (slot.Button != null)
                {
                    slot.Button.onClick.AddListener(() => HandleSlotClicked(slot));
                }
            }

            if (undoButton != null)
            {
                undoButton.onClick.AddListener(toolModeController.UndoLast);
            }

            if (quickButton != null)
            {
                quickButton.onClick.AddListener(ToggleQuickMenu);
            }

            if (researchButton != null)
            {
                researchButton.onClick.AddListener(ToggleResearch);
            }
        }

        private static void ToggleResearch()
        {
            ResearchPanel panel = FindAnyObjectByType<ResearchPanel>();
            if (panel != null)
            {
                panel.Toggle();
            }
        }

        /// <summary>Ação rápida abre os atalhos (Famílias, Expedições, Pesquisa, Rádio) e fecha os cartões.</summary>
        private void ToggleQuickMenu()
        {
            SetQuickMenu(!_quickOpen);
            if (_quickOpen)
            {
                OpenSlot(null);
            }
        }

        private void SetQuickMenu(bool open)
        {
            _quickOpen = open;
            if (quickMenu != null)
            {
                quickMenu.SetActive(open);
            }

            HudTheme theme = cardTemplate.Theme;
            if (quickRing != null)
            {
                quickRing.color = open ? theme.Selected : theme.TextPrimary;
            }

            if (quickLabel != null)
            {
                quickLabel.color = open ? theme.Selected : theme.TextPrimary;
            }
        }

        /// <summary>Faixa de informação: aparece enquanto uma construção está escolhida para posicionar.</summary>
        private void RefreshInfo()
        {
            if (infoRoot == null)
            {
                return;
            }

            BuildingData data = toolModeController.CurrentMode == GameMode.Build ? buildingSystem.SelectedBuilding : null;
            infoRoot.SetActive(data != null);
            if (data == null)
            {
                return;
            }

            infoName.text = data.DisplayName;
            string size = $"{data.Size.x}×{data.Size.y}";
            infoDescription.text = string.IsNullOrWhiteSpace(data.Description) ? size : $"{size} · {data.Description}";
        }

        private void HandleSlotClicked(Slot slot)
        {
            if (slot.OpensResearch)
            {
                ResearchPanel panel = FindAnyObjectByType<ResearchPanel>();
                if (panel != null)
                {
                    panel.Toggle();
                }
            }

            if (_openSlot != slot)
            {
                SetQuickMenu(false);
            }

            OpenSlot(_openSlot == slot ? null : slot);
        }

        private void OpenSlot(Slot slot)
        {
            _openSlot = slot;
            for (int i = 0; i < _catalog.Count; i++)
            {
                _buildingCards[i].gameObject.SetActive(slot != null && slot.Kind == SlotKind.Buildings && Contains(slot, _catalog[i].Category));
            }

            if (_roadCard != null)
            {
                _roadCard.gameObject.SetActive(slot != null && slot.Kind == SlotKind.Road);
            }

            if (cardsPanel != null)
            {
                cardsPanel.SetActive(slot != null && HasVisibleCard());
            }

            RefreshSlotColors();
        }

        private void RefreshSlotColors()
        {
            HudTheme theme = cardTemplate.Theme;
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                bool open = slot == _openSlot;
                bool empty = IsEmpty(slot);
                if (slot.Ring != null)
                {
                    slot.Ring.color = open ? theme.Selected : theme.TextTertiary;
                }

                if (slot.Icon != null)
                {
                    slot.Icon.color = empty || AllLocked(slot) ? theme.TextTertiary : theme.TextPrimary;
                }

                if (slot.Label != null)
                {
                    slot.Label.color = open ? theme.Selected : theme.TextSecondary;
                }

                if (slot.Button != null)
                {
                    slot.Button.interactable = !empty;
                }
            }
        }

        private static bool Contains(Slot slot, BuildingCategory category)
        {
            for (int i = 0; i < slot.Categories.Length; i++)
            {
                if (slot.Categories[i] == category)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Botão sem nenhuma construção (nem pesquisa) fica apagado e não clica.</summary>
        private bool IsEmpty(Slot slot)
        {
            if (slot.Kind == SlotKind.Road)
            {
                return !includeRoad;
            }

            if (slot.OpensResearch)
            {
                return false;
            }

            for (int i = 0; i < _catalog.Count; i++)
            {
                if (Contains(slot, _catalog[i].Category))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Grupo sem nenhuma construção liberada aparece com o ícone apagado.</summary>
        private bool AllLocked(Slot slot)
        {
            if (slot.Kind == SlotKind.Road || slot.OpensResearch)
            {
                return false;
            }

            for (int i = 0; i < _catalog.Count; i++)
            {
                if (Contains(slot, _catalog[i].Category) && buildingSystem.IsUnlocked(_catalog[i], out _))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
