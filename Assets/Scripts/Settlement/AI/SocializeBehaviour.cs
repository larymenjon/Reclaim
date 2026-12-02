using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>Depois do expediente e antes de dormir, adultos se juntam na fogueira e conversam até a hora de dormir.</summary>
    public class SocializeBehaviour : CitizenBehaviour
    {
        private const float SeatDistance = 0.5f;
        private const float CheckInterval = 1f;
        private const float NoPlaceWait = 2f;

        public override string Name => "Conversar";

        public override float Score(Citizen citizen)
        {
            return citizen.IsAdult && citizen.Context.IsEvening ? citizen.AI.SocializePriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Socializing;
            GatheringPoint point = citizen.Context.Places?.FindNearest(citizen.transform.position, p => p.IsSocial);
            if (point == null)
            {
                yield return NoPlaceWait;
                yield break;
            }

            try
            {
                citizen.JoinGathering(point);
                yield return citizen.MoveTo(point.SeatFor(citizen), SeatDistance);
                citizen.FaceTowards(point.Center);
                while (citizen.Context.IsEvening)
                {
                    yield return CheckInterval;
                }
            }
            finally
            {
                citizen.LeaveGathering();
            }
        }
    }
}
