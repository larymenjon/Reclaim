using Reclaim.Flow;
using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Aponta, de Resources, para o catálogo do Novo Jogo: a cena de jogo descobre por aqui qual mapa
    /// foi escolhido (o catálogo em si fica em Data/NovoJogo). Criado pelo gerador de terrenos.
    /// </summary>
    public class MapCatalogLink : ScriptableObject
    {
        [SerializeField] private NewGameCatalog catalog;

        public NewGameCatalog Catalog => catalog;

        public void Configure(NewGameCatalog value) => catalog = value;
    }
}
