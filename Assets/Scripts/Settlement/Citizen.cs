using System.Collections;
using System.Collections.Generic;
using Reclaim.Economy;
using Reclaim.Economy.Forestry;
using Reclaim.Population;
using Reclaim.Settlement.AI;
using Reclaim.Work;
using UnityEngine;

namespace Reclaim.Settlement
{
    public enum CitizenKind
    {
        Man,
        Woman,
        Child
    }

    /// <summary>
    /// Morador com autonomia. Guarda o estado individual (calor corporal, energia, luto, greve,
    /// reservas de trabalho, carga) e executa a rotina escolhida pelo CitizenBrain.
    /// O que cada comportamento faz fica nas classes de AI/*Behaviour. Quem decide o ofício é o
    /// jogador, pelo painel da construção.
    /// </summary>
    public class Citizen : MonoBehaviour
    {
        private const float WaypointReachDistance = 0.5f;
        private const float SteerLookAhead = 1.8f;
        private const float TurnSpeed = 10f;
        private const int MaxRepaths = 3;
        private static readonly float[] SteerAngles = { 0f, 40f, -40f, 80f, -80f, 120f, -120f };

        private readonly CitizenBrain _brain = new CitizenBrain();
        private readonly CitizenTaskRunner _runner = new CitizenTaskRunner();
        private readonly List<Vector3> _path = new List<Vector3>();

        private Renderer[] _renderers;
        private CitizenAnimator _animator;
        private GameObject _carryVisual;
        private GameObject _selectionRing;
        private float _baseSpeed;
        private float _nextThinkAt;
        private float _currentSpeed;
        private bool _wasFamilySick;
        private int _carriedWood;
        private int _carriedScrap;
        private int _carriedMaterial;

        public SettlementContext Context { get; private set; }
        public CitizenAISettings AI => Context.AI;
        public Family Family { get; private set; }
        public CitizenKind Kind { get; private set; }
        public FamilyHome Home { get; private set; }
        public Workplace Workplace { get; private set; }
        public JobType Job { get; private set; }
        public string FirstName { get; private set; }
        public string Surname { get; private set; }
        public string FullName => string.IsNullOrEmpty(Surname) ? FirstName : FirstName + " " + Surname;

        public bool IsAdult => Kind != CitizenKind.Child;
        public bool HasJob => Job != JobType.None && Workplace != null;

        // ---------- Estado individual ----------

        public CitizenActivity Activity { get; set; } = CitizenActivity.Idle;
        public CitizenBehaviour CurrentBehaviour => _brain.Current;

        /// <summary>Calor corporal de 0 a 100. Cai no frio ao ar livre; sobe perto do fogo e em casa.</summary>
        public float Warmth { get; private set; } = 85f;

        /// <summary>Energia de 0 a 100. Cai trabalhando; sobe dormindo.</summary>
        public float Energy { get; private set; } = 90f;

        public bool IsInside { get; private set; }
        public bool IsBedridden { get; private set; }
        public bool IsOnStrike { get; set; }
        public bool IsArriving { get; set; }
        public bool IsLeaving { get; set; }
        public Vector3 LeavePoint { get; set; }

        /// <summary>Tarefa em andamento que só deve ser interrompida por algo urgente.</summary>
        public bool IsProtected { get; set; }

        public float MournUntil { get; set; } = -1f;
        public float NextGraveVisitAt { get; set; }
        public bool HasGraveToVisit { get; private set; }
        public Vector3 GraveToVisit { get; private set; }
        public int LastMealKey { get; set; } = -1;

        /// <summary>Conhecimento de 0 a 100, ganho estudando. Em 100 o morador se forma.</summary>
        public float Knowledge { get; private set; }
        public bool IsEducated { get; private set; }

        /// <summary>Material de obra nas costas (já pago no clique, por isso não volta ao estoque).</summary>
        public int CarriedMaterial
        {
            get => _carriedMaterial;
            set { _carriedMaterial = Mathf.Max(0, value); RefreshCarryVisual(); }
        }

