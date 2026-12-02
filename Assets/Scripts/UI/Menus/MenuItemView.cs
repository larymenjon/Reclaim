using System;
using Reclaim.UI.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Reclaim.UI.Menus
{
    /// <summary>
    /// Item do menu principal (componente "Item de menu" do Figma). Estados Padrão, Ativo e Desabilitado:
    /// o Ativo ganha a barra laranja à esquerda, o gradiente e o texto primário.
    /// </summary>
    public class MenuItemView : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text detail;
        [SerializeField] private Image accentBar;
        [SerializeField] private Image highlight;
        [SerializeField] private HudTheme theme;

        public event Action<MenuItemView> Hovered;

        public Button Button => button;
        public bool IsInteractable => button != null && button.interactable && gameObject.activeInHierarchy;

        public void SetInteractable(bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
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

        public void SetActiveState(bool active)
        {
            bool interactable = button == null || button.interactable;
            if (accentBar != null)
            {
                accentBar.enabled = active;
            }

            if (highlight != null)
            {
                highlight.enabled = active;
            }

            if (label != null && theme != null)
            {
                label.color = !interactable ? WithAlpha(theme.TextTertiary, 0.5f) : active ? theme.TextPrimary : theme.TextSecondary;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (IsInteractable)
            {
                Hovered?.Invoke(this);
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (IsInteractable)
            {
                Hovered?.Invoke(this);
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
