using System.Globalization;
using UnityEngine;

namespace Reclaim.UI.NewGame
{
    /// <summary>Formatos de número das telas de Novo Jogo, com vírgula decimal como no Figma.</summary>
    public static class NewGameFormat
    {
        private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

        /// <summary>1.1 vira "×1,1"; 1.25 vira "×1,25".</summary>
        public static string Multiplier(float value) => "×" + value.ToString("0.0#", Brazil);

        /// <summary>0.35 vira "35%".</summary>
        public static string Percent(float fraction) => Mathf.RoundToInt(fraction * 100f) + "%";
    }
}