        /// <summary>Carga reservada no canteiro que ainda não foi entregue.</summary>
        public int PendingMaterialLoad { get; set; }

        public GatheringPoint Gathering { get; private set; }
        public TreeResourceNode ReservedTree { get; set; }
        public ScrapPile ReservedPile { get; set; }
        public ConstructionSite ReservedSite { get; set; }

        public int CarriedWood
        {
            get => _carriedWood;
            set { _carriedWood = Mathf.Max(0, value); RefreshCarryVisual(); }
        }

        public int CarriedScrap
        {
            get => _carriedScrap;
            set { _carriedScrap = Mathf.Max(0, value); RefreshCarryVisual(); }
        }

        public bool IsMourning => UnityEngine.Time.time < MournUntil && HasGraveToVisit;
        public bool IsExhausted => Energy < AI.ExhaustedBelow;
        public bool IsCold => Warmth < AI.SeekWarmthBelow;
        public float CurrentSpeed => _currentSpeed;
        public Vector3 HomePoint => Home != null ? Home.Position : Context.CampCenter;

        // ---------- Ciclo de vida ----------

        public void Initialize(SettlementContext context, Family family, CitizenKind kind, FamilyHome home, string firstName, string surname)
        {
            Context = context;
            Family = family;
            Kind = kind;
            Home = home;
            FirstName = firstName;
            Surname = surname;

            float baseSpeed = kind == CitizenKind.Child ? context.Settings.ChildSpeed : context.Settings.AdultSpeed;
            _baseSpeed = baseSpeed * Random.Range(0.9f, 1.1f);
            Warmth = Random.Range(70f, 95f);
            Energy = Random.Range(70f, 100f);
            _wasFamilySick = family.IsSick;
            _renderers = GetComponentsInChildren<Renderer>();
            _animator = gameObject.AddComponent<CitizenAnimator>();
            _animator.Initialize(context.AI, transform.childCount > 0 ? transform.GetChild(0) : null);

            // Moradores não pensam todos no mesmo quadro.
            _nextThinkAt = UnityEngine.Time.time + Random.Range(0f, 2f);
        }

        private void Update()
        {
            if (Context == null || Family == null)
            {
                return;
            }

            float now = UnityEngine.Time.time;
            UpdateVitals(UnityEngine.Time.deltaTime);
            UpdateSickness();

            if (now >= _nextThinkAt || !_runner.IsRunning)
            {
                _nextThinkAt = now + AI.DecisionIntervalSeconds * Random.Range(0.85f, 1.15f);
                Think(now);
            }

            _runner.Tick(now);
            _animator.SetMotion(_currentSpeed, CarriedWood > 0 || CarriedScrap > 0 || CarriedMaterial > 0, IsGatheredActivity());
        }

        private void OnDestroy()
        {
            _runner.Stop();
            ReleaseReservations();
            LeaveGathering();
            if (Workplace != null)
            {
                Workplace.NotifyWorkerLost(this);
            }
        }

        // ---------- Decisão ----------

        private void Think(float now)
        {
            CitizenBehaviour next = _brain.Evaluate(this, !_runner.IsRunning);
            if (next == null)
            {
                return;
            }

            _runner.Stop();
            IsProtected = false;
            _brain.SetCurrent(next);
            _runner.Start(next.Run(this), now);
        }

        /// <summary>Força uma nova decisão no próximo quadro (ofício mudou, casa mudou...).</summary>
        public void Rethink()
        {
            _nextThinkAt = 0f;
        }

        // ---------- Comandos vindos do jogo ----------

        public void SetHome(FamilyHome home)
        {
            Home = home;
            Rethink();
        }

        public void AssignJob(JobType job, Workplace workplace)
        {
            Job = job;
            Workplace = workplace;
            Rethink();
        }

        public void ClearJob()
        {
            Job = JobType.None;
            Workplace = null;
            Rethink();
        }

