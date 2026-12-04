using System.Collections.Generic;
using Reclaim.Construction;
using Reclaim.Economy;
using Reclaim.Economy.Forestry;
using Reclaim.Gameplay;
using Reclaim.Grid;
using Reclaim.Input;
using Reclaim.Population;
using Reclaim.Research;
using Reclaim.Settlement.AI;
using Reclaim.Simulation;
using Reclaim.UI.World;
using Reclaim.Work;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Monta o começo do jogo na cena de jogo: acampamento em círculo no meio do mapa com uma barraca
    /// por família e a fogueira no centro, o cemitério, os moradores (homem, mulher, criança) e os
    /// cachorros, árvores e sucata espalhadas, o horizonte de montanhas e as pendências iniciais.
    /// Também mantém os moradores em dia com as famílias (nascimento, morte, chegada, partida),
    /// abre o canteiro de cada obra para os construtores e muda as famílias para as casas prontas.
    /// Nasce sozinho em qualquer cena que tenha a ColonySimulation.
    /// </summary>
    public class SettlementBootstrap : MonoBehaviour
    {
        private const float SyncIntervalSeconds = 1f;
        private const int MaxPlacementAttemptsPerItem = 6;
        private const float OuterTentRingFactor = 1.6f;
        private const float HomeOffsetFromTent = 3f;
        private const float MapEdgeMargin = 25f;
        private const float CampfireFootprintRadius = 2.2f;
        private const float StockpileDistance = 15f;

        private SettlementSettings _settings;
        private EnvironmentCatalog _environment;
        private CitizenAISettings _ai;
        private SettlementContext _context;
        private ColonySimulation _simulation;
        private FamilyManager _families;
        private BuildingSystem _buildings;
        private CitizenRoster _roster;
        private WorkSystem _work;
        private CitizenDirector _director;
        private ResearchSystem _research;

        private Transform _peopleRoot;
        private Transform _tentsRoot;
        private readonly Dictionary<Family, FamilyHome> _homes = new Dictionary<Family, FamilyHome>();
        private readonly HashSet<Family> _populated = new HashSet<Family>();
        private bool _campBuilt;
        private float _nextSync;

        // ---------- Entrada automática ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookSceneLoads()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (FindAnyObjectByType<ColonySimulation>() == null || FindAnyObjectByType<SettlementBootstrap>() != null)
            {
                return;
            }

            new GameObject("Assentamento").AddComponent<SettlementBootstrap>();
        }

        // ---------- Montagem ----------

        private void Start()
        {
            _settings = SettlementSettings.LoadOrDefault();
            _environment = EnvironmentCatalog.Load();
            _ai = CitizenAISettings.LoadOrDefault();
            _simulation = FindAnyObjectByType<ColonySimulation>();
            _families = _simulation.Families;
            _buildings = FindAnyObjectByType<BuildingSystem>();

            CreateContext();
            ReplaceLegacySystems();

            _peopleRoot = new GameObject("Moradores").transform;
            _peopleRoot.SetParent(transform, false);
            _tentsRoot = new GameObject("Barracas").transform;
            _tentsRoot.SetParent(transform, false);

            CreateDirector();
            CreateResearch();
            CreateCampfire();
            CreateCampStockpile();
            CreateCemetery();
            BuildCamp();
            SpawnDogs();
            ScatterRuins();
            ScatterVehiclesAndProps();
            ScatterTrees();
            ScatterScrap();
            ScatterUndergrowth();
            CreateHorizon();
            CreateWorkUi();
            CreateObjectives();
            CreateImmigration();

            if (_buildings != null)
            {
                _buildings.OnBuildingPlaced += HandleBuildingPlaced;
                _buildings.OnBuildingCompleted += HandleBuildingCompleted;
            }

            _families.OnFamilyRemoved += HandleFamilyRemoved;
        }

        private void OnDestroy()
        {
            if (_buildings != null)
            {
                _buildings.OnBuildingPlaced -= HandleBuildingPlaced;
                _buildings.OnBuildingCompleted -= HandleBuildingCompleted;
            }

            if (_families != null)
            {
                _families.OnFamilyRemoved -= HandleFamilyRemoved;
            }

            if (_research != null)
            {
                _research.OnResearchCompleted -= HandleResearchCompleted;
                BuildingUnlocks.IsResearchCompleted = null;
            }
        }

        private void Update()
        {
            if (_families == null || UnityEngine.Time.time < _nextSync)
            {
                return;
            }

            _nextSync = UnityEngine.Time.time + SyncIntervalSeconds;
            RehouseFamiliesWhoLostTheirHouse();
            SyncCitizensWithFamilies();
        }

        private void CreateContext()
        {
            _roster = new CitizenRoster();
            GridManager grid = FindAnyObjectByType<GridManager>();
            _context = new SettlementContext
            {
                Settings = _settings,
                AI = _ai,
                Clock = _simulation.Clock,
                Climate = _simulation.Climate,
                Stock = _simulation.Resources,
                Families = _families,
                Forestry = FindAnyObjectByType<TreeForestrySystem>(),
                Grid = grid,
                Pathfinder = grid != null
                    ? new GridPathfinder(grid) { RoadCostMultiplier = _ai.RoadPathCostMultiplier, MaxSearchNodes = _ai.MaxPathSearchNodes }
                    : null,
                Roster = _roster,
                Places = new SettlementPlaces(),
                Housing = new HousingRegistry()
            };
            _work = new WorkSystem(_context, _roster);
            _context.Work = _work;
            _context.CampCenter = ResolveCampCenter();
        }

        /// <summary>Corte automático e moradores aleatórios do começo do projeto dão lugar aos moradores com ofício.</summary>
        private void ReplaceLegacySystems()
        {
            if (_context.Forestry != null)
            {
                _context.Forestry.SetAutoHarvest(false);
            }

            foreach (PopulationCharacterSpawner spawner in FindObjectsByType<PopulationCharacterSpawner>(FindObjectsSortMode.None))
            {
                spawner.enabled = false;
            }
        }

        private Vector3 ResolveCampCenter()
        {
            Vector3 center;
            if (_context.Grid != null)
            {
                center = _context.Grid.GridToWorld(new GridCoordinate(_context.Grid.GridWidth / 2, _context.Grid.GridHeight / 2));
            }
            else if (WorldGround.TryGetTerrainRect(out Rect rect))
            {
                center = new Vector3(rect.center.x, 0f, rect.center.y);
            }
            else
            {
                center = Vector3.zero;
            }

            return WorldGround.Snap(center);
        }

        private void CreateDirector()
        {
            GameObject host = new GameObject("IA dos moradores");
            host.transform.SetParent(transform, false);
            _director = host.AddComponent<CitizenDirector>();
            _director.Initialize(_context);
        }

        /// <summary>Árvore de conhecimento da partida. Também passa a decidir quais construções a pesquisa libera.</summary>
        private void CreateResearch()
        {
            GameObject host = new GameObject("Pesquisa");
            host.transform.SetParent(transform, false);
            _research = host.AddComponent<ResearchSystem>();
            _context.ResearchCatalog = ResearchCatalog.LoadOrEmpty();
            _research.Initialize(_context.ResearchCatalog);
            _research.OnResearchCompleted += HandleResearchCompleted;
            _context.Research = _research;
            BuildingUnlocks.IsResearchCompleted = _research.IsCompleted;
            Road.RoadResearch.Hook(_research);
        }

        private static void HandleResearchCompleted(ResearchData research)
        {
            SettlementNotices.Post(SettlementNoticeKind.Good, "Pesquisa concluída", research.DisplayName);
        }

        /// <summary>Pilha de suprimentos do acampamento: de onde sai o material das obras até existir um armazém.</summary>
        private void CreateCampStockpile()
        {
            Vector3 direction = new Vector3(-1f, 0f, -1f).normalized;
            Vector3 position = WorldGround.Snap(_context.CampCenter + direction * StockpileDistance);
            GameObject pile = PlaceholderFactory.CreateSupplyPile();
            pile.name = "Pilha de suprimentos";
            pile.transform.SetParent(transform, false);
            pile.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-direction));
            ReserveCellsAround(position, CampfireFootprintRadius, pile);
            _context.Places.CampStockpile = WorldGround.Snap(position - direction * 2f);
        }

        private void CreateImmigration()
        {
            GameObject host = new GameObject("Imigração");
            host.transform.SetParent(transform, false);
            host.AddComponent<ImmigrationSystem>().Initialize(_context, _simulation.Morale);
        }

        private void CreateCampfire()
        {
            GameObject fire = _settings.CampfirePrefab != null ? Instantiate(_settings.CampfirePrefab) : PlaceholderFactory.CreateCampfire();
            fire.name = "Fogueira";
            fire.transform.SetParent(transform, false);
            fire.transform.SetPositionAndRotation(_context.CampCenter, Quaternion.identity);

            _context.Places.SetCampfire(new GatheringPoint("Fogueira", _context.CampCenter, _settings.CampfireSeatRadius, true, true, true));
            ReserveCellsAround(_context.CampCenter, CampfireFootprintRadius, fire);
        }

        /// <summary>Marca as células como ocupadas para o jogador não construir em cima (fogueira, por exemplo).</summary>
        private void ReserveCellsAround(Vector3 center, float radius, GameObject occupant)
        {
            GridManager grid = _context.Grid;
            if (grid == null || !grid.TryWorldToGrid(center, out GridCoordinate origin))
            {
                return;
            }

            int cells = Mathf.Max(0, Mathf.CeilToInt(radius / grid.CellSize) - 1);
            for (int x = -cells; x <= cells; x++)
            {
                for (int y = -cells; y <= cells; y++)
                {
                    GridCoordinate cell = new GridCoordinate(origin.X + x, origin.Y + y);
                    if (grid.IsCellBuildable(cell))
                    {
                        grid.SetOccupancy(cell, OccupancyType.Building, occupant);
                    }
                }
            }
        }

        private void CreateCemetery()
        {
            _context.Places.Cemetery = new Cemetery(transform, _context.CampCenter, _settings.CemeteryDistance, _settings.GravePrefab, _context.Grid);
        }

        // ---------- Acampamento e moradores ----------

        private void BuildCamp()
        {
            IReadOnlyList<Family> families = _families.Families;
            for (int i = 0; i < families.Count; i++)
            {
                float angle = i / Mathf.Max(1f, families.Count) * Mathf.PI * 2f;
                PlaceTentFor(families[i], angle, _settings.CampRadius);
            }

            SyncCitizensWithFamilies();
            _campBuilt = true;
        }

        /// <summary>Barraca da família, virada para o centro. A porta de casa fica entre a barraca e a fogueira.</summary>
        private void PlaceTentFor(Family family, float angle, float radius)
        {
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            Vector3 position = WorldGround.Snap(_context.CampCenter + offset);
            Vector3 toCenter = _context.CampCenter - position;
            toCenter.y = 0f;
            toCenter = toCenter.sqrMagnitude > 0.001f ? toCenter.normalized : Vector3.forward;

            GameObject tent = _settings.TentPrefab != null ? Instantiate(_settings.TentPrefab) : PlaceholderFactory.CreateTent();
            tent.name = $"Barraca_{_director.SurnameFor(family)}";
            tent.transform.SetParent(_tentsRoot, false);
            tent.transform.SetPositionAndRotation(position, Quaternion.LookRotation(toCenter));

            if (!_homes.TryGetValue(family, out FamilyHome home))
            {
                home = new FamilyHome();
                _homes[family] = home;
            }

            home.Position = WorldGround.Snap(position + toCenter * HomeOffsetFromTent);
            home.Tent = tent;
            home.House = null;
            family.SetHomeless(true);
        }

        private void PlaceTentOnOuterRing(Family family)
        {
            PlaceTentFor(family, Random.Range(0f, Mathf.PI * 2f), _settings.CampRadius * OuterTentRingFactor);
        }

        private void SyncCitizensWithFamilies()
        {
            IReadOnlyList<Family> families = _families.Families;
            for (int i = 0; i < families.Count; i++)
            {
                Family family = families[i];
                bool isNewFamily = !_homes.ContainsKey(family);
                bool arriving = isNewFamily && _campBuilt;
                if (isNewFamily)
                {
                    SettleNewFamily(family, arriving);
                }

                SyncMembers(family, arriving);
            }
        }

        /// <summary>
        /// Família nova durante a partida (migrantes) vai direto para uma casa com vaga, que é o que a
        /// atraiu. Sem vaga, ou no começo da partida, fica numa barraca.
        /// </summary>
        private void SettleNewFamily(Family family, bool arriving)
        {
            if (arriving && _context.Housing.TryFindFreeHouse(out Building house))
            {
                _homes[family] = new FamilyHome();
                MoveFamilyIntoHouse(family, house, false);
                _director.HandleArrival(family, house);
                return;
            }

            PlaceTentOnOuterRing(family);
            if (arriving)
            {
                _director.HandleArrival(family, null);
            }
        }

        /// <summary>Iguala os moradores visíveis aos membros da família: cria os que nasceram ou chegaram e enterra os que morreram.</summary>
        private void SyncMembers(Family family, bool arriving)
        {
            bool alreadyPopulated = _populated.Contains(family);
            Vector3 entryPoint = arriving ? MapEdgePoint() : Vector3.zero;

            while (_roster.CountOf(family) < family.MembersCount)
            {
                Citizen citizen = SpawnCitizen(family, arriving, entryPoint);
                if (alreadyPopulated && !arriving)
                {
                    _director.HandleBirth(citizen);
                }
            }

            _populated.Add(family);

            while (_roster.CountOf(family) > family.MembersCount)
            {
                Citizen dead = _roster.RemoveRandom(family);
                _director.HandleDeath(dead);
                DestroyCitizen(dead);
            }
        }

        private Citizen SpawnCitizen(Family family, bool arriving, Vector3 entryPoint)
        {
            FamilyHome home = _homes[family];
            CitizenKind kind = NextKindFor(family);

            Vector3 origin = arriving ? entryPoint : home.Position;
            Vector2 jitter = Random.insideUnitCircle * 2.5f;
            Vector3 position = WorldGround.Snap(origin + new Vector3(jitter.x, 0f, jitter.y));

            string firstName = CitizenNames.PickFirstName(_ai, kind);
            string surname = _director.SurnameFor(family);

            GameObject root = new GameObject($"{firstName} {surname}");
            root.transform.SetParent(_peopleRoot, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

            GameObject model = InstantiatePerson(kind);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            Citizen citizen = root.AddComponent<Citizen>();
            citizen.Initialize(_context, family, kind, home, firstName, surname);
            citizen.IsArriving = arriving;
            _roster.Add(family, citizen);
            return citizen;
        }

        /// <summary>Primeiro um adulto, depois o par (homem e mulher), depois crianças.</summary>
        private CitizenKind NextKindFor(Family family)
        {
            int adults = _roster.CountAdultsOf(family);
            if (adults == 0)
            {
                return family.MembersCount == 1 && Random.value < 0.5f ? CitizenKind.Woman : CitizenKind.Man;
            }

            if (adults == 1)
            {
                return ExistingAdultKind(family) == CitizenKind.Man ? CitizenKind.Woman : CitizenKind.Man;
            }

            return CitizenKind.Child;
        }

        private CitizenKind ExistingAdultKind(Family family)
        {
            IReadOnlyList<Citizen> members = _roster.OfFamily(family);
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].IsAdult)
                {
                    return members[i].Kind;
                }
            }

            return CitizenKind.Man;
        }

        private GameObject InstantiatePerson(CitizenKind kind)
        {
            GameObject prefab = kind == CitizenKind.Man ? _settings.PickManPrefab()
                : kind == CitizenKind.Woman ? _settings.PickWomanPrefab()
                : _settings.PickChildPrefab();
            return prefab != null ? Instantiate(prefab) : PlaceholderFactory.CreatePerson(kind);
        }

        private static void DestroyCitizen(Citizen citizen)
        {
            if (citizen != null)
            {
                Destroy(citizen.gameObject);
            }
        }

        /// <summary>Ponto na borda da área jogável, numa direção aleatória a partir do acampamento.</summary>
        private Vector3 MapEdgePoint()
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 point = _context.CampCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _ai.ArrivalDistance;
            if (WorldGround.TryGetTerrainRect(out Rect rect))
            {
                point.x = Mathf.Clamp(point.x, rect.xMin + MapEdgeMargin, rect.xMax - MapEdgeMargin);
                point.z = Mathf.Clamp(point.z, rect.yMin + MapEdgeMargin, rect.yMax - MapEdgeMargin);
            }

            return WorldGround.Snap(point);
        }

        /// <summary>
        /// Família sumiu da simulação. Sem membros, morreu: enterro. Com membros, foi embora (evento):
        /// os moradores caminham até a borda do mapa e somem.
        /// </summary>
        private void HandleFamilyRemoved(Family family)
        {
            List<Citizen> members = _roster.RemoveFamily(family);
            if (family.IsAlive)
            {
                Vector3 exit = MapEdgePoint();
                foreach (Citizen citizen in members)
                {
                    if (citizen != null)
                    {
                        citizen.StartLeaving(exit);
                    }
                }

                _director.HandleFamilyLeft(family);
            }
            else
            {
                _director.HandleFamilyExtinct(family, members);
                foreach (Citizen citizen in members)
                {
                    DestroyCitizen(citizen);
                }
            }

            if (_homes.TryGetValue(family, out FamilyHome home))
            {
                if (home.Tent != null)
                {
                    Destroy(home.Tent);
                }

                _context.Housing.MoveOut(family);
                _homes.Remove(family);
            }

            _populated.Remove(family);
        }

        private void SpawnDogs()
        {
            int dogs = Mathf.CeilToInt(_families.FamilyCount * _settings.DogsPerTwoFamilies / 2f);
            Transform root = new GameObject("Cachorros").transform;
            root.SetParent(transform, false);

            for (int i = 0; i < dogs; i++)
            {
                Vector2 offset = Random.insideUnitCircle * (_settings.CampRadius + 6f);
                Vector3 position = WorldGround.Snap(_context.CampCenter + new Vector3(offset.x, 0f, offset.y));

                GameObject dog = _settings.DogPrefab != null ? Instantiate(_settings.DogPrefab) : PlaceholderFactory.CreateDog();
                dog.name = "Cachorro_" + (i + 1);
                dog.transform.SetParent(root, false);
                dog.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                dog.AddComponent<DogWanderer>().Initialize(_context);
            }
        }

        // ---------- Obras, casas e locais de trabalho ----------

        /// <summary>Obra nova: passa a depender de construtores e abre o canteiro.</summary>
        private void HandleBuildingPlaced(Building building)
        {
            if (!_settings.ConstructionNeedsWorkers || building.IsConstructionComplete)
            {
                return;
            }

            int cells = Mathf.Max(1, building.OccupiedCells.Count);
            int maxBuilders = Mathf.Max(_ai.MinBuildersPerSite, Mathf.CeilToInt(cells * _ai.BuildersPerCell));
            building.RequireLabor(maxBuilders);
            _work.RegisterSite(building, maxBuilders);

            ConstructionSite site = _work.FindSite(building);
            if (site != null && _settings.BuildersCarryMaterials)
            {
                site.RequireMaterials(TotalCost(building.Data));
            }
        }

        private static int TotalCost(BuildingData data)
        {
            int total = 0;
            for (int i = 0; i < data.Costs.Count; i++)
            {
                total += Mathf.RoundToInt(data.Costs[i].Amount);
            }

            return total;
        }

        private void HandleBuildingCompleted(Building building)
        {
            _work.UnregisterSite(building);
            float cell = _context.Grid != null ? _context.Grid.CellSize : 1f;
            _context.Places.RegisterBuilding(building, BuildingEntry.PointFor(building, cell));
            if (building.Data.WorkEfficiencyBonus > 0f)
            {
                _context.RegisterEfficiencyBuilding(building);
                SettlementNotices.Post(SettlementNoticeKind.Good, building.Data.DisplayName,
                    $"Trabalho {Mathf.RoundToInt(_context.WorkEfficiencyBonus * 100f)}% mais rápido com a energia");
            }

            if (building.Data.JobSlots.Count > 0)
            {
                building.gameObject.AddComponent<Workplace>().Initialize(building, _work, _context);
            }

            if (building.Data.CountsAsHouse)
            {
                _context.Housing.RegisterHouse(building);
                MoveFamiliesIntoHouse(building);
            }
        }

        /// <summary>Famílias sem casa (em barraca) se mudam até lotar a casa (Family Capacity do BuildingData).</summary>
        private void MoveFamiliesIntoHouse(Building house)
        {
            List<Family> homeless = new List<Family>();
            foreach (KeyValuePair<Family, FamilyHome> pair in _homes)
            {
                if (!pair.Value.IsHouse)
                {
                    homeless.Add(pair.Key);
                }
            }

            for (int i = 0; i < homeless.Count && _context.Housing.FreeSlotsIn(house) > 0; i++)
            {
                MoveFamilyIntoHouse(homeless[i], house, true);
            }
        }

        private void MoveFamilyIntoHouse(Family family, Building house, bool announce)
        {
            FamilyHome home = _homes[family];
            if (home.Tent != null)
            {
                Destroy(home.Tent);
                home.Tent = null;
            }

            float cell = _context.Grid != null ? _context.Grid.CellSize : 1f;
            home.House = house;
            home.Position = BuildingEntry.PointFor(house, cell);
            family.SetHomeless(false);
            _context.Housing.MoveIn(family, house);
            if (announce)
            {
                _director.HandleMoveIn(family, house);
            }

            RethinkFamily(family);
        }

        /// <summary>Casa desfeita (Z) depois da mudança: as famílias voltam para barracas.</summary>
        private void RehouseFamiliesWhoLostTheirHouse()
        {
            List<Family> evicted = _context.Housing.PruneDestroyedHouses();
            for (int i = 0; i < evicted.Count; i++)
            {
                if (_homes.ContainsKey(evicted[i]))
                {
                    PlaceTentOnOuterRing(evicted[i]);
                    RethinkFamily(evicted[i]);
                }
            }
        }

        private void RethinkFamily(Family family)
        {
            IReadOnlyList<Citizen> members = _roster.OfFamily(family);
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i] != null)
                {
                    members[i].Rethink();
                }
            }
        }

        // ---------- Mundo ----------

        private void ScatterTrees()
        {
            // Mapa com mais ou menos mata (madeira do Novo Jogo).
            int target = Mathf.RoundToInt(_settings.TreeCount * (MapTerrainLoader.Current != null ? MapTerrainLoader.Current.WoodMultiplier : 1f));
            if (target <= 0)
            {
                return;
            }

            Transform root = new GameObject("Arvores").transform;
            root.SetParent(transform, false);

            List<Vector3> clusters = new List<Vector3>();
            for (int i = 0; i < _settings.ForestClusters; i++)
            {
                clusters.Add(RandomPointAround(_context.CampCenter, _settings.TreeClearRadiusAroundCamp * 2f, _settings.PopulateRadius * 0.9f));
            }

            HashSet<Vector2Int> taken = new HashSet<Vector2Int>();
            int placed = 0;
            int attempts = 0;
            int maxAttempts = target * MaxPlacementAttemptsPerItem;
            while (placed < target && attempts++ < maxAttempts)
            {
                bool inForest = clusters.Count > 0 && Random.value < 0.75f;
                Vector3 point = inForest
                    ? RandomPointAround(clusters[Random.Range(0, clusters.Count)], 6f, 70f)
                    : RandomPointAround(_context.CampCenter, _settings.TreeClearRadiusAroundCamp, _settings.PopulateRadius);

                if (!IsFreeSpot(point, _settings.TreeClearRadiusAroundCamp) || !ClaimSpacing(taken, point, _settings.MinTreeSpacing))
                {
                    continue;
                }

                CreateTree(root, WorldGround.Snap(point));
                placed++;
            }
        }

        private void CreateTree(Transform parent, Vector3 position)
        {
            GameObject tree = new GameObject("Arvore");
            tree.SetActive(false);
            tree.transform.SetParent(parent, false);
            tree.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            tree.transform.localScale = Vector3.one * Random.Range(0.85f, 1.2f);

            CapsuleCollider capsule = tree.AddComponent<CapsuleCollider>();
            capsule.radius = 0.6f;
            capsule.height = 8f;
            capsule.center = new Vector3(0f, 4f, 0f);

            // Variação do Blender: folhosa, pinheiro ou árvore morta de pé (dá menos madeira).
            GameObject standing = _settings.TreeStandingPrefab;
            GameObject stump = _settings.TreeStumpPrefab;
            GameObject sapling = _settings.TreeSaplingPrefab;
            int wood = _settings.WoodPerTree;
            if (_environment != null)
            {
                float roll = Random.value;
                GameObject[] pool = roll < _environment.DeadTreeChance
                    ? _environment.DeadTrees
                    : roll < _environment.DeadTreeChance + _environment.PineChance ? _environment.PineTrees : _environment.BroadleafTrees;
                GameObject chosen = EnvironmentCatalog.Pick(pool) ?? EnvironmentCatalog.Pick(_environment.BroadleafTrees);
                if (chosen != null)
                {
                    standing = chosen;
                    if (pool == _environment.DeadTrees)
                    {
                        wood = Mathf.Max(1, Mathf.RoundToInt(wood * 0.6f));
                    }
                }

                stump = EnvironmentCatalog.Pick(_environment.Stumps) ?? stump;
                sapling = EnvironmentCatalog.Pick(_environment.Saplings) ?? sapling;
            }

            TreeResourceNode node = tree.AddComponent<TreeResourceNode>();
            node.Configure(standing, stump, sapling, wood, _settings.ChopSeconds, _settings.PlantSeconds, _settings.GrowSeconds);
            tree.SetActive(true);
        }

        /// <summary>Lugar livre: dentro do mapa, sem encosta, fora do acampamento e sem nada ocupando a célula.</summary>
        private bool IsFreeSpot(Vector3 point, float campClearance)
        {
            if (!IsGoodSpot(point, campClearance))
            {
                return false;
            }

            GridManager grid = _context.Grid;
            return grid == null || !grid.TryWorldToGrid(point, out GridCoordinate cell) || grid.IsCellBuildable(cell);
        }

        /// <summary>Prédios, casas e o posto destruídos. Ficam longe do acampamento e ocupam as células.</summary>
        private void ScatterRuins()
        {
            if (_environment == null || _environment.RuinCount <= 0 || _environment.Ruins.Length == 0)
            {
                return;
            }

            Transform root = new GameObject("Ruinas").transform;
            root.SetParent(transform, false);
            List<Vector3> placed = new List<Vector3>();
            int attempts = 0;
            while (placed.Count < _environment.RuinCount && attempts++ < _environment.RuinCount * 30)
            {
                Vector3 point = RandomPointAround(_context.CampCenter, _environment.RuinCampClearance, _settings.PopulateRadius);
                if (!IsFreeSpot(point, _environment.RuinCampClearance) || IsNear(placed, point, 45f) || !IsFlatArea(point, 9f, 12f))
                {
                    continue;
                }

                GameObject prefab = EnvironmentCatalog.Pick(_environment.Ruins);
                GameObject ruin = SpawnSceneryPiece(prefab, root, point, Random.Range(0, 4) * 90f + Random.Range(-12f, 12f), 1f);
                if (ruin == null)
                {
                    break;
                }

                Bounds bounds = WorldBounds(ruin);
                ReserveCellsAround(point, Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.85f, ruin);
                placed.Add(point);

                // Restos em volta da ruína: entulho, carro largado e mato.
                for (int i = 0; i < 3; i++)
                {
                    Vector3 near = point + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(10f, 18f);
                    if (IsFreeSpot(near, 20f))
                    {
                        GameObject extra = i == 0 ? EnvironmentCatalog.Pick(_environment.Vehicles) : EnvironmentCatalog.Pick(_environment.Props);
                        GameObject piece = SpawnSceneryPiece(extra, root, near, Random.Range(0f, 360f), 1f);
                        if (piece != null) ReserveCellsAround(near, 1.5f, piece);
                    }
                }
            }
        }

        /// <summary>Carros abandonados em fila (como num engarrafamento antigo) e objetos soltos.</summary>
        private void ScatterVehiclesAndProps()
        {
            if (_environment == null)
            {
                return;
            }

            Transform root = new GameObject("Restos").transform;
            root.SetParent(transform, false);

            for (int g = 0; g < _environment.VehicleGroups && _environment.Vehicles.Length > 0; g++)
            {
                Vector3 start = RandomPointAround(_context.CampCenter, 45f, _settings.PopulateRadius);
                float heading = Random.Range(0f, 360f);
                Vector3 step = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                int count = Random.Range(2, 6);
                for (int i = 0; i < count; i++)
                {
                    Vector3 point = start + step * (i * Random.Range(6f, 9f)) +
                                    Quaternion.Euler(0f, heading + 90f, 0f) * Vector3.forward * Random.Range(-2.2f, 2.2f);
                    if (!IsFreeSpot(point, 40f))
                    {
                        continue;
                    }

                    GameObject car = SpawnSceneryPiece(EnvironmentCatalog.Pick(_environment.Vehicles), root, point,
                        heading + 90f + Random.Range(-25f, 25f) + (Random.value < 0.15f ? 90f : 0f), 1f);
                    if (car != null) ReserveCellsAround(point, 2f, car);
                }
            }

            int placed = 0;
            int attempts = 0;
            while (placed < _environment.PropCount && attempts++ < _environment.PropCount * MaxPlacementAttemptsPerItem && _environment.Props.Length > 0)
            {
                Vector3 point = RandomPointAround(_context.CampCenter, 30f, _settings.PopulateRadius);
                if (!IsFreeSpot(point, 30f))
                {
                    continue;
                }

                GameObject prop = SpawnSceneryPiece(EnvironmentCatalog.Pick(_environment.Props), root, point, Random.Range(0f, 360f), 1f);
                if (prop != null) ReserveCellsAround(point, 1.5f, prop);
                placed++;
            }
        }

        /// <summary>Arbustos e touceiras de capim: só visual, somem quando se constrói em cima.</summary>
        private void ScatterUndergrowth()
        {
            if (_environment == null)
            {
                return;
            }

            Transform root = new GameObject("Vegetacao").transform;
            root.SetParent(transform, false);
            SpawnUndergrowth(root, _environment.Bushes, _environment.BushCount, 12f);
            SpawnUndergrowth(root, _environment.GrassClumps, _environment.GrassCount, 7f);
        }

        private void SpawnUndergrowth(Transform root, GameObject[] pool, int count, float campClearance)
        {
            if (pool == null || pool.Length == 0)
            {
                return;
            }

            int placed = 0;
            int attempts = 0;
            while (placed < count && attempts++ < count * MaxPlacementAttemptsPerItem)
            {
                // Metade nasce perto de outra peça já colocada: o mato cresce em manchas.
                Vector3 point = placed > 8 && Random.value < 0.5f
                    ? root.GetChild(Random.Range(0, root.childCount)).position + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f))
                    : RandomPointAround(_context.CampCenter, campClearance, _settings.PopulateRadius);
                if (!IsFreeSpot(point, campClearance))
                {
                    continue;
                }

                GameObject piece = SpawnSceneryPiece(EnvironmentCatalog.Pick(pool), root, point, Random.Range(0f, 360f), Random.Range(0.75f, 1.3f), false);
                if (piece != null) piece.AddComponent<Decoration>();
                placed++;
            }
        }

        private GameObject SpawnSceneryPiece(GameObject prefab, Transform parent, Vector3 point, float yaw, float scale, bool solid = true)
        {
            if (prefab == null)
            {
                return null;
            }

            Vector3 position = WorldGround.Snap(point);
            GameObject piece = Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), parent);
            piece.transform.localScale = Vector3.one * scale;
            if (solid && piece.GetComponentInChildren<Collider>() == null)
            {
                // Colisor de caixa para clique e para a câmera não atravessar.
                Bounds bounds = WorldBounds(piece);
                BoxCollider box = piece.AddComponent<BoxCollider>();
                box.center = piece.transform.InverseTransformPoint(bounds.center);
                box.size = new Vector3(bounds.size.x / scale, bounds.size.y / scale, bounds.size.z / scale) * 0.8f;
            }

            return piece;
        }

        private static Bounds WorldBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.one);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private static bool IsNear(List<Vector3> points, Vector3 point, float distance)
        {
            float sqr = distance * distance;
            for (int i = 0; i < points.Count; i++)
            {
                if ((points[i] - point).sqrMagnitude < sqr)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Terreno quase plano num raio: ruína grande não fica pendurada em barranco.</summary>
        private static bool IsFlatArea(Vector3 center, float radius, float maxDegrees)
        {
            float h0 = WorldGround.HeightAt(center.x, center.z);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                float h = WorldGround.HeightAt(center.x + Mathf.Cos(angle) * radius, center.z + Mathf.Sin(angle) * radius);
                if (Mathf.Abs(h - h0) > Mathf.Tan(maxDegrees * Mathf.Deg2Rad) * radius)
                {
                    return false;
                }
            }

            return WorldGround.SlopeAt(center.x, center.z) <= maxDegrees;
        }

        private void ScatterScrap()
        {
            int target = Mathf.RoundToInt(_settings.ScrapPileCount * (MapTerrainLoader.Current != null ? MapTerrainLoader.Current.ScrapMultiplier : 1f));
            if (target <= 0)
            {
                return;
            }

            Transform root = new GameObject("Sucata").transform;
            root.SetParent(transform, false);

            HashSet<Vector2Int> taken = new HashSet<Vector2Int>();
            int placed = 0;
            int attempts = 0;
            int maxAttempts = target * MaxPlacementAttemptsPerItem;
            while (placed < target && attempts++ < maxAttempts)
            {
                bool nearCamp = Random.value < 0.4f;
                Vector3 point = nearCamp
                    ? RandomPointAround(_context.CampCenter, 25f, 160f)
                    : RandomPointAround(_context.CampCenter, 25f, _settings.PopulateRadius);

                if (!IsFreeSpot(point, 20f) || !ClaimSpacing(taken, point, 6f))
                {
                    continue;
                }

                GameObject pile = new GameObject("Sucata");
                pile.SetActive(false);
                pile.transform.SetParent(root, false);
                pile.transform.SetPositionAndRotation(WorldGround.Snap(point), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

                bool rubble = Random.value < 0.35f;
                int amount = Mathf.Max(1, Mathf.RoundToInt(_settings.ScrapPerPile * (rubble ? 0.6f : 1f) * Random.Range(0.7f, 1.3f)));
                GameObject visual = _settings.ScrapPilePrefab;
                if (_environment != null)
                {
                    visual = EnvironmentCatalog.Pick(rubble ? _environment.RubblePiles : _environment.ScrapPiles) ?? visual;
                }

                pile.AddComponent<ScrapPile>().Configure(amount, _settings.CollectSeconds, visual, rubble);
                pile.SetActive(true);
                placed++;
            }
        }

        private static Vector3 RandomPointAround(Vector3 center, float minRadius, float maxRadius)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Mathf.Sqrt(Random.Range(minRadius * minRadius, maxRadius * maxRadius));
            return center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }

        /// <summary>Dentro do terreno (com folga da borda), fora do acampamento e sem encosta íngreme.</summary>
        private bool IsGoodSpot(Vector3 point, float campClearance)
        {
            if ((point - _context.CampCenter).sqrMagnitude < campClearance * campClearance)
            {
                return false;
            }

            if (WorldGround.TryGetTerrainRect(out Rect rect))
            {
                Rect inner = new Rect(rect.xMin + 20f, rect.yMin + 20f, rect.width - 40f, rect.height - 40f);
                if (!inner.Contains(new Vector2(point.x, point.z)))
                {
                    return false;
                }
            }

            return WorldGround.SlopeAt(point.x, point.z) <= _settings.MaxSlopeDegrees && !WorldGround.IsBlockedGround(point.x, point.z);
        }

        /// <summary>Evita itens colados: só um por célula de grade de tamanho "spacing".</summary>
        private static bool ClaimSpacing(HashSet<Vector2Int> taken, Vector3 point, float spacing)
        {
            Vector2Int cell = new Vector2Int(Mathf.FloorToInt(point.x / spacing), Mathf.FloorToInt(point.z / spacing));
            return taken.Add(cell);
        }

        private void CreateHorizon()
        {
            gameObject.AddComponent<MapHorizon>().Initialize(_settings, _context.Clock);
        }

        // ---------- Interface ----------

        private void CreateWorkUi()
        {
            InputHandler input = FindAnyObjectByType<InputHandler>();
            ToolModeController tools = FindAnyObjectByType<ToolModeController>();

            GameObject host = new GameObject("PainelDaConstrucao");
            host.transform.SetParent(transform, false);
            host.AddComponent<BuildingInfoPanel>().Initialize(_context, _director, _buildings, input, tools);

            GameObject research = new GameObject("PainelDePesquisa");
            research.transform.SetParent(transform, false);
            research.AddComponent<ResearchPanel>().Initialize(_context);

            GameObject inspector = new GameObject("PainelDoMorador");
            inspector.transform.SetParent(transform, false);
            inspector.AddComponent<CitizenInspectorPanel>().Initialize(_context, _director, input, tools);
        }

        private void CreateObjectives()
        {
            GameObject host = new GameObject("Pendencias");
            host.transform.SetParent(transform, false);
            host.AddComponent<StartingObjectives>().Initialize(_settings, _buildings, _roster, _families);
        }
    }
}
