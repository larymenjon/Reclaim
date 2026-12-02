using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Com uma escola pronta, as crianças vão à aula no horário de trabalho em vez de brincar,
    /// e ganham conhecimento. Uma criança formada vira um adulto formado no futuro.
    /// </summary>
    public class SchoolBehaviour : CitizenBehaviour
    {
        private const float DoorDistance = 0.8f;

        public override string Name => "Ir à escola";

        public override float Score(Citizen citizen)
        {
            SettlementContext context = citizen.Context;
            bool canGo = !citizen.IsAdult && !citizen.IsEducated && context.IsWorkTime && !context.IsChildSleepTime
                         && context.Places != null && context.Places.HasSchool;
            return canGo ? citizen.AI.ChildSchoolPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            if (!citizen.Context.Places.TryGetSchoolNear(citizen.transform.position, out UnityEngine.Vector3 door))
            {
                yield break;
            }

            citizen.Activity = CitizenActivity.Commuting;
            try
            {
                yield return citizen.MoveTo(door, DoorDistance);
                yield return WorkRoutines.StudyCycle(citizen, citizen.AI.ChildKnowledgePerHour);
            }
            finally
            {
                citizen.SetInside(false);
            }
        }
    }
}
