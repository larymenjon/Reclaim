using System;

namespace Reclaim.Work
{
    /// <summary>
    /// Ofícios que o jogador designa nas construções de trabalho.
    /// Valores explícitos porque o enum é serializado em assets de construção.
    /// </summary>
    public enum JobType
    {
        None = 0,
        Lumberjack = 1,
        Scavenger = 2,
        Planter = 3,
        Builder = 4,
        Scientist = 5,
        Student = 6,
        Farmer = 7,
        WaterCarrier = 8,
        Medic = 9,
        Merchant = 10,
        Refiner = 11
    }

    /// <summary>Quantos trabalhadores de um ofício cabem em uma construção.</summary>
    [Serializable]
    public struct JobSlot
    {
        public JobType job;
        public int capacity;
    }

    public static class JobTypeNames
    {
        public static string Display(JobType job)
        {
            switch (job)
            {
                case JobType.Lumberjack: return "Lenhador";
                case JobType.Scavenger: return "Catador de sucata";
                case JobType.Planter: return "Plantador";
                case JobType.Builder: return "Construtor";
                case JobType.Scientist: return "Cientista";
                case JobType.Student: return "Estudante";
                case JobType.Farmer: return "Agricultor";
                case JobType.WaterCarrier: return "Coletor de água";
                case JobType.Medic: return "Médico";
                case JobType.Merchant: return "Comerciante";
                case JobType.Refiner: return "Frentista";
                default: return "Sem ofício";
            }
        }

        /// <summary>Uma linha explicando o ofício, usada no painel da construção.</summary>
        public static string Description(JobType job)
        {
            switch (job)
            {
                case JobType.Lumberjack: return "Derruba a árvore mais próxima e traz a madeira para cá.";
                case JobType.Scavenger: return "Recolhe sucata e escombros pelo mapa e traz para cá.";
                case JobType.Planter: return "Planta mudas nos tocos para a floresta voltar.";
                case JobType.Builder: return "Busca material no armazém e trabalha nas obras abertas.";
                case JobType.Scientist: return "Pesquisa a tecnologia escolhida. Formado rende mais que leigo.";
                case JobType.Student: return "Estuda até se formar. Formados viram cientistas melhores.";
                case JobType.Farmer: return "Cuida da horta e colhe comida para a colônia.";
                case JobType.WaterCarrier: return "Tira e filtra água do poço para a colônia.";
                case JobType.Medic: return "Trata os doentes e recupera a saúde das famílias. Gasta remédios.";
                case JobType.Merchant: return "Troca sucata com caravanas por comida e remédios.";
                case JobType.Refiner: return "Refina sucata e tanques velhos em combustível para aquecer as casas no frio.";
                default: return "";
            }
        }
    }
}
