using System.Collections;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Um comportamento possível do morador (dormir, trabalhar, se aquecer...).
    /// Score diz o quanto ele quer fazer isso agora (0 = não se aplica); o cérebro escolhe o maior.
    /// Run é a rotina, executada pelo CitizenTaskRunner. Pode ser interrompida a qualquer yield,
    /// então tudo que for reservado ou alterado deve ser desfeito num bloco finally.
    /// As instâncias são compartilhadas por todos os moradores: estado fica no Citizen, nunca aqui.
    /// </summary>
    public abstract class CitizenBehaviour
    {
        public abstract string Name { get; }

        public abstract float Score(Citizen citizen);

        public abstract IEnumerator Run(Citizen citizen);
    }
}