        public void StartMourning(Vector3 grave, float durationSeconds)
        {
            HasGraveToVisit = true;
            GraveToVisit = grave;
            MournUntil = Mathf.Max(MournUntil, UnityEngine.Time.time + durationSeconds);
            NextGraveVisitAt = UnityEngine.Time.time;
            Rethink();
        }

        public void StartLeaving(Vector3 exitPoint)
        {
            IsLeaving = true;
            LeavePoint = exitPoint;
            if (Workplace != null)
            {
                Workplace.NotifyWorkerLost(this);
            }

            ClearJob();
        }

        public void SetSelected(bool selected)
        {
            if (selected && _selectionRing == null)
            {
                _selectionRing = PlaceholderFactory.CreateSelectionRing();
                _selectionRing.transform.SetParent(transform, false);
            }

            if (_selectionRing != null)
            {
                _selectionRing.SetActive(selected);
            }
        }

        // ---------- Ajudas usadas pelos comportamentos ----------

        /// <summary>Velocidade de trabalho de 0 a 1 a partir de fome, saúde, moral, energia, frio e doença.</summary>
        public float WorkEfficiency()
        {
            float efficiency = 1f;
            efficiency -= AI.HungerPenalty * Family.Hunger / 100f;
            efficiency -= AI.HealthPenalty * (1f - Family.Health / 100f);
            efficiency -= AI.MoralePenalty * (1f - Family.Morale / 100f);
            efficiency -= AI.EnergyPenalty * (1f - Energy / 100f);
            efficiency -= AI.ColdPenalty * (1f - Warmth / 100f);
            if (Family.IsSick)
            {
                efficiency *= AI.SickEfficiency;
            }

            // Painéis solares (luz e ferramentas elétricas) somam por cima do teto normal.
            return Mathf.Clamp(efficiency, AI.MinEfficiency, 1f) * (1f + Context.WorkEfficiencyBonus);
        }

