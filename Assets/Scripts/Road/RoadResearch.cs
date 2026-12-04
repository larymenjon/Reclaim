using System;
using Reclaim.Research;

namespace Reclaim.Road
{
    /// <summary>
    /// Nível das estradas da colônia. Começam como rastro de terra; quando a pesquisa "Asfalto" termina,
    /// todas viram asfalto (as que existem e as novas) e os moradores andam mais rápido nelas.
    /// </summary>
    public static class RoadResearch
    {
        public const string AsphaltId = "asfalto";

        /// <summary>Somado ao bônus de estrada do morador quando a estrada é asfaltada.</summary>
        public const float PavedSpeedBonus = 1.2f;

        public static bool IsPaved { get; private set; }

        public static event Action OnPaved;

        /// <summary>Chamado ao criar a pesquisa da partida. Zera o estado da partida anterior.</summary>
        public static void Hook(ResearchSystem research)
        {
            IsPaved = false;
            if (research == null)
            {
                return;
            }

            research.OnResearchCompleted += HandleCompleted;
            for (int i = 0; i < research.All.Count; i++)
            {
                if (research.All[i] != null && research.All[i].Id == AsphaltId && research.IsCompleted(research.All[i]))
                {
                    Pave();
                }
            }
        }

        public static void Pave()
        {
            if (IsPaved)
            {
                return;
            }

            IsPaved = true;
            OnPaved?.Invoke();
        }

        private static void HandleCompleted(ResearchData research)
        {
            if (research != null && research.Id == AsphaltId)
            {
                Pave();
            }
        }
    }
}
