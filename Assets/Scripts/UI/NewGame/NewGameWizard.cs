using Reclaim.Flow;
using Reclaim.Input;
using Reclaim.Leaders;
using Reclaim.UI.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Novo jogo do redesign (telas 02a a 02d do Figma): Líder, Colônia, Mapa e Dificuldade,
    /// com o Resumo da partida à direita. Guarda as escolhas em NewGameSettings e usa o
    /// NewGameSetupManager para voltar ao menu ou começar a partida.
    /// Teclado: setas trocam o líder no passo 1, Enter avança, Esc volta.
    /// </summary>
    public class NewGameWizard : MonoBehaviour
    {
        private const int StepLeader = 0;
        private const int StepColony = 1;
        private const int StepMap = 2;
        private const int StepDifficulty = 3;
        private const int StepCount = 4;

        [SerializeField] private NewGameSetupManager manager;
        [SerializeField] private HudTheme theme;

        [Header("Dados")]
        [SerializeField] private LeaderData[] leaders = new LeaderData[7];
        [Tooltip("Ícone de cada especialização, na ordem do enum LeaderSpecialization.")]
        [SerializeField] private Sprite[] specializationIcons = new Sprite[7];
        [SerializeField] private NewGameMapOption[] maps = new NewGameMapOption[3];
        [SerializeField] private NewGameDifficultyOption[] difficulties = new NewGameDifficultyOption[3];

        [Header("Bandeira (Ferrugem, Musgo, Osso, Aço, Carvão)")]
        [SerializeField] private Color[] flagColors = new Color[5];
        [Tooltip("Cor do símbolo para cada cor de tecido, na mesma posição.")]
        [SerializeField] private Color[] flagSymbolColors = new Color[5];
        [SerializeField] private Sprite[] flagSymbols = new Sprite[5];

        [Header("Resumo: valores antes de mapa e dificuldade")]
        [SerializeField, Min(0)] private int baseFamilies = 5;
        [SerializeField, Min(0)] private int baseHope = 60;
        [SerializeField, Min(0)] private int baseWood = 120;
        [SerializeField, Min(0)] private int baseScrap = 120;
        [SerializeField, Min(0f)] private float baseFoodDays = 10f;
        [SerializeField, Min(0f)] private float baseWaterDays = 10f;
        [Tooltip("Nome de cada nível do medidor de risco, de 1 a 5.")]
        [SerializeField] private string[] riskLabels = { "Tranquilo", "Exigente", "Duro", "Brutal", "Implacável" };

        [Header("Estrutura")]
        [SerializeField] private GameObject[] stepPanels = new GameObject[StepCount];
        [SerializeField] private WizardStepView[] steps = new WizardStepView[StepCount];
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backLabel;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;

        [Header("1 · Líder")]
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text catchphrase;
        [SerializeField] private TMP_Text leaderName;
        [SerializeField] private TMP_Text leaderDescription;
        [SerializeField] private Image specializationIcon;
        [SerializeField] private TMP_Text specializationText;
        [SerializeField] private AbilityView passive;
        [SerializeField] private AbilityView active;
        [SerializeField] private AbilityView dilemma;
        [SerializeField] private GameObject buffsColumn;
        [SerializeField] private TMP_Text buffsText;
        [SerializeField] private GameObject debuffsColumn;
        [SerializeField] private TMP_Text debuffsText;
        [SerializeField] private SelectableFrame[] leaderThumbnails = new SelectableFrame[7];
        [SerializeField] private Image[] leaderThumbnailPortraits = new Image[7];

        [Header("2 · Colônia")]
        [SerializeField] private TMP_InputField colonyNameInput;
        [SerializeField] private FlagView flagPreview;
        [SerializeField] private SelectableFrame[] colorSwatches = new SelectableFrame[5];
        [SerializeField] private SelectableFrame[] symbolSwatches = new SelectableFrame[5];
        [SerializeField] private Image[] symbolSwatchIcons = new Image[5];

        [Header("3 · Mapa")]
        [SerializeField] private MapCardView[] mapCards = new MapCardView[3];

        [Header("4 · Dificuldade")]
        [SerializeField] private DifficultyCardView[] difficultyCards = new DifficultyCardView[3];
        [SerializeField] private Toggle sandboxToggle;

        [Header("Resumo da partida")]
        [SerializeField] private SummaryView summary;

        private int _step;
        private int _leader;
        private int _map;
        private int _difficulty;
        private int _flagColor;
        private int _flagSymbol;
        private string _colonyName;

        private void Start()
        {
            _leader = Clamp(manager != null ? manager.SelectedLeaderIndex : 0, leaders.Length);
            _map = Clamp(manager != null ? manager.SelectedMapIndex : 0, maps.Length);
            _difficulty = Clamp(manager != null ? manager.SelectedDifficultyIndex : 1, difficulties.Length);
            _flagColor = Clamp(NewGameSettings.FlagBackgroundIndex, flagColors.Length);
            _flagSymbol = Clamp(NewGameSettings.FlagSymbolIndex, flagSymbols.Length);
            _colonyName = NewGameSettings.CityName;

            BindButtons();
            FillStaticContent();
            ShowStep(StepLeader);
            RefreshAll();
        }

        private void Update()
        {
            if (_step == StepLeader)
            {
                if (PointerInput.KeyPressedThisFrame(Key.RightArrow)) SelectLeader((_leader + 1) % Mathf.Max(1, leaders.Length));
                if (PointerInput.KeyPressedThisFrame(Key.LeftArrow)) SelectLeader((_leader - 1 + leaders.Length) % Mathf.Max(1, leaders.Length));
            }

            bool typing = colonyNameInput != null && colonyNameInput.isFocused;
            if (typing)
            {
                return;
            }

            if (PointerInput.KeyPressedThisFrame(Key.Enter) || PointerInput.KeyPressedThisFrame(Key.NumpadEnter)) Next();
            if (PointerInput.KeyPressedThisFrame(Key.Escape)) Back();
        }

        // ---------- Navegação ----------

        public void Next()
        {
            if (_step < StepDifficulty)
            {
                ShowStep(_step + 1);
                return;
            }

            SaveChoices();
            if (manager != null)
            {
                manager.OnContinuePressed();
            }
        }

        public void Back()
        {
            if (_step > StepLeader)
            {
                ShowStep(_step - 1);
                return;
            }

            SaveChoices();
            if (manager != null)
            {
                manager.OnBackPressed();
            }
        }

        private void ShowStep(int step)
        {
            _step = Mathf.Clamp(step, 0, StepCount - 1);
            for (int i = 0; i < stepPanels.Length; i++)
            {
                if (stepPanels[i] != null) stepPanels[i].SetActive(i == _step);
            }

            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] != null) steps[i].SetState(theme, i, _step);
            }

            if (backLabel != null) backLabel.text = _step == StepLeader ? "Menu" : "Voltar";
            if (nextLabel != null) nextLabel.text = _step == StepDifficulty ? "Começar" : "Próximo";
        }

        private void BindButtons()
        {
            if (backButton != null) backButton.onClick.AddListener(Back);
            if (nextButton != null) nextButton.onClick.AddListener(Next);

            for (int i = 0; i < steps.Length; i++)
            {
                int index = i;
                if (steps[i]?.button != null) steps[i].button.onClick.AddListener(() => ShowStep(index));
            }

            BindFrames(leaderThumbnails, SelectLeader);
            BindFrames(colorSwatches, SelectFlagColor);
            BindFrames(symbolSwatches, SelectFlagSymbol);
            for (int i = 0; i < mapCards.Length; i++)
            {
                int index = i;
                if (mapCards[i]?.frame?.button != null) mapCards[i].frame.button.onClick.AddListener(() => SelectMap(index));
            }

            for (int i = 0; i < difficultyCards.Length; i++)
            {
                int index = i;
                if (difficultyCards[i]?.frame?.button != null) difficultyCards[i].frame.button.onClick.AddListener(() => SelectDifficulty(index));
            }

            if (colonyNameInput != null)
            {
                colonyNameInput.text = _colonyName;
                colonyNameInput.onValueChanged.AddListener(OnColonyNameChanged);
            }

            if (sandboxToggle != null)
            {
                sandboxToggle.isOn = NewGameSettings.Sandbox;
            }
        }

        private static void BindFrames(SelectableFrame[] frames, System.Action<int> onSelect)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                int index = i;
                if (frames[i]?.button != null) frames[i].button.onClick.AddListener(() => onSelect(index));
            }
        }

        // ---------- Escolhas ----------

        private void SelectLeader(int index)
        {
            _leader = Clamp(index, leaders.Length);
            RefreshLeader();
            RefreshSummary();
        }

        private void SelectFlagColor(int index)
        {
            _flagColor = Clamp(index, flagColors.Length);
            RefreshColony();
            RefreshSummary();
        }

        private void SelectFlagSymbol(int index)
        {
            _flagSymbol = Clamp(index, flagSymbols.Length);
            RefreshColony();
            RefreshSummary();
        }

        private void SelectMap(int index)
        {
            _map = Clamp(index, maps.Length);
            RefreshMaps();
            RefreshSummary();
        }

        private void SelectDifficulty(int index)
        {
            _difficulty = Clamp(index, difficulties.Length);
            RefreshDifficulties();
            RefreshSummary();
        }

        private void OnColonyNameChanged(string value)
        {
            _colonyName = string.IsNullOrWhiteSpace(value) ? NewGameSettings.DefaultCityName : value.Trim();
            RefreshSummary();
        }

        private void SaveChoices()
        {
            if (manager != null)
            {
                manager.SetLeader(_leader);
                manager.SetMap(_map);
                manager.SetDifficulty(_difficulty);
                manager.SetCityName(_colonyName);
            }

            NewGameSettings.FlagBackgroundIndex = _flagColor;
            NewGameSettings.FlagSymbolColorIndex = _flagColor;
            NewGameSettings.FlagSymbolIndex = _flagSymbol;
            NewGameSettings.Sandbox = sandboxToggle != null && sandboxToggle.isOn;
        }

        // ---------- Tela ----------

        private void FillStaticContent()
        {
            for (int i = 0; i < leaderThumbnailPortraits.Length && i < leaders.Length; i++)
            {
                CoverSprite.Apply(leaderThumbnailPortraits[i], leaders[i] != null ? leaders[i].Portrait : null);
            }

            for (int i = 0; i < colorSwatches.Length && i < flagColors.Length; i++)
            {
                Image fill = colorSwatches[i]?.button != null ? colorSwatches[i].button.targetGraphic as Image : null;
                if (fill != null) fill.color = flagColors[i];
            }

            for (int i = 0; i < symbolSwatchIcons.Length && i < flagSymbols.Length; i++)
            {
                if (symbolSwatchIcons[i] == null) continue;

                symbolSwatchIcons[i].sprite = flagSymbols[i];
                symbolSwatchIcons[i].enabled = flagSymbols[i] != null;
            }

            for (int i = 0; i < mapCards.Length && i < maps.Length; i++)
            {
                if (mapCards[i] != null && maps[i] != null) mapCards[i].Show(maps[i]);
            }

            for (int i = 0; i < difficultyCards.Length && i < difficulties.Length; i++)
            {
                if (difficultyCards[i] != null && difficulties[i] != null) difficultyCards[i].Show(difficulties[i], theme);
            }
        }

        private void RefreshAll()
        {
            RefreshLeader();
            RefreshColony();
            RefreshMaps();
            RefreshDifficulties();
            RefreshSummary();
        }

        private void RefreshLeader()
        {
            LeaderData leader = CurrentLeader;
            for (int i = 0; i < leaderThumbnails.Length; i++)
            {
                leaderThumbnails[i]?.SetSelected(theme, i == _leader, theme.BorderSubtle);
            }

            if (leader == null)
            {
                return;
            }

            CoverSprite.Apply(portrait, leader.Portrait);

            if (catchphrase != null) catchphrase.text = $"\"{leader.Catchphrase}\"";
            if (leaderName != null) leaderName.text = leader.LeaderName;
            if (leaderDescription != null) leaderDescription.text = FirstParagraph(leader.Description);

            int specialization = (int)leader.Specialization;
            if (specializationIcon != null)
            {
                Sprite icon = specialization >= 0 && specialization < specializationIcons.Length ? specializationIcons[specialization] : null;
                specializationIcon.sprite = icon;
                specializationIcon.enabled = icon != null;
            }

            if (specializationText != null) specializationText.text = $"{SpecializationName(leader.Specialization)} · {leader.SubDescription}";

            passive?.Show("Passiva", leader.PassiveName, leader.PassiveDescription);
            active?.Show($"Ativa · recarga {leader.ActiveCooldownDays:0} dias", leader.ActiveName, leader.ActiveDescription);
            dilemma?.Show("Dilema exclusivo", leader.DilemmaName, leader.DilemmaDescription);

            ShowList(buffsColumn, buffsText, leader.Buffs);
            ShowList(debuffsColumn, debuffsText, leader.Debuffs);
        }

        private void RefreshColony()
        {
            flagPreview?.Show(FlagColor, FlagSymbol, FlagSymbolColor);
            for (int i = 0; i < colorSwatches.Length; i++)
            {
                colorSwatches[i]?.SetSelected(theme, i == _flagColor, theme.Border);
            }

            for (int i = 0; i < symbolSwatches.Length; i++)
            {
                symbolSwatches[i]?.SetSelected(theme, i == _flagSymbol, theme.Border);
            }
        }

        private void RefreshMaps()
        {
            for (int i = 0; i < mapCards.Length; i++)
            {
                mapCards[i]?.frame?.SetSelected(theme, i == _map, theme.Border);
            }
        }

        private void RefreshDifficulties()
        {
            for (int i = 0; i < difficultyCards.Length; i++)
            {
                difficultyCards[i]?.frame?.SetSelected(theme, i == _difficulty, theme.Border);
            }
        }

        private void RefreshSummary()
        {
            if (summary == null)
            {
                return;
            }

            NewGameMapOption map = CurrentMap;
            NewGameDifficultyOption difficulty = CurrentDifficulty;
            LeaderData leader = CurrentLeader;

            summary.flag?.Show(FlagColor, FlagSymbol, FlagSymbolColor);
            SetText(summary.colonyName, _colonyName);
            SetText(summary.leaderAndMap, $"{(leader != null ? leader.LeaderName : "?")} · {(map != null ? map.displayName : "?")}");

            float consumption = difficulty != null ? Mathf.Max(0.01f, difficulty.consumptionMultiplier) : 1f;
            SetText(summary.families, baseFamilies.ToString());
            SetText(summary.hope, baseHope.ToString());
            SetText(summary.wood, Mathf.RoundToInt(baseWood * (map != null ? map.woodMultiplier : 1f)).ToString());
            SetText(summary.scrap, Mathf.RoundToInt(baseScrap * (map != null ? map.scrapMultiplier : 1f)).ToString());
            SetText(summary.foodDays, Mathf.FloorToInt(baseFoodDays / consumption).ToString());
            SetText(summary.waterDays, Mathf.FloorToInt(baseWaterDays / consumption).ToString());
            SetText(summary.firstHorde, difficulty != null ? difficulty.firstHordeNight.ToString() : "?");
            SetText(summary.entrances, map != null ? map.hordeEntrances.ToString() : "?");

            int risk = Mathf.Clamp(1 + (difficulty != null ? difficulty.risk : 0) + (map != null ? map.risk : 0), 1, 5);
            string riskLabel = riskLabels != null && risk - 1 < riskLabels.Length ? riskLabels[risk - 1] : risk.ToString();
            summary.ShowRisk(theme, risk, riskLabel);
            summary.ShowTags(theme, leader != null ? leader.Buffs : null, leader != null ? leader.Debuffs : null);
        }

        // ---------- Utilitários ----------

        private LeaderData CurrentLeader => _leader >= 0 && _leader < leaders.Length ? leaders[_leader] : null;
        private NewGameMapOption CurrentMap => _map >= 0 && _map < maps.Length ? maps[_map] : null;
        private NewGameDifficultyOption CurrentDifficulty => _difficulty >= 0 && _difficulty < difficulties.Length ? difficulties[_difficulty] : null;
        private Color FlagColor => _flagColor < flagColors.Length ? flagColors[_flagColor] : Color.gray;
        private Color FlagSymbolColor => _flagColor < flagSymbolColors.Length ? flagSymbolColors[_flagColor] : Color.white;
        private Sprite FlagSymbol => _flagSymbol < flagSymbols.Length ? flagSymbols[_flagSymbol] : null;

        private static void ShowList(GameObject column, TMP_Text text, string[] lines)
        {
            bool hasLines = lines != null && lines.Length > 0;
            if (column != null) column.SetActive(hasLines);
            if (text != null) text.text = hasLines ? string.Join("\n", lines) : string.Empty;
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null) text.text = value;
        }

        /// <summary>A descrição do líder traz o efeito num segundo parágrafo; a tela mostra só o primeiro.</summary>
        private static string FirstParagraph(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            int split = text.IndexOf("\n\n", System.StringComparison.Ordinal);
            return split > 0 ? text.Substring(0, split) : text;
        }

        private static string SpecializationName(LeaderSpecialization specialization)
        {
            switch (specialization)
            {
                case LeaderSpecialization.Construction: return "Construção";
                case LeaderSpecialization.Defense: return "Defesa";
                case LeaderSpecialization.Food: return "Comida";
                case LeaderSpecialization.Health: return "Saúde";
                case LeaderSpecialization.Exploration: return "Exploração";
                case LeaderSpecialization.Resources: return "Recursos";
                case LeaderSpecialization.Morale: return "Moral";
                default: return specialization.ToString();
            }
        }

        private static int Clamp(int value, int count) => Mathf.Clamp(value, 0, Mathf.Max(0, count - 1));
    }
}
