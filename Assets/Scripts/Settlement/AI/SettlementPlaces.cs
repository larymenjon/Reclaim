using System;
using System.Collections.Generic;
using Reclaim.Construction;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Lugares que a IA conhece: a fogueira do acampamento, construções com calor ou de encontro
    /// e o cemitério. Construções entram aqui quando a obra termina (BuildingData > Moradores).
    /// </summary>
    public class SettlementPlaces
    {
        private const float BuildingSeatRadius = 2.6f;

        private readonly List<GatheringPoint> _gatherings = new List<GatheringPoint>();

        public GatheringPoint Campfire { get; private set; }
        public Cemetery Cemetery { get; set; }
        public IReadOnlyList<GatheringPoint> Gatherings => _gatherings;

        public void SetCampfire(GatheringPoint campfire)
        {
            if (Campfire != null)
            {
                _gatherings.Remove(Campfire);
            }

            Campfire = campfire;
            if (campfire != null)
            {
                _gatherings.Add(campfire);
            }
        }

        public void RegisterBuilding(Building building)
        {
            if (building == null || building.Data == null || (!building.Data.ProvidesWarmth && !building.Data.IsGatheringPlace))
            {
                return;
            }

            float radius = Mathf.Max(building.Data.Size.x, building.Data.Size.y) * 0.5f + BuildingSeatRadius;
            bool gathering = building.Data.IsGatheringPlace;
            _gatherings.Add(new GatheringPoint(building.Data.DisplayName, building.transform.position, radius,
                building.Data.ProvidesWarmth, gathering, gathering || building.Data.ProvidesWarmth, building));
        }

        /// <summary>Ponto válido mais perto que satisfaz o filtro, ou nulo.</summary>
        public GatheringPoint FindNearest(Vector3 from, Func<GatheringPoint, bool> filter)
        {
            PruneInvalid();

            GatheringPoint best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _gatherings.Count; i++)
            {
                GatheringPoint point = _gatherings[i];
                if (!filter(point))
                {
                    continue;
                }

                float sqr = (point.Center - from).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = point;
                }
            }

            return best;
        }

        /// <summary>Algum ponto com calor dentro do raio da posição.</summary>
        public bool IsNearHeat(Vector3 position, float heatRadius)
        {
            for (int i = 0; i < _gatherings.Count; i++)
            {
                if (_gatherings[i].IsValid && _gatherings[i].IsWithinHeat(position, heatRadius))
                {
                    return true;
                }
            }

            return false;
        }

        private void PruneInvalid()
        {
            for (int i = _gatherings.Count - 1; i >= 0; i--)
            {
                if (_gatherings[i] != Campfire && !_gatherings[i].IsValid)
                {
                    _gatherings.RemoveAt(i);
                }
            }
        }
    }
}
