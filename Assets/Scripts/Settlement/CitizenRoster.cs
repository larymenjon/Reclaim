using System.Collections.Generic;
using Reclaim.Population;
using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>Lista dos moradores vivos no mundo, por família. A quantidade acompanha o FamilyManager.</summary>
    public class CitizenRoster
    {
        private readonly List<Citizen> _all = new List<Citizen>();
        private readonly Dictionary<Family, List<Citizen>> _byFamily = new Dictionary<Family, List<Citizen>>();

        public IReadOnlyList<Citizen> All => _all;

        public IReadOnlyList<Citizen> OfFamily(Family family)
        {
            return _byFamily.TryGetValue(family, out List<Citizen> members) ? members : (IReadOnlyList<Citizen>)System.Array.Empty<Citizen>();
        }

        public int CountOf(Family family) => _byFamily.TryGetValue(family, out List<Citizen> members) ? members.Count : 0;

        public int CountAdultsOf(Family family)
        {
            int adults = 0;
            if (_byFamily.TryGetValue(family, out List<Citizen> members))
            {
                for (int i = 0; i < members.Count; i++)
                {
                    if (members[i].IsAdult)
                    {
                        adults++;
                    }
                }
            }

            return adults;
        }

        public void Add(Family family, Citizen citizen)
        {
            if (!_byFamily.TryGetValue(family, out List<Citizen> members))
            {
                members = new List<Citizen>();
                _byFamily[family] = members;
            }

            members.Add(citizen);
            _all.Add(citizen);
        }

        /// <summary>Remove um morador sorteado da família (morte). Devolve quem saiu, ou nulo.</summary>
        public Citizen RemoveRandom(Family family)
        {
            if (!_byFamily.TryGetValue(family, out List<Citizen> members) || members.Count == 0)
            {
                return null;
            }

            int index = Random.Range(0, members.Count);
            Citizen removed = members[index];
            members.RemoveAt(index);
            _all.Remove(removed);
            return removed;
        }

        public List<Citizen> RemoveFamily(Family family)
        {
            List<Citizen> removed = new List<Citizen>();
            if (_byFamily.TryGetValue(family, out List<Citizen> members))
            {
                removed.AddRange(members);
                _all.RemoveAll(c => members.Contains(c));
                _byFamily.Remove(family);
            }

            return removed;
        }

        public IEnumerable<Family> Families => _byFamily.Keys;

        /// <summary>Adultos sem ofício.</summary>
        public int CountFreeAdults()
        {
            int free = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i] != null && _all[i].IsAdult && _all[i].Job == Work.JobType.None)
                {
                    free++;
                }
            }

            return free;
        }

        /// <summary>
        /// Escolhe quem vai trabalhar num local: primeiro alguém de uma família que já trabalha lá,
        /// depois da família com mais adultos livres, e no empate o mais perto. Assim cada "+" no
        /// painel tende a trazer a família inteira para o mesmo posto.
        /// </summary>
        public Citizen FindFreeAdultForWork(Vector3 point, Work.Workplace workplace)
        {
            Citizen best = null;
            float bestScore = float.MinValue;
            for (int i = 0; i < _all.Count; i++)
            {
                Citizen candidate = _all[i];
                if (candidate == null || !candidate.IsAdult || candidate.Job != Work.JobType.None || candidate.IsLeaving)
                {
                    continue;
                }

                float score = FreeAdultsOf(candidate.Family) * 100f - (candidate.transform.position - point).magnitude;
                if (workplace != null && workplace.EmploysFamily(candidate.Family))
                {
                    score += 10000f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        public int FreeAdultsOf(Family family)
        {
            int free = 0;
            if (_byFamily.TryGetValue(family, out List<Citizen> members))
            {
                for (int i = 0; i < members.Count; i++)
                {
                    if (members[i] != null && members[i].IsAdult && members[i].Job == Work.JobType.None)
                    {
                        free++;
                    }
                }
            }

            return free;
        }

        /// <summary>Adulto sem ofício mais perto do ponto, ou nulo se todos já trabalham.</summary>
        public Citizen FindFreeAdultNear(Vector3 point)
        {
            Citizen best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _all.Count; i++)
            {
                Citizen candidate = _all[i];
                if (candidate == null || !candidate.IsAdult || candidate.Job != Work.JobType.None)
                {
                    continue;
                }

                float sqr = (candidate.transform.position - point).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }

            return best;
        }
    }
}
