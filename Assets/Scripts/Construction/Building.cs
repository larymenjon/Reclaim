using System.Collections.Generic;
using Reclaim.Grid;
using UnityEngine;

namespace Reclaim.Construction
{
    /// <summary>
    /// Instância de uma construção no mundo. Avança pelos estágios de obra
    /// (fundação, meio, concluída) e troca o visual de cada estágio.
    /// O meio da obra chega na metade do tempo. Construções sem modelos de estágio
    /// crescem em altura junto com o progresso.
    /// Por padrão a obra avança sozinha com o tempo. Depois de RequireLabor(), só avança com o
    /// trabalho entregue pelos construtores em AddLabor (um construtor com eficiência total
    /// equivale ao tempo normal; dois constroem no dobro da velocidade).
    /// </summary>
    public class Building : MonoBehaviour
    {
        public enum ConstructionStage
        {
            Foundation = 0,
            Mid = 1,
            Completed = 2
        }

        private const float MidStageProgress = 0.5f;
        private const float LotStageProgress = 0.15f;
        private const float GrowthStartHeight = 0.1f;

        public BuildingData Data { get; private set; }
        public GridCoordinate OriginCell { get; private set; }
        public int RotationSteps { get; private set; }
        public IReadOnlyList<GridCoordinate> OccupiedCells => _occupiedCells;
        public ConstructionStage CurrentStage { get; private set; } = ConstructionStage.Completed;
        public bool IsConstructionComplete => CurrentStage == ConstructionStage.Completed;
        public float ConstructionProgress01 { get; private set; } = 1f;

        /// <summary>Segundos de jogo que faltam para concluir a obra (no ritmo atual de construtores, se houver).</summary>
        public float ConstructionSecondsRemaining
        {
            get
            {
                if (Data == null)
                {
                    return 0f;
                }

                float remaining = Mathf.Max(0f, Data.ConstructionDurationSeconds * (1f - ConstructionProgress01));
                return RequiresLabor ? remaining / Mathf.Max(1, ActiveBuilders) : remaining;
            }
        }

        /// <summary>A obra só avança com trabalho de construtores.</summary>
        public bool RequiresLabor { get; private set; }

        /// <summary>Construtores trabalhando agora na obra. Atualizado pelo canteiro.</summary>
        public int ActiveBuilders { get; private set; }

        /// <summary>Quantos construtores cabem nesta obra ao mesmo tempo.</summary>
        public int MaxBuilders { get; private set; } = 1;

        /// <summary>Maior altura que o visual já teve, para posicionar a barra de progresso acima dele.</summary>
        public float VisualHeight { get; private set; }

        private readonly List<GridCoordinate> _occupiedCells = new List<GridCoordinate>();
        private Transform _visualRoot;
        private GameObject _activeStageInstance;
        private GameObject _activeStagePrefab;
        private float _cellSize = 1f;
        private bool _growsWithProgress;
        private float _pendingLabor;
        private float _progressCap01 = 1f;

        public event System.Action<Building> OnConstructionCompleted;
        public event System.Action<Building, float> OnConstructionProgressChanged;

        public void Initialize(BuildingData data, GridCoordinate originCell, int rotationSteps, IReadOnlyList<GridCoordinate> occupiedCells, float cellSize = 1f)
        {
            if (data == null)
            {
                Debug.LogError("Building.Initialize called with null BuildingData.", this);
                return;
            }

            if (occupiedCells == null)
            {
                Debug.LogError("Building.Initialize called with null occupiedCells list.", this);
                return;
            }

            Data = data;
            OriginCell = originCell;
            RotationSteps = rotationSteps;
            _cellSize = cellSize;
            _growsWithProgress = data.FoundationStagePrefab == null && data.MidStagePrefab == null;

            _occupiedCells.Clear();
            for (int i = 0; i < occupiedCells.Count; i++)
            {
                _occupiedCells.Add(occupiedCells[i]);
            }

            EnsureVisualRoot();
            EnsureProgressUi();
            BeginConstruction();
        }

