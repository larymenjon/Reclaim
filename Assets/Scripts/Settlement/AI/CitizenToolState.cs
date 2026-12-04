using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>Mostra uma ferramenta do <see cref="CitizenTools"/> enquanto o estado do Animator está tocando.</summary>
    public class CitizenToolState : StateMachineBehaviour
    {
        [SerializeField] private CitizenTool tool;

        public CitizenTool Tool
        {
            get => tool;
            set => tool = value;
        }

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            CitizenTools tools = animator.GetComponent<CitizenTools>();
            if (tools != null)
            {
                tools.Begin(tool);
            }
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            CitizenTools tools = animator.GetComponent<CitizenTools>();
            if (tools != null)
            {
                tools.End(tool);
            }
        }
    }
}
