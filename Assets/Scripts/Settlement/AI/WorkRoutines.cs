using System.Collections;
using Reclaim.Economy;
using Reclaim.Economy.Forestry;
using Reclaim.Work;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Ciclos de cada ofício, usados pelo trabalho designado e pela construção voluntária.
    /// A duração de cada ação (corte, coleta, plantio, obra) é dividida pela eficiência do morador.
    /// </summary>
    public static class WorkRoutines
    {
        private const float ArriveDistance = 0.6f;
        private const float TreeReach = 1.4f;
        private const float PileReach = 1.4f;
        private const float StumpReach = 1.2f;
        private const float NothingToDoWait = 3f;

        public static IEnumerator LumberjackCycle(Citizen citizen, Vector3 entry)
        {
            TreeResourceNode tree = citizen.Context.Work.ReserveTree(entry, citizen);
            if (tree == null)
            {
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.ReservedTree = tree;
            citizen.Activity = CitizenActivity.Commuting;
            yield return citizen.MoveTo(tree.transform.position, TreeReach);
            if (tree == null)
            {
                yield break;
            }

            citizen.FaceTowards(tree.transform.position);
            citizen.Activity = CitizenActivity.Chopping;
            yield return WorkFor(citizen, tree.ChopDurationSeconds, citizen.AI.ChopTrigger);

            int wood = tree != null ? tree.CompleteChop() : 0;
            citizen.ReleaseReservations();
            yield return Haul(citizen, entry, wood, 0);
        }

        public static IEnumerator ScavengerCycle(Citizen citizen, Vector3 entry)
        {
            ScrapPile pile = citizen.Context.Work.ReservePile(entry, citizen);
            if (pile == null)
            {
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.ReservedPile = pile;
            citizen.Activity = CitizenActivity.Commuting;
            yield return citizen.MoveTo(pile.transform.position, PileReach);
            if (pile == null)
            {
                yield break;
            }

            citizen.FaceTowards(pile.transform.position);
            citizen.Activity = CitizenActivity.Collecting;
            yield return WorkFor(citizen, pile.CollectDurationSeconds, citizen.AI.CollectTrigger);

            int scrap = pile != null ? pile.Collect() : 0;
            citizen.ReservedPile = null;
            yield return Haul(citizen, entry, 0, scrap);
        }

        public static IEnumerator PlanterCycle(Citizen citizen, Vector3 entry)
        {
            TreeResourceNode stump = citizen.Context.Work.ReserveStump(entry, citizen);
            if (stump == null)
            {
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.ReservedTree = stump;
            citizen.Activity = CitizenActivity.Commuting;
            yield return citizen.MoveTo(stump.transform.position, StumpReach);
            if (stump != null)
            {
                citizen.FaceTowards(stump.transform.position);
                citizen.Activity = CitizenActivity.Planting;
                yield return WorkFor(citizen, stump.PlantDurationSeconds, citizen.AI.PlantTrigger);
                if (stump != null)
                {
                    stump.Plant();
                }
            }

            citizen.ReleaseReservations();
        }

        /// <summary>Vai até a obra mais próxima com vaga e trabalha nela até acabar, cansar ou ser interrompido.</summary>
        public static IEnumerator BuildCycle(Citizen citizen, Vector3 origin)
        {
            ConstructionSite site = citizen.Context.Work.ReserveSiteSpot(origin, citizen, out Vector3 spot);
            if (site == null)
            {
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.ReservedSite = site;
            citizen.Activity = CitizenActivity.Commuting;
            yield return citizen.MoveTo(spot, ArriveDistance);

            citizen.Activity = CitizenActivity.Building;
            float nextAction = 0f;
            while (site.IsValid && site.Holds(citizen) && !citizen.IsExhausted)
            {
                citizen.FaceTowards(site.Center);
                site.Building.AddLabor(Time.deltaTime * citizen.WorkEfficiency() * citizen.AI.BuilderWorkRate);
                if (Time.time >= nextAction)
                {
                    citizen.PlayAction(citizen.AI.BuildTrigger);
                    nextAction = Time.time + citizen.AI.BuildActionInterval;
                }

                yield return null;
            }

            citizen.ReleaseReservations();
        }

        /// <summary>Executa uma ação de "baseSeconds" na velocidade da eficiência atual, repetindo a animação.</summary>
        private static IEnumerator WorkFor(Citizen citizen, float baseSeconds, string trigger)
        {
            float done = 0f;
            float nextAction = 0f;
            while (done < baseSeconds)
            {
                if (Time.time >= nextAction)
                {
                    citizen.PlayAction(trigger);
                    nextAction = Time.time + citizen.AI.BuildActionInterval;
                }

                done += Time.deltaTime * citizen.WorkEfficiency();
                yield return null;
            }
        }

        /// <summary>Leva a carga até a entrada do local de trabalho. Protegido: só algo urgente interrompe.</summary>
        private static IEnumerator Haul(Citizen citizen, Vector3 entry, int wood, int scrap)
        {
            if (wood <= 0 && scrap <= 0)
            {
                yield break;
            }

            citizen.CarriedWood += wood;
            citizen.CarriedScrap += scrap;
            citizen.IsProtected = true;
            citizen.Activity = CitizenActivity.Hauling;
            yield return citizen.MoveTo(entry, ArriveDistance);
            citizen.DepositCarried(entry);
            citizen.IsProtected = false;
        }

        private static IEnumerator IdleWait(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Idle;
            yield return NothingToDoWait;
        }
    }
}
