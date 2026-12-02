// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.Steering
{
    public sealed class FlowFieldGrid
    {
        private const ushort UnreachableCost = ushort.MaxValue;

        private readonly int _columns;
        private readonly int _rows;
        private readonly float _cellSize;
        private readonly Vector3 _origin;
        private readonly bool[] _blocked;
        private readonly ushort[] _integrationCost;
        private readonly Vector3[] _flowDirections;

        public int Columns => _columns;
        public int Rows => _rows;
        public float CellSize => _cellSize;

        public FlowFieldGrid(int columns, int rows, float cellSize, Vector3 origin)
        {
            _columns = Mathf.Max(2, columns);
            _rows = Mathf.Max(2, rows);
            _cellSize = Mathf.Max(0.25f, cellSize);
            _origin = origin;

            int total = _columns * _rows;
            _blocked = new bool[total];
            _integrationCost = new ushort[total];
            _flowDirections = new Vector3[total];
        }

        public void ClearBlocked()
        {
            for (int i = 0; i < _blocked.Length; i++)
            {
                _blocked[i] = false;
            }
        }

        public void SetBlocked(int col, int row, bool blocked)
        {
            if (!IsInside(col, row))
            {
                return;
            }

            _blocked[ToIndex(col, row)] = blocked;
        }

        public bool IsBlocked(int col, int row)
        {
            if (!IsInside(col, row))
            {
                return true;
            }

            return _blocked[ToIndex(col, row)];
        }

        public bool IsInside(int col, int row)
        {
            return col >= 0 && col < _columns && row >= 0 && row < _rows;
        }

        public int ToIndex(int col, int row)
        {
            return row * _columns + col;
        }

        public Vector3 GetCellCenter(int col, int row)
        {
            return new Vector3(
                _origin.x + (col + 0.5f) * _cellSize,
                0.04f,
                _origin.z + (row + 0.5f) * _cellSize
            );
        }

        public bool WorldToCell(Vector3 worldPos, out int col, out int row)
        {
            col = Mathf.FloorToInt((worldPos.x - _origin.x) / _cellSize);
            row = Mathf.FloorToInt((worldPos.z - _origin.z) / _cellSize);
            return IsInside(col, row);
        }

        public Vector3 SampleDirection(Vector3 worldPos)
        {
            if (!WorldToCell(worldPos, out int col, out int row))
            {
                return Vector3.zero;
            }

            return _flowDirections[ToIndex(col, row)];
        }

        public void Recalculate(Vector3 targetWorldPos)
        {
            for (int i = 0; i < _integrationCost.Length; i++)
            {
                _integrationCost[i] = UnreachableCost;
                _flowDirections[i] = Vector3.zero;
            }

            if (!WorldToCell(targetWorldPos, out int targetCol, out int targetRow))
            {
                return;
            }

            int targetIdx = ToIndex(targetCol, targetRow);
            if (_blocked[targetIdx])
            {
                return;
            }

            Queue<int> frontier = new Queue<int>();
            _integrationCost[targetIdx] = 0;
            frontier.Enqueue(targetIdx);

            int[] dCol = { 1, -1, 0, 0 };
            int[] dRow = { 0, 0, 1, -1 };

            while (frontier.Count > 0)
            {
                int currentIdx = frontier.Dequeue();
                int cCol = currentIdx % _columns;
                int cRow = currentIdx / _columns;
                ushort currentCost = _integrationCost[currentIdx];

                for (int dir = 0; dir < 4; dir++)
                {
                    int nCol = cCol + dCol[dir];
                    int nRow = cRow + dRow[dir];
                    if (!IsInside(nCol, nRow))
                    {
                        continue;
                    }

                    int nIdx = ToIndex(nCol, nRow);
                    if (_blocked[nIdx])
                    {
                        continue;
                    }

                    ushort nextCost = (ushort)Mathf.Min(UnreachableCost - 1, currentCost + 1);
                    if (nextCost < _integrationCost[nIdx])
                    {
                        _integrationCost[nIdx] = nextCost;
                        frontier.Enqueue(nIdx);
                    }
                }
            }

            int[] nCol8 = { 1, -1, 0, 0, 1, 1, -1, -1 };
            int[] nRow8 = { 0, 0, 1, -1, 1, -1, 1, -1 };

            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _columns; c++)
                {
                    int idx = ToIndex(c, r);
                    if (_blocked[idx] || _integrationCost[idx] == 0 || _integrationCost[idx] == UnreachableCost)
                    {
                        _flowDirections[idx] = Vector3.zero;
                        continue;
                    }

                    ushort bestCost = _integrationCost[idx];
                    int bestCol = c;
                    int bestRow = r;

                    for (int k = 0; k < 8; k++)
                    {
                        int nc = c + nCol8[k];
                        int nr = r + nRow8[k];
                        if (!IsInside(nc, nr))
                        {
                            continue;
                        }

                        int nIdx = ToIndex(nc, nr);
                        if (_blocked[nIdx])
                        {
                            continue;
                        }

                        if (k >= 4)
                        {
                            int adj1 = ToIndex(c + nCol8[k], r);
                            int adj2 = ToIndex(c, r + nRow8[k]);
                            if (_blocked[adj1] || _blocked[adj2])
                            {
                                continue;
                            }
                        }

                        ushort neighborCost = _integrationCost[nIdx];
                        if (neighborCost < bestCost)
                        {
                            bestCost = neighborCost;
                            bestCol = nc;
                            bestRow = nr;
                        }
                    }

                    if (bestCol != c || bestRow != r)
                    {
                        Vector3 dir = new Vector3(bestCol - c, 0f, bestRow - r).normalized;
                        _flowDirections[idx] = dir;
                    }
                    else
                    {
                        _flowDirections[idx] = Vector3.zero;
                    }
                }
            }
        }
    }
}