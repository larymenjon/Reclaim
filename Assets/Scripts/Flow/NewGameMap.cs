using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>
    /// Mapa escolhido no Novo Jogo (componente "Cartão de mapa" do Figma).
    /// Os multiplicadores entram no resumo da partida; a simulação ainda não os aplica.
    /// </summary>
    [CreateAssetMenu(fileName = "Mapa", menuName = "Reclaim/Novo Jogo/Mapa")]
    public class NewGameMap : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 4)] private string description;
        [SerializeField] private Sprite art;
        [Tooltip("Selo opcional acima do nome, como \"Primeira partida\".")]
        [SerializeField] private string badge;

        [Header("Recursos e ameaça")]
        [SerializeField, Min(0f)] private float woodMultiplier = 1f;
        [SerializeField, Min(0f)] private float scrapMultiplier = 1f;
        [SerializeField, Min(1)] private int hordeEntrances = 3;
        [SerializeField, Range(0f, 1f)] private float contamination = 0.1f;
        [Tooltip("Somado ao risco da dificuldade no medidor do resumo.")]
        [SerializeField, Range(0, 2)] private int risk;

        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Art => art;
        public string Badge => badge;
        public float WoodMultiplier => woodMultiplier;
        public float ScrapMultiplier => scrapMultiplier;
        public int HordeEntrances => hordeEntrances;
        public float Contamination => contamination;
        public int Risk => risk;

        public void Configure(string name, string text, Sprite image, string seal, float wood, float scrap, int entrances,
            float contaminationRate, int extraRisk)
        {
            displayName = name;
            description = text;
            art = image;
            badge = seal;
            woodMultiplier = wood;
            scrapMultiplier = scrap;
            hordeEntrances = entrances;
            contamination = contaminationRate;
            risk = extraRisk;
        }
    }
}
