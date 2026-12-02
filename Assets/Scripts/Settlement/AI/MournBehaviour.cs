using System.Collections;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Depois de uma morte, a família (ou vizinhos, se a família inteira morreu) visita o túmulo
    /// de tempos em tempos durante o luto. O luto tem prioridade sobre o trabalho.
    /// </summary>
    public class MournBehaviour : CitizenBehaviour
    {
        private const float GraveStandRadius = 1.6f;
        private const float ArriveDistance = 0.5f;

        public override string Name => "Luto";

        public override float Score(Citizen citizen)
        {
            if (!citizen.IsMourning)
            {
                return 0f;
            }

            bool visiting = citizen.CurrentBehaviour == this;
            return visiting || Time.time >= citizen.NextGraveVisitAt ? citizen.AI.MournPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Mourning;
            try
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector3 spot = citizen.GraveToVisit + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * GraveStandRadius;
                yield return citizen.MoveTo(WorldGround.Snap(spot), ArriveDistance);
                citizen.FaceTowards(citizen.GraveToVisit);
                yield return citizen.AI.GraveVisitSeconds;
            }
            finally
            {
                citizen.NextGraveVisitAt = Time.time + citizen.AI.GraveVisitCooldownSeconds;
            }
        }
    }
}
