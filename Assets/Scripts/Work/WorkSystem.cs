using System.Collections.Generic;
using Reclaim.Construction;
using Reclaim.Economy;
using Reclaim.Economy.Forestry;
using Reclaim.Settlement;
using UnityEngine;

namespace Reclaim.Work
{
    /// <summary>
    /// Entrega aos trabalhadores o que fazer: a árvore mais próxima para cortar, o monte de sucata para
    /// recolher, o toco para replantar e a obra que precisa de construtores. Cada alvo é reservado para
    /// um morador só, e o que é produzido entra no estoque da colônia.
    /// </summary>
    public class WorkSystem
    {
        private readonly SettlementContext _context;
        private readonly List<ConstructionSite> _sites = new List<ConstructionSite>();

        public CitizenRoster Roster { get; }
        public IReadOnlyList<ConstructionSite> Sites => _sites;

        /// <summary>Alguma obra ainda tem lugar para mais um construtor.</summary>
        public bool HasOpenSite
        {
            get
            {
                PruneSites();
                for (int i = 0; i < _sites.Count; i++)
                {
                    if (_sites[i].FreeSpots > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public WorkSystem(SettlementContext context, CitizenRoster roster)
        {
            _context = context;
            Roster = roster;
        }

        public TreeResourceNode ReserveTree(Vector3 origin, Object by)
        {
            TreeResourceNode best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < TreeResourceNode.All.Count; i++)
            {
                TreeResourceNode node = TreeResourceNode.All[i];
                if (node == null || !node.IsHarvestable)
                {
                    continue;
                }

                float sqr = (node.transform.position - origin).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = node;
                }
            }

            return best != null && best.TryReserve(by) ? best : null;
        }

        public TreeResourceNode ReserveStump(Vector3 origin, Object by)
        {
            TreeResourceNode best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < TreeResourceNode.All.Count; i++)
            {
                TreeResourceNode node = TreeResourceNode.All[i];
                if (node == null || !node.NeedsReplant)
                {
                    continue;
                }

                float sqr = (node.transform.position - origin).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = node;
                }
            }

            return best != null && best.TryReserve(by) ? best : null;
        }

        public ScrapPile ReservePile(Vector3 origin, Object by)
        {
            ScrapPile best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < ScrapPile.All.Count; i++)
            {
                ScrapPile pile = ScrapPile.All[i];
                if (pile == null || !pile.IsAvailable)
                {
                    continue;
                }

                float sqr = (pile.transform.position - origin).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = pile;
                }
            }

            return best != null && best.TryReserve(by) ? best : null;
        }

        // ---------- Obras ----------

        public void RegisterSite(Building building, int maxBuilders)
        {
            if (building == null || building.IsConstructionComplete || FindSite(building) != null)
            {
                return;
            }

            _sites.Add(new ConstructionSite(building, maxBuilders, _context.Grid));
        }

        public void UnregisterSite(Building building)
        {
            ConstructionSite site = FindSite(building);
            if (site == null)
            {
                return;
            }

            site.ReleaseAll();
            _sites.Remove(site);
        }

        /// <summary>Obra mais próxima com vaga. Devolve o canteiro e o ponto reservado para o morador.</summary>
        public ConstructionSite ReserveSiteSpot(Vector3 origin, Citizen by, out Vector3 spot)
        {
            spot = default;
            PruneSites();

            ConstructionSite best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _sites.Count; i++)
            {
                ConstructionSite site = _sites[i];
                if (site.Holds(by))
                {
                    best = site;
                    break;
                }

                if (site.FreeSpots == 0)
                {
                    continue;
                }

                float sqr = (site.Center - origin).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = site;
                }
            }

            return best != null && best.TryReserve(by, out spot) ? best : null;
        }

        private ConstructionSite FindSite(Building building)
        {
            for (int i = 0; i < _sites.Count; i++)
            {
                if (_sites[i].Building == building)
                {
                    return _sites[i];
                }
            }

            return null;
        }

        /// <summary>Remove canteiros de obras concluídas ou desfeitas (Z).</summary>
        private void PruneSites()
        {
            for (int i = _sites.Count - 1; i >= 0; i--)
            {
                if (_sites[i].IsValid)
                {
                    continue;
                }

                _sites[i].ReleaseAll();
                _sites.RemoveAt(i);
            }
        }

        // ---------- Entregas ----------

        public void DepositWood(int amount, Vector3 worldPosition)
        {
            if (_context.Forestry != null)
            {
                _context.Forestry.DepositWood(amount, worldPosition);
            }
            else if (_context.Stock != null)
            {
                _context.Stock.Add(ResourceType.Wood, amount);
            }
        }

        public void DepositScrap(int amount)
        {
            if (_context.Stock != null)
            {
                _context.Stock.Add(ResourceType.Scrap, amount);
            }
        }
    }
}
