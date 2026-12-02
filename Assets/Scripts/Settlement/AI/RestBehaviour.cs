using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>Membro de família doente que ficou de cama: fica em casa e não trabalha até a família curar.</summary>
    public class RestBehaviour : CitizenBehaviour
    {
        private const float DoorDistance = 0.8f;
        private const float CheckInterval = 1f;

        public override string Name => "Ficar de cama";

        public override float Score(Citizen citizen)
        {
            return citizen.IsBedridden ? citizen.AI.RestPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Commuting;
            try
            {
                yield return citizen.MoveTo(citizen.HomePoint, DoorDistance);
                citizen.Activity = CitizenActivity.Resting;
                citizen.SetInside(true);
                while (citizen.IsBedridden)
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
