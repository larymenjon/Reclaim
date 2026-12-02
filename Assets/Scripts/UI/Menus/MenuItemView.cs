using System;
using Reclaim.UI.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Reclaim.UI.Menus
{
    /// <summary>
    /// Item do menu principal (componente "Item de menu" do Figma). Estados Padrão e Ativo;
    /// desabilitado fica apagado e não aceita foco. Quem decide qual item está ativo é o MainMenuView.
    /// </summary>
    public class MenuItemView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private HudTheme theme;
        [SerializeField] private Image highlight;
        [SerializeField] private Image accentBar;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text detail;
        [SerializeField, Range(0f, 1f)] private float disabledAlpha = 0.35f;
        [SerializeField] private UnityEvent onConfirm = new UnityEvent();

        private bool _interactable = true;
        private bool _active;

        public event Action<MenuItemView> Hovered;
        public event Action<MenuItemView> Clicked;

        public bool Interactable => _interactable;

        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            Refresh();
        }

        public void SetDetail(string text)
        {
            if (detail == null)
            {
                return;
            }

            detail.text = text;
            detail.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void SetActive(bool active)
        {
            _active = active && _interactable;
            Refresh();
        }

        public void Confirm()
        {
            if (_interactable)
            {
                onConfirm.Invoke();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_interactable)
            {
                Hovered?.Invoke(this);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_interactable && eventData.button == PointerEventData.InputButton.Left)
            {
                Clicked?.Invoke(this);
            }
        }

        private void Refresh()
        {
            if (highlight != null)
            {
                highlight.enabled = _active;
            }

            if (accentBar != null)
            {
                accentBar.enabled = _active;
            }

            if (label != null && theme != null)
            {
                Color color = _active ? theme.TextPrimary : theme.TextSecondary;
                color.a = _interactable ? 1f : disabledAlpha;
                label.color = color;
            }
        }
    }
}
