using UnityEngine;

namespace Reclaim.Settlement.AI
{
    public enum CitizenTool
    {
        None,
        Axe,
        Hammer
    }

    /// <summary>
    /// Ferramentas que o modelo do morador traz presas na mão direita (machado e martelo).
    /// Ficam escondidas e só aparecem enquanto o Animator está num estado de ofício, pelo
    /// <see cref="CitizenToolState"/> desses estados. Conta entradas e saídas porque, quando o
    /// mesmo golpe é repetido, o estado novo entra antes de o antigo sair.
    /// </summary>
    public class CitizenTools : MonoBehaviour
    {
        [SerializeField] private GameObject axe;
        [SerializeField] private GameObject hammer;

        private int _axeUsers;
        private int _hammerUsers;

        public void Configure(GameObject axeObject, GameObject hammerObject)
        {
            axe = axeObject;
            hammer = hammerObject;
            Refresh();
        }

        private void Awake()
        {
            Refresh();
        }

        public void Begin(CitizenTool tool)
        {
            Count(tool, 1);
        }

        public void End(CitizenTool tool)
        {
            Count(tool, -1);
        }

        private void Count(CitizenTool tool, int delta)
        {
            if (tool == CitizenTool.Axe)
            {
                _axeUsers = Mathf.Max(0, _axeUsers + delta);
            }
            else if (tool == CitizenTool.Hammer)
            {
                _hammerUsers = Mathf.Max(0, _hammerUsers + delta);
            }

            Refresh();
        }

        private void Refresh()
        {
            if (axe != null)
            {
                axe.SetActive(_axeUsers > 0);
            }

            if (hammer != null)
            {
                hammer.SetActive(_hammerUsers > 0);
            }
        }
    }
}
