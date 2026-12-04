using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Peças do cenário pós-apocalíptico feitas no Blender (Art/Blender/scripts/gerar_ambiente.py):
    /// variações de árvore, tocos, mudas, mato, sucata, entulho, carros, objetos soltos e ruínas.
    /// Preenchido por Reclaim > Cenário > Montar cenário do Blender. O SettlementBootstrap sorteia
    /// daqui o que espalha pelo mapa; listas vazias caem nos prefabs do SettlementSettings.
    /// </summary>
    [CreateAssetMenu(fileName = "EnvironmentCatalog", menuName = "Reclaim/Cenário/Catálogo do cenário")]
    public class EnvironmentCatalog : ScriptableObject
    {
        private const string ResourcePath = "EnvironmentCatalog";

        [Header("Árvores (todas dão madeira)")]
        [SerializeField] private GameObject[] broadleafTrees = new GameObject[0];
        [SerializeField] private GameObject[] pineTrees = new GameObject[0];
        [SerializeField] private GameObject[] deadTrees = new GameObject[0];
        [SerializeField] private GameObject[] stumps = new GameObject[0];
        [SerializeField] private GameObject[] saplings = new GameObject[0];
        [SerializeField, Range(0f, 1f)] private float pineChance = 0.3f;
        [Tooltip("Parte das árvores que morreu de pé. Dá menos madeira.")]
        [SerializeField, Range(0f, 1f)] private float deadTreeChance = 0.18f;

        [Header("Vegetação rasteira (só visual, some quando se constrói em cima)")]
        [SerializeField] private GameObject[] bushes = new GameObject[0];
        [SerializeField] private GameObject[] grassClumps = new GameObject[0];
        [SerializeField, Min(0)] private int bushCount = 260;
        [SerializeField, Min(0)] private int grassCount = 520;

        [Header("Sucata recolhível")]
        [SerializeField] private GameObject[] scrapPiles = new GameObject[0];
        [SerializeField] private GameObject[] rubblePiles = new GameObject[0];

        [Header("Restos da cidade (bloqueiam a construção)")]
        [SerializeField] private GameObject[] vehicles = new GameObject[0];
        [SerializeField] private GameObject[] props = new GameObject[0];
        [SerializeField] private GameObject[] ruins = new GameObject[0];
        [SerializeField, Min(0)] private int vehicleGroups = 9;
        [SerializeField, Min(0)] private int propCount = 45;
        [SerializeField, Min(0)] private int ruinCount = 12;
        [Tooltip("Ruínas ficam a pelo menos esta distância do acampamento.")]
        [SerializeField, Min(0f)] private float ruinCampClearance = 70f;

        public float PineChance => pineChance;
        public float DeadTreeChance => deadTreeChance;
        public int BushCount => bushCount;
        public int GrassCount => grassCount;
        public int VehicleGroups => vehicleGroups;
        public int PropCount => propCount;
        public int RuinCount => ruinCount;
        public float RuinCampClearance => ruinCampClearance;

        public GameObject[] BroadleafTrees => broadleafTrees;
        public GameObject[] PineTrees => pineTrees;
        public GameObject[] DeadTrees => deadTrees;
        public GameObject[] Stumps => stumps;
        public GameObject[] Saplings => saplings;
        public GameObject[] Bushes => bushes;
        public GameObject[] GrassClumps => grassClumps;
        public GameObject[] ScrapPiles => scrapPiles;
        public GameObject[] RubblePiles => rubblePiles;
        public GameObject[] Vehicles => vehicles;
        public GameObject[] Props => props;
        public GameObject[] Ruins => ruins;

        public static EnvironmentCatalog Load() => Resources.Load<EnvironmentCatalog>(ResourcePath);

        /// <summary>Um item ao acaso; nulo se a lista está vazia.</summary>
        public static GameObject Pick(GameObject[] list)
        {
            if (list == null || list.Length == 0)
            {
                return null;
            }

            GameObject item = list[Random.Range(0, list.Length)];
            return item != null ? item : null; // referência perdida vira null de verdade (para o operador ??)
        }

        public void Configure(GameObject[] broadleaf, GameObject[] pines, GameObject[] dead, GameObject[] stumpList,
            GameObject[] saplingList, GameObject[] bushList, GameObject[] grassList, GameObject[] scrap, GameObject[] rubble,
            GameObject[] vehicleList, GameObject[] propList, GameObject[] ruinList)
        {
            broadleafTrees = broadleaf;
            pineTrees = pines;
            deadTrees = dead;
            stumps = stumpList;
            saplings = saplingList;
            bushes = bushList;
            grassClumps = grassList;
            scrapPiles = scrap;
            rubblePiles = rubble;
            vehicles = vehicleList;
            props = propList;
            ruins = ruinList;
        }
    }
}
