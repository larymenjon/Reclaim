using System.Collections;
using Reclaim.Economy;
using Reclaim.Economy.Forestry;
using Reclaim.Research;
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

        /// <summary>
        /// Vai até a obra mais próxima com vaga e trabalha nela: enquanto faltar material, busca no
        /// armazém (ou na pilha do acampamento) e leva até o canteiro; com material entregue, constrói.
        /// Termina quando a obra fica pronta, o morador cansa ou é interrompido.
        /// </summary>
        public static IEnumerator BuildCycle(Citizen citizen, Vector3 origin)
        {
            ConstructionSite site = citizen.Context.Work.ReserveSiteSpot(origin, citizen, out Vector3 spot);
            if (site == null)
            {
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.ReservedSite = site;
            float nextAction = 0f;
            while (site.IsValid && site.Holds(citizen) && !citizen.IsExhausted)
            {
                if (site.NeedsPickup)
                {
                    yield return FetchMaterial(citizen, site, spot);
                    continue;
                }

                if (FlatDistance(citizen.transform.position, spot) > ArriveDistance * 2f)
                {
                    citizen.Activity = CitizenActivity.Commuting;
                    yield return citizen.MoveTo(spot, ArriveDistance);
                    continue;
                }

                citizen.FaceTowards(site.Center);
                if (!site.CanBuildNow)
                {
                    citizen.Activity = CitizenActivity.WaitingForMaterials;
                    yield return 0.5f;
                    continue;
                }

                citizen.Activity = CitizenActivity.Building;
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

        /// <summary>Uma viagem de material: armazém, pega a carga, volta ao canteiro e entrega.</summary>
        private static IEnumerator FetchMaterial(Citizen citizen, ConstructionSite site, Vector3 spot)
        {
            int load = site.ReserveLoad(citizen.AI.CarryCapacity);
            if (load <= 0)
            {
                yield break;
            }

            citizen.PendingMaterialLoad = load;
            citizen.Activity = CitizenActivity.FetchingMaterial;
            Vector3 supply = citizen.Context.Places != null ? citizen.Context.Places.SupplyPointNear(site.Center) : citizen.Context.CampCenter;
            yield return citizen.MoveTo(supply, ArriveDistance * 2f);
            citizen.PlayAction(citizen.AI.CollectTrigger);
            yield return citizen.AI.LoadHandlingSeconds;

            citizen.CarriedMaterial = load;
            yield return citizen.MoveTo(spot, ArriveDistance);
            yield return citizen.AI.LoadHandlingSeconds;

            if (site.IsValid)
            {
                site.Deliver(load);
            }

            citizen.PendingMaterialLoad = 0;
            citizen.CarriedMaterial = 0;
        }

        /// <summary>Cientista: entra no laboratório e produz pontos enquanto houver pesquisa escolhida.</summary>
        public static IEnumerator ResearchCycle(Citizen citizen)
        {
            ResearchSystem research = citizen.Context.Research;
            ResearchCatalog catalog = citizen.Context.ResearchCatalog;
            if (research == null || research.Current == null)
            {
                citizen.SetInside(false);
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.Activity = CitizenActivity.Researching;
            citizen.SetInside(true);
            float perHour = catalog != null ? catalog.PointsPerScientistHour : 1f;
            float trained = citizen.IsEducated || catalog == null ? 1f : catalog.UntrainedMultiplier;
            while (research.Current != null)
            {
                float hours = Time.deltaTime / Mathf.Max(0.01f, citizen.Context.SecondsPerGameHour);
                research.AddPoints(perHour * trained * citizen.WorkEfficiency() * hours);
                yield return null;
            }
        }

        /// <summary>
        /// Ofícios de produção: agricultor (comida), coletor de água, comerciante (troca sucata por comida
        /// e remédios) e frentista (refina sucata em combustível). Produz no ritmo do BuildingData vezes a
        /// eficiência e entrega em unidades inteiras. Quem gasta sucata para quando ela acaba no estoque.
        /// </summary>
        public static IEnumerator ProductionCycle(Citizen citizen, ResourceType resource, CitizenActivity activity, bool worksInside = false)
        {
            ResourceStock stock = citizen.Context.Stock;
            Workplace workplace = citizen.Workplace;
            Construction.BuildingData data = workplace != null && workplace.Building != null ? workplace.Building.Data : null;
            float perHour = data != null ? data.OutputPerWorkerHour : 0f;
            if (stock == null || perHour <= 0f)
            {
                yield return IdleWait(citizen);
                yield break;
            }

            float scrapPerUnit = data.ScrapPerOutput;
            float medicinePerUnit = data.MedicinePerOutput;
            float pending = 0f;
            float medicinePending = 0f;
            float nextAction = 0f;
            citizen.SetInside(worksInside);
            try
            {
                while (citizen.HasJob && citizen.Workplace == workplace)
                {
                    int affordable = scrapPerUnit > 0f ? Mathf.FloorToInt(stock.GetAmount(ResourceType.Scrap) / scrapPerUnit) : int.MaxValue;
                    if (affordable <= 0)
                    {
                        // Sem sucata não há o que trocar nem refinar: espera chegar mais.
                        citizen.Activity = CitizenActivity.WaitingForMaterials;
                        pending = Mathf.Min(pending, 1f);
                        yield return 1f;
                        continue;
                    }

                    citizen.Activity = activity;
                    if (!worksInside && Time.time >= nextAction)
                    {
                        citizen.PlayAction(resource == ResourceType.Food ? citizen.AI.PlantTrigger : citizen.AI.CollectTrigger);
                        nextAction = Time.time + citizen.AI.BuildActionInterval;
                    }

                    float hours = Time.deltaTime / Mathf.Max(0.01f, citizen.Context.SecondsPerGameHour);
                    pending += perHour * citizen.WorkEfficiency() * hours;
                    if (pending >= 1f)
                    {
                        int whole = Mathf.Min(Mathf.FloorToInt(pending), affordable);
                        if (scrapPerUnit > 0f)
                        {
                            stock.ConsumeUpTo(ResourceType.Scrap, whole * scrapPerUnit);
                        }

                        stock.Add(resource, whole);
                        pending -= whole;

                        medicinePending += whole * medicinePerUnit;
                        if (medicinePending >= 1f)
                        {
                            float medicine = Mathf.Floor(medicinePending);
                            stock.Add(ResourceType.Medicine, medicine);
                            medicinePending -= medicine;
                        }
                    }

                    yield return null;
                }
            }
            finally
            {
                citizen.SetInside(false);
                // Colheita e água já tiradas não se perdem quando o expediente acaba.
                if (pending > 0f && scrapPerUnit <= 0f)
                {
                    stock.Add(resource, pending);
                }
            }
        }

        /// <summary>
        /// Médico: atende no hospital. Cada atendimento escolhe a família mais necessitada (doente primeiro,
        /// depois a de menor saúde), devolve saúde e, com remédio, cura a doença. Sem remédio a cura é incerta.
        /// </summary>
        public static IEnumerator MedicCycle(Citizen citizen)
        {
            Workplace workplace = citizen.Workplace;
            Construction.BuildingData data = workplace != null && workplace.Building != null ? workplace.Building.Data : null;
            Population.FamilyManager families = citizen.Context.Families;
            ResourceStock stock = citizen.Context.Stock;
            if (data == null || families == null || data.PatientsPerWorkerHour <= 0f)
            {
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.SetInside(true);
            float pending = 0f;
            try
            {
                while (citizen.HasJob && citizen.Workplace == workplace)
                {
                    Population.Family patient = MostInNeed(families);
                    if (patient == null)
                    {
                        // Ninguém precisa de atendimento agora.
                        citizen.Activity = CitizenActivity.Idle;
                        pending = 0f;
                        yield return 2f;
                        continue;
                    }

                    citizen.Activity = CitizenActivity.Treating;
                    float hours = Time.deltaTime / Mathf.Max(0.01f, citizen.Context.SecondsPerGameHour);
                    pending += data.PatientsPerWorkerHour * citizen.WorkEfficiency() * hours;
                    if (pending >= 1f)
                    {
                        pending -= 1f;
                        Treat(patient, stock, citizen);
                    }

                    yield return null;
                }
            }
            finally
            {
                citizen.SetInside(false);
            }
        }

        private const float HealthNeedingCare = 85f;
        private const float HealthPerTreatment = 12f;
        private const float CureChanceWithoutMedicine = 0.3f;

        private static Population.Family MostInNeed(Population.FamilyManager families)
        {
            Population.Family best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < families.Families.Count; i++)
            {
                Population.Family family = families.Families[i];
                if (family == null || !family.IsAlive || !family.IsSick && family.Health >= HealthNeedingCare)
                {
                    continue;
                }

                float score = family.Health - (family.IsSick ? 100f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = family;
                }
            }

            return best;
        }

        private static void Treat(Population.Family patient, ResourceStock stock, Citizen medic)
        {
            patient.ApplyHealth(HealthPerTreatment);
            if (!patient.IsSick)
            {
                return;
            }

            bool hasMedicine = stock != null && stock.GetAmount(ResourceType.Medicine) >= 1f
                               && stock.ConsumeUpTo(ResourceType.Medicine, 1f) >= 1f;
            if (hasMedicine || Random.value < CureChanceWithoutMedicine)
            {
                patient.SetSick(false);
                SettlementNotices.Post(SettlementNoticeKind.Good, "Hospital", $"{medic.FullName} curou a família {patient.FamilyName}");
            }
        }

        /// <summary>Estudante: entra na escola e ganha conhecimento até se formar.</summary>
        public static IEnumerator StudyCycle(Citizen citizen, float knowledgePerHour)
        {
            if (citizen.IsEducated)
            {
                citizen.SetInside(false);
                yield return IdleWait(citizen);
                yield break;
            }

            citizen.Activity = CitizenActivity.Studying;
            citizen.SetInside(true);
            while (!citizen.IsEducated)
            {
                float hours = Time.deltaTime / Mathf.Max(0.01f, citizen.Context.SecondsPerGameHour);
                if (citizen.AddKnowledge(knowledgePerHour * citizen.WorkEfficiency() * hours))
                {
                    SettlementNotices.Post(SettlementNoticeKind.Good, "Educação", $"{citizen.FullName} se formou");
                }

                yield return null;
            }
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

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private static IEnumerator IdleWait(Citizen citizen)
        {
            citizen.Activity = CitizenActivity.Idle;
            yield return NothingToDoWait;
        }
    }
}
