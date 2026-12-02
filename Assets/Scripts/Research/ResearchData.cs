using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Research
{
    /// <summary>
    /// Um item da árvore de conhecimento (tijolo, aço, energia renovável...). O custo é em pontos de
    /// pesquisa, produzidos pelos cientistas no laboratório. Construções que dependem dele listam
    /// este asset em BuildingData > Requisitos.
    /// </summary>
    [CreateAssetMenu(fileName = "Pesquisa", menuName = "Reclaim/Pesquisa/Item de pesquisa")]
    public class ResearchData : ScriptableObject
    {
        [SerializeField] private string id = "research";
        [SerializeField] private string displayName = "Nova pesquisa";
        [SerializeField, TextArea(2, 5)] private string description = "";
        [SerializeField] private Sprite icon;
        [SerializeField] private ResearchCategory category;
        [Tooltip("Pontos de pesquisa para concluir. Um cientista formado faz cerca de 1 ponto por hora de expediente.")]
        [SerializeField, Min(1f)] private float researchPoints = 60f;
        [Tooltip("Pesquisas que precisam estar concluídas antes desta.")]
        [SerializeField] private List<ResearchData> prerequisites = new List<ResearchData>();
        [Tooltip("Já vem conhecida no começo da partida (madeira e sucata, por exemplo).")]
        [SerializeField] private bool knownAtStart;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public ResearchCategory Category => category;
        public float ResearchPoints => researchPoints;
        public IReadOnlyList<ResearchData> Prerequisites => prerequisites;
        public bool KnownAtStart => knownAtStart;
    }
}
