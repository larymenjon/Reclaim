using Reclaim.Settlement;
using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>
    /// Dificuldade e mapa escolhidos no Novo Jogo, lidos do catálogo (via MapCatalogLink em Resources)
    /// e dos índices salvos em NewGameSettings. A simulação usa isto para montar o começo da partida
    /// com os mesmos números que o resumo do Novo Jogo mostrou.
    /// </summary>
    public static class NewGameStart
    {
        private const string LinkPath = "MapCatalogLink";

        public static bool TryResolve(out DifficultyDefinition difficulty, out NewGameMap map)
        {
            difficulty = null;
            map = null;

            MapCatalogLink link = Resources.Load<MapCatalogLink>(LinkPath);
            NewGameCatalog catalog = link != null ? link.Catalog : null;
            if (catalog == null || catalog.DifficultyCount == 0)
            {
                return false;
            }

            difficulty = catalog.Difficulty(NewGameSettings.GetDifficultyIndex(catalog.DefaultDifficulty));
            map = catalog.MapCount > 0 ? catalog.Map(NewGameSettings.GetMapIndex(catalog.DefaultMap)) : null;
            return difficulty != null;
        }
    }
}
