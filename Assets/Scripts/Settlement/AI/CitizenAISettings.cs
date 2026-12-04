using UnityEngine;
using UnityEngine.InputSystem;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Como os moradores decidem e se comportam: prioridades de cada comportamento, rotina, calor
    /// corporal, cansaço, luto, greve, eficiência no trabalho, movimento, obras, animação e nomes.
    /// Fica em Assets/Resources/CitizenAISettings. Sem o asset, valem os padrões abaixo.
    /// O que existe no mundo (prefabs, horários de trabalho e sono) continua no SettlementSettings.
    /// </summary>
    [CreateAssetMenu(fileName = "CitizenAISettings", menuName = "Reclaim/Assentamento/IA dos moradores")]
    public class CitizenAISettings : ScriptableObject
    {
        public const string ResourcePath = "CitizenAISettings";

        [Header("Decisão")]
        [Tooltip("De quanto em quanto tempo (segundos de jogo) cada morador reavalia o que fazer.")]
        [SerializeField, Min(0.1f)] private float decisionIntervalSeconds = 0.75f;
        [Tooltip("Quanto um comportamento precisa superar o atual para interromper.")]
        [SerializeField, Range(0f, 0.5f)] private float switchMargin = 0.05f;
        [Tooltip("A partir desta prioridade, interrompe até tarefa protegida (entrega de madeira, por exemplo).")]
        [SerializeField, Range(0f, 1f)] private float urgentPriority = 0.95f;

        [Header("Prioridades (0 a 1, a maior vence)")]
        [SerializeField, Range(0f, 1f)] private float arrivePriority = 1f;
        [SerializeField, Range(0f, 1f)] private float shelterPriority = 0.97f;
        [Tooltip("Prioridade de se aquecer quando o calor corporal chega a zero. Cresce conforme esfria.")]
        [SerializeField, Range(0f, 1f)] private float warmUpMaxPriority = 0.96f;
        [SerializeField, Range(0f, 1f)] private float sleepPriority = 0.9f;
        [SerializeField, Range(0f, 1f)] private float restPriority = 0.8f;
        [SerializeField, Range(0f, 1f)] private float exhaustedPriority = 0.72f;
        [SerializeField, Range(0f, 1f)] private float mournPriority = 0.7f;
        [SerializeField, Range(0f, 1f)] private float eatPriority = 0.65f;
        [SerializeField, Range(0f, 1f)] private float workPriority = 0.6f;
        [SerializeField, Range(0f, 1f)] private float protestPriority = 0.55f;
        [SerializeField, Range(0f, 1f)] private float volunteerBuildPriority = 0.62f;
        [SerializeField, Range(0f, 1f)] private float socializePriority = 0.4f;
        [SerializeField, Range(0f, 1f)] private float playPriority = 0.4f;
        [SerializeField, Range(0f, 1f)] private float wanderPriority = 0.15f;

        [Header("Rotina")]
        [Tooltip("Horas das refeições. Moradores comem em casa ou na fogueira.")]
        [SerializeField] private float[] mealHours = { 12f, 19f };
        [Tooltip("Janela, em horas de jogo, depois da hora da refeição em que ainda vão comer.")]
        [SerializeField, Min(0.1f)] private float mealWindowHours = 2f;
        [Tooltip("Quanto tempo a refeição dura, em segundos de jogo (um dia inteiro dura 48 s na velocidade 1x).")]
        [SerializeField, Min(0.5f)] private float mealDurationSeconds = 6f;
        [Tooltip("Mais longe que isto da fogueira ou de casa, o morador come onde está (marmita).")]
        [SerializeField, Min(1f)] private float mealTravelMaxDistance = 30f;
        [Tooltip("Crianças vão dormir mais cedo.")]
        [SerializeField, Range(0f, 24f)] private float childSleepHour = 20f;

        [Header("Calor corporal (0 a 100, taxas por minuto de jogo, não por hora do relógio)")]
        [Tooltip("Perda por minuto para cada grau abaixo da tolerância da família, ao ar livre.")]
        [SerializeField, Min(0f)] private float warmthLossPerDegree = 4f;
        [SerializeField, Min(0f)] private float warmthRecoveryOutdoors = 10f;
        [SerializeField, Min(0f)] private float warmthGainNearFire = 90f;
        [SerializeField, Min(0f)] private float warmthGainInHouse = 60f;
        [Tooltip("Barraca protege pouco. No inverno forte, quem dorme em barraca acorda e vai para a fogueira.")]
        [SerializeField, Min(0f)] private float warmthGainInTent = 10f;
        [Tooltip("Quanto do frio a barraca barra (0 = nada, 1 = todo).")]
        [SerializeField, Range(0f, 1f)] private float tentColdProtection = 0.25f;
        [SerializeField, Range(0f, 100f)] private float seekWarmthBelow = 35f;
        [SerializeField, Range(0f, 100f)] private float warmEnoughAbove = 85f;
        [Tooltip("Distância da fogueira em que o morador sente o calor.")]
        [SerializeField, Min(1f)] private float heatRadius = 5f;
        [Tooltip("Abaixo desta temperatura todos se abrigam em casa ou na barraca.")]
        [SerializeField] private float shelterBelowCelsius = -24f;

        [Header("Energia (0 a 100, taxas por hora de jogo)")]
        [SerializeField, Min(0f)] private float energyLossWorking = 6f;
        [SerializeField, Min(0f)] private float energyLossAwake = 2f;
        [SerializeField, Min(0f)] private float energyGainSleeping = 12f;
        [SerializeField, Min(0f)] private float energyGainResting = 6f;
        [SerializeField, Range(0f, 100f)] private float exhaustedBelow = 12f;
        [SerializeField, Range(0f, 100f)] private float restedAbove = 45f;

        [Header("Doença, luto e greve")]
        [Tooltip("Chance de cada membro de família doente ficar de cama.")]
        [SerializeField, Range(0f, 1f)] private float bedriddenChance = 0.6f;
        [Tooltip("Por quantas horas de jogo a família fica de luto depois de uma morte.")]
        [SerializeField, Min(0f)] private float mournHours = 24f;
        [Tooltip("Quanto tempo cada visita ao túmulo dura, em segundos de jogo.")]
        [SerializeField, Min(0.5f)] private float graveVisitSeconds = 8f;
        [Tooltip("Intervalo entre visitas ao túmulo, em segundos de jogo.")]
        [SerializeField, Min(0f)] private float graveVisitCooldownSeconds = 20f;
        [Tooltip("Quando uma família inteira morre, quantos vizinhos vão ao enterro.")]
        [SerializeField, Min(0)] private int funeralMourners = 3;
        [Tooltip("Moral da família abaixo da qual um trabalhador pode se recusar a trabalhar no dia.")]
        [SerializeField, Range(0f, 100f)] private float strikeMoraleThreshold = 20f;
        [SerializeField, Range(0f, 1f)] private float strikeChancePerDay = 0.35f;

        [Header("Eficiência no trabalho (multiplica a velocidade de corte, coleta, plantio e obra)")]
        [SerializeField, Range(0.05f, 1f)] private float minEfficiency = 0.35f;
        [SerializeField, Range(0f, 1f)] private float hungerPenalty = 0.4f;
        [SerializeField, Range(0f, 1f)] private float healthPenalty = 0.35f;
        [SerializeField, Range(0f, 1f)] private float moralePenalty = 0.3f;
        [SerializeField, Range(0f, 1f)] private float energyPenalty = 0.35f;
        [SerializeField, Range(0f, 1f)] private float coldPenalty = 0.25f;
        [SerializeField, Range(0.05f, 1f)] private float sickEfficiency = 0.6f;

        [Header("Movimento e caminho")]
        [SerializeField, Min(0.1f)] private float sickSpeedMultiplier = 0.7f;
        [SerializeField, Min(0.1f)] private float exhaustedSpeedMultiplier = 0.8f;
        [SerializeField, Min(0.1f)] private float coldHurrySpeedMultiplier = 1.15f;
        [SerializeField, Min(0.1f)] private float roadSpeedMultiplier = 1.25f;
        [Tooltip("Custo de andar numa célula de estrada no cálculo de caminho. Menor = preferem mais a estrada.")]
        [SerializeField, Range(0.1f, 1f)] private float roadPathCostMultiplier = 0.6f;
        [SerializeField, Min(200)] private int maxPathSearchNodes = 6000;
        [Tooltip("Sem avançar por este tempo, recalcula o caminho.")]
        [SerializeField, Min(0.5f)] private float repathIfStuckSeconds = 2.5f;
        [Tooltip("De que distância do acampamento chegam as famílias novas (migrantes).")]
        [SerializeField, Min(20f)] private float arrivalDistance = 140f;

        [Header("Construção")]
        [Tooltip("Segundos de obra que um construtor com eficiência total faz por segundo.")]
        [SerializeField, Min(0.05f)] private float builderWorkRate = 1f;
        [Tooltip("Construtores por célula da pegada. Casa 2x2 com 0,75 aceita 3.")]
        [SerializeField, Min(0.1f)] private float buildersPerCell = 0.75f;
        [SerializeField, Min(1)] private int minBuildersPerSite = 2;
        [SerializeField, Min(0.2f)] private float buildActionInterval = 1.2f;
        [Tooltip("Unidades de material (madeira + sucata) que um construtor leva por viagem do armazém até a obra.")]
        [SerializeField, Min(1)] private int carryCapacity = 10;
        [Tooltip("Tempo para pegar ou largar a carga, em segundos de jogo.")]
        [SerializeField, Min(0f)] private float loadHandlingSeconds = 1f;

        [Header("Estudo e pesquisa")]
        [Tooltip("Conhecimento (0 a 100) que um estudante adulto ganha por hora de aula. Em 100 ele se forma.")]
        [SerializeField, Min(0.1f)] private float adultKnowledgePerHour = 8f;
        [Tooltip("Conhecimento que uma criança ganha por hora na escola.")]
        [SerializeField, Min(0f)] private float childKnowledgePerHour = 4f;
        [Tooltip("Prioridade de uma criança ir à escola (quando existe escola pronta).")]
        [SerializeField, Range(0f, 1f)] private float childSchoolPriority = 0.45f;

        [Header("Crianças")]
        [SerializeField, Min(1f)] private float playRadius = 9f;
        [SerializeField, Range(0f, 1f)] private float followBuddyChance = 0.5f;

        [Header("Animação (nomes dos parâmetros do Animator; vazio = não usa)")]
        [Tooltip("Float com a velocidade atual em m/s.")]
        [SerializeField] private string speedParameter = "Velocity";
        [Tooltip("Bool ligado enquanto anda.")]
        [SerializeField] private string movingParameter = "Moving";
        [Tooltip("Bool ligado enquanto carrega madeira ou sucata.")]
        [SerializeField] private string carryingParameter = "";
        [Tooltip("Bool ligado enquanto está sentado ou parado em roda (fogueira, refeição, luto).")]
        [SerializeField] private string idleGatherParameter = "";
        [SerializeField] private string chopTrigger = "ChopHorizontalTrigger";
        [SerializeField] private string buildTrigger = "ChopVerticalTrigger";
        [SerializeField] private string collectTrigger = "ItemPickupTrigger";
        [SerializeField] private string plantTrigger = "ItemPlantTrigger";

        [Header("Nomes (vazio = lista padrão do jogo)")]
        [SerializeField] private string[] maleNames = new string[0];
        [SerializeField] private string[] femaleNames = new string[0];
        [SerializeField] private string[] surnames = new string[0];

        [Header("Depuração")]
        [Tooltip("Mostra o que cada morador está fazendo acima da cabeça.")]
        [SerializeField] private Key debugToggleKey = Key.F3;
        [SerializeField] private bool showDebugOnStart;

        public float DecisionIntervalSeconds => decisionIntervalSeconds;
        public float SwitchMargin => switchMargin;
        public float UrgentPriority => urgentPriority;

        public float ArrivePriority => arrivePriority;
        public float ShelterPriority => shelterPriority;
        public float WarmUpMaxPriority => warmUpMaxPriority;
        public float SleepPriority => sleepPriority;
        public float RestPriority => restPriority;
        public float ExhaustedPriority => exhaustedPriority;
        public float MournPriority => mournPriority;
        public float EatPriority => eatPriority;
        public float WorkPriority => workPriority;
        public float ProtestPriority => protestPriority;
        public float VolunteerBuildPriority => volunteerBuildPriority;
        public float SocializePriority => socializePriority;
        public float PlayPriority => playPriority;
        public float WanderPriority => wanderPriority;

        public float[] MealHours => mealHours;
        public float MealWindowHours => mealWindowHours;
        public float MealDurationSeconds => mealDurationSeconds;
        public float MealTravelMaxDistance => mealTravelMaxDistance;
        public float ChildSleepHour => childSleepHour;

        public float WarmthLossPerDegree => warmthLossPerDegree;
        public float WarmthRecoveryOutdoors => warmthRecoveryOutdoors;
        public float WarmthGainNearFire => warmthGainNearFire;
        public float WarmthGainInHouse => warmthGainInHouse;
        public float WarmthGainInTent => warmthGainInTent;
        public float TentColdProtection => tentColdProtection;
        public float SeekWarmthBelow => seekWarmthBelow;
        public float WarmEnoughAbove => warmEnoughAbove;
        public float HeatRadius => heatRadius;
        public float ShelterBelowCelsius => shelterBelowCelsius;

        public float EnergyLossWorking => energyLossWorking;
        public float EnergyLossAwake => energyLossAwake;
        public float EnergyGainSleeping => energyGainSleeping;
        public float EnergyGainResting => energyGainResting;
        public float ExhaustedBelow => exhaustedBelow;
        public float RestedAbove => restedAbove;

        public float BedriddenChance => bedriddenChance;
        public float MournHours => mournHours;
        public float GraveVisitSeconds => graveVisitSeconds;
        public float GraveVisitCooldownSeconds => graveVisitCooldownSeconds;
        public int FuneralMourners => funeralMourners;
        public float StrikeMoraleThreshold => strikeMoraleThreshold;
        public float StrikeChancePerDay => strikeChancePerDay;

        public float MinEfficiency => minEfficiency;
        public float HungerPenalty => hungerPenalty;
        public float HealthPenalty => healthPenalty;
        public float MoralePenalty => moralePenalty;
        public float EnergyPenalty => energyPenalty;
        public float ColdPenalty => coldPenalty;
        public float SickEfficiency => sickEfficiency;

        public float SickSpeedMultiplier => sickSpeedMultiplier;
        public float ExhaustedSpeedMultiplier => exhaustedSpeedMultiplier;
        public float ColdHurrySpeedMultiplier => coldHurrySpeedMultiplier;
        public float RoadSpeedMultiplier => roadSpeedMultiplier;
        public float RoadPathCostMultiplier => roadPathCostMultiplier;
        public int MaxPathSearchNodes => maxPathSearchNodes;
        public float RepathIfStuckSeconds => repathIfStuckSeconds;
        public float ArrivalDistance => arrivalDistance;

        public float BuilderWorkRate => builderWorkRate;
        public float BuildersPerCell => buildersPerCell;
        public int MinBuildersPerSite => minBuildersPerSite;
        public float BuildActionInterval => buildActionInterval;
        public int CarryCapacity => carryCapacity;
        public float LoadHandlingSeconds => loadHandlingSeconds;
        public float AdultKnowledgePerHour => adultKnowledgePerHour;
        public float ChildKnowledgePerHour => childKnowledgePerHour;
        public float ChildSchoolPriority => childSchoolPriority;

        public float PlayRadius => playRadius;
        public float FollowBuddyChance => followBuddyChance;

        public string SpeedParameter => speedParameter;
        public string MovingParameter => movingParameter;
        public string CarryingParameter => carryingParameter;
        public string IdleGatherParameter => idleGatherParameter;
        public string ChopTrigger => chopTrigger;
        public string BuildTrigger => buildTrigger;
        public string CollectTrigger => collectTrigger;
        public string PlantTrigger => plantTrigger;

        public string[] MaleNames => maleNames;
        public string[] FemaleNames => femaleNames;
        public string[] Surnames => surnames;

        public Key DebugToggleKey => debugToggleKey;
        public bool ShowDebugOnStart => showDebugOnStart;

        /// <summary>Carrega o asset de Resources; sem ele, usa os valores padrão.</summary>
        public static CitizenAISettings LoadOrDefault()
        {
            CitizenAISettings loaded = Resources.Load<CitizenAISettings>(ResourcePath);
            if (loaded != null)
            {
                return loaded;
            }

            Debug.LogWarning("[CitizenAISettings] Asset não encontrado em Resources; usando padrões. Use o menu Reclaim > Criar configuração da IA dos moradores.");
            return CreateInstance<CitizenAISettings>();
        }
    }
}
