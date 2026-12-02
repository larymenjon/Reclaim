namespace Reclaim.Construction
{
    /// <summary>Abas da doca de construção. Valores explícitos porque o enum vai para assets.</summary>
    public enum BuildingCategory
    {
        Production = 0,
        Housing = 1,
        Logistics = 2,
        Education = 3,
        Health = 4,
        Commerce = 5,
        Energy = 6,
        Decoration = 7
    }

    public static class BuildingCategoryNames
    {
        public static string Display(BuildingCategory category)
        {
            switch (category)
            {
                case BuildingCategory.Production: return "Produção";
                case BuildingCategory.Housing: return "Moradia";
                case BuildingCategory.Logistics: return "Armazenagem";
                case BuildingCategory.Education: return "Educação";
                case BuildingCategory.Health: return "Saúde";
                case BuildingCategory.Commerce: return "Comércio";
                case BuildingCategory.Energy: return "Energia";
                default: return "Decoração";
            }
        }
    }
}
