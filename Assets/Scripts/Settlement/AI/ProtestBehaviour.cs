using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Trabalhador em greve (moral da família muito baixa) passa o expediente parado no ponto de
    /// encontro em vez de trabalhar. A greve é sorteada a cada manhã pelo CitizenDirector.
    /// </summary>
    public class ProtestBehaviour : CitizenBehaviour
    {
        private const float SeatDistance = 0.5f;
        private const float CheckInterval = 2f;

        public override string Name => "Greve";

        public override float Score(Citizen citizen)
        {
            bool protesting = citizen.IsAdult && citizen.HasJob && citizen.IsOnStrike && citizen.Context.IsWorkTime;
            return protesting ? citizen.AI.ProtestPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Protesting;
            GatheringPoint square = citizen.Context.Places?.FindNearest(citizen.transform.position, p => p.IsSocial);
            try
            {
                if (square != null)
                {
                    citizen.JoinGathering(square);
                    yield return citizen.MoveTo(square.SeatFor(citizen), SeatDistance);
                    citizen.FaceTowards(square.Center);
                }

                while (citizen.IsOnStrike)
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
