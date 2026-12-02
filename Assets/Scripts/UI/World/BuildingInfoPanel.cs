using System.Collections.Generic;
using System.Text;
using Reclaim.Construction;
using Reclaim.Economy;
using Reclaim.Gameplay;
using Reclaim.Grid;
using Reclaim.Input;
using Reclaim.Population;
using Reclaim.Settlement;
using Reclaim.Settlement.AI;
using Reclaim.Work;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Reclaim.UI.World
{
    /// <summary>
    /// Painel da construção. Com nenhuma ferramenta ativa, clicar numa construção mostra o que ela
    /// faz e, conforme o tipo: o andamento da obra (etapa, material, construtores), as famílias que
    /// moram nela, os ofícios com "+" e "-" para designar trabalhadores, o estoque do armazém e a
    /// pesquisa do laboratório.
    /// O "+" chama primeiro gente de uma família que já trabalha ali, depois da família com mais
    /// adultos livres, então as famílias tendem a trabalhar juntas no mesmo posto.
    /// </summary>
    public class BuildingInfoPanel : MonoBehaviour
    {
        private const float PanelWidth = 440f;
        private const float RefreshInterval = 0.25f;

        private sealed class JobRow
        {
            public JobType Job;
            public TMP_Text Count;
            public TMP_Text Workers;
        }

        private readonly List<JobRow> _jobRows = new List<JobRow>();
        private readonly Dictionary<string, TMP_Text> _statusTexts = new Dictionary<string, TMP_Text>();
        private SettlementContext _context;
        private CitizenDirector _director;
        private BuildingSystem _buildings;
        private InputHandler _input;
        private ToolModeController _tools;

        private RectTransform _root;
        private RectTransform _body;
        private Building _current;
        private Workplace _workplace;
        private TMP_Text _status;
        private RectTransform _progressFill;
        private TMP_Text _freeWorkers;
        private float _nextRefresh;

        public void Initialize(SettlementContext context, CitizenDirector director, BuildingSystem buildings, InputHandler input, ToolModeController tools)
        {
            _context = context;
            _director = director;
            _buildings = buildings;
            _input = input;
            _tools = tools;

            Canvas canvas = RuntimeUiKit.CreateCanvas(transform, "BuildingInfoCanvas", 50);
            _root = RuntimeUiKit.Rect("Âncora", canvas.transform);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(1f, 0.5f);
            _root.anchoredPosition = new Vector2(-32f, 40f);
            _root.sizeDelta = new Vector2(PanelWidth, 10f);
            Close();

            if (_input != null)
            {
                _input.OnPrimaryPressed += HandlePrimaryPressed;
            }
        }

        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.OnPrimaryPressed -= HandlePrimaryPressed;
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_current == null || PointerInput.KeyPressedThisFrame(Key.Escape) || _tools != null && _tools.CurrentMode != GameMode.None)
            {
                Close();
                return;
            }

            // Obra que terminou com o painel aberto ganha as seções de construção pronta.
            if (_current.IsConstructionComplete && _progressFill != null)
            {
                Open(_current);
                return;
            }

            if (UnityEngine.Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = UnityEngine.Time.unscaledTime + RefreshInterval;
                Refresh();
            }
        }

        private bool IsOpen => _body != null;

        // ---------- Seleção ----------

        private void HandlePrimaryPressed(GridCoordinate cell, Vector3 worldPoint)
        {
            if (_tools != null && _tools.CurrentMode != GameMode.None)
            {
                return;
            }

            // Clique num morador abre o painel do morador, não o da construção atrás dele.
            if (CitizenInspectorPanel.PickUnderPointer(_context.Roster) != null)
            {
                Close();
                return;
            }

            Building building = FindBuildingAt(cell);
            if (building == null)
            {
                Close();
                return;
            }

            Open(building);
        }

        private Building FindBuildingAt(GridCoordinate cell)
        {
            if (_context.Grid == null || !_context.Grid.TryGetCell(cell, out GridCellData data) || data.Occupant == null)
            {
                return null;
            }

            GameObject occupant = data.Occupant as GameObject;
            return occupant != null ? occupant.GetComponent<Building>() : null;
        }

        private void Open(Building building)
        {
            Close();
            _current = building;
            _workplace = building.GetComponent<Workplace>();
            Build();
            Refresh();
        }

        private void Close()
        {
            _current = null;
            _workplace = null;
            _status = null;
            _progressFill = null;
            _freeWorkers = null;
            _jobRows.Clear();
            _statusTexts.Clear();
            if (_root != null)
            {
                RuntimeUiKit.ClearChildren(_root);
            }

            _body = null;
        }

        // ---------- Montagem ----------

        private void Build()
        {
            BuildingData data = _current.Data;
            _body = RuntimeUiKit.ColumnPanel("Painel da construção", _root, PanelWidth, 8f, 16);
            RectTransform frame = (RectTransform)_body.parent;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(1f, 0.5f);
            frame.anchoredPosition = Vector2.zero;

            BuildHeader(data);
            TMP_Text description = RuntimeUiKit.Text(_body, DescriptionOf(data), 18f, FontStyles.Normal, RuntimeUiKit.TextSecondary);

            if (!_current.IsConstructionComplete)
            {
                BuildConstructionSection();
                return;
            }

            if (data.CountsAsHouse)
            {
                BuildStatusSection("Moradores");
            }

            if (data.IsStorage)
            {
                BuildStatusSection("Estoque");
            }

            if (_workplace != null)
            {
                BuildWorkSection();
            }

            if (HasJob(data, JobType.Scientist))
            {
                BuildStatusSection("Pesquisa");
                RuntimeUiKit.Button(_body, "Abrir pesquisa", -1f, 36f, OpenResearch, out _);
            }

            if (HasJob(data, JobType.Student))
            {
                BuildStatusSection("Educação");
            }
        }

        private void BuildHeader(BuildingData data)
        {
            RectTransform header = RuntimeUiKit.Row("Cabeçalho", _body, 8f, 40f);
            TMP_Text title = RuntimeUiKit.Text(header, data.DisplayName, 30f, FontStyles.Bold, RuntimeUiKit.TextPrimary);
            RuntimeUiKit.Flexible(title.gameObject);
            RuntimeUiKit.Button(header, "X", 36f, 36f, Close, out _);

            string category = BuildingCategoryNames.Display(data.Category).ToUpperInvariant();
            RuntimeUiKit.Text(_body, $"{category}  |  {data.Size.x}x{data.Size.y}", 15f, FontStyles.Bold, RuntimeUiKit.TextTertiary);
        }

        private void BuildConstructionSection()
        {
            RuntimeUiKit.Text(_body, "EM OBRA", 16f, FontStyles.Bold, RuntimeUiKit.Warning);
            RuntimeUiKit.ProgressBar(_body, 10f, out UnityEngine.UI.Image fill);
            _progressFill = fill.rectTransform;
            _status = RuntimeUiKit.Text(_body, "", 18f, FontStyles.Normal, RuntimeUiKit.TextPrimary);
        }

        private void BuildStatusSection(string heading)
        {
            RuntimeUiKit.Text(_body, heading.ToUpperInvariant(), 16f, FontStyles.Bold, RuntimeUiKit.TextTertiary);
            TMP_Text text = RuntimeUiKit.Text(_body, "", 18f, FontStyles.Normal, RuntimeUiKit.TextPrimary);
            text.name = heading;
            _statusTexts[heading] = text;
        }

        private void BuildWorkSection()
        {
            RuntimeUiKit.Text(_body, "TRABALHADORES", 16f, FontStyles.Bold, RuntimeUiKit.TextTertiary);
            _freeWorkers = RuntimeUiKit.Text(_body, "", 16f, FontStyles.Normal, RuntimeUiKit.TextSecondary);

            IReadOnlyList<JobSlot> slots = _workplace.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                _jobRows.Add(BuildJobRow(slots[i].job));
            }
        }

        private JobRow BuildJobRow(JobType job)
        {
            RectTransform card = RuntimeUiKit.Rect("Ofício " + JobTypeNames.Display(job), _body);
            card.gameObject.AddComponent<UnityEngine.UI.Image>().color = RuntimeUiKit.PanelRaised;
            RuntimeUiKit.Column(card.gameObject, 4f, 10);

            RectTransform row = RuntimeUiKit.Row("Linha", card, 6f, 34f);
            TMP_Text name = RuntimeUiKit.Text(row, JobTypeNames.Display(job), 20f, FontStyles.Bold, RuntimeUiKit.TextPrimary);
            RuntimeUiKit.Flexible(name.gameObject);
            RuntimeUiKit.Button(row, "-", 34f, 34f, () => ChangeWorkers(job, false), out _);
            TMP_Text count = RuntimeUiKit.Text(row, "0/0", 20f, FontStyles.Bold, RuntimeUiKit.TextPrimary);
            count.alignment = TextAlignmentOptions.Center;
            RuntimeUiKit.Size(count.gameObject, 56f, -1f);
            RuntimeUiKit.Button(row, "+", 34f, 34f, () => ChangeWorkers(job, true), out _);

            TMP_Text description = RuntimeUiKit.Text(card, JobTypeNames.Description(job), 15f, FontStyles.Normal, RuntimeUiKit.TextSecondary);
            TMP_Text workers = RuntimeUiKit.Text(card, "", 15f, FontStyles.Italic, RuntimeUiKit.TextTertiary);

            return new JobRow { Job = job, Count = count, Workers = workers };
        }

        // ---------- Conteúdo ----------

        private void Refresh()
        {
            if (_current == null)
            {
                return;
            }

            if (!_current.IsConstructionComplete)
            {
                RefreshConstruction();
                return;
            }

            SetStatus("Moradores", HousingText());
            SetStatus("Estoque", StockText());
            SetStatus("Pesquisa", ResearchText());
            SetStatus("Educação", EducationText());
            RefreshJobs();
        }

        private void RefreshConstruction()
        {
            RuntimeUiKit.SetProgress(_progressFill, _current.ConstructionProgress01);
            ConstructionSite site = _context.Work != null ? _context.Work.FindSite(_current) : null;
            StringBuilder text = new StringBuilder();
            string stage = _current.CurrentStage == Building.ConstructionStage.Foundation ? "Fundação" : "Estrutura";
            text.Append($"Etapa: {stage} ({_current.ConstructionProgress01 * 100f:0}%)\n");

            if (site != null && site.MaterialsRequired > 0)
            {
                text.Append($"Material na obra: {site.MaterialsDelivered}/{site.MaterialsRequired}");
                if (site.MaterialsInTransit > 0)
                {
                    text.Append($" ({site.MaterialsInTransit} a caminho)");
                }

                text.Append('\n');
            }

            if (_current.RequiresLabor)
            {
                text.Append($"Construtores: {_current.ActiveBuilders}/{_current.MaxBuilders}");
                if (_current.ActiveBuilders == 0)
                {
                    text.Append("\n<color=#E0A83A>Ninguém livre para construir. Deixe adultos sem ofício ou designe Construtores na Oficina.</color>");
                }
            }
            else
            {
                text.Append($"Faltam {Mathf.CeilToInt(_current.ConstructionSecondsRemaining)} s");
            }

            _status.text = text.ToString();
        }

        private void RefreshJobs()
        {
            if (_workplace == null)
            {
                return;
            }

            for (int i = 0; i < _jobRows.Count; i++)
            {
                JobRow row = _jobRows[i];
                row.Count.text = $"{_workplace.AssignedTo(row.Job)}/{_workplace.CapacityOf(row.Job)}";
                row.Workers.text = WorkerNames(_workplace.WorkersOf(row.Job));
            }

            _freeWorkers.text = $"Adultos sem ofício: {_context.Roster.CountFreeAdults()}. O + chama primeiro quem é da mesma família.";
        }

        private void ChangeWorkers(JobType job, bool add)
        {
            if (_workplace == null)
            {
                return;
            }

            if (add)
            {
                _workplace.TryAssign(job);
            }
            else
            {
                _workplace.Unassign(job);
            }

            Refresh();
        }

        private string WorkerNames(IReadOnlyList<Citizen> workers)
        {
            if (workers.Count == 0)
            {
                return "Ninguém designado.";
            }

            List<string> names = new List<string>(workers.Count);
            for (int i = 0; i < workers.Count; i++)
            {
                if (workers[i] != null)
                {
                    names.Add(workers[i].FullName + (workers[i].IsEducated ? " (formado)" : ""));
                }
            }

            return string.Join(", ", names);
        }

        private string HousingText()
        {
            if (_context.Housing == null)
            {
                return "";
            }

            IReadOnlyList<Family> residents = _context.Housing.ResidentsOf(_current);
            StringBuilder text = new StringBuilder($"{residents.Count}/{_current.Data.FamilyCapacity} famílias");
            for (int i = 0; i < residents.Count; i++)
            {
                text.Append($"\n{_director.FamilyLabel(residents[i])}: {residents[i].MembersCount} pessoas");
            }

            if (residents.Count < _current.Data.FamilyCapacity)
            {
                text.Append("\n<color=#8D8A7E>Vaga livre atrai famílias que estão na estrada.</color>");
            }

            return text.ToString();
        }

        private string StockText()
        {
            ResourceStock stock = _context.Stock;
            if (stock == null)
            {
                return "";
            }

            return $"Madeira {stock.GetAmount(ResourceType.Wood):0}/{stock.GetCapacity(ResourceType.Wood):0}   "
                   + $"Sucata {stock.GetAmount(ResourceType.Scrap):0}/{stock.GetCapacity(ResourceType.Scrap):0}\n"
                   + "Construtores retiram aqui o material das obras.";
        }

        private string ResearchText()
        {
            Reclaim.Research.ResearchSystem research = _context.Research;
            if (research == null)
            {
                return "";
            }

            if (research.Current == null)
            {
                return "Nenhuma pesquisa escolhida. Os cientistas ficam parados.";
            }

            return $"{research.Current.DisplayName}: {research.Progress01 * 100f:0}%";
        }

        private string EducationText()
        {
            int educated = 0;
            int total = 0;
            foreach (Citizen citizen in _context.Roster.All)
            {
                if (citizen == null)
                {
                    continue;
                }

                total++;
                if (citizen.IsEducated)
                {
                    educated++;
                }
            }

            return $"Formados na colônia: {educated}/{total}. Crianças vêm à aula sozinhas no horário de trabalho.";
        }

        private void SetStatus(string heading, string text)
        {
            if (_statusTexts.TryGetValue(heading, out TMP_Text label) && label != null)
            {
                label.text = text;
            }
        }

        private void OpenResearch()
        {
            ResearchPanel panel = FindAnyObjectByType<ResearchPanel>();
            if (panel != null)
            {
                panel.Open();
            }
        }

        private static bool HasJob(BuildingData data, JobType job)
        {
            for (int i = 0; i < data.JobSlots.Count; i++)
            {
                if (data.JobSlots[i].job == job)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Descrição do asset; sem ela, um resumo montado a partir do que a construção oferece.</summary>
        private static string DescriptionOf(BuildingData data)
        {
            string description = data.Description;
            bool empty = string.IsNullOrWhiteSpace(description) || description.StartsWith("Sem descri");
            if (!empty)
            {
                return description;
            }

            if (data.CountsAsHouse)
            {
                return data.FamilyCapacity == 1 ? "Abriga 1 família." : $"Abriga {data.FamilyCapacity} famílias.";
            }

            return data.JobSlots.Count > 0 ? "Local de trabalho. Designe moradores nos ofícios abaixo." : "Construção da colônia.";
        }
    }
}
