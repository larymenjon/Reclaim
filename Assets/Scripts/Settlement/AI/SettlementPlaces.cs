using System;
using System.Collections.Generic;
using Reclaim.Construction;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Lugares que a IA conhece: a fogueira do acampamento, construções com calor ou de encontro,
    /// armazéns (de onde sai o material das obras), escolas e o cemitério. Construções entram aqui
    /// quando a obra termina (BuildingData > Moradores).
    /// </summary>
    public class SettlementPlaces
    {
        private const float BuildingSeatRadius = 2.6f;

        private readonly List<GatheringPoint> _gatherings = new List<GatheringPoint>();
        private readonly List<KeyValuePair<Building, Vector3>> _storages = new List<KeyValuePair<Building, Vector3>>();
        private readonly List<KeyValuePair<Building, Vector3>> _schools = new List<KeyValuePair<Building, Vector3>>();

        public GatheringPoint Campfire { get; private set; }
        public Cemetery Cemetery { get; set; }
        public IReadOnlyList<GatheringPoint> Gatherings => _gatherings;

        /// <summary>Pilha de suprimentos do acampamento: vale como armazém até existir um de verdade.</summary>
        public Vector3 CampStockpile { get; set; }

        public bool HasSchool
        {
            get
            {
                Prune(_schools);
                return _schools.Count > 0;
            }
        }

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

        /// <summary>Registra o que a construção pronta oferece. "entry" é a porta, onde os moradores chegam.</summary>
        public void RegisterBuilding(Building building, Vector3 entry)
        {
            if (building == null || building.Data == null)
            {
                return;
            }

            if (building.Data.IsStorage)
            {
                _storages.Add(new KeyValuePair<Building, Vector3>(building, entry));
            }

            if (HasStudentSlots(building.Data))
            {
                _schools.Add(new KeyValuePair<Building, Vector3>(building, entry));
            }

            if (!building.Data.ProvidesWarmth && !building.Data.IsGatheringPlace)
            {
                return;
            }

            float radius = Mathf.Max(building.Data.Size.x, building.Data.Size.y) * 0.5f + BuildingSeatRadius;
            bool gathering = building.Data.IsGatheringPlace;
            _gatherings.Add(new GatheringPoint(building.Data.DisplayName, building.transform.position, radius,
                building.Data.ProvidesWarmth, gathering, gathering || building.Data.ProvidesWarmth, building));
        }

        /// <summary>Porta do armazém mais perto; sem armazém, a pilha de suprimentos do acampamento.</summary>
        public Vector3 SupplyPointNear(Vector3 from)
        {
            Prune(_storages);
            return NearestEntry(_storages, from, CampStockpile);
        }

        /// <summary>Porta da escola mais perto. Falso se não há escola pronta.</summary>
        public bool TryGetSchoolNear(Vector3 from, out Vector3 door)
        {
            Prune(_schools);
            door = NearestEntry(_schools, from, Vector3.zero);
            return _schools.Count > 0;
        }

        private static Vector3 NearestEntry(List<KeyValuePair<Building, Vector3>> places, Vector3 from, Vector3 fallback)
        {
            Vector3 best = fallback;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < places.Count; i++)
            {
                float sqr = (places[i].Value - from).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = places[i].Value;
                }
            }

            return best;
        }

        private static void Prune(List<KeyValuePair<Building, Vector3>> places)
        {
            places.RemoveAll(pair => pair.Key == null);
        }

        private static bool HasStudentSlots(BuildingData data)
        {
            for (int i = 0; i < data.JobSlots.Count; i++)
            {
                if (data.JobSlots[i].job == Reclaim.Work.JobType.Student)
                {
                    return true;
                }
            }

            return false;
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
