using System.Collections.Generic;
using Reclaim.Construction;
using Reclaim.Population;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Quem mora em cada casa pronta e quantas vagas sobram (Family Capacity do BuildingData).
    /// Usado pela mudança das famílias, pela imigração e pelo painel da construção.
    /// </summary>
    public class HousingRegistry
    {
        private readonly Dictionary<Building, List<Family>> _residents = new Dictionary<Building, List<Family>>();
        private readonly Dictionary<Family, Building> _houseOf = new Dictionary<Family, Building>();

        public void RegisterHouse(Building house)
        {
            if (house != null && house.Data.CountsAsHouse && !_residents.ContainsKey(house))
            {
                _residents[house] = new List<Family>();
            }
        }

        public IReadOnlyList<Family> ResidentsOf(Building house)
        {
            return house != null && _residents.TryGetValue(house, out List<Family> list) ? list : (IReadOnlyList<Family>)System.Array.Empty<Family>();
        }

        public int FreeSlotsIn(Building house)
        {
            return house != null && _residents.TryGetValue(house, out List<Family> list) ? house.Data.FamilyCapacity - list.Count : 0;
        }

        /// <summary>Vagas livres somando todas as casas prontas.</summary>
        public int TotalFreeSlots
        {
            get
            {
                int free = 0;
                foreach (KeyValuePair<Building, List<Family>> pair in _residents)
                {
                    if (pair.Key != null)
                    {
                        free += pair.Key.Data.FamilyCapacity - pair.Value.Count;
                    }
                }

                return free;
            }
        }

        public bool TryFindFreeHouse(out Building house)
        {
            foreach (KeyValuePair<Building, List<Family>> pair in _residents)
            {
                if (pair.Key != null && pair.Value.Count < pair.Key.Data.FamilyCapacity)
                {
                    house = pair.Key;
                    return true;
                }
            }

            house = null;
            return false;
        }

        public void MoveIn(Family family, Building house)
        {
            MoveOut(family);
            if (house == null || !_residents.TryGetValue(house, out List<Family> list))
            {
                return;
            }

            list.Add(family);
            _houseOf[family] = house;
        }

        public void MoveOut(Family family)
        {
            if (!_houseOf.TryGetValue(family, out Building house))
            {
                return;
            }

            _houseOf.Remove(family);
            if (!ReferenceEquals(house, null) && _residents.TryGetValue(house, out List<Family> list))
            {
                list.Remove(family);
            }
        }

        /// <summary>Remove casas desfeitas (Z) e devolve as famílias que moravam nelas.</summary>
        public List<Family> PruneDestroyedHouses()
        {
            List<Family> evicted = new List<Family>();
            List<Building> gone = new List<Building>();
            foreach (KeyValuePair<Building, List<Family>> pair in _residents)
            {
                if (pair.Key == null)
                {
                    gone.Add(pair.Key);
                    evicted.AddRange(pair.Value);
                }
            }

            for (int i = 0; i < gone.Count; i++)
            {
                _residents.Remove(gone[i]);
            }

            for (int i = 0; i < evicted.Count; i++)
            {
                _houseOf.Remove(evicted[i]);
            }

            return evicted;
        }
    }
}
