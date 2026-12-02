using System;
using UnityEngine;

namespace Reclaim.Leaders
{
    /// <summary>
    /// Um efeito do líder como texto: "Felicidade" e "+30%". A lista de buffs mostra "+30% felicidade"
    /// e a etiqueta do resumo mostra "Felicidade +30%". Ainda não muda a simulação.
    /// </summary>
    [Serializable]
    public struct LeaderEffect
    {
        [SerializeField] private string label;
        [SerializeField] private string value;
        [SerializeField] private bool isPenalty;

        public LeaderEffect(string label, string value, bool isPenalty)
        {
            this.label = label;
            this.value = value;
            this.isPenalty = isPenalty;
        }

        public string Label => label;
        public string Value => value;
        public bool IsPenalty => isPenalty;

        public string AsListLine => $"{value} {label}".ToLowerInvariant();
        public string AsTag => $"{label} {value}";
    }
}
