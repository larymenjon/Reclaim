namespace Reclaim.Settlement.AI
{
    /// <summary>O que o morador está fazendo agora. Usado pelo painel do morador, pela depuração e pela animação.</summary>
    public enum CitizenActivity
    {
        Idle,
        Arriving,
        Sheltering,
        WarmingUp,
        Sleeping,
        Resting,
        Mourning,
        Eating,
        Commuting,
        Chopping,
        Collecting,
        Planting,
        Building,
        FetchingMaterial,
        WaitingForMaterials,
        Hauling,
        Researching,
        Studying,
        Protesting,
        Socializing,
        Playing,
        Wandering,
        Farming,
        DrawingWater,
        Treating,
        Trading,
        Refining
    }

    public static class CitizenActivityNames
    {
        public static string Display(CitizenActivity activity)
        {
            switch (activity)
            {
                case CitizenActivity.Arriving: return "Chegando ao acampamento";
                case CitizenActivity.Sheltering: return "Abrigado do frio extremo";
                case CitizenActivity.WarmingUp: return "Se aquecendo";
                case CitizenActivity.Sleeping: return "Dormindo";
                case CitizenActivity.Resting: return "De cama";
                case CitizenActivity.Mourning: return "De luto";
                case CitizenActivity.Eating: return "Comendo";
                case CitizenActivity.Commuting: return "Indo trabalhar";
                case CitizenActivity.Chopping: return "Cortando árvore";
                case CitizenActivity.Collecting: return "Recolhendo sucata";
                case CitizenActivity.Planting: return "Plantando muda";
                case CitizenActivity.Building: return "Construindo";
                case CitizenActivity.FetchingMaterial: return "Levando material para a obra";
                case CitizenActivity.WaitingForMaterials: return "Esperando material na obra";
                case CitizenActivity.Researching: return "Pesquisando";
                case CitizenActivity.Studying: return "Estudando";
                case CitizenActivity.Hauling: return "Levando carga";
                case CitizenActivity.Protesting: return "Recusando o trabalho";
                case CitizenActivity.Socializing: return "Conversando";
                case CitizenActivity.Playing: return "Brincando";
                case CitizenActivity.Wandering: return "Andando por perto";
                case CitizenActivity.Farming: return "Cuidando da horta";
                case CitizenActivity.DrawingWater: return "Tirando água do poço";
                case CitizenActivity.Treating: return "Atendendo doentes";
                case CitizenActivity.Trading: return "Negociando com caravanas";
                case CitizenActivity.Refining: return "Refinando combustível";
                default: return "Parado";
            }
        }
    }
}
