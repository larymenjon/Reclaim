using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.NewGame
{
    /// <summary>Bandeira da colônia: tecido na cor escolhida e símbolo na cor que combina com ela.</summary>
    public class FlagView : MonoBehaviour
    {
        [SerializeField] private Image cloth;
        [SerializeField] private Image symbol;

        public void Show(NewGameDraft draft)
        {
            cloth.color = draft.Catalog.FlagColor(draft.FlagColor);
            symbol.sprite = draft.Catalog.FlagSymbol(draft.FlagSymbol);
            symbol.color = draft.Catalog.FlagSymbolColor(draft.FlagColor);
            symbol.enabled = symbol.sprite != null;
        }
    }
}