        /// <summary>A partir de agora a obra depende de construtores. Sem efeito em obra já concluída.</summary>
        public void RequireLabor(int maxBuilders)
        {
            if (IsConstructionComplete)
            {
                return;
            }

            RequiresLabor = true;
            MaxBuilders = Mathf.Max(1, maxBuilders);
            OnConstructionProgressChanged?.Invoke(this, ConstructionProgress01);
        }

        /// <summary>
        /// Até onde a obra pode chegar com o material já entregue no canteiro (0 a 1).
        /// Sem material, os construtores não passam da fração entregue.
        /// </summary>
        public float ProgressCap01 => _progressCap01;

        public void SetProgressCap(float cap01)
        {
            _progressCap01 = Mathf.Clamp01(cap01);
        }

        /// <summary>A obra está esperando material: o progresso já encostou no que foi entregue.</summary>
        public bool IsWaitingForMaterials => RequiresLabor && !IsConstructionComplete && ConstructionProgress01 >= _progressCap01 - 0.001f;

        /// <summary>Entrega segundos de obra. Chamado a cada quadro por quem está construindo.</summary>
        public void AddLabor(float seconds)
        {
            if (RequiresLabor && !IsConstructionComplete && seconds > 0f)
            {
                _pendingLabor += seconds;
            }
        }

        public void SetActiveBuilders(int count)
        {
            int clamped = Mathf.Max(0, count);
            if (clamped == ActiveBuilders)
            {
                return;
            }

            ActiveBuilders = clamped;
            OnConstructionProgressChanged?.Invoke(this, ConstructionProgress01);
        }

        private void BeginConstruction()
        {
            if (Data == null)
            {
                return;
            }

            StopAllCoroutines();
            StartCoroutine(ConstructionRoutine());
        }

        private System.Collections.IEnumerator ConstructionRoutine()
        {
            float duration = Mathf.Max(0f, Data.ConstructionDurationSeconds);
            if (duration <= 0.01f)
            {
                ConstructionProgress01 = 1f;
                SetStage(ConstructionStage.Completed);
                OnConstructionProgressChanged?.Invoke(this, ConstructionProgress01);
                yield break;
            }

            ConstructionProgress01 = 0f;
            SetStage(ConstructionStage.Foundation);
            OnConstructionProgressChanged?.Invoke(this, ConstructionProgress01);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed = Mathf.Min(elapsed + ConsumeProgressThisFrame(), duration * _progressCap01);
                ConstructionProgress01 = Mathf.Clamp01(elapsed / duration);

                if (ConstructionProgress01 >= MidStageProgress && CurrentStage == ConstructionStage.Foundation)
                {
                    SetStage(ConstructionStage.Mid);
                }
                else if (CurrentStage == ConstructionStage.Foundation)
                {
                    // Troca o lote pela fundação quando a obra sai do começo.
                    ShowStageVisual(ResolveStagePrefab(CurrentStage));
                }

                ApplyGrowth();
                OnConstructionProgressChanged?.Invoke(this, ConstructionProgress01);
                yield return null;
            }

            ConstructionProgress01 = 1f;
            ActiveBuilders = 0;
            SetStage(ConstructionStage.Completed);
            OnConstructionProgressChanged?.Invoke(this, ConstructionProgress01);
        }

        private float ConsumeProgressThisFrame()
        {
            if (!RequiresLabor)
            {
                return UnityEngine.Time.deltaTime;
            }

            float labor = _pendingLabor;
            _pendingLabor = 0f;
            return labor;
        }

        private void SetStage(ConstructionStage stage)
        {
            CurrentStage = stage;
            ShowStageVisual(ResolveStagePrefab(stage));
            ApplyGrowth();

            if (stage == ConstructionStage.Completed)
            {
                OnConstructionCompleted?.Invoke(this);
            }
        }

