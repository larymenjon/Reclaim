using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Construction
{
    /// <summary>
    /// Lista de construções que aparecem na doca, na ordem dos cartões. Fica em
    /// Assets/Resources/BuildingCatalog. Sem ele, a doca usa a lista montada pela HUD.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingCatalog", menuName = "Reclaim/Construção/Catálogo de construções")]
    public class BuildingCatalog : ScriptableObject
    {
        public const string ResourcePath = "BuildingCatalog";

        [SerializeField] private List<BuildingData> buildings = new List<BuildingData>();

        public IReadOnlyList<BuildingData> Buildings => buildings;

        public static BuildingCatalog Load() => Resources.Load<BuildingCatalog>(ResourcePath);
    }
}
