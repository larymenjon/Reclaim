namespace Reclaim.Research
{
    /// <summary>Ramos da árvore de conhecimento. Valores explícitos porque o enum vai para assets.</summary>
    public enum ResearchCategory
    {
        RawMaterials = 0,
        Energy = 1,
        Construction = 2,
        Health = 3,
        Commerce = 4,
        Urbanism = 5
    }

    public static class ResearchCategoryNames
    {
        public static string Display(ResearchCategory category)
        {
            switch (category)
            {
                case ResearchCategory.RawMaterials: return "Matéria-prima";
                case ResearchCategory.Energy: return "Energia";
                case ResearchCategory.Construction: return "Construção";
                case ResearchCategory.Health: return "Saúde";
                case ResearchCategory.Commerce: return "Comércio";
                default: return "Urbanismo";
            }
        }
    }
}
