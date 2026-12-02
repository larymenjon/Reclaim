using System;
using System.Collections.Generic;
using System.Text;
using Reclaim.Construction;
using Reclaim.Population;
using Reclaim.Work;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Pendências do começo: dar casa a todas as famílias, erguer o armazém e a oficina e designar
    /// lenhador e catador. Só mostra o que falta; não trava nem libera nada na simulação.
    /// Quando a HUD do redesign está na cena, ela desenha as pendências (ExternalView); senão, um painel simples.
    /// </summary>
    public class StartingObjectives : MonoBehaviour
    {
        public readonly struct Line
        {
            public Line(string label, int current, int target)
            {
                Label = label;
                Current = Mathf.Min(current, target);
                Target = target;
            }

            public string Label { get; }
            public int Current { get; }
            public int Target { get; }
            public bool Done => Current >= Target;
        }

        public const string Hint = "Sem ferramenta ativa, clique na Oficina pronta para designar trabalhadores, ou num morador para ver o que ele está fazendo.";
        public const string DoneMessage = "Colônia de pé. Boa sorte no inverno.";

        private const float RefreshInterval = 0.5f;
        private const float HideDelayAfterDone = 10f;

        /// <summary>Ligado por uma HUD que desenha as pendências. Com ele, o painel simples não é criado.</summary>
        public static bool ExternalView { get; set; }

        /// <summary>Pendências da partida atual (nulo antes da colônia nascer).</summary>
        public static StartingObjectives Active { get; private set; }

        public static event Action<StartingObjectives> Activated;

        /// <summary>As linhas mudaram ou o painel deve sumir.</summary>
        public event Action Changed;

        private readonly List<Line> _lines = new List<Line>();
        private SettlementSettings _settings;
        private BuildingSystem _buildings;
        private CitizenRoster _roster;
        private FamilyManager _families;
        private int _storageBuilt;
        private int _industryBuilt;
        private TMP_Text _text;
        private GameObject _panel;
        private float _nextRefresh;
        private float _doneAt = -1f;

        public bool IsComplete { get; private set; }

        /// <summary>Falso depois de alguns segundos com tudo concluído.</summary>
        public bool IsVisible { get; private set; } = true;

        public IReadOnlyList<Line> Lines => _lines;

        public void Initialize(SettlementSettings settings, BuildingSystem buildings, CitizenRoster roster, FamilyManager families)
        {
            _settings = settings;
            _buildings = buildings;
            _roster = roster;
            _families = families;

            if (!ExternalView)
            {
                BuildUi();
            }

            if (_buildings != null)
            {
                _buildings.OnBuildingCompleted += HandleBuildingCompleted;
            }

            Refresh();
            Active = this;
            Activated?.Invoke(this);
        }

        private void OnDestroy()
        {
            if (_buildings != null)
            {
                _buildings.OnBuildingCompleted -= HandleBuildingCompleted;
            }

            if (Active == this)
            {
                Active = null;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh)
            {
                return;
            }

            _nextRefresh = Time.unscaledTime + RefreshInterval;
            Refresh();

            if (IsVisible && IsComplete && _doneAt >= 0f && Time.unscaledTime - _doneAt > HideDelayAfterDone)
            {
                IsVisible = false;
                if (_panel != null)
                {
                    _panel.SetActive(false);
                }

                Changed?.Invoke();
            }
        }

        private void HandleBuildingCompleted(Building building)
        {
            if (_settings.StorageBuilding != null && building.Data == _settings.StorageBuilding)
            {
                _storageBuilt++;
            }

            if (_settings.IndustryBuilding != null && building.Data == _settings.IndustryBuilding)
            {
                _industryBuilt++;
            }
        }

        private void Refresh()
        {
            int familiesTotal = _families != null ? _families.FamilyCount : 0;
            int housed = _families != null ? familiesTotal - _families.HomelessFamilies : 0;

            _lines.Clear();
            _lines.Add(new Line("Famílias com casa", housed, familiesTotal));
            if (_settings.StorageBuilding != null) _lines.Add(new Line("Armazém", _storageBuilt, 1));
            if (_settings.IndustryBuilding != null) _lines.Add(new Line("Oficina", _industryBuilt, 1));
            _lines.Add(new Line("Lenhador designado", CountJob(JobType.Lumberjack), 1));
            _lines.Add(new Line("Catador designado", CountJob(JobType.Scavenger), 1));

            bool done = true;
            for (int i = 0; i < _lines.Count; i++)
            {
                done &= _lines[i].Done;
            }

            if (done && !IsComplete)
            {
                _doneAt = Time.unscaledTime;
            }

            IsComplete = done;
            if (_text != null)
            {
                _text.text = PlainText();
            }

            Changed?.Invoke();
        }

        private string PlainText()
        {
            StringBuilder text = new StringBuilder("<b>PENDÊNCIAS</b>\n");
            if (IsComplete)
            {
                return text.Append(DoneMessage).ToString();
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                Line line = _lines[i];
                text.Append(line.Done ? "<color=#6DD16F>[x]</color> " : "[ ] ")
                    .Append($"{line.Label} {line.Current}/{line.Target}\n");
            }

            return text.Append("<size=70%><color=#B8B4A6>").Append(Hint).Append("</color></size>").ToString();
        }

        private int CountJob(JobType job)
        {
            int count = 0;
            for (int i = 0; i < _roster.All.Count; i++)
            {
                if (_roster.All[i] != null && _roster.All[i].Job == job)
                {
                    count++;
                }
            }

            return count;
        }

        private void BuildUi()
        {
            GameObject canvasObject = new GameObject("ObjectivesCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            _panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            _panel.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = (RectTransform)_panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(24f, -130f);
            rect.sizeDelta = new Vector2(430f, 230f);
            Image background = _panel.GetComponent<Image>();
            background.color = new Color(0.08f, 0.08f, 0.07f, 0.85f);
            background.raycastTarget = false;

            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(_panel.transform, false);
            RectTransform textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 10f);
            textRect.offsetMax = new Vector2(-16f, -10f);

            _text = textObject.GetComponent<TextMeshProUGUI>();
            _text.fontSize = 24f;
            _text.color = Color.white;
            _text.alignment = TextAlignmentOptions.TopLeft;
            _text.raycastTarget = false;
        }
    }
}
