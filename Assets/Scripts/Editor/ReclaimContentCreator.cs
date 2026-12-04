using System.Collections.Generic;
using Reclaim.Construction;
using Reclaim.Research;
using Reclaim.Road;
using Reclaim.Work;
using UnityEditor;
using UnityEngine;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Cria o conteúdo da árvore de conhecimento e das construções novas, se ainda não existir:
    /// pesquisas em Assets/Data/Pesquisa, construções em Assets/Data/Construcoes, e os catálogos
    /// Assets/Resources/ResearchCatalog e Assets/Resources/BuildingCatalog.
    /// Roda sozinho ao abrir o projeto e pelo menu Reclaim > Criar conteúdo de pesquisa e construções.
    /// Nunca sobrescreve um asset que já existe: o que você ajustar no Inspector fica.
    /// Os modelos das construções novas são provisórios (prefabs que já estão no projeto).
    /// </summary>
    [InitializeOnLoad]
    public static class ReclaimContentCreator
    {
        private const string ResearchFolder = "Assets/Data/Pesquisa";
        private const string BuildingFolder = "Assets/Data/Construcoes";
        private const string ResearchCatalogPath = "Assets/Resources/ResearchCatalog.asset";
        private const string BuildingCatalogPath = "Assets/Resources/BuildingCatalog.asset";

        private const string WoodenPrefab = "Assets/Prefabs/Wooden Variant.prefab";
        private const string LabPrefab = "Assets/Prefabs/Laboratory Variant.prefab";
        private const string HousePrefab = "Assets/Prefabs/House1 Variant.prefab";
        private const string StoragePrefab = "Assets/Prefabs/Storage Variant.prefab";
        private const string ScrapPrefab = "Assets/Prefabs/Sucataria Variant.prefab";
        private const string CubePrefab = "Assets/Prefabs/Cube.001.prefab";

        static ReclaimContentCreator()
        {
            EditorApplication.delayCall += () => EnsureContent(false);
        }

        [MenuItem("Reclaim/Criar conteúdo de pesquisa e construções")]
        public static void CreateFromMenu()
        {
            EnsureContent(true);
        }

        private static void EnsureContent(bool select)
        {
            EnsureFolder("Assets/Data", "Pesquisa");
            EnsureFolder("Assets/Data", "Construcoes");
            EnsureFolder("Assets", "Resources");

            Dictionary<string, ResearchData> research = CreateResearch();
            List<BuildingData> buildings = CreateBuildings(research);

            ResearchCatalog researchCatalog = EnsureCatalog<ResearchCatalog>(ResearchCatalogPath, "research", new List<Object>(research.Values));
            EnsureCatalog<BuildingCatalog>(BuildingCatalogPath, "buildings", new List<Object>(buildings.ToArray()));
            AssetDatabase.SaveAssets();

            if (select)
            {
                Selection.activeObject = researchCatalog;
                EditorGUIUtility.PingObject(researchCatalog);
            }
        }

        // ---------- Pesquisas ----------

        private static Dictionary<string, ResearchData> CreateResearch()
        {
            Dictionary<string, ResearchData> all = new Dictionary<string, ResearchData>();
            Add(all, Research("madeira", "Madeira", ResearchCategory.RawMaterials, 1f, true,
                "Cortar, secar e serrar madeira. Os sobreviventes já sabem."));
            Add(all, Research("sucata", "Sucata", ResearchCategory.RawMaterials, 1f, true,
                "Desmontar o que sobrou do mundo antigo e reaproveitar. Os sobreviventes já sabem."));
            Add(all, Research("tijolo", "Tijolo", ResearchCategory.RawMaterials, 40f, false,
                "Fornos de barro e argamassa. Paredes que seguram o frio e duram gerações.", all["madeira"]));
            Add(all, Research("ferro", "Ferro", ResearchCategory.RawMaterials, 60f, false,
                "Fundir o metal da sucata de novo. Ferramentas, pregos e estruturas.", all["sucata"]));
            Add(all, Research("aco", "Aço", ResearchCategory.RawMaterials, 90f, false,
                "Ferro refinado. Base para tudo que precisa ser grande e resistente.", all["ferro"]));
            Add(all, Research("energia_renovavel", "Energia renovável", ResearchCategory.Energy, 120f, false,
                "Painéis e baterias montados com peças recuperadas. Luz sem queimar combustível.", all["ferro"]));
            Add(all, Research("medicina", "Medicina básica", ResearchCategory.Health, 70f, false,
                "Higiene, triagem e remédios simples. O primeiro passo para um hospital."));
            Add(all, Research("comercio", "Comércio", ResearchCategory.Commerce, 60f, false,
                "Medidas, registros e trocas justas. Abre caminho para mercados e para a moeda."));
            Add(all, Research("combustivel", "Combustível", ResearchCategory.Commerce, 80f, false,
                "Refinar e guardar combustível com segurança.", all["ferro"]));
            Add(all, Research("urbanismo", "Urbanismo", ResearchCategory.Urbanism, 50f, false,
                "Planejar ruas, praças e lugares de encontro. A colônia começa a parecer cidade.", all["tijolo"]));
            Add(all, Research("engenharia", "Engenharia civil", ResearchCategory.Construction, 140f, false,
                "Prédios altos e grandes vãos. Futuro: shopping, estádio e prédios públicos.", all["aco"], all["urbanismo"]));
            Add(all, Research(RoadResearch.AsphaltId, "Asfalto", ResearchCategory.Urbanism, 110f, false,
                "Betume tirado do combustível velho e brita do entulho. Os rastros de terra viram asfalto e " +
                "os moradores andam mais rápido por eles.", all["urbanismo"], all["combustivel"]));
            return all;
        }

        private static void Add(Dictionary<string, ResearchData> all, ResearchData data)
        {
            all[data.Id] = data;
        }

        private static ResearchData Research(string id, string name, ResearchCategory category, float points, bool known,
            string description, params ResearchData[] prerequisites)
        {
            string path = $"{ResearchFolder}/{id}.asset";
            ResearchData existing = AssetDatabase.LoadAssetAtPath<ResearchData>(path);
            if (existing != null)
            {
                return existing;
            }

            ResearchData data = ScriptableObject.CreateInstance<ResearchData>();
            AssetDatabase.CreateAsset(data, path);
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("id").stringValue = id;
            serialized.FindProperty("displayName").stringValue = name;
            serialized.FindProperty("description").stringValue = description;
            serialized.FindProperty("category").intValue = (int)category;
            serialized.FindProperty("researchPoints").floatValue = points;
            serialized.FindProperty("knownAtStart").boolValue = known;
            SetObjectList(serialized.FindProperty("prerequisites"), prerequisites);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        // ---------- Construções ----------

        private static List<BuildingData> CreateBuildings(Dictionary<string, ResearchData> research)
        {
            BuildingData industry = AssetDatabase.LoadAssetAtPath<BuildingData>("Assets/Data/Industry.asset");
            BuildingData storage = AssetDatabase.LoadAssetAtPath<BuildingData>("Assets/Data/Storage.asset");
            BuildingData basicHouse = AssetDatabase.LoadAssetAtPath<BuildingData>("Assets/Data/Casa_Basica.asset");
            BuildingData bigHouse = AssetDatabase.LoadAssetAtPath<BuildingData>("Assets/Data/Casa_Grande.asset");

            List<BuildingData> list = new List<BuildingData> { industry, storage, basicHouse, bigHouse };

            list.Add(Building(new BuildingSpec("casa_tijolo", "Casa de tijolo", BuildingCategory.Housing, HousePrefab, 2, 2, 10, 20)
            {
                Description = "Paredes de tijolo seguram o frio. Abriga 2 famílias.",
                IsHouse = true,
                FamilyCapacity = 2,
                RequiredBuildings = new[] { industry, storage },
                RequiredResearch = new[] { research["tijolo"] }
            }));
            list.Add(Building(new BuildingSpec("escola", "Escola", BuildingCategory.Education, WoodenPrefab, 2, 2, 30, 15)
            {
                Description = "Centro de educação. Adultos estudam aqui até se formar; as crianças vêm à aula sozinhas. Formados viram cientistas mais rápidos.",
                Jobs = new[] { Slot(JobType.Student, 4) },
                MinHouses = 1
            }));
            list.Add(Building(new BuildingSpec("laboratorio", "Laboratório", BuildingCategory.Education, LabPrefab, 2, 2, 25, 30)
            {
                Description = "Centro de pesquisa. Cientistas estudam a tecnologia escolhida na aba Pesquisa. Sem formação, pesquisam mais devagar.",
                Jobs = new[] { Slot(JobType.Scientist, 3) },
                MinHouses = 1
            }));
            list.Add(Building(new BuildingSpec("hospital", "Hospital", BuildingCategory.Health, LabPrefab, 3, 2, 40, 40)
            {
                Description = "Trata doentes da colônia. Médicos curam com remédios.",
                Jobs = new[] { Slot(JobType.Medic, 2) },
                MinHouses = 2,
                RequiredResearch = new[] { research["medicina"] }
            }));
            list.Add(Building(new BuildingSpec("supermercado", "Supermercado", BuildingCategory.Commerce, StoragePrefab, 3, 2, 30, 30)
            {
                Description = "Comerciantes trocam sucata por comida e remédios.",
                Jobs = new[] { Slot(JobType.Merchant, 2) },
                MinHouses = 3,
                RequiredResearch = new[] { research["comercio"] }
            }));
            list.Add(Building(new BuildingSpec("posto_combustivel", "Posto de combustível", BuildingCategory.Commerce, ScrapPrefab, 2, 2, 20, 40)
            {
                Description = "Frentistas refinam sucata em combustível para o aquecimento.",
                Jobs = new[] { Slot(JobType.Refiner, 2) },
                MinHouses = 3,
                RequiredResearch = new[] { research["combustivel"] }
            }));
            list.Add(Building(new BuildingSpec("painel_solar", "Painel solar", BuildingCategory.Energy, CubePrefab, 1, 1, 5, 25)
            {
                Description = "Energia limpa montada com peças recuperadas. Acelera o trabalho de todos.",
                RequiredResearch = new[] { research["energia_renovavel"] }
            }));
            list.Add(Building(new BuildingSpec("praca", "Praça", BuildingCategory.Decoration, CubePrefab, 3, 3, 15, 10)
            {
                Description = "Ponto de encontro. Moradores conversam, comem e se reúnem aqui.",
                IsGathering = true,
                RequiredResearch = new[] { research["urbanismo"] }
            }));
            list.Add(Building(new BuildingSpec("fogueira", "Fogueira", BuildingCategory.Decoration, CubePrefab, 1, 1, 5, 0)
            {
                Description = "Aquece quem está perto e reúne os moradores à noite. Útil perto das áreas de trabalho no inverno.",
                ProvidesWarmth = true,
                IsGathering = true
            }));

            list.RemoveAll(data => data == null);
            return list;
        }

        private sealed class BuildingSpec
        {
            public readonly string Id;
            public readonly string Name;
            public readonly BuildingCategory Category;
            public readonly string PrefabPath;
            public readonly Vector2Int Size;
            public readonly int Wood;
            public readonly int Scrap;
            public string Description = "";
            public bool IsHouse;
            public int FamilyCapacity = 1;
            public bool ProvidesWarmth;
            public bool IsGathering;
            public int MinHouses;
            public JobSlot[] Jobs = new JobSlot[0];
            public BuildingData[] RequiredBuildings = new BuildingData[0];
            public ResearchData[] RequiredResearch = new ResearchData[0];

            public BuildingSpec(string id, string name, BuildingCategory category, string prefabPath, int width, int depth, int wood, int scrap)
            {
                Id = id;
                Name = name;
                Category = category;
                PrefabPath = prefabPath;
                Size = new Vector2Int(width, depth);
                Wood = wood;
                Scrap = scrap;
            }
        }

        private static JobSlot Slot(JobType job, int capacity)
        {
            return new JobSlot { job = job, capacity = capacity };
        }

        private static BuildingData Building(BuildingSpec spec)
        {
            string path = $"{BuildingFolder}/{spec.Id}.asset";
            BuildingData existing = AssetDatabase.LoadAssetAtPath<BuildingData>(path);
            if (existing != null)
            {
                return existing;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
            if (prefab == null)
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WoodenPrefab);
            }

            BuildingData data = ScriptableObject.CreateInstance<BuildingData>();
            AssetDatabase.CreateAsset(data, path);
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("id").stringValue = spec.Id;
            serialized.FindProperty("displayName").stringValue = spec.Name;
            serialized.FindProperty("description").stringValue = spec.Description;
            serialized.FindProperty("category").intValue = (int)spec.Category;
            serialized.FindProperty("prefab").objectReferenceValue = prefab;
            serialized.FindProperty("completedStagePrefab").objectReferenceValue = prefab;
            serialized.FindProperty("size").vector2IntValue = spec.Size;
            serialized.FindProperty("fitToFootprint").boolValue = true;
            serialized.FindProperty("countsAsHouse").boolValue = spec.IsHouse;
            serialized.FindProperty("familyCapacity").intValue = spec.FamilyCapacity;
            serialized.FindProperty("woodCost").intValue = spec.Wood;
            serialized.FindProperty("scrapCost").intValue = spec.Scrap;
            serialized.FindProperty("constructionDurationSeconds").floatValue = 10f + (spec.Size.x * spec.Size.y - 4) * 1.5f;
            serialized.FindProperty("providesWarmth").boolValue = spec.ProvidesWarmth;
            serialized.FindProperty("isGatheringPlace").boolValue = spec.IsGathering;
            serialized.FindProperty("minCompletedHouses").intValue = spec.MinHouses;
            SetObjectList(serialized.FindProperty("requiredBuildings"), spec.RequiredBuildings);
            SetObjectList(serialized.FindProperty("requiredResearch"), spec.RequiredResearch);

            SerializedProperty jobs = serialized.FindProperty("jobSlots");
            jobs.arraySize = spec.Jobs.Length;
            for (int i = 0; i < spec.Jobs.Length; i++)
            {
                SerializedProperty slot = jobs.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("job").intValue = (int)spec.Jobs[i].job;
                slot.FindPropertyRelative("capacity").intValue = spec.Jobs[i].capacity;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        // ---------- Catálogos ----------

        /// <summary>Cria o catálogo se faltar e acrescenta o que ainda não está nele, sem tirar nada.</summary>
        private static T EnsureCatalog<T>(string path, string listField, List<Object> items) where T : ScriptableObject
        {
            T catalog = AssetDatabase.LoadAssetAtPath<T>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            SerializedObject serialized = new SerializedObject(catalog);
            SerializedProperty list = serialized.FindProperty(listField);
            HashSet<Object> present = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null || present.Contains(items[i]))
                {
                    continue;
                }

                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = items[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private static void SetObjectList(SerializedProperty list, Object[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
