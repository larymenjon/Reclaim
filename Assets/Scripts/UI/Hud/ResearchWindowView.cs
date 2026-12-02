using System.Collections.Generic;
using System.Globalization;
using Reclaim.Construction;
using Reclaim.Input;
using Reclaim.Research;
using Reclaim.Settlement;
using Reclaim.Work;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Reclaim.UI.Hud
{
    /// <summary>
    /// Janela de Pesquisa do Figma (06c): árvore em colunas por tier, à esquerda, e o detalhe da pesquisa
    /// escolhida à direita, com Pesquisar e Colocar na fila. O tier de cada pesquisa é a profundidade dos
    /// pré-requisitos (sem pré-requisito é Tier I). Abre pela Ação rápida, pela doca ou pelo laboratório.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class ResearchWindowView : MonoBehaviour
    {
        private const float TreeWidth = 1022f;
        private const float MaxCardWidth = 260f;
        private const float ColumnGap = 40f;
        private const float RefreshInterval = 0.25f;

        private static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };

        public static ResearchWindowView Instance { get; private set; }

        [SerializeField] private HudTheme theme;
        [SerializeField] private GameObject window;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform tree;
        [SerializeField] private RectTransform columnTemplate;
        [SerializeField] private ResearchNodeView nodeTemplate;
        [SerializeField] private Sprite iconDone;
        [SerializeField] private Sprite iconResearch;
        [SerializeField] private Sprite iconLocked;
        [SerializeField] private Sprite borderThin;
        [SerializeField] private Sprite borderThick;

        [Header("Detalhe")]
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailDescription;
        [SerializeField] private TMP_Text costValue;
        [SerializeField] private TMP_Text timeValue;
        [SerializeField] private TMP_Text requiresValue;
        [SerializeField] private TMP_Text unlocksValue;
        [SerializeField] private TMP_Text note;
        [SerializeField] private Button startButton;
        [SerializeField] private TMP_Text startLabel;
        [SerializeField] private Button queueButton;
        [SerializeField] private TMP_Text queueLabel;

        private readonly Dictionary<ResearchData, ResearchNodeView> _nodes = new Dictionary<ResearchData, ResearchNodeView>();
        private readonly Dictionary<ResearchData, int> _tiers = new Dictionary<ResearchData, int>();
        private SettlementContext _context;
        private ResearchSystem _research;
        private ResearchData _selected;
        private float _nextRefresh;

        public bool IsOpen => window != null && window.activeSelf;

        private void Awake()
        {
            Instance = this;
            window.SetActive(false);
            columnTemplate.gameObject.SetActive(false);
            nodeTemplate.gameObject.SetActive(false);
            closeButton.onClick.AddListener(Close);
            startButton.onClick.AddListener(StartSelected);
            queueButton.onClick.AddListener(ToggleQueueSelected);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Unsubscribe();
        }

        /// <summary>Chamado pelo ResearchPanel quando a colônia nasce.</summary>
        public void Initialize(SettlementContext context)
        {
            Unsubscribe();
            _context = context;
            _research = context != null ? context.Research : null;
            if (_research != null)
            {
                _research.OnResearchStarted += HandleChanged;
                _research.OnResearchCompleted += HandleChanged;
                _research.OnQueueChanged += Refresh;
            }

            BuildTree();
        }

        private void Unsubscribe()
        {
            if (_research != null)
            {
                _research.OnResearchStarted -= HandleChanged;
                _research.OnResearchCompleted -= HandleChanged;
                _research.OnQueueChanged -= Refresh;
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            if (PointerInput.ConsumeEscape())
            {
                Close();
                return;
            }

            if (UnityEngine.Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = UnityEngine.Time.unscaledTime + RefreshInterval;
                Refresh();
            }
        }

        public void Open()
        {
            if (_research == null)
            {
                return;
            }

            if (_selected == null)
            {
                _selected = _research.Current != null ? _research.Current : FirstAvailable();
            }

            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Refresh();
        }

        public void Close()
        {
            window.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void HandleChanged(ResearchData research)
        {
            Refresh();
        }

        // ---------- Árvore ----------

        private void BuildTree()
        {
            for (int i = tree.childCount - 1; i >= 0; i--)
            {
                Transform child = tree.GetChild(i);
                if (child != columnTemplate.transform)
                {
                    Destroy(child.gameObject);
                }
            }

            _nodes.Clear();
            _tiers.Clear();
            if (_research == null)
            {
                return;
            }

            int tierCount = 0;
            foreach (ResearchData research in _research.All)
            {
                if (research != null)
                {
                    tierCount = Mathf.Max(tierCount, TierOf(research, 0) + 1);
                }
            }

            float width = tierCount == 0 ? MaxCardWidth : Mathf.Min(MaxCardWidth, (TreeWidth - ColumnGap * (tierCount - 1)) / tierCount);
            for (int tier = 0; tier < tierCount; tier++)
            {
                RectTransform column = Instantiate(columnTemplate, tree);
                column.name = "Tier " + RomanOf(tier);
                column.gameObject.SetActive(true);
                column.GetComponentInChildren<TMP_Text>().text = "Tier " + RomanOf(tier);

                // Concluídas primeiro, depois na ordem do catálogo.
                List<ResearchData> inTier = new List<ResearchData>();
                foreach (ResearchData research in _research.All)
                {
                    if (research != null && _tiers[research] == tier)
                    {
                        inTier.Add(research);
                    }
                }

                inTier.Sort((a, b) => _research.IsCompleted(b).CompareTo(_research.IsCompleted(a)));
                foreach (ResearchData research in inTier)
                {
                    ResearchNodeView node = Instantiate(nodeTemplate, column);
                    node.name = research.DisplayName;
                    node.gameObject.SetActive(true);
                    node.Layout.preferredWidth = width;
                    node.Layout.minWidth = width;
                    node.Tier.text = "Tier " + RomanOf(tier);
                    node.Name.text = research.DisplayName;
                    ResearchData captured = research;
                    node.Button.onClick.AddListener(() => Select(captured));
                    _nodes[research] = node;
                }
            }
        }

        private int TierOf(ResearchData research, int depth)
        {
            if (_tiers.TryGetValue(research, out int known))
            {
                return known;
            }

            int tier = 0;
            if (depth < 16)
            {
                for (int i = 0; i < research.Prerequisites.Count; i++)
                {
                    if (research.Prerequisites[i] != null)
                    {
                        tier = Mathf.Max(tier, TierOf(research.Prerequisites[i], depth + 1) + 1);
                    }
                }
            }

            _tiers[research] = tier;
            return tier;
        }

        private static string RomanOf(int tier) => tier < Roman.Length ? Roman[tier] : (tier + 1).ToString();

        private void Select(ResearchData research)
        {
            _selected = research;
            Refresh();
        }

        private ResearchData FirstAvailable()
        {
            foreach (ResearchData research in _research.All)
            {
                if (_research.IsAvailable(research))
                {
                    return research;
                }
            }

            return _research.All.Count > 0 ? _research.All[0] : null;
        }

        // ---------- Conteúdo ----------

        private void Refresh()
        {
            if (!IsOpen || _research == null)
            {
                return;
            }

            subtitle.text = SubtitleText();
            foreach (KeyValuePair<ResearchData, ResearchNodeView> pair in _nodes)
            {
                RefreshNode(pair.Key, pair.Value);
            }

            RefreshDetail();
        }

        private void RefreshNode(ResearchData research, ResearchNodeView node)
        {
            bool done = _research.IsCompleted(research);
            bool running = _research.Current == research;
            bool available = _research.IsAvailable(research);
            bool selected = research == _selected;
            int queued = _research.QueuePosition(research);

            node.Background.color = running ? theme.AccentBackground : theme.PanelRaised;
            node.Group.alpha = done || running || available ? 1f : 0.6f;

            bool thick = done || running || selected;
            node.Border.sprite = thick ? borderThick : borderThin;
            node.Border.color = selected ? theme.Selected
                : running ? theme.Accent
                : done ? theme.Good
                : available ? theme.Border
                : theme.BorderSubtle;

            node.Icon.sprite = done ? iconDone : available || running ? iconResearch : iconLocked;
            node.Icon.color = done ? theme.Good
                : running || selected ? theme.Selected
                : available ? theme.TextSecondary
                : theme.TextTertiary;

            node.Name.color = available || done || running ? theme.TextPrimary : theme.TextSecondary;
            if (done || running || available)
            {
                string unlocks = UnlocksOf(research, ", ");
                node.Detail.text = unlocks.Length > 0 ? "Libera: " + unlocks : done ? "Concluída" : research.Description;
                node.Detail.color = theme.TextSecondary;
            }
            else
            {
                node.Detail.text = "Requer: " + MissingPrerequisites(research, ", ");
                node.Detail.color = theme.Warning;
            }

            float points = _research.PointsOf(research);
            bool started = running || points > 0f;
            node.Bar.SetActive(started && !done);
            node.BarFill.anchorMax = new Vector2(Mathf.Clamp01(points / research.ResearchPoints), 1f);

            string progress = null;
            if (running)
            {
                progress = $"{Percent(research)} · {DaysLeftText(research)}";
            }
            else if (queued > 0)
            {
                progress = started ? $"{Percent(research)} · na fila ({queued}º)" : $"Na fila ({queued}º)";
            }
            else if (started && !done)
            {
                progress = $"{Percent(research)} · pausada";
            }

            node.Progress.gameObject.SetActive(progress != null);
            if (progress != null)
            {
                node.Progress.text = progress;
                node.Progress.color = running ? theme.Selected : theme.TextTertiary;
            }
        }

        private void RefreshDetail()
        {
            ResearchData research = _selected;
            if (research == null)
            {
                detailName.text = "";
                detailDescription.text = "Nenhuma pesquisa cadastrada.";
                startButton.gameObject.SetActive(false);
                queueButton.gameObject.SetActive(false);
                return;
            }

            bool done = _research.IsCompleted(research);
            bool running = _research.Current == research;
            bool available = _research.IsAvailable(research);
            int queued = _research.QueuePosition(research);

            detailName.text = research.DisplayName;
            detailDescription.text = research.Description;
            costValue.text = $"{research.ResearchPoints:0} pontos";
            timeValue.text = done ? "Concluída" : TimeText(research);
            string requires = PrerequisitesOf(research, " · ");
            requiresValue.text = requires.Length > 0 ? requires : "Nada";
            string unlocks = UnlocksOf(research, " · ");
            unlocksValue.text = unlocks.Length > 0 ? unlocks : "—";

            string message;
            Color color = theme.Warning;
            if (done)
            {
                message = "Pesquisa concluída.";
                color = theme.Good;
            }
            else if (running)
            {
                message = $"Em andamento: {Percent(research)}, {DaysLeftText(research)}.";
                color = theme.Selected;
            }
            else if (!available)
            {
                message = "Pesquise antes: " + MissingPrerequisites(research, ", ") + ".";
            }
            else if (_research.Current != null)
            {
                message = queued > 0
                    ? $"Na fila, na {queued}ª posição. Começa sozinha quando as anteriores terminarem."
                    : $"{_research.Current.DisplayName} está em andamento. Pesquisar agora pausa ela sem perder o progresso; na fila, esta começa quando a atual terminar.";
            }
            else
            {
                message = "Nenhuma pesquisa em andamento.";
                color = theme.TextTertiary;
            }

            if (!done && CountScientists(out _) == 0)
            {
                message += " Ninguém está pesquisando: construa um Laboratório e designe Cientistas nele.";
                color = theme.Warning;
            }

            note.text = message;
            note.color = color;

            startButton.gameObject.SetActive(!done);
            startButton.interactable = available && !running;
            startLabel.text = running ? "Pesquisando" : "Pesquisar";

            bool canQueue = available && !running && _research.Current != null;
            queueButton.gameObject.SetActive(!done && !running);
            queueButton.interactable = canQueue || queued > 0;
            queueLabel.text = queued > 0 ? "Tirar da fila" : "Colocar na fila";
        }

        private void StartSelected()
        {
            if (_selected != null && _research.TryStart(_selected))
            {
                Refresh();
            }
        }

        private void ToggleQueueSelected()
        {
            if (_selected == null)
            {
                return;
            }

            if (_research.QueuePosition(_selected) > 0)
            {
                _research.Dequeue(_selected);
            }
            else
            {
                _research.Enqueue(_selected);
            }

            Refresh();
        }

        // ---------- Textos ----------

        private string SubtitleText()
        {
            int scientists = CountScientists(out int educated);
            string team = scientists == 0
                ? "Nenhum cientista: construa um Laboratório e designe Cientistas nele"
                : $"{scientists} {(scientists == 1 ? "cientista" : "cientistas")} ({educated} {(educated == 1 ? "formado" : "formados")})";
            string current = _research.Current != null ? $"Pesquisando: {_research.Current.DisplayName}" : "Nenhuma pesquisa em andamento";
            string queue = _research.Queue.Count > 0 ? $" · {_research.Queue.Count} na fila" : "";
            return $"{team} · {current}{queue}";
        }

        private string Percent(ResearchData research)
        {
            return $"{Mathf.FloorToInt(Mathf.Clamp01(_research.PointsOf(research) / research.ResearchPoints) * 100f)}%";
        }

        private string DaysLeftText(ResearchData research)
        {
            float days = DaysLeft(research, out _);
            return days < 0f ? "parada" : FormatDays(days);
        }

        private string TimeText(ResearchData research)
        {
            float days = DaysLeft(research, out int scientists);
            if (days < 0f)
            {
                return "Sem cientistas";
            }

            return $"{FormatDays(days)} com {scientists} {(scientists == 1 ? "cientista" : "cientistas")}";
        }

        /// <summary>
        /// Dias de jogo para terminar. A pesquisa em andamento usa o ritmo medido; as outras, o que os cientistas
        /// de agora fariam num expediente. -1 quando ninguém pesquisa.
        /// </summary>
        private float DaysLeft(ResearchData research, out int scientists)
        {
            scientists = CountScientists(out int educated);
            float remaining = Mathf.Max(0f, research.ResearchPoints - _research.PointsOf(research));
            if (scientists == 0)
            {
                return -1f;
            }

            if (research == _research.Current)
            {
                float seconds = _research.EstimatedSecondsLeft();
                if (seconds >= 0f)
                {
                    return seconds / (_context.SecondsPerGameHour * 24f);
                }
            }

            ResearchCatalog catalog = _research.Catalog;
            float perHour = catalog != null ? catalog.PointsPerScientistHour : 1f;
            float untrained = catalog != null ? catalog.UntrainedMultiplier : 1f;
            float shiftHours = _context.Settings != null ? Mathf.Max(1f, _context.Settings.WorkEndHour - _context.Settings.WorkStartHour) : 10f;
            float perDay = (educated + (scientists - educated) * untrained) * perHour * shiftHours;
            return perDay <= 0f ? -1f : remaining / perDay;
        }

        private static string FormatDays(float days)
        {
            if (days < 1f)
            {
                return "menos de 1 dia";
            }

            int rounded = Mathf.CeilToInt(days);
            return rounded == 1 ? "1 dia" : $"{rounded.ToString(CultureInfo.InvariantCulture)} dias";
        }

        private int CountScientists(out int educated)
        {
            int scientists = 0;
            educated = 0;
            if (_context == null || _context.Roster == null)
            {
                return 0;
            }

            foreach (Citizen citizen in _context.Roster.All)
            {
                if (citizen != null && citizen.Job == JobType.Scientist)
                {
                    scientists++;
                    educated += citizen.IsEducated ? 1 : 0;
                }
            }

            return scientists;
        }

        private static string PrerequisitesOf(ResearchData research, string separator)
        {
            List<string> names = new List<string>();
            for (int i = 0; i < research.Prerequisites.Count; i++)
            {
                if (research.Prerequisites[i] != null)
                {
                    names.Add(research.Prerequisites[i].DisplayName);
                }
            }

            return string.Join(separator, names);
        }

        private string MissingPrerequisites(ResearchData research, string separator)
        {
            List<string> names = new List<string>();
            for (int i = 0; i < research.Prerequisites.Count; i++)
            {
                ResearchData prerequisite = research.Prerequisites[i];
                if (prerequisite != null && !_research.IsCompleted(prerequisite))
                {
                    names.Add(prerequisite.DisplayName);
                }
            }

            return string.Join(separator, names);
        }

        private static string UnlocksOf(ResearchData research, string separator)
        {
            List<string> names = new List<string>();
            BuildingCatalog catalog = BuildingCatalog.Load();
            if (catalog == null)
            {
                return "";
            }

            for (int i = 0; i < catalog.Buildings.Count; i++)
            {
                BuildingData data = catalog.Buildings[i];
                if (data == null)
                {
                    continue;
                }

                for (int r = 0; r < data.RequiredResearch.Count; r++)
                {
                    if (data.RequiredResearch[r] == research)
                    {
                        names.Add(data.DisplayName);
                        break;
                    }
                }
            }

            return string.Join(separator, names);
        }
    }
}
