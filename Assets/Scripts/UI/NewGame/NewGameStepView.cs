using UnityEngine;

namespace Reclaim.UI.NewGame
{
    /// <summary>Um passo do assistente de Novo Jogo (Líder, Colônia, Mapa, Dificuldade).</summary>
    public abstract class NewGameStepView : MonoBehaviour
    {
        protected NewGameDraft Draft { get; private set; }

        public void Bind(NewGameDraft draft)
        {
            Draft = draft;
            OnBind();
            Refresh();
        }

        /// <summary>Redesenha o passo a partir do rascunho. Chamado a cada mudança.</summary>
        public abstract void Refresh();

        /// <summary>Teclas próprias do passo enquanto ele está aberto.</summary>
        public virtual void HandleKeyboard()
        {
        }

        protected virtual void OnBind()
        {
        }
    }
}
