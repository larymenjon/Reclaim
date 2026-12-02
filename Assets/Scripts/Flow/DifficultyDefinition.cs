using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>
    /// Dificuldade escolhida no Novo Jogo (componente "Cartão de dificuldade" do Figma).
    /// Os estoques iniciais aparecem no resumo multiplicados pelo mapa; a simulação ainda não os aplica.
    /// </summary>
    [CreateAssetMenu(fileName = "Dificuldade", menuName = "Reclaim/Novo Jogo/Dificuldade")]
    public class DifficultyDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 4)] private string description;
        [Tooltip("Uma regra por linha; o cartão adiciona o marcador \"·\".")]
        [SerializeField, TextArea(3, 5)] private string rules;
        [Tooltip("Caveiras acesas no cartão, de 1 a 3.")]
        [SerializeField, Range(1, 3)] private int level = 2;
        [Tooltip("Somado ao risco do mapa no medidor do resumo.")]
        [SerializeField, Range(0, 3)] private int risk = 1;

        [Header("Começo da partida")]
        [SerializeField, Min(1)] private int startingFamilies = 5;
        [SerializeField, Range(0, 100)] private int startingHope = 60;
        [SerializeField, Min(0)] private int startingWood = 120;
        [SerializeField, Min(0)] private int startingScrap = 120;
        [SerializeField, Min(0)] private int foodDays = 10;
        [SerializeField, Min(0)] private int waterDays = 10;
        [SerializeField, Min(1)] private int firstHordeNight = 5;
        [SerializeField, Min(0f)] private float consumptionMultiplier = 1f;

        public string DisplayName => displayName;
        public string Description => description;
        public string Rules => rules;
        public int Level => level;
        public int Risk => risk;
        public int StartingFamilies => startingFamilies;
        public int StartingHope => startingHope;
        public int StartingWood => startingWood;
        public int StartingScrap => startingScrap;
        public int FoodDays => foodDays;
        public int WaterDays => waterDays;
        public int FirstHordeNight => firstHordeNight;
        public float ConsumptionMultiplier => consumptionMultiplier;

        public void Configure(string name, string text, string ruleLines, int skulls, int extraRisk)
        {
            displayName = name;
            description = text;
            rules = ruleLines;
            level = skulls;
            risk = extraRisk;
        }

        public void ConfigureStart(int families, int hope, int wood, int scrap, int food, int water, int hordeNight, float consumption)
        {
            startingFamilies = families;
            startingHope = hope;
            startingWood = wood;
            startingScrap = scrap;
            foodDays = food;
            waterDays = water;
            firstHordeNight = hordeNight;
            consumptionMultiplier = consumption;
        }
    }
}