        private GameObject ResolveStagePrefab(ConstructionStage stage)
        {
            if (Data == null)
            {
                return null;
            }

            GameObject completed = Data.CompletedStagePrefab != null ? Data.CompletedStagePrefab : Data.Prefab;
            if (_growsWithProgress || stage == ConstructionStage.Completed)
            {
                return completed;
            }

            if (stage == ConstructionStage.Foundation && Data.LotStagePrefab != null && ConstructionProgress01 < LotStageProgress)
            {
                return Data.LotStagePrefab;
            }

            GameObject foundation = Data.FoundationStagePrefab != null ? Data.FoundationStagePrefab : Data.Prefab;
            if (stage == ConstructionStage.Mid && Data.MidStagePrefab != null)
            {
                return Data.MidStagePrefab;
            }

            return foundation;
        }

        private void ShowStageVisual(GameObject prefab)
        {
            if (prefab == null || prefab == _activeStagePrefab)
            {
                return;
            }

            if (_activeStageInstance != null)
            {
                Destroy(_activeStageInstance);
            }

            _visualRoot.localScale = Vector3.one;
            _activeStagePrefab = prefab;
            _activeStageInstance = Instantiate(prefab, _visualRoot);
            _activeStageInstance.transform.localPosition = Vector3.zero;
            _activeStageInstance.transform.localRotation = Quaternion.identity;

            if (Data.FitToFootprint)
            {
                Vector2 target = new Vector2(Data.Size.x, Data.Size.y) * (_cellSize * Data.FootprintFill);
                bool isCompleted = prefab == ResolveStagePrefab(ConstructionStage.Completed);
                if (!isCompleted && TryGetCompletedSize(out Vector2 finalSize, false))
                {
                    // As etapas da obra usam a mesma escala do prédio pronto, para não mudarem de tamanho.
                    _activeStageInstance.transform.localScale *= Mathf.Min(target.x / finalSize.x, target.y / finalSize.y);
                    VisualHeight = Mathf.Max(VisualHeight, BuildingVisualFit.Ground(_activeStageInstance.transform, _visualRoot));
                    return;
                }

                VisualHeight = Mathf.Max(VisualHeight, BuildingVisualFit.Fit(_activeStageInstance.transform, _visualRoot, target));
                return;
            }

            Transform model = _activeStageInstance.transform;
            model.localScale *= Data.VisualScale;
            bool isCompletedModel = prefab == ResolveStagePrefab(ConstructionStage.Completed);
            float height = isCompletedModel || !TryGetCompletedSize(out Vector2 completedSize)
                ? BuildingVisualFit.Ground(model, _visualRoot)
                : BuildingVisualFit.Fit(model, _visualRoot, completedSize);
            VisualHeight = Mathf.Max(VisualHeight, height);
        }

        /// <summary>Largura e profundidade do modelo pronto, para a fundação e o meio da obra terem o mesmo tamanho.</summary>
        private bool TryGetCompletedSize(out Vector2 size, bool applyVisualScale = true)
        {
            size = default;
            GameObject completed = ResolveStagePrefab(ConstructionStage.Completed);
            if (completed == null)
            {
                return false;
            }

            GameObject probe = Instantiate(completed, _visualRoot);
            probe.transform.localPosition = Vector3.zero;
            probe.transform.localRotation = Quaternion.identity;
            if (applyVisualScale)
            {
                probe.transform.localScale *= Data.VisualScale;
            }

            bool measured = BuildingVisualFit.TryGetLocalBounds(_visualRoot, probe, out Bounds bounds);
            probe.SetActive(false);
            Destroy(probe);

            size = new Vector2(bounds.size.x, bounds.size.z);
            return measured && size.x > 0.0001f && size.y > 0.0001f;
        }

        /// <summary>Sem modelos de estágio, a obra sobe do chão até a altura final.</summary>
        private void ApplyGrowth()
        {
            if (_visualRoot == null)
            {
                return;
            }

            float height = _growsWithProgress && !IsConstructionComplete
                ? Mathf.Lerp(GrowthStartHeight, 1f, ConstructionProgress01)
                : 1f;
            _visualRoot.localScale = new Vector3(1f, height, 1f);
        }

        private void EnsureVisualRoot()
        {
            if (_visualRoot != null)
            {
                return;
            }

            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);
        }

        private void EnsureProgressUi()
        {
            if (GetComponent<BuildingConstructionProgressUI>() == null)
            {
                gameObject.AddComponent<BuildingConstructionProgressUI>();
            }
        }
    }
}
