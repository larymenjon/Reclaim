using System.Collections;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>Família que deixou a colônia (evento) caminha até a borda do mapa e some.</summary>
    public class LeaveBehaviour : CitizenBehaviour
    {
        private const float ExitDistance = 2f;

        public override string Name => "Partir";

        public override float Score(Citizen citizen)
        {
            return citizen.IsLeaving ? citizen.AI.ArrivePriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Wandering;
            citizen.IsProtected = true;
            yield return citizen.MoveTo(citizen.LeavePoint, ExitDistance);
            Object.Destroy(citizen.gameObject);
        }
    }
}
