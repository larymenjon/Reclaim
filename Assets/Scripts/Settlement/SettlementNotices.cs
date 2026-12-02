using System;

namespace Reclaim.Settlement
{
    public enum SettlementNoticeKind
    {
        Info,
        Good,
        Warning,
        Critical
    }

    /// <summary>
    /// Avisos do assentamento para a HUD (morte com nome, nascimento, chegada, greve).
    /// O assentamento não conhece a UI: publica aqui e o HudFeedbackRouter decide como mostrar.
    /// </summary>
    public static class SettlementNotices
    {
        /// <summary>Tipo, título e mensagem.</summary>
        public static event Action<SettlementNoticeKind, string, string> Posted;

        /// <summary>Há moradores visíveis publicando avisos de morte com nome (a HUD não repete o aviso genérico).</summary>
        public static bool ReportsDeaths { get; set; }

        public static void Post(SettlementNoticeKind kind, string title, string message)
        {
            Posted?.Invoke(kind, title, message);
        }
    }
}
