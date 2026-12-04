using Reclaim.Flow;
using Reclaim.Grid;
using Reclaim.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Troca o terreno da cena pelo do mapa escolhido no Novo Jogo (Vale das Ruínas, Lago Rubro, Terras
    /// Fendidas), antes do Start dos sistemas que espalham o cenário. Também põe a água (rio, lago),
    /// o brilho no fundo das fendas e bloqueia na grade as células alagadas ou dentro das fendas.
    /// Os terrenos saem de Reclaim/Mapas/Gerar terrenos dos mapas e todos têm o tamanho do terreno da
    /// cena, então grade e câmera continuam valendo.
    /// </summary>
    public static class MapTerrainLoader
    {
        private const string LinkPath = "MapCatalogLink";

        /// <summary>Mapa da partida atual (nulo fora da cena de jogo ou sem catálogo).</summary>
        public static NewGameMap Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookSceneLoads()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Current = null;
            WorldGround.WaterLevel = float.NegativeInfinity;
            WorldGround.BlockedBelow = float.NegativeInfinity;
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || Object.FindAnyObjectByType<ColonySimulation>() == null)
            {
                return;
            }

            MapCatalogLink link = Resources.Load<MapCatalogLink>(LinkPath);
            NewGameCatalog catalog = link != null ? link.Catalog : null;
            if (catalog == null || catalog.MapCount == 0)
            {
                return;
            }

            NewGameMap map = catalog.Map(Mathf.Clamp(NewGameSettings.GetMapIndex(catalog.DefaultMap), 0, catalog.MapCount - 1));
            Current = map;
            if (map == null || map.Terrain == null)
            {
                return;
            }

            Apply(terrain, map);
        }

        private static void Apply(Terrain terrain, NewGameMap map)
        {
            terrain.terrainData = map.Terrain;
            TerrainCollider collider = terrain.GetComponent<TerrainCollider>();
            if (collider != null)
            {
                collider.terrainData = map.Terrain;
            }

            terrain.Flush();
            Vector3 origin = terrain.transform.position;
            Vector3 size = map.Terrain.size;

            if (map.WaterLevel >= 0f)
            {
                WorldGround.WaterLevel = origin.y + map.WaterLevel;
                CreatePlane("Agua", origin, size, WorldGround.WaterLevel, WaterMaterial(map.WaterColor));
            }

            if (map.GlowLevel >= 0f)
            {
                WorldGround.BlockedBelow = origin.y + map.GlowLevel + 2.5f;
                CreatePlane("Brilho das fendas", origin, size, origin.y + map.GlowLevel, GlowMaterial(map.GlowColor));
            }

            BlockGrid(terrain.gameObject);
        }

        /// <summary>Células alagadas ou no fundo das fendas não aceitam construção nem estrada.</summary>
        private static void BlockGrid(GameObject occupant)
        {
            GridManager grid = Object.FindAnyObjectByType<GridManager>();
            if (grid == null)
            {
                return;
            }

            for (int x = 0; x < grid.GridWidth; x++)
            {
                for (int y = 0; y < grid.GridHeight; y++)
                {
                    GridCoordinate cell = new GridCoordinate(x, y);
                    Vector3 center = grid.GridToWorld(cell);
                    if (WorldGround.IsBlockedGround(center.x, center.z))
                    {
                        grid.SetOccupancy(cell, OccupancyType.Building, occupant);
                    }
                }
            }
        }

        private static void CreatePlane(string name, Vector3 origin, Vector3 size, float height, Material material)
        {
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name = name;
            Object.Destroy(plane.GetComponent<Collider>());
            plane.transform.SetPositionAndRotation(new Vector3(origin.x + size.x / 2f, height, origin.z + size.z / 2f),
                Quaternion.Euler(90f, 0f, 0f));
            plane.transform.localScale = new Vector3(size.x, size.z, 1f);
            Renderer renderer = plane.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Material WaterMaterial(Color color)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Agua" };
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.92f);
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        private static Material GlowMaterial(Color color)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Brilho" };
            material.SetColor("_BaseColor", color * 2.2f);
            return material;
        }
    }
}
