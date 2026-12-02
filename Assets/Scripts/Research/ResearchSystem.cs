using System;
using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Research
{
    /// <summary>
    /// Árvore de conhecimento da colônia: o que já foi pesquisado, o que está em andamento, o progresso
    /// e a fila. Uma pesquisa por vez; trocar de pesquisa guarda o progresso da anterior. Quando a atual
    /// termina, começa a próxima da fila. Os pontos vêm dos cientistas (WorkRoutines.ResearchCycle).
    /// </summary>
    public class ResearchSystem : MonoBehaviour
    {
        private const float RateSmoothing = 2f;

        private readonly HashSet<ResearchData> _completed = new HashSet<ResearchData>();
        private readonly Dictionary<ResearchData, float> _savedPoints = new Dictionary<ResearchData, float>();
        private readonly List<ResearchData> _queue = new List<ResearchData>();
        private ResearchCatalog _catalog;
        private float _pointsThisFrame;

        public ResearchData Current { get; private set; }
        public float CurrentPoints { get; private set; }
        public float Progress01 => Current == null ? 0f : Mathf.Clamp01(CurrentPoints / Current.ResearchPoints);

        /// <summary>Pontos por segundo de jogo, suavizado. Usado para estimar quanto falta.</summary>
        public float PointsPerSecond { get; private set; }

        public ResearchCatalog Catalog => _catalog;
        public IReadOnlyList<ResearchData> All => _catalog != null ? _catalog.Research : Array.Empty<ResearchData>();
        public IReadOnlyList<ResearchData> Queue => _queue;

        public event Action<ResearchData> OnResearchStarted;
        public event Action<ResearchData> OnResearchCompleted;
        public event Action OnQueueChanged;

        public void Initialize(ResearchCatalog catalog)
        {
            _catalog = catalog;
            _completed.Clear();
            _savedPoints.Clear();
            _queue.Clear();
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i] != null && All[i].KnownAtStart)
                {
                    _completed.Add(All[i]);
                }
            }
        }

        private void Update()
        {
            float deltaTime = UnityEngine.Time.deltaTime;
            if (deltaTime > 0f)
            {
                float rate = _pointsThisFrame / deltaTime;
                PointsPerSecond = Mathf.Lerp(PointsPerSecond, rate, Mathf.Clamp01(RateSmoothing * deltaTime));
            }

            _pointsThisFrame = 0f;
        }

        public bool IsCompleted(ResearchData research) => research != null && _completed.Contains(research);

        /// <summary>Pré-requisitos prontos e ainda não pesquisada.</summary>
        public bool IsAvailable(ResearchData research)
        {
            if (research == null || IsCompleted(research))
            {
                return false;
            }

            for (int i = 0; i < research.Prerequisites.Count; i++)
            {
                if (research.Prerequisites[i] != null && !IsCompleted(research.Prerequisites[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Pontos já feitos numa pesquisa, inclusive numa que foi pausada.</summary>
        public float PointsOf(ResearchData research)
        {
            if (research == null)
            {
                return 0f;
            }

            if (research == Current)
            {
                return CurrentPoints;
            }

            return _savedPoints.TryGetValue(research, out float saved) ? saved : 0f;
        }

        /// <summary>Posição na fila começando em 1, ou 0 se não está na fila.</summary>
        public int QueuePosition(ResearchData research) => _queue.IndexOf(research) + 1;

        /// <summary>Troca a pesquisa atual. O progresso da anterior fica guardado para quando ela voltar.</summary>
        public bool TryStart(ResearchData research)
        {
            if (!IsAvailable(research) || research == Current)
            {
                return false;
            }

            SaveCurrent();
            Current = research;
            CurrentPoints = _savedPoints.TryGetValue(research, out float saved) ? saved : 0f;
            _savedPoints.Remove(research);
            if (_queue.Remove(research))
            {
                OnQueueChanged?.Invoke();
            }

            OnResearchStarted?.Invoke(research);
            return true;
        }

        /// <summary>Põe no fim da fila. Sem nada em andamento, começa direto.</summary>
        public bool Enqueue(ResearchData research)
        {
            if (!IsAvailable(research) || research == Current || _queue.Contains(research))
            {
                return false;
            }

            if (Current == null)
            {
                return TryStart(research);
            }

            _queue.Add(research);
            OnQueueChanged?.Invoke();
            return true;
        }

        public bool Dequeue(ResearchData research)
        {
            if (!_queue.Remove(research))
            {
                return false;
            }

            OnQueueChanged?.Invoke();
            return true;
        }

        public void Cancel()
        {
            SaveCurrent();
            Current = null;
            CurrentPoints = 0f;
        }

        public void AddPoints(float points)
        {
            if (Current == null || points <= 0f)
            {
                return;
            }

            _pointsThisFrame += points;
            CurrentPoints += points;
            if (CurrentPoints < Current.ResearchPoints)
            {
                return;
            }

            ResearchData done = Current;
            _completed.Add(done);
            _savedPoints.Remove(done);
            Current = null;
            CurrentPoints = 0f;
            OnResearchCompleted?.Invoke(done);
            StartNextInQueue();
        }

        /// <summary>Segundos de jogo estimados para concluir no ritmo atual, ou -1 se ninguém está pesquisando.</summary>
        public float EstimatedSecondsLeft()
        {
            if (Current == null || PointsPerSecond <= 0.0001f)
            {
                return -1f;
            }

            return (Current.ResearchPoints - CurrentPoints) / PointsPerSecond;
        }

        private void SaveCurrent()
        {
            if (Current != null && CurrentPoints > 0f)
            {
                _savedPoints[Current] = CurrentPoints;
            }
        }

        private void StartNextInQueue()
        {
            bool changed = false;
            while (_queue.Count > 0)
            {
                ResearchData next = _queue[0];
                _queue.RemoveAt(0);
                changed = true;
                if (TryStart(next))
                {
                    break;
                }
            }

            if (changed)
            {
                OnQueueChanged?.Invoke();
            }
        }
    }
}
