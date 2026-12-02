using System.Collections.Generic;
using Reclaim.Grid;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Cemitério do acampamento. Cada morte vira um túmulo em fileiras, num canto fixo perto do
    /// acampamento. O túmulo ocupa a célula do grid para ninguém construir em cima dele.
    /// </summary>
    public class Cemetery
    {
        private const int GravesPerRow = 6;
        private const float ColumnSpacing = 2f;
        private const float RowSpacing = 2.6f;
        private const int MaxSlotSearch = 400;

        private readonly Transform _root;
        private readonly Vector3 _origin;
        private readonly Vector3 _right;
        private readonly Vector3 _back;
        private readonly GameObject _gravePrefab;
        private readonly GridManager _grid;
        private readonly List<Vector3> _graves = new List<Vector3>();
        private int _nextSlot;

        public IReadOnlyList<Vector3> Graves => _graves;
        public Vector3 Origin => _origin;

        public Cemetery(Transform parent, Vector3 campCenter, float distance, GameObject gravePrefab, GridManager grid)
        {
            Vector3 direction = new Vector3(1f, 0f, -1f).normalized;
            _origin = WorldGround.Snap(campCenter + direction * distance);
            _right = Vector3.Cross(Vector3.up, direction).normalized;
            _back = direction;
            _gravePrefab = gravePrefab;
            _grid = grid;

            _root = new GameObject("Cemiterio").transform;
            _root.SetParent(parent, false);
            _root.position = _origin;
        }

        /// <summary>Ergue um túmulo e devolve onde ele ficou.</summary>
        public Vector3 AddGrave(string label)
        {
            Vector3 position = NextFreeSlot();
            Quaternion rotation = Quaternion.LookRotation(-_back);

            GameObject grave = _gravePrefab != null ? Object.Instantiate(_gravePrefab) : PlaceholderFactory.CreateGrave();
            grave.name = "Tumulo_" + label;
            grave.transform.SetParent(_root, false);
            grave.transform.SetPositionAndRotation(position, rotation);

            if (_grid != null && _grid.TryWorldToGrid(position, out GridCoordinate cell))
            {
                _grid.SetOccupancy(cell, OccupancyType.Building, grave);
            }

            _graves.Add(position);
            return position;
        }

        private Vector3 NextFreeSlot()
        {
            for (int attempt = 0; attempt < MaxSlotSearch; attempt++)
            {
                int slot = _nextSlot++;
                int row = slot / GravesPerRow;
                int column = slot % GravesPerRow;
                Vector3 candidate = _origin
                                    + _right * ((column - (GravesPerRow - 1) * 0.5f) * ColumnSpacing)
                                    + _back * (row * RowSpacing);
                candidate = WorldGround.Snap(candidate);

                if (_grid == null || !_grid.TryWorldToGrid(candidate, out GridCoordinate cell) || _grid.IsCellBuildable(cell))
                {
                    return candidate;
                }
            }

            return WorldGround.Snap(_origin);
        }
    }
}
