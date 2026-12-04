using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>
    /// Mapa escolhido no Novo Jogo (componente "Cartão de mapa" do Figma).
    /// Os multiplicadores entram no resumo da partida. O terreno, a água e a névoa são aplicados no começo
    /// da partida pelo MapTerrainLoader; madeira e sucata mudam quantas árvores e pilhas o mapa espalha.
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

        [Header("Terreno (Reclaim/Mapas/Gerar terrenos dos mapas)")]
        [Tooltip("Relevo e pintura do chão deste mapa. Vazio mantém o terreno da cena.")]
        [SerializeField] private TerrainData terrain;
        [Tooltip("Altura da água em metros (rio, lago). Negativo: mapa sem água.")]
        [SerializeField] private float waterLevel = -1f;
        [SerializeField] private Color waterColor = new Color(0.1f, 0.16f, 0.16f, 0.88f);
        [Tooltip("Brilho no fundo das fendas (Terras Fendidas). Negativo: sem brilho.")]
        [SerializeField] private float glowLevel = -1f;
        [SerializeField] private Color glowColor = new Color(1f, 0.35f, 0.08f);
        [SerializeField] private bool fog;
        [SerializeField] private Color fogColor = new Color(0.5f, 0.5f, 0.5f);
        [SerializeField, Min(0f)] private float fogDensity = 0.004f;

        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Art => art;
        public string Badge => badge;
        public float WoodMultiplier => woodMultiplier;
        public float ScrapMultiplier => scrapMultiplier;
        public int HordeEntrances => hordeEntrances;
        public float Contamination => contamination;
        public int Risk => risk;
        public TerrainData Terrain => terrain;
        public float WaterLevel => waterLevel;
        public Color WaterColor => waterColor;
        public float GlowLevel => glowLevel;
        public Color GlowColor => glowColor;
        public bool Fog => fog;
        public Color FogColor => fogColor;
        public float FogDensity => fogDensity;

        public void ConfigureTerrain(TerrainData data, float water, Color waterTint, float glow, Color glowTint,
            bool useFog, Color fogTint, float density)
        {
            terrain = data;
            waterLevel = water;
            waterColor = waterTint;
            glowLevel = glow;
            glowColor = glowTint;
            fog = useFog;
            fogColor = fogTint;
            fogDensity = density;
        }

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
