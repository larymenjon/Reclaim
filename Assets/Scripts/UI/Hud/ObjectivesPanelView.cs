using Reclaim.Settlement;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reclaim.UI.Hud
{
    /// <summary>
    /// Pendências do começo da partida no estilo da HUD: cabeçalho com o total concluído, uma linha por pendência
    /// (caixa marcada, texto e contagem) e a dica embaixo. Os dados vêm do StartingObjectives.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class ObjectivesPanelView : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Row
        {
            public GameObject Root;
            public Image Box;
            public Image Check;
            public TMP_Text Label;
            public TMP_Text Count;
        }

        [SerializeField] private HudTheme theme;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private Row[] rows = new Row[0];
        [SerializeField] private TMP_Text hintText;

        private StartingObjectives _objectives;

        private void Awake()
        {
            // Avisa antes da colônia nascer, para o painel simples antigo não ser criado.
            StartingObjectives.ExternalView = true;
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            StartingObjectives.Activated += Attach;
            if (StartingObjectives.Active != null)
            {
                Attach(StartingObjectives.Active);
            }
        }

        private void OnDisable()
        {
            StartingObjectives.Activated -= Attach;
            Detach();
        }

        private void OnDestroy()
        {
            StartingObjectives.ExternalView = false;
        }

        private void Attach(StartingObjectives objectives)
        {
            Detach();
            _objectives = objectives;
            _objectives.Changed += Refresh;
            Refresh();
        }

        private void Detach()
        {
            if (_objectives != null)
            {
                _objectives.Changed -= Refresh;
                _objectives = null;
            }
        }

        private void Refresh()
        {
            bool visible = _objectives != null && _objectives.IsVisible;
            panel.SetActive(visible);
            if (!visible)
            {
                return;
            }

            int done = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                bool used = i < _objectives.Lines.Count;
                row.Root.SetActive(used);
                if (!used)
                {
                    continue;
                }

                StartingObjectives.Line line = _objectives.Lines[i];
                done += line.Done ? 1 : 0;
                row.Label.text = line.Label;
                row.Count.text = $"{line.Current}/{line.Target}";
                row.Check.enabled = line.Done;
                row.Box.color = line.Done ? theme.Good : theme.Border;
                row.Label.color = line.Done ? theme.TextTertiary : theme.TextPrimary;
                row.Count.color = line.Done ? theme.Good : theme.TextSecondary;
            }

            totalText.text = $"{done}/{_objectives.Lines.Count}";
            totalText.color = _objectives.IsComplete ? theme.Good : theme.TextTertiary;
            hintText.text = _objectives.IsComplete ? StartingObjectives.DoneMessage : StartingObjectives.Hint;
            hintText.color = _objectives.IsComplete ? theme.Good : theme.TextTertiary;
        }
    }
}
