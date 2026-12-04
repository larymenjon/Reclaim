using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Adulto sem ofício ajuda nas obras do começo do expediente até perto da hora de dormir. É o que ergue as primeiras casas,
    /// quando ninguém foi designado ainda. Desligue em SettlementSettings > Idle Adults Help Build
    /// para exigir construtores designados na oficina.
    /// </summary>
    public class VolunteerBuildBehaviour : CitizenBehaviour
    {
        public override string Name => "Ajudar na obra";

        public override float Score(Citizen citizen)
        {
            SettlementContext context = citizen.Context;
            if (!citizen.IsAdult || citizen.HasJob || citizen.IsExhausted || !context.Settings.IdleAdultsHelpBuild
                || !context.IsBuildDaylight || context.Work == null)
            {
                return 0f;
            }

            bool hasSite = citizen.ReservedSite != null && citizen.ReservedSite.IsValid || context.Work.HasOpenSite;
            return hasSite ? citizen.AI.VolunteerBuildPriority : 0f;
        }

        public override IEnumerator Run(Citizen citizen)
        {
            try
            {
                yield return WorkRoutines.BuildCycle(citizen, citizen.transform.position);
            }
            finally
            {
                citizen.ReleaseReservations();
            }
        }
    }
}
