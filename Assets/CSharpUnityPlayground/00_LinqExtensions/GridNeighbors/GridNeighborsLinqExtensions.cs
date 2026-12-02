// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CSharpUnityPlayground.LinqExtensions
{
    public static class GridNeighborsLinqExtensions
    {
        /// <summary>
        /// Convierte una posición de mundo a coordenadas de grilla (col, row)
        /// respecto a un centro, tamaño de celda y límites opcionales.
        /// </summary>
        public static Vector2Int ToGridCoordinates(
            this Vector3 worldPosition,
            Vector3 gridOrigin,
            float cellSize,
            int columns = int.MaxValue,
            int rows = int.MaxValue)
        {
            float safeCellSize = Mathf.Max(0.0001f, cellSize);
            Vector3 local = worldPosition - gridOrigin;

            int col = Mathf.RoundToInt(local.x / safeCellSize);
            int row = Mathf.RoundToInt(-local.z / safeCellSize);

            if (columns != int.MaxValue && rows != int.MaxValue)
            {
                col += columns / 2;
                row += rows / 2;
                col = Mathf.Clamp(col, 0, Math.Max(0, columns - 1));
                row = Mathf.Clamp(row, 0, Math.Max(0, rows - 1));
            }

            return new Vector2Int(col, row);
        }

        /// <summary>
        /// Devuelve las coordenadas vecinas válidas dentro de una grilla [0..columns-1, 0..rows-1].
        /// </summary>
        public static IEnumerable<Vector2Int> GetNeighbors(
            this Vector2Int cell,
            int columns,
            int rows,
            bool includeDiagonals = false)
        {
            if (columns <= 0 || rows <= 0)
                yield break;

            for (int dRow = -1; dRow <= 1; dRow++)
            {
                for (int dCol = -1; dCol <= 1; dCol++)
                {
                    if (dRow == 0 && dCol == 0)
                        continue;

                    if (!includeDiagonals && dRow != 0 && dCol != 0)
                        continue;

                    int nCol = cell.x + dCol;
                    int nRow = cell.y + dRow;

                    if (nCol >= 0 && nCol < columns && nRow >= 0 && nRow < rows)
                    {
                        yield return new Vector2Int(nCol, nRow);
                    }
                }
            }
        }

        /// <summary>
        /// Filtra elementos de una secuencia que ocupan alguna de las celdas vecinas indicadas.
        /// </summary>
        public static IEnumerable<T> WhereInCells<T>(
            this IEnumerable<T> source,
            IEnumerable<Vector2Int> targetCells,
            Func<T, Vector2Int> cellSelector)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (targetCells == null)
                throw new ArgumentNullException(nameof(targetCells));
            if (cellSelector == null)
                throw new ArgumentNullException(nameof(cellSelector));

            HashSet<Vector2Int> cellSet = targetCells.ToHashSet();
            return source.Where(item => item != null && cellSet.Contains(cellSelector(item)));
        }
    }
}