using System.Collections;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Com o calor corporal baixo, o morador vai ao ponto quente mais perto: fogueira, construção
    /// com calor ou a própria casa. Fica até se aquecer. Quanto mais frio, maior a prioridade:
    /// no limite passa até do sono, e quem dorme em barraca no inverno forte levanta para a fogueira.
    /// </summary>
    public class WarmUpBehaviour : CitizenBehaviour
    {
        private const float SeatDistance = 0.5f;
        private const float DoorDistance = 0.8f;
        private const float CheckInterval = 1f;
        private const float PriorityAboveWork = 0.05f;

        public override string Name => "Se aquecer";

        public override float Score(Citizen citizen)
        {
            CitizenAISettings ai = citizen.AI;
            bool warmingNow = citizen.CurrentBehaviour == this;
            if (citizen.Warmth >= ai.SeekWarmthBelow && !(warmingNow && citizen.Warmth < ai.WarmEnoughAbove))
            {
                return 0f;
            }

            float floor = Mathf.Min(ai.WarmUpMaxPriority, ai.WorkPriority + PriorityAboveWork);
            float coldness = 1f - Mathf.Clamp01(citizen.Warmth / Mathf.Max(1f, ai.SeekWarmthBelow));
            return Mathf.Lerp(floor, ai.WarmUpMaxPriority, coldness);
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.WarmingUp;
            GatheringPoint fire = citizen.Context.Places?.FindNearest(citizen.transform.position, p => p.ProvidesWarmth);
            bool houseIsCloser = citizen.Home != null && citizen.Home.IsHouse
                                 && (fire == null || Distance(citizen, citizen.HomePoint) < Distance(citizen, fire.Center));

            try
            {
                if (houseIsCloser || fire == null)
                {
                    yield return citizen.MoveTo(citizen.HomePoint, DoorDistance);
                    citizen.SetInside(true);
                }
                else
                {
                    citizen.JoinGathering(fire);
                    yield return citizen.MoveTo(fire.SeatFor(citizen), SeatDistance);
                    citizen.FaceTowards(fire.Center);
                }

                while (citizen.Warmth < citizen.AI.WarmEnoughAbove)
                {
                    yield return CheckInterval;
                }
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
    }
}
