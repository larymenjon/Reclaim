using TMPro;
using UnityEngine;

namespace Reclaim.UI.Hud
{
    /// <summary>
    /// Cores, fontes e formas da HUD para peças criadas por código fora do Canvas (rótulos sobre obras, por exemplo).
    /// Fica na raiz da HUD do redesign; quem precisa lê HudStyle.Current e, se for nulo, usa o próprio padrão.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class HudStyle : MonoBehaviour
    {
        [SerializeField] private HudTheme theme;
        [SerializeField] private TMP_FontAsset semiBold;
        [SerializeField] private TMP_FontAsset bold;
        [SerializeField] private Sprite border;
        [SerializeField] private Sprite white;

        public static HudStyle Current { get; private set; }

        public HudTheme Theme => theme;
        public TMP_FontAsset SemiBold => semiBold;
        public TMP_FontAsset Bold => bold;
        public Sprite Border => border;
        public Sprite White => white;

        private void Awake()
        {
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}
