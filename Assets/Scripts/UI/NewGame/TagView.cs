using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>Etiqueta de bônus ou penalidade: borda e texto na mesma cor.</summary>
    public class TagView : MonoBehaviour
    {
        [SerializeField] private Image border;
        [SerializeField] private TMP_Text text;

        public void Show(string value, Color color)
        {
            text.text = value;
            text.color = color;
            border.color = color;
        }
    }
}
