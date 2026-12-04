using System.Collections.Generic;
using Reclaim.Economy;
using Reclaim.Research;
using Reclaim.Work;
using UnityEngine;
using UnityEngine.Serialization;

namespace Reclaim.Construction
{
    /// <summary>Definição de uma construção: visual, tamanho no grid, custo e tempo de obra.</summary>
    [CreateAssetMenu(fileName = "BuildingData", menuName = "Reclaim/Construção/Definição de Construção")]
    public class BuildingData : ScriptableObject
    {
        [Header("Identidade")]
        [SerializeField] private string id = "building";
        [SerializeField] private string displayName = "Nova construção";
        [SerializeField, TextArea(2, 5)] private string description = "";
        [SerializeField] private Sprite icon;
        [Tooltip("Aba da doca de construção.")]
        [SerializeField] private BuildingCategory category = BuildingCategory.Production;

        [Header("Posicionamento")]
        [SerializeField] private GameObject prefab;
        [SerializeField] private Vector2Int size = Vector2Int.one;
        [SerializeField] private bool canRotate = true;
        [Tooltip("Multiplica a escala original do modelo. 1 = como foi modelado.")]
        [SerializeField, Min(0.1f)] private float visualScale = 1f;
        [Tooltip("Ignora a escala do modelo e o ajusta para caber na pegada definida em Size.")]
        [SerializeField] private bool fitToFootprint;
        [Tooltip("Quanto da pegada o modelo ocupa. 1 = encosta nas bordas das células.")]
        [SerializeField, Range(0.5f, 1f)] private float footprintFill = 0.9f;
        [Tooltip("Conta no total de casas exibido na HUD quando a obra termina.")]
        [SerializeField] private bool countsAsHouse;
        [Tooltip("Quantas famílias moram nesta casa. Só vale com Counts As House ligado.")]
        [SerializeField, Min(1)] private int familyCapacity = 1;

        [Header("Custo")]
        [FormerlySerializedAs("cost")]
        [SerializeField, Min(0)] private int woodCost = 10;
        [SerializeField, Min(0)] private int scrapCost;
        [SerializeField, Min(0f)] private float constructionDurationSeconds = 10f;

        [Header("Trabalho")]
        [Tooltip("Ofícios que o jogador pode designar quando a obra termina. Vazio = não é local de trabalho.")]
        [SerializeField] private List<JobSlot> jobSlots = new List<JobSlot>();
        [Tooltip("Agricultor e coletor de água: unidades (comida ou água) por trabalhador a cada hora de expediente, com eficiência total.")]
        [SerializeField, Min(0f)] private float outputPerWorkerHour = 1f;
        [Tooltip("Sucata gasta por unidade produzida (comerciante, frentista). 0 = não gasta nada. Sem sucata no estoque, a produção para.")]
        [SerializeField, Min(0f)] private float scrapPerOutput;
        [Tooltip("Comerciante: remédios ganhos a cada unidade de comida trocada.")]
        [SerializeField, Min(0f)] private float medicinePerOutput;
        [Tooltip("Médico: famílias que cada médico atende por hora de expediente.")]
        [SerializeField, Min(0f)] private float patientsPerWorkerHour = 0.5f;

        [Header("Bônus da colônia")]
        [Tooltip("Pronta, soma esta fração à eficiência de trabalho de todos (painel solar: luz e ferramentas elétricas). O total é limitado.")]
        [SerializeField, Range(0f, 0.5f)] private float workEfficiencyBonus;

        [Header("Requisitos (o cartão fica bloqueado até cumprir)")]
        [Tooltip("Construções que precisam ter pelo menos uma pronta.")]
        [SerializeField] private List<BuildingData> requiredBuildings = new List<BuildingData>();
        [SerializeField, Min(0)] private int minCompletedHouses;
        [SerializeField] private List<ResearchData> requiredResearch = new List<ResearchData>();

        [Header("Moradores")]
        [Tooltip("Aquece quem fica perto (fogueira, braseiro). Moradores com frio vêm até aqui.")]
        [SerializeField] private bool providesWarmth;
        [Tooltip("Ponto de encontro: moradores conversam, comem e protestam aqui.")]
        [SerializeField] private bool isGatheringPlace;
        [Tooltip("Armazém: guarda o estoque e é de onde os construtores retiram material para as obras.")]
        [SerializeField] private bool isStorage;

        [Header("Estágios visuais da obra (opcionais)")]
        [Tooltip("Lote demarcado, mostrado no começo da obra, antes da fundação.")]
        [SerializeField] private GameObject lotStagePrefab;
        [SerializeField] private GameObject foundationStagePrefab;
        [SerializeField] private GameObject midStagePrefab;
        [SerializeField] private GameObject completedStagePrefab;

        private readonly List<ResourceAmount> _costs = new List<ResourceAmount>(2);

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public BuildingCategory Category => category;
        public IReadOnlyList<BuildingData> RequiredBuildings => requiredBuildings;
        public int MinCompletedHouses => minCompletedHouses;
        public IReadOnlyList<ResearchData> RequiredResearch => requiredResearch;
        public bool IsStorage => isStorage;
        public GameObject Prefab => prefab;
        public Vector2Int Size => size;
        public bool CanRotate => canRotate;
        public float VisualScale => visualScale;
        public bool FitToFootprint => fitToFootprint;
        public float FootprintFill => footprintFill;
        public bool CountsAsHouse => countsAsHouse;
        public int FamilyCapacity => familyCapacity;
        public int WoodCost => woodCost;
        public int ScrapCost => scrapCost;
        public float ConstructionDurationSeconds => constructionDurationSeconds;
        public IReadOnlyList<JobSlot> JobSlots => jobSlots;
        public float OutputPerWorkerHour => outputPerWorkerHour;
        public float ScrapPerOutput => scrapPerOutput;
        public float MedicinePerOutput => medicinePerOutput;
        public float PatientsPerWorkerHour => patientsPerWorkerHour;
        public float WorkEfficiencyBonus => workEfficiencyBonus;
        public bool ProvidesWarmth => providesWarmth;
        public bool IsGatheringPlace => isGatheringPlace;
        public GameObject LotStagePrefab => lotStagePrefab;
        public GameObject FoundationStagePrefab => foundationStagePrefab;
        public GameObject MidStagePrefab => midStagePrefab;
        public GameObject CompletedStagePrefab => completedStagePrefab;

        public IReadOnlyList<ResourceAmount> Costs
        {
            get
            {
                _costs.Clear();
                if (woodCost > 0)
                {
                    _costs.Add(new ResourceAmount(ResourceType.Wood, woodCost));
                }

                if (scrapCost > 0)
                {
                    _costs.Add(new ResourceAmount(ResourceType.Scrap, scrapCost));
                }

                return _costs;
            }
        }
    }
}
