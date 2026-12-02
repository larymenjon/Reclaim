using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>Família nova (migrantes de evento) entra pela borda do mapa e caminha até a barraca.</summary>
    public class ArriveBehaviour : CitizenBehaviour
    {
        private const float ArriveDistance = 1.5f;

        public override string Name => "Chegar";

        public override float Score(Citizen citizen)
        {
            return citizen.IsArriving ? citizen.AI.ArrivePriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Arriving;
            citizen.IsProtected = true;
            try
            {
                yield return citizen.MoveTo(citizen.HomePoint, ArriveDistance);
                citizen.IsArriving = false;
            }
            finally
            {
                citizen.IsProtected = false;
            }
        }
    }
}
