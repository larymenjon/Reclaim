using System.Collections.Generic;
using Reclaim.Construction;
using Reclaim.Input;
using Reclaim.Research;
using Reclaim.Settlement;
using Reclaim.UI.Hud;
using Reclaim.Work;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Reclaim.UI.World
{
    /// <summary>
    /// Árvore de conhecimento. Abas por ramo (matéria-prima, energia, saúde...), cada item com custo,
    /// pré-requisitos, o que libera e o botão de pesquisar. No topo, a pesquisa atual, o progresso,
    /// os cientistas trabalhando e a estimativa em dias. Abre pela aba Pesquisa da doca ou pelo
    /// painel do laboratório.
    /// </summary>
    public class ResearchPanel : MonoBehaviour
    {
        private const float PanelWidth = 860f;
        private const float RefreshInterval = 0.3f;

        private SettlementContext _context;
        private ResearchSystem _research;
        private RectTransform _root;
        private RectTransform _list;
        private RectTransform _tabs;
        private RectTransform _currentFill;
        private TMP_Text _currentText;
        private ResearchCategory _category = ResearchCategory.RawMaterials;
        private float _nextRefresh;

        public bool IsOpen => ResearchWindowView.Instance != null ? ResearchWindowView.Instance.IsOpen : _root != null && _root.gameObject.activeSelf;

        public void Initialize(SettlementContext context)
        {
            _context = context;
            _research = context.Research;
            if (ResearchWindowView.Instance != null)
            {
                // A HUD do redesign tem a janela do Figma; este painel antigo só repassa.
                ResearchWindowView.Instance.Initialize(context);
            }

            Canvas canvas = RuntimeUiKit.CreateCanvas(transform, "ResearchCanvas", 60);
            _root = RuntimeUiKit.Rect("Âncora", canvas.transform);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 0.5f);
            _root.anchoredPosition = new Vector2(0f, 30f);
            _root.sizeDelta = new Vector2(PanelWidth, 10f);
            BuildShell();
            _root.gameObject.SetActive(false);

            if (_research != null)
            {
                _research.OnResearchStarted += HandleResearchChanged;
                _research.OnResearchCompleted += HandleResearchChanged;
            }
        }

        private void OnDestroy()
        {
            if (_research != null)
            {
                _research.OnResearchStarted -= HandleResearchChanged;
                _research.OnResearchCompleted -= HandleResearchChanged;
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
                RefreshCurrent();
            }
        }

        public void Open()
        {
            if (ResearchWindowView.Instance != null)
            {
                ResearchWindowView.Instance.Open();
                return;
            }

            _root.gameObject.SetActive(true);
            RebuildTabs();
            RebuildList();
            RefreshCurrent();
        }

        public void Close()
        {
            if (ResearchWindowView.Instance != null)
            {
                ResearchWindowView.Instance.Close();
            }

            _root.gameObject.SetActive(false);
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

        private void HandleResearchChanged(ResearchData research)
        {
            if (IsOpen)
            {
                RebuildList();
                RefreshCurrent();
            }
        }

        // ---------- Montagem ----------

        private void BuildShell()
        {
            RectTransform body = RuntimeUiKit.ColumnPanel("Painel de pesquisa", _root, PanelWidth, 10f, 18);
            RectTransform frame = (RectTransform)body.parent;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = Vector2.zero;

            RectTransform header = RuntimeUiKit.Row("Cabeçalho", body, 8f, 44f);
            TMP_Text title = RuntimeUiKit.Text(header, "PESQUISA", 34f, FontStyles.Bold, RuntimeUiKit.TextPrimary);
            RuntimeUiKit.Flexible(title.gameObject);
            RuntimeUiKit.Button(header, "X", 40f, 40f, Close, out _);

            RectTransform current = RuntimeUiKit.Rect("Pesquisa atual", body);
            current.gameObject.AddComponent<Image>().color = RuntimeUiKit.PanelRaised;
            RuntimeUiKit.Column(current.gameObject, 6f, 12);
            _currentText = RuntimeUiKit.Text(current, "", 18f, FontStyles.Normal, RuntimeUiKit.TextPrimary);
            RuntimeUiKit.ProgressBar(current, 10f, out Image fill);
            _currentFill = fill.rectTransform;

            _tabs = RuntimeUiKit.Row("Ramos", body, 6f, 38f);
            _list = RuntimeUiKit.Rect("Itens", body);
            RuntimeUiKit.Column(_list.gameObject, 8f, 0);
        }

        private void RebuildTabs()
        {
            RuntimeUiKit.ClearChildren(_tabs);
            HashSet<ResearchCategory> present = new HashSet<ResearchCategory>();
            foreach (ResearchData research in AllResearch())
            {
                present.Add(research.Category);
            }

            if (present.Count > 0 && !present.Contains(_category))
            {
                foreach (ResearchCategory first in present)
                {
                    _category = first;
                    break;
                }
            }

            foreach (ResearchCategory category in System.Enum.GetValues(typeof(ResearchCategory)))
            {
                if (!present.Contains(category))
                {
                    continue;
                }

                ResearchCategory captured = category;
                Button button = RuntimeUiKit.Button(_tabs, ResearchCategoryNames.Display(category), 130f, 36f, () => SelectCategory(captured), out TMP_Text label);
                bool selected = category == _category;
                button.targetGraphic.color = selected ? RuntimeUiKit.Warning : RuntimeUiKit.Border;
                label.color = selected ? RuntimeUiKit.Panel : RuntimeUiKit.TextPrimary;
            }
        }

        private void SelectCategory(ResearchCategory category)
        {
            _category = category;
            RebuildTabs();
            RebuildList();
        }

        private void RebuildList()
        {
            RuntimeUiKit.ClearChildren(_list);
            bool any = false;
            foreach (ResearchData research in AllResearch())
            {
                if (research.Category != _category)
                {
                    continue;
                }

                BuildItem(research);
                any = true;
            }

            if (!any)
            {
                RuntimeUiKit.Text(_list, "Nada para pesquisar neste ramo ainda.", 18f, FontStyles.Italic, RuntimeUiKit.TextTertiary);
            }
        }

        private void BuildItem(ResearchData research)
        {
            RectTransform card = RuntimeUiKit.Rect(research.DisplayName, _list);
            card.gameObject.AddComponent<Image>().color = RuntimeUiKit.PanelRaised;
            RuntimeUiKit.Column(card.gameObject, 4f, 12);

            RectTransform row = RuntimeUiKit.Row("Linha", card, 8f, 34f);
            TMP_Text name = RuntimeUiKit.Text(row, research.DisplayName, 22f, FontStyles.Bold, RuntimeUiKit.TextPrimary);
            RuntimeUiKit.Flexible(name.gameObject);
            TMP_Text cost = RuntimeUiKit.Text(row, $"{research.ResearchPoints:0} pontos", 16f, FontStyles.Normal, RuntimeUiKit.TextSecondary);
            RuntimeUiKit.Size(cost.gameObject, 110f, -1f);
            BuildItemAction(row, research);

            RuntimeUiKit.Text(card, research.Description, 16f, FontStyles.Normal, RuntimeUiKit.TextSecondary);
            string details = DetailsOf(research);
            if (details.Length > 0)
            {
                RuntimeUiKit.Text(card, details, 15f, FontStyles.Italic, RuntimeUiKit.TextTertiary);
            }
        }

        private void BuildItemAction(Transform row, ResearchData research)
        {
            if (_research.IsCompleted(research))
            {
                TMP_Text done = RuntimeUiKit.Text(row, "Concluída", 18f, FontStyles.Bold, RuntimeUiKit.Good);
                RuntimeUiKit.Size(done.gameObject, 150f, -1f);
                return;
            }

            if (_research.Current == research)
            {
                TMP_Text running = RuntimeUiKit.Text(row, "Em andamento", 18f, FontStyles.Bold, RuntimeUiKit.Warning);
                RuntimeUiKit.Size(running.gameObject, 150f, -1f);
                return;
            }

            if (!_research.IsAvailable(research))
            {
                TMP_Text locked = RuntimeUiKit.Text(row, "Bloqueada", 18f, FontStyles.Bold, RuntimeUiKit.TextTertiary);
                RuntimeUiKit.Size(locked.gameObject, 150f, -1f);
                return;
            }

            RuntimeUiKit.Button(row, "Pesquisar", 150f, 34f, () => _research.TryStart(research), out _);
        }

        // ---------- Conteúdo ----------

        private void RefreshCurrent()
        {
            if (_research == null)
            {
                return;
            }

            CountScientists(out int scientists, out int educated);
            string team = scientists == 0
                ? "<color=#E0A83A>Nenhum cientista. Construa um Laboratório e designe Cientistas nele.</color>"
                : $"Cientistas: {scientists} ({educated} formados). Formados pesquisam mais rápido; forme gente na Escola.";

            if (_research.Current == null)
            {
                _currentText.text = "Nenhuma pesquisa em andamento. Escolha uma abaixo.\n" + team;
                RuntimeUiKit.SetProgress(_currentFill, 0f);
                return;
            }

            float seconds = _research.EstimatedSecondsLeft();
            float secondsPerDay = _context.SecondsPerGameHour * 24f;
            string eta = seconds < 0f ? "parada (ninguém pesquisando agora)" : $"cerca de {Mathf.Max(0.1f, seconds / secondsPerDay):0.0} dias";
            _currentText.text = $"<b>{_research.Current.DisplayName}</b>  {_research.CurrentPoints:0}/{_research.Current.ResearchPoints:0} pontos, {eta}\n{team}";
            RuntimeUiKit.SetProgress(_currentFill, _research.Progress01);
        }

        private void CountScientists(out int scientists, out int educated)
        {
            scientists = 0;
            educated = 0;
            foreach (Citizen citizen in _context.Roster.All)
            {
                if (citizen != null && citizen.Job == JobType.Scientist)
                {
                    scientists++;
                    if (citizen.IsEducated)
                    {
                        educated++;
                    }
                }
            }
        }

        private string DetailsOf(ResearchData research)
        {
            List<string> parts = new List<string>();
            List<string> prerequisites = new List<string>();
            for (int i = 0; i < research.Prerequisites.Count; i++)
            {
                if (research.Prerequisites[i] != null)
                {
                    prerequisites.Add(research.Prerequisites[i].DisplayName);
                }
            }

            if (prerequisites.Count > 0)
            {
                parts.Add("Requer: " + string.Join(", ", prerequisites));
            }

            List<string> unlocks = UnlockedBuildings(research);
            if (unlocks.Count > 0)
            {
                parts.Add("Libera: " + string.Join(", ", unlocks));
            }

            return string.Join("   |   ", parts);
        }

        private static List<string> UnlockedBuildings(ResearchData research)
        {
            List<string> names = new List<string>();
            BuildingCatalog catalog = BuildingCatalog.Load();
            if (catalog == null)
            {
                return names;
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

            return names;
        }

        private IEnumerable<ResearchData> AllResearch()
        {
            if (_research == null)
            {
                yield break;
            }

            for (int i = 0; i < _research.All.Count; i++)
            {
                if (_research.All[i] != null)
                {
                    yield return _research.All[i];
                }
            }
        }
    }
}
