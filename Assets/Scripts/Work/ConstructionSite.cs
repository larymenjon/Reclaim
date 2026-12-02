using System.Collections.Generic;
using Reclaim.Construction;
using Reclaim.Grid;
using Reclaim.Settlement;
using UnityEngine;

namespace Reclaim.Work
{
    /// <summary>
    /// Canteiro de uma obra em andamento: os pontos em volta da pegada onde os construtores ficam,
    /// quem está em cada um e o material. O custo já saiu do estoque no clique; os construtores
    /// buscam esse material no armazém (ou na pilha do acampamento) e trazem para cá. A obra só
    /// avança até a fração de material entregue.
    /// </summary>
    public class ConstructionSite
    {
        private readonly List<Vector3> _spots = new List<Vector3>();
        private readonly Citizen[] _occupants;

        public Building Building { get; }
        public int MaterialsRequired { get; private set; }
        public int MaterialsDelivered { get; private set; }
        public int MaterialsInTransit { get; private set; }

        /// <summary>Ainda falta material que ninguém foi buscar.</summary>
        public bool NeedsPickup => MaterialsDelivered + MaterialsInTransit < MaterialsRequired;

        /// <summary>Tem material entregue que ainda não virou obra.</summary>
        public bool CanBuildNow => IsValid && !Building.IsWaitingForMaterials;
        public bool IsValid => Building != null && !Building.IsConstructionComplete;
        public Vector3 Center => Building != null ? Building.transform.position : Vector3.zero;

        public int FreeSpots
        {
            get
            {
                int free = 0;
                for (int i = 0; i < _occupants.Length; i++)
                {
                    if (_occupants[i] == null)
                    {
                        free++;
                    }
                }

                return free;
            }
        }

        public ConstructionSite(Building building, int maxBuilders, GridManager grid)
        {
            Building = building;
            ComputeSpots(grid, Mathf.Max(1, maxBuilders));
            _occupants = new Citizen[_spots.Count];
        }

        /// <summary>Liga a entrega de material. Sem chamar isto, a obra não depende de material.</summary>
        public void RequireMaterials(int units)
        {
            MaterialsRequired = Mathf.Max(0, units);
            MaterialsDelivered = 0;
            MaterialsInTransit = 0;
            RefreshProgressCap();
        }

        /// <summary>Reserva uma carga para um construtor buscar. Devolve quanto ele vai trazer (0 = nada a buscar).</summary>
        public int ReserveLoad(int carryCapacity)
        {
            int open = MaterialsRequired - MaterialsDelivered - MaterialsInTransit;
            int load = Mathf.Clamp(open, 0, Mathf.Max(1, carryCapacity));
            MaterialsInTransit += load;
            return load;
        }

        public void Deliver(int load)
        {
            int amount = Mathf.Min(load, MaterialsInTransit);
            MaterialsInTransit -= amount;
            MaterialsDelivered = Mathf.Min(MaterialsRequired, MaterialsDelivered + amount);
            RefreshProgressCap();
        }

        /// <summary>O construtor largou a carga no caminho (foi interrompido): volta a ficar disponível para busca.</summary>
        public void CancelLoad(int load)
        {
            MaterialsInTransit = Mathf.Max(0, MaterialsInTransit - load);
        }

        private void RefreshProgressCap()
        {
            if (Building != null)
            {
                Building.SetProgressCap(MaterialsRequired <= 0 ? 1f : MaterialsDelivered / (float)MaterialsRequired);
            }
        }

        public bool TryReserve(Citizen citizen, out Vector3 spot)
        {
            spot = default;
            if (!IsValid || citizen == null)
            {
                return false;
            }

            int existing = IndexOf(citizen);
            if (existing >= 0)
            {
                spot = _spots[existing];
                return true;
            }

            for (int i = 0; i < _occupants.Length; i++)
            {
                if (_occupants[i] != null)
                {
                    continue;
                }

                _occupants[i] = citizen;
                spot = _spots[i];
                RefreshBuilderCount();
                return true;
            }

            return false;
        }

        public void Release(Citizen citizen)
        {
            int index = IndexOf(citizen);
            if (index < 0)
            {
                return;
            }

            _occupants[index] = null;
            RefreshBuilderCount();
        }

        public bool Holds(Citizen citizen) => IndexOf(citizen) >= 0;

        /// <summary>Esvazia o canteiro (obra pronta ou desfeita). Quem estava lá percebe pelo Holds.</summary>
        public void ReleaseAll()
        {
            for (int i = 0; i < _occupants.Length; i++)
            {
                _occupants[i] = null;
            }

            RefreshBuilderCount();
        }

        private int IndexOf(Citizen citizen)
        {
            for (int i = 0; i < _occupants.Length; i++)
            {
                // Comparação de referência: um morador destruído ainda ocupa a vaga até ser removido aqui.
                if (ReferenceEquals(_occupants[i], citizen))
                {
                    return i;
                }
            }

            return -1;
        }

        private void RefreshBuilderCount()
        {
            if (Building == null)
            {
                return;
            }

            int working = 0;
            for (int i = 0; i < _occupants.Length; i++)
            {
                if (_occupants[i] != null)
                {
                    working++;
                }
            }

            Building.SetActiveBuilders(working);
        }

        /// <summary>Células livres coladas na pegada, espaçadas de forma que os construtores cerquem a obra.</summary>
        private void ComputeSpots(GridManager grid, int count)
        {
            List<Vector3> border = new List<Vector3>();
            if (grid != null && Building.OccupiedCells.Count > 0)
            {
                CollectBorderCells(grid, border);
            }

            if (border.Count == 0)
            {
                CollectRing(border, count);
            }

            float step = border.Count / (float)Mathf.Min(count, border.Count);
            for (int i = 0; i < count && i < border.Count; i++)
            {
                _spots.Add(border[Mathf.Min(border.Count - 1, Mathf.FloorToInt(i * step))]);
            }
        }

        private void CollectBorderCells(GridManager grid, List<Vector3> result)
        {
            HashSet<GridCoordinate> footprint = new HashSet<GridCoordinate>(Building.OccupiedCells);
            HashSet<GridCoordinate> added = new HashSet<GridCoordinate>();
            Vector3 center = Building.transform.position;

            foreach (GridCoordinate cell in Building.OccupiedCells)
            {
                foreach (GridCoordinate neighbor in grid.GetCardinalNeighbors(cell))
                {
                    if (footprint.Contains(neighbor) || grid.IsCellOccupied(neighbor) && !grid.IsRoadCell(neighbor) || !added.Add(neighbor))
                    {
                        continue;
                    }

                    result.Add(WorldGround.Snap(grid.GridToWorld(neighbor)));
                }
            }

            // Ordena pelo ângulo em volta do centro para o espaçamento distribuir os construtores pelos lados.
            result.Sort((a, b) => Angle(a, center).CompareTo(Angle(b, center)));
        }

        private void CollectRing(List<Vector3> result, int count)
        {
            float radius = Mathf.Max(Building.Data.Size.x, Building.Data.Size.y) * 0.75f + 1f;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                result.Add(WorldGround.Snap(Building.transform.position + offset));
            }
        }

        private static float Angle(Vector3 point, Vector3 center)
        {
            return Mathf.Atan2(point.z - center.z, point.x - center.x);
        }
    }
}
