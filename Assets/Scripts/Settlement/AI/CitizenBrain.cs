using System.Collections.Generic;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Decide qual comportamento o morador executa. Avalia todos, escolhe o de maior prioridade e só
    /// troca o atual quando o novo supera por uma margem (evita ficar pulando entre dois),
    /// quando o atual deixou de valer (prioridade zero) ou quando a rotina terminou.
    /// Tarefa protegida (carregando madeira, chegando ao acampamento) só cede para algo urgente.
    /// </summary>
    public class CitizenBrain
    {
        private static IReadOnlyList<CitizenBehaviour> _defaultBehaviours;

        private readonly IReadOnlyList<CitizenBehaviour> _behaviours;

        public CitizenBehaviour Current { get; private set; }
        public float CurrentScore { get; private set; }

        public CitizenBrain() : this(DefaultBehaviours)
        {
        }

        public CitizenBrain(IReadOnlyList<CitizenBehaviour> behaviours)
        {
            _behaviours = behaviours;
        }

        /// <summary>
        /// Ordem importa só no empate: quem vem antes ganha. Para um comportamento novo, crie a classe
        /// e acrescente aqui; a prioridade dele vai no CitizenAISettings.
        /// </summary>
        public static IReadOnlyList<CitizenBehaviour> DefaultBehaviours =>
            _defaultBehaviours ??= new CitizenBehaviour[]
            {
                new ArriveBehaviour(),
                new LeaveBehaviour(),
                new ShelterBehaviour(),
                new WarmUpBehaviour(),
                new SleepBehaviour(),
                new RestBehaviour(),
                new MournBehaviour(),
                new EatBehaviour(),
                new WorkBehaviour(),
                new ProtestBehaviour(),
                new VolunteerBuildBehaviour(),
                new SchoolBehaviour(),
                new SocializeBehaviour(),
                new PlayBehaviour(),
                new WanderBehaviour()
            };

        /// <summary>Devolve o comportamento que deve começar agora, ou nulo para manter o atual.</summary>
        public CitizenBehaviour Evaluate(Citizen citizen, bool routineFinished)
        {
            CitizenBehaviour best = null;
            float bestScore = 0f;
            float currentScore = 0f;

            for (int i = 0; i < _behaviours.Count; i++)
            {
                CitizenBehaviour behaviour = _behaviours[i];
                float score = behaviour.Score(citizen);
                if (behaviour == Current)
                {
                    currentScore = score;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = behaviour;
                }
            }

            CurrentScore = currentScore;
            if (best == null)
            {
                return null;
            }

            if (Current == null || routineFinished)
            {
                return best;
            }

            if (best == Current)
            {
                return null;
            }

            CitizenAISettings settings = citizen.AI;
            if (citizen.IsProtected)
            {
                return bestScore >= settings.UrgentPriority ? best : null;
            }

            if (currentScore <= 0f)
            {
                return best;
            }

            return bestScore >= currentScore + settings.SwitchMargin ? best : null;
        }

        public void SetCurrent(CitizenBehaviour behaviour)
        {
            Current = behaviour;
        }
    }
}
