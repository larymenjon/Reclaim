using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// À noite todos dormem em casa ou na barraca (crianças mais cedo). Fora da noite, quem está
    /// exausto também vai cochilar até recuperar parte da energia.
    /// </summary>
    public class SleepBehaviour : CitizenBehaviour
    {
        private const float DoorDistance = 0.8f;
        private const float CheckInterval = 1f;

        public override string Name => "Dormir";

        public override float Score(Citizen citizen)
        {
            SettlementContext context = citizen.Context;
            bool night = citizen.IsAdult ? context.IsSleepTime : context.IsChildSleepTime;
            if (night)
            {
                return citizen.AI.SleepPriority;
            }

            bool napping = citizen.CurrentBehaviour == this && citizen.Energy < citizen.AI.RestedAbove;
            return citizen.IsExhausted || napping ? citizen.AI.ExhaustedPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Commuting;
            try
            {
                yield return citizen.MoveTo(citizen.HomePoint, DoorDistance);
                citizen.Activity = CitizenActivity.Sleeping;
                citizen.SetInside(true);
                while (true)
                {
                    yield return CheckInterval;
                }
            }
            finally
            {
                citizen.SetInside(false);
            }
        }
    }
}
