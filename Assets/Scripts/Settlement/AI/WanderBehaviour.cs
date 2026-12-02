using System.Collections;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>Quando nada mais pede atenção: anda por perto de casa e para um pouco. Sempre disponível.</summary>
    public class WanderBehaviour : CitizenBehaviour
    {
        private const float ChildRadius = 7f;
        private const float AdultRadius = 13f;
        private const float StopDistance = 0.6f;

        public override string Name => "Andar por perto";

        public override float Score(Citizen citizen)
        {
            return citizen.AI.WanderPriority;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Wandering;
            float radius = citizen.IsAdult ? AdultRadius : ChildRadius;
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 target = citizen.HomePoint + new Vector3(offset.x, 0f, offset.y);
            if (!citizen.Context.IsBlocked(target))
            {
                yield return citizen.MoveTo(target, StopDistance);
            }

            citizen.Activity = CitizenActivity.Idle;
            yield return Random.Range(2f, 7f);
        }
    }
}
