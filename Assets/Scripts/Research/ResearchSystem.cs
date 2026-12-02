using System;
using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Research
{
    /// <summary>
    /// Árvore de conhecimento da colônia: o que já foi pesquisado, o que está em andamento e o
    /// progresso. Uma pesquisa por vez. Os pontos vêm dos cientistas (WorkRoutines.ResearchCycle).
    /// </summary>
    public class ResearchSystem : MonoBehaviour
    {
        private const float RateSmoothing = 2f;

        private readonly HashSet<ResearchData> _completed = new HashSet<ResearchData>();
        private ResearchCatalog _catalog;
        private float _pointsThisFrame;

        public ResearchData Current { get; private set; }
        public float CurrentPoints { get; private set; }
        public float Progress01 => Current == null ? 0f : Mathf.Clamp01(CurrentPoints / Current.ResearchPoints);

        /// <summary>Pontos por segundo de jogo, suavizado. Usado para estimar quanto falta.</summary>
        public float PointsPerSecond { get; private set; }

        public ResearchCatalog Catalog => _catalog;
        public IReadOnlyList<ResearchData> All => _catalog != null ? _catalog.Research : Array.Empty<ResearchData>();

        public event Action<ResearchData> OnResearchStarted;
        public event Action<ResearchData> OnResearchCompleted;

        public void Initialize(ResearchCatalog catalog)
        {
            _catalog = catalog;
            _completed.Clear();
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

        /// <summary>Troca a pesquisa atual. O progresso da anterior é perdido.</summary>
        public bool TryStart(ResearchData research)
        {
            if (!IsAvailable(research) || research == Current)
            {
                return false;
            }

            Current = research;
            CurrentPoints = 0f;
            OnResearchStarted?.Invoke(research);
            return true;
        }

        public void Cancel()
        {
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
            Current = null;
            CurrentPoints = 0f;
            OnResearchCompleted?.Invoke(done);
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
    }
}
