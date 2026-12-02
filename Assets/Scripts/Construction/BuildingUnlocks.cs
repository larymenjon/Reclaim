using System;
using System.Collections.Generic;
using System.Text;
using Reclaim.Research;

namespace Reclaim.Construction
{
    /// <summary>
    /// Diz se uma construção já pode ser erguida e, se não, o que falta: construções prontas,
    /// número de casas ou pesquisa. A pesquisa é consultada pelo ResearchSystem, que se registra aqui.
    /// </summary>
    public static class BuildingUnlocks
    {
        /// <summary>Preenchido pelo ResearchSystem da partida. Nulo = pesquisa não trava nada.</summary>
        public static Func<ResearchData, bool> IsResearchCompleted { get; set; }

        public static bool IsUnlocked(BuildingData data, BuildingSystem buildings, out string reason)
        {
            reason = null;
            if (data == null)
            {
                return false;
            }

            List<string> missing = new List<string>();
            for (int i = 0; i < data.RequiredBuildings.Count; i++)
            {
                BuildingData required = data.RequiredBuildings[i];
                if (required != null && (buildings == null || buildings.CompletedCountOf(required) == 0))
                {
                    missing.Add(required.DisplayName);
                }
            }

            int houses = buildings != null ? buildings.CompletedHouses : 0;
            if (houses < data.MinCompletedHouses)
            {
                missing.Add(data.MinCompletedHouses == 1 ? "1 casa pronta" : $"{data.MinCompletedHouses} casas prontas");
            }

            for (int i = 0; i < data.RequiredResearch.Count; i++)
            {
                ResearchData research = data.RequiredResearch[i];
                if (research != null && IsResearchCompleted != null && !IsResearchCompleted(research))
                {
                    missing.Add("pesquisa " + research.DisplayName);
                }
            }

            if (missing.Count == 0)
            {
                return true;
            }

            StringBuilder builder = new StringBuilder("Requer ");
            builder.Append(string.Join(", ", missing));
            reason = builder.ToString();
            return false;
        }
    }
}
