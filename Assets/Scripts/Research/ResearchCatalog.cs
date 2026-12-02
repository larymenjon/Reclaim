using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Research
{
    /// <summary>
    /// Todas as pesquisas do jogo e o ritmo dos cientistas. Fica em Assets/Resources/ResearchCatalog,
    /// criado pelo menu Reclaim > Criar conteúdo de pesquisa e construções.
    /// </summary>
    [CreateAssetMenu(fileName = "ResearchCatalog", menuName = "Reclaim/Pesquisa/Catálogo de pesquisas")]
    public class ResearchCatalog : ScriptableObject
    {
        public const string ResourcePath = "ResearchCatalog";

        [SerializeField] private List<ResearchData> research = new List<ResearchData>();
        [Tooltip("Pontos por hora de jogo de um cientista formado, com eficiência total.")]
        [SerializeField, Min(0.01f)] private float pointsPerScientistHour = 1f;
        [Tooltip("Quanto um cientista sem formação rende, comparado a um formado.")]
        [SerializeField, Range(0.05f, 1f)] private float untrainedMultiplier = 0.4f;

        public IReadOnlyList<ResearchData> Research => research;
        public float PointsPerScientistHour => pointsPerScientistHour;
        public float UntrainedMultiplier => untrainedMultiplier;

        public static ResearchCatalog LoadOrEmpty()
        {
            ResearchCatalog loaded = Resources.Load<ResearchCatalog>(ResourcePath);
            if (loaded != null)
            {
                return loaded;
            }

            Debug.LogWarning("[ResearchCatalog] Asset não encontrado em Resources. Use o menu Reclaim > Criar conteúdo de pesquisa e construções.");
            return CreateInstance<ResearchCatalog>();
        }
    }
}
