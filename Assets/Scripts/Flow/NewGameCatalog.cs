using Reclaim.Leaders;
using UnityEngine;

namespace Reclaim.Flow
{
    /// <summary>
    /// Tudo que a tela de Novo Jogo oferece: líderes, mapas, dificuldades e as opções da bandeira.
    /// A ordem das listas é a ordem na tela e o índice salvo em NewGameSettings.
    /// </summary>
    [CreateAssetMenu(fileName = "CatalogoNovoJogo", menuName = "Reclaim/Novo Jogo/Catálogo")]
    public class NewGameCatalog : ScriptableObject
    {
        [SerializeField] private LeaderData[] leaders;
        [SerializeField] private NewGameMap[] maps;
        [SerializeField] private DifficultyDefinition[] difficulties;

        [Header("Bandeira (Ferrugem, Musgo, Osso, Aço, Carvão no Figma)")]
        [SerializeField] private Color[] flagColors;
        [Tooltip("Cor do símbolo para cada cor de fundo, na mesma posição.")]
        [SerializeField] private Color[] flagSymbolColors;
        [SerializeField] private Sprite[] flagSymbols;

        [Header("Ícones de especialização, na ordem do enum LeaderSpecialization")]
        [SerializeField] private Sprite[] specializationIcons;

        [Header("Padrões de uma partida nova")]
        [SerializeField, Min(0)] private int defaultLeader;
        [SerializeField, Min(0)] private int defaultMap;
        [SerializeField, Min(0)] private int defaultDifficulty = 1;

        public int LeaderCount => Count(leaders);
        public int MapCount => Count(maps);
        public int DifficultyCount => Count(difficulties);
        public int FlagColorCount => Count(flagColors);
        public int FlagSymbolCount => Count(flagSymbols);
        public int DefaultLeader => defaultLeader;
        public int DefaultMap => defaultMap;
        public int DefaultDifficulty => defaultDifficulty;

        public LeaderData Leader(int index) => Pick(leaders, index);
        public NewGameMap Map(int index) => Pick(maps, index);
        public DifficultyDefinition Difficulty(int index) => Pick(difficulties, index);
        public Color FlagColor(int index) => Pick(flagColors, index);
        public Color FlagSymbolColor(int index) => Count(flagSymbolColors) > 0 ? Pick(flagSymbolColors, index) : Color.white;
        public Sprite FlagSymbol(int index) => Pick(flagSymbols, index);

        public Sprite SpecializationIcon(LeaderSpecialization specialization) => Pick(specializationIcons, (int)specialization);

        public void Configure(LeaderData[] leaderList, NewGameMap[] mapList, DifficultyDefinition[] difficultyList,
            Color[] colors, Color[] symbolColors, Sprite[] symbols, Sprite[] specializations, int leader, int map, int difficulty)
        {
            leaders = leaderList;
            maps = mapList;
            difficulties = difficultyList;
            flagColors = colors;
            flagSymbolColors = symbolColors;
            flagSymbols = symbols;
            specializationIcons = specializations;
            defaultLeader = leader;
            defaultMap = map;
            defaultDifficulty = difficulty;
        }

        private static int Count<T>(T[] array) => array != null ? array.Length : 0;

        private static T Pick<T>(T[] array, int index)
        {
            if (array == null || array.Length == 0)
            {
                return default;
            }

            return array[Mathf.Clamp(index, 0, array.Length - 1)];
        }
    }
}
