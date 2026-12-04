using System.Collections.Generic;
using Reclaim.Grid;
using UnityEngine;

namespace Reclaim.Settlement
{
    /// <summary>
    /// Mato, arbusto ou outro enfeite do cenário. Não ocupa célula do grid: quando uma construção
    /// é colocada por cima, ele some.
    /// </summary>
    public class Decoration : MonoBehaviour
    {
        private static readonly List<Decoration> All = new List<Decoration>();
        private static readonly HashSet<GridCoordinate> Cells = new HashSet<GridCoordinate>();

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        /// <summary>Remove os enfeites que estão dentro das células.</summary>
        public static void ClearInside(GridManager grid, IReadOnlyList<GridCoordinate> cells)
        {
            if (grid == null || cells == null || cells.Count == 0)
            {
                return;
            }

            Cells.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                Cells.Add(cells[i]);
            }

            for (int i = All.Count - 1; i >= 0; i--)
            {
                Decoration decoration = All[i];
                if (grid.TryWorldToGrid(decoration.transform.position, out GridCoordinate cell) && Cells.Contains(cell))
                {
                    Destroy(decoration.gameObject);
                }
            }
        }
    }
}
