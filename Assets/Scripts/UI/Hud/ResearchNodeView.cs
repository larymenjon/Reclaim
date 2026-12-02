using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.Hud
{
    /// <summary>Peças de um cartão da árvore de pesquisa ("Nó de pesquisa" do Figma). A janela clona o modelo e preenche.</summary>
    public class ResearchNodeView : MonoBehaviour
    {
        public Image Background;
        public Image Border;
        public CanvasGroup Group;
        public Button Button;
        public TMP_Text Tier;
        public Image Icon;
        public TMP_Text Name;
        public TMP_Text Detail;
        public GameObject Bar;
        public RectTransform BarFill;
        public TMP_Text Progress;
        public LayoutElement Layout;
    }
}
