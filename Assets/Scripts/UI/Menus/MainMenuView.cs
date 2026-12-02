using Reclaim.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Reclaim.UI.Menus
{
    /// <summary>
    /// Navegação do menu principal: o mouse ou as setas escolhem o item Ativo, Enter ou clique confirmam.
    /// Continuar e Carregar ficam desabilitados sem save; Continuar mostra o resumo do último save.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] private MenuManager manager;
        [SerializeField] private MenuItemView continueItem;
        [SerializeField] private MenuItemView loadItem;
        [Tooltip("Todos os itens, de cima para baixo, incluindo o Continuar.")]
        [SerializeField] private MenuItemView[] items;

        private int _activeIndex = -1;

        private void Start()
        {
            if (manager == null || items == null || items.Length == 0)
            {
                Debug.LogWarning("[MainMenuView] MenuManager ou itens não configurados.", this);
                enabled = false;
                return;
            }

            if (continueItem != null)
            {
                continueItem.SetInteractable(manager.HasSaveData);
                continueItem.SetDetail(manager.SaveSummary);
            }

            if (loadItem != null)
            {
                loadItem.SetInteractable(manager.HasSaveData);
            }

            for (int i = 0; i < items.Length; i++)
            {
                items[i].Hovered += Activate;
                items[i].Clicked += Confirm;
            }

            SetActive(NextInteractable(-1, 1));
        }

        private void OnDestroy()
        {
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null)
                {
                    items[i].Hovered -= Activate;
                    items[i].Clicked -= Confirm;
                }
            }
        }

        private void Update()
        {
            if (PointerInput.KeyPressedThisFrame(Key.DownArrow) || PointerInput.KeyPressedThisFrame(Key.S))
            {
                SetActive(NextInteractable(_activeIndex, 1));
            }
            else if (PointerInput.KeyPressedThisFrame(Key.UpArrow) || PointerInput.KeyPressedThisFrame(Key.W))
            {
                SetActive(NextInteractable(_activeIndex, -1));
            }
            else if ((PointerInput.KeyPressedThisFrame(Key.Enter) || PointerInput.KeyPressedThisFrame(Key.NumpadEnter))
                && _activeIndex >= 0)
            {
                items[_activeIndex].Confirm();
            }
        }

        private void Activate(MenuItemView item) => SetActive(System.Array.IndexOf(items, item));

        private void Confirm(MenuItemView item)
        {
            Activate(item);
            item.Confirm();
        }

        private void SetActive(int index)
        {
            if (index < 0)
            {
                return;
            }

            _activeIndex = index;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].SetActive(i == _activeIndex);
            }
        }

        /// <summary>Próximo item habilitado na direção dada, dando a volta na lista.</summary>
        private int NextInteractable(int from, int direction)
        {
            for (int step = 1; step <= items.Length; step++)
            {
                int index = ((from + direction * step) % items.Length + items.Length) % items.Length;
                if (items[index].Interactable)
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
