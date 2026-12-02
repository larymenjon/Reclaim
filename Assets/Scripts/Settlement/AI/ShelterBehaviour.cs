using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Frio extremo (abaixo de Shelter Below Celsius) ou alerta pedido por evento: todos correm
    /// para casa ou barraca e ficam lá dentro até passar.
    /// </summary>
    public class ShelterBehaviour : CitizenBehaviour
    {
        private const float DoorDistance = 0.8f;
        private const float CheckInterval = 1f;

        public override string Name => "Abrigar";

        public override float Score(Citizen citizen)
        {
            return citizen.Context.IsShelterAlert ? citizen.AI.ShelterPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Sheltering;
            try
            {
                yield return citizen.MoveTo(citizen.HomePoint, DoorDistance);
                citizen.SetInside(true);
                while (citizen.Context.IsShelterAlert)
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