        public void SetInside(bool inside)
        {
            if (IsInside == inside)
            {
                return;
            }

            IsInside = inside;
            if (_renderers == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].enabled = !inside;
                }
            }
        }

        public void JoinGathering(GatheringPoint point)
        {
            if (Gathering == point)
            {
                return;
            }

            LeaveGathering();
            Gathering = point;
            point?.Join(this);
        }

        public void LeaveGathering()
        {
            if (Gathering == null)
            {
                return;
            }

            Gathering.Leave(this);
            Gathering = null;
        }

        public void FaceTowards(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        /// <summary>Soma conhecimento. Devolve verdadeiro no momento em que o morador se forma.</summary>
        public bool AddKnowledge(float amount)
        {
            if (IsEducated || amount <= 0f)
            {
                return false;
            }

            Knowledge = Mathf.Min(100f, Knowledge + amount);
            if (Knowledge < 100f)
            {
                return false;
            }

            IsEducated = true;
            return true;
        }

        public void PlayAction(string trigger)
        {
            _animator.Trigger(trigger);
        }

        /// <summary>Entrega a carga no estoque (madeira passa pela floresta para mostrar o "+N").</summary>
        public void DepositCarried(Vector3 at)
        {
            if (CarriedWood > 0)
            {
                Context.Work.DepositWood(CarriedWood, at);
                CarriedWood = 0;
            }

            if (CarriedScrap > 0)
            {
                Context.Work.DepositScrap(CarriedScrap);
                CarriedScrap = 0;
            }
        }

        public void ReleaseReservations()
        {
            if (ReservedTree != null)
            {
                ReservedTree.Release(this);
                ReservedTree = null;
            }

            if (ReservedPile != null)
            {
                ReservedPile.Release(this);
                ReservedPile = null;
            }

            if (ReservedSite != null)
            {
                if (PendingMaterialLoad > 0)
                {
                    ReservedSite.CancelLoad(PendingMaterialLoad);
                }

                ReservedSite.Release(this);
                ReservedSite = null;
            }

            PendingMaterialLoad = 0;
            if (_carriedMaterial > 0)
            {
                CarriedMaterial = 0;
            }
        }

        /// <summary>Anda até o ponto pelo caminho do grid, desviando de construções. Desiste se ficar preso.</summary>
        public IEnumerator MoveTo(Vector3 target, float stopDistance)
        {
            SetInside(false);
            RequestPath(target);

            float startedAt = UnityEngine.Time.time;
            float timeout = Mathf.Max(15f, FlatDistance(transform.position, target) / Mathf.Max(0.1f, _baseSpeed) * 4f);
            float bestDistance = float.MaxValue;
            float lastProgressAt = startedAt;
            int repaths = 0;
            int waypoint = 0;

            try
            {
                while (true)
                {
                    float remaining = FlatDistance(transform.position, target);
                    if (remaining <= stopDistance || UnityEngine.Time.time - startedAt > timeout)
                    {
                        yield break;
                    }

                    if (remaining < bestDistance - 0.2f)
                    {
                        bestDistance = remaining;
                        lastProgressAt = UnityEngine.Time.time;
                    }
                    else if (UnityEngine.Time.time - lastProgressAt > AI.RepathIfStuckSeconds)
                    {
                        if (++repaths > MaxRepaths)
                        {
                            yield break;
                        }

                        RequestPath(target);
                        waypoint = 0;
                        lastProgressAt = UnityEngine.Time.time;
                    }

                    Vector3 next = _path[Mathf.Min(waypoint, _path.Count - 1)];
                    if (waypoint < _path.Count - 1 && FlatDistance(transform.position, next) < WaypointReachDistance)
                    {
                        waypoint++;
                        continue;
                    }

                    Step(next);
                    yield return null;
                }
            }
            finally
            {
                _currentSpeed = 0f;
            }
        }

        // ---------- Interno ----------

        private void RequestPath(Vector3 target)
        {
            if (Context.Pathfinder == null || !Context.Pathfinder.TryFindPath(transform.position, target, _path))
            {
                _path.Clear();
                _path.Add(target);
            }
        }

        private void Step(Vector3 waypoint)
        {
            Vector3 toWaypoint = waypoint - transform.position;
            toWaypoint.y = 0f;
            float distance = toWaypoint.magnitude;
            float deltaTime = UnityEngine.Time.deltaTime;
            if (distance < 0.0001f || deltaTime <= 0f)
            {
                _currentSpeed = 0f;
                return;
            }

            Vector3 direction = Steer(toWaypoint / distance);
            float speed = ResolveSpeed();
            float step = Mathf.Min(distance, speed * deltaTime);
            Vector3 position = transform.position + direction * step;
            position.y = WorldGround.HeightAt(position.x, position.z, position.y);
            transform.position = position;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), TurnSpeed * deltaTime);
            _currentSpeed = step / deltaTime;
        }

        private float ResolveSpeed()
        {
            float speed = _baseSpeed;
            if (Family.IsSick)
            {
                speed *= AI.SickSpeedMultiplier;
            }

            if (IsExhausted)
            {
                speed *= AI.ExhaustedSpeedMultiplier;
            }

            if (Activity == CitizenActivity.WarmingUp || Activity == CitizenActivity.Sheltering)
            {
                speed *= AI.ColdHurrySpeedMultiplier;
            }

            if (Context.IsRoad(transform.position))
            {
                speed *= AI.RoadSpeedMultiplier * (Road.RoadResearch.IsPaved ? Road.RoadResearch.PavedSpeedBonus : 1f);
            }

            return speed;
        }

        private Vector3 Steer(Vector3 desired)
        {
            for (int i = 0; i < SteerAngles.Length; i++)
            {
                Vector3 candidate = Quaternion.Euler(0f, SteerAngles[i], 0f) * desired;
                if (!Context.IsBlocked(transform.position + candidate * SteerLookAhead))
                {
                    return candidate;
                }
            }

            return desired;
        }

        /// <summary>
        /// Calor muda por minuto de jogo (depende de quanto tempo o morador passa no frio, inclusive
        /// andando). Energia muda por hora do relógio (acompanha o expediente e a noite de sono).
        /// </summary>
        private void UpdateVitals(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
            {
                return;
            }

            float minutes = deltaSeconds / 60f;
            float gameHours = deltaSeconds / Mathf.Max(0.01f, Context.SecondsPerGameHour);
            Warmth = Mathf.Clamp(Warmth + WarmthRate() * minutes, 0f, 100f);
            Energy = Mathf.Clamp(Energy + EnergyRate() * gameHours, 0f, 100f);
        }

        private float WarmthRate()
        {
            float coldGap = Family.TemperatureTolerance - Context.TemperatureCelsius;
            float coldLoss = coldGap > 0f ? coldGap * AI.WarmthLossPerDegree : 0f;

            if (IsInside)
            {
                if (Home != null && Home.IsHouse)
                {
                    return AI.WarmthGainInHouse;
                }

                return AI.WarmthGainInTent - coldLoss * (1f - AI.TentColdProtection);
            }

            if (Context.Places != null && Context.Places.IsNearHeat(transform.position, AI.HeatRadius))
            {
                return AI.WarmthGainNearFire;
            }

            if (coldGap <= 0f)
            {
                return AI.WarmthRecoveryOutdoors;
            }

            // Esforço físico aquece: na obra ou carregando material o frio pesa pela metade.
            return IsDoingPhysicalWork() ? -coldLoss * 0.5f : -coldLoss;
        }

        private bool IsDoingPhysicalWork()
        {
            switch (Activity)
            {
                case CitizenActivity.Chopping:
                case CitizenActivity.Collecting:
                case CitizenActivity.Planting:
                case CitizenActivity.Building:
                case CitizenActivity.FetchingMaterial:
                case CitizenActivity.Hauling:
                    return true;
                default:
                    return false;
            }
        }

        private float EnergyRate()
        {
            switch (Activity)
            {
                case CitizenActivity.Sleeping:
                    return AI.EnergyGainSleeping;
                case CitizenActivity.Resting:
                case CitizenActivity.Sheltering:
                    return AI.EnergyGainResting;
                case CitizenActivity.Chopping:
                case CitizenActivity.Collecting:
                case CitizenActivity.Planting:
                case CitizenActivity.Building:
                case CitizenActivity.FetchingMaterial:
                case CitizenActivity.Hauling:
                    return -AI.EnergyLossWorking;
                default:
                    return -AI.EnergyLossAwake;
            }
        }

        /// <summary>Quando a família adoece, cada membro tem uma chance de ficar de cama; ao curar, todos levantam.</summary>
        private void UpdateSickness()
        {
            bool sick = Family.IsSick;
            if (sick == _wasFamilySick)
            {
                return;
            }

            _wasFamilySick = sick;
            IsBedridden = sick && Random.value < AI.BedriddenChance;
            Rethink();
        }

        private bool IsGatheredActivity()
        {
            return Activity == CitizenActivity.WarmingUp || Activity == CitizenActivity.Eating
                   || Activity == CitizenActivity.Socializing || Activity == CitizenActivity.Mourning
                   || Activity == CitizenActivity.Protesting;
        }

        private void RefreshCarryVisual()
        {
            bool carrying = _carriedWood > 0 || _carriedScrap > 0 || _carriedMaterial > 0;
            if (!carrying)
            {
                if (_carryVisual != null)
                {
                    Destroy(_carryVisual);
                    _carryVisual = null;
                }

                return;
            }

            if (_carryVisual != null)
            {
                return;
            }

            bool wood = _carriedWood > 0 || _carriedMaterial > 0;
            GameObject prefab = wood ? Context.Settings.WoodBundlePrefab : Context.Settings.ScrapBundlePrefab;
            _carryVisual = prefab != null ? Instantiate(prefab) : PlaceholderFactory.CreateCarryBundle(wood);
            _carryVisual.transform.SetParent(transform, false);
            _carryVisual.transform.localPosition = new Vector3(0f, Kind == CitizenKind.Child ? 0.8f : 1.25f, -0.35f);
            _carryVisual.transform.localRotation = Quaternion.identity;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
