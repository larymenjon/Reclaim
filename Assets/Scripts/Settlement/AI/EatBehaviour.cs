using System.Collections;
using Reclaim.Economy;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Nas horas de refeição, cada morador come uma vez: em casa, se já tem casa, ou na fogueira do
    /// acampamento. Quem está longe (lenhador no meio da floresta) come onde está. Sem comida no
    /// estoque, não há refeição. O consumo em si é do NeedsSystem; aqui é a cena da refeição.
    /// </summary>
    public class EatBehaviour : CitizenBehaviour
    {
        private const float SeatDistance = 0.5f;
        private const float DoorDistance = 0.8f;
        private const int MealsPerDayKeyFactor = 10;

        public override string Name => "Comer";

        public override float Score(Citizen citizen)
        {
            if (citizen.CurrentBehaviour == this)
            {
                return citizen.AI.EatPriority;
            }

            return DueMealKey(citizen) >= 0 && HasFood(citizen) ? citizen.AI.EatPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            int mealKey = DueMealKey(citizen);
            if (mealKey >= 0)
            {
                citizen.LastMealKey = mealKey;
            }

            citizen.Activity = CitizenActivity.Commuting;
            float duration = citizen.AI.MealDurationSeconds * Random.Range(0.8f, 1.2f);
            float maxTravel = citizen.AI.MealTravelMaxDistance;
            try
            {
                GatheringPoint table = citizen.Context.Places?.FindNearest(citizen.transform.position, p => p.IsMealPlace);
                bool hasHouse = citizen.Home != null && citizen.Home.IsHouse;
                if (hasHouse && Distance(citizen, citizen.HomePoint) <= maxTravel)
                {
                    yield return citizen.MoveTo(citizen.HomePoint, DoorDistance);
                    citizen.SetInside(true);
                }
                else if (table != null && Distance(citizen, table.Center) <= maxTravel)
                {
                    citizen.JoinGathering(table);
                    yield return citizen.MoveTo(table.SeatFor(citizen), SeatDistance);
                    citizen.FaceTowards(table.Center);
                }

                // Longe de casa e da fogueira, come onde está.
                citizen.Activity = CitizenActivity.Eating;
                yield return duration;
            }
            finally
            {
                citizen.SetInside(false);
                citizen.LeaveGathering();
            }
        }

        private static float Distance(Citizen citizen, Vector3 point)
        {
            return Vector3.Distance(citizen.transform.position, point);
        }

        /// <summary>Chave da refeição que está na hora e ainda não foi feita hoje, ou -1.</summary>
        private static int DueMealKey(Citizen citizen)
        {
            float[] hours = citizen.AI.MealHours;
            if (hours == null)
            {
                return -1;
            }

            float now = citizen.Context.Hour;
            for (int i = 0; i < hours.Length; i++)
            {
                int key = citizen.Context.DayIndex * MealsPerDayKeyFactor + i;
                if (now >= hours[i] && now < hours[i] + citizen.AI.MealWindowHours && citizen.LastMealKey != key)
                {
                    return key;
                }
            }

            return -1;
        }

        private static bool HasFood(Citizen citizen)
        {
            return citizen.Context.Stock == null || citizen.Context.Stock.GetAmount(ResourceType.Food) > 0f;
        }
    }
}
