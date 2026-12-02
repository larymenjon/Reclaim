using Reclaim.Flow;
using Reclaim.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Reclaim.UI.Menus
{
    /// <summary>
    /// Menu principal do redesign (tela 01 do Figma). Liga cada item às ações do MenuManager,
    /// mantém um item Ativo (mouse ou setas) e confirma com Enter.
    /// Continuar e Carregar ficam desabilitados enquanto não existir save.
    /// Opções e Créditos ficam desabilitados até as telas 05 entrarem no jogo.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] private MenuManager menuManager;

        [Header("Itens, de cima para baixo")]
        [SerializeField] private MenuItemView continueItem;
        [SerializeField] private MenuItemView newGameItem;
        [SerializeField] private MenuItemView loadItem;
        [SerializeField] private MenuItemView optionsItem;
        [SerializeField] private MenuItemView creditsItem;
        [SerializeField] private MenuItemView exitItem;

        private MenuItemView[] _items;
        private int _activeIndex = -1;

        private void Start()
        {
            _items = new[] { continueItem, newGameItem, loadItem, optionsItem, creditsItem, exitItem };

            bool hasSave = menuManager != null && menuManager.HasSaveData;
            if (continueItem != null)
            {
                continueItem.SetInteractable(hasSave);
                continueItem.SetDetail(hasSave ? NewGameSettings.CityName : string.Empty);
            }

            if (loadItem != null) loadItem.SetInteractable(hasSave);
            if (optionsItem != null) optionsItem.SetInteractable(false);
            if (creditsItem != null) creditsItem.SetInteractable(false);

            Bind(continueItem, () => menuManager.LoadGame());
            Bind(newGameItem, () => menuManager.NewGame());
            Bind(loadItem, () => menuManager.LoadGame());
            Bind(exitItem, () => menuManager.ExitGame());

            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i] != null)
                {
                    _items[i].Hovered += SetActive;
                }
            }

            SetActive(FirstInteractable());
        }

        private void OnDestroy()
        {
            if (_items == null)
            {
                return;
            }

            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i] != null)
                {
                    _items[i].Hovered -= SetActive;
                }
            }
        }

        private void Update()
        {
            if (_items == null)
            {
                return;
            }

            if (PointerInput.KeyPressedThisFrame(Key.DownArrow)) Step(1);
            if (PointerInput.KeyPressedThisFrame(Key.UpArrow)) Step(-1);

            bool confirm = PointerInput.KeyPressedThisFrame(Key.Enter) || PointerInput.KeyPressedThisFrame(Key.NumpadEnter);
            if (confirm && _activeIndex >= 0 && _items[_activeIndex] != null && _items[_activeIndex].IsInteractable)
            {
                _items[_activeIndex].Button.onClick.Invoke();
            }
        }

        private void Bind(MenuItemView item, UnityEngine.Events.UnityAction action)
        {
            if (item != null && item.Button != null && menuManager != null)
            {
                item.Button.onClick.AddListener(action);
            }
        }

        private void Step(int direction)
        {
            int count = _items.Length;
            int index = _activeIndex;
            for (int tries = 0; tries < count; tries++)
            {
                index = (index + direction + count) % count;
                if (_items[index] != null && _items[index].IsInteractable)
                {
                    SetActive(_items[index]);
                    return;
                }
            }
        }

        private MenuItemView FirstInteractable()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i] != null && _items[i].IsInteractable)
                {
                    return _items[i];
                }
            }

            return null;
        }

        private void SetActive(MenuItemView active)
        {
            _activeIndex = System.Array.IndexOf(_items, active);
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i] != null)
                {
                    _items[i].SetActiveState(_items[i] == active);
                }
            }
        }
    }
}
