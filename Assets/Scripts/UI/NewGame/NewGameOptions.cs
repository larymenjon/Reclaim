using System;
using UnityEngine;

namespace Reclaim.UI.NewGame
{
    /// <summary>
    /// Mapa do Novo jogo (componente "Cartão de mapa" do Figma). Os números aparecem no cartão
    /// e no Resumo da partida; a simulação do alpha ainda não os aplica.
    /// </summary>
    [Serializable]
    public class NewGameMapOption
    {
        public string displayName = "Mapa";
        [TextArea(2, 3)] public string description;
        public Sprite art;
        [Tooltip("Selo acima do nome, como \"Primeira partida\". Vazio esconde o selo.")]
        public string badge;
        public float woodMultiplier = 1f;
        public float scrapMultiplier = 1f;
        [Min(0)] public int hordeEntrances = 3;
        [Range(0, 100)] public int contaminationPercent = 10;
        [Tooltip("Soma no medidor de risco: risco = 1 + dificuldade + mapa.")]
        [Min(0)] public int risk;
    }

    /// <summary>Dificuldade do Novo jogo (componente "Cartão de dificuldade" do Figma).</summary>
    [Serializable]
    public class NewGameDifficultyOption
    {
        public string displayName = "Dificuldade";
        [TextArea(2, 3)] public string description;
        [Tooltip("Uma linha por regra; o cartão põe o \"·\" na frente.")]
        public string[] rules = Array.Empty<string>();
        [Range(1, 3)] public int skulls = 1;
        [Min(1)] public int firstHordeNight = 5;
        [Tooltip("Multiplica o consumo; o resumo divide os dias de comida e água por este valor.")]
        public float consumptionMultiplier = 1f;
        [Min(0)] public int risk;
    }
}
