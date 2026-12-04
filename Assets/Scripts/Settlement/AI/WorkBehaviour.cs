using System.Collections;
using Reclaim.Work;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Adulto com ofício vai ao local de trabalho no horário e repete o ciclo do ofício
    /// (lenhador, catador, plantador, construtor, cientista, estudante). Exausto ou em greve, não trabalha.
    /// Se for interrompido carregando algo, entrega na hora para o estoque não perder a carga.
    /// </summary>
    public class WorkBehaviour : CitizenBehaviour
    {
        private const float ArriveDistance = 0.6f;
        private const float UnknownJobWait = 2f;

        public override string Name => "Trabalhar";

        public override float Score(Citizen citizen)
        {
            bool canWork = citizen.IsAdult && citizen.HasJob && !citizen.IsOnStrike && !citizen.IsExhausted
                           && citizen.Context.IsWorkTime && citizen.Workplace.IsOperational;
            return canWork ? citizen.AI.WorkPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            Vector3 entry = citizen.Workplace.EntryPoint;
            citizen.Activity = CitizenActivity.Commuting;
            try
            {
                yield return citizen.MoveTo(entry, ArriveDistance);
                while (citizen.HasJob)
                {
                    yield return CycleFor(citizen, entry);
                }
            }
            finally
            {
                citizen.SetInside(false);
                citizen.ReleaseReservations();
                citizen.DepositCarried(citizen.transform.position);
                citizen.IsProtected = false;
            }
        }

        private static IEnumerator CycleFor(Citizen citizen, Vector3 entry)
        {
            switch (citizen.Job)
            {
                case JobType.Lumberjack:
                    return WorkRoutines.LumberjackCycle(citizen, entry);
                case JobType.Scavenger:
                    return WorkRoutines.ScavengerCycle(citizen, entry);
                case JobType.Planter:
                    return WorkRoutines.PlanterCycle(citizen, entry);
                case JobType.Builder:
                    return WorkRoutines.BuildCycle(citizen, entry);
                case JobType.Scientist:
                    return WorkRoutines.ResearchCycle(citizen);
                case JobType.Student:
                    return WorkRoutines.StudyCycle(citizen, citizen.AI.AdultKnowledgePerHour);
                case JobType.Farmer:
                    return WorkRoutines.ProductionCycle(citizen, Economy.ResourceType.Food, CitizenActivity.Farming);
                case JobType.WaterCarrier:
                    return WorkRoutines.ProductionCycle(citizen, Economy.ResourceType.Water, CitizenActivity.DrawingWater);
                case JobType.Merchant:
                    return WorkRoutines.ProductionCycle(citizen, Economy.ResourceType.Food, CitizenActivity.Trading, true);
                case JobType.Refiner:
                    return WorkRoutines.ProductionCycle(citizen, Economy.ResourceType.Fuel, CitizenActivity.Refining, true);
                case JobType.Medic:
                    return WorkRoutines.MedicCycle(citizen);
                default:
                    return Wait(UnknownJobWait);
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return seconds;
        }
    }
}
