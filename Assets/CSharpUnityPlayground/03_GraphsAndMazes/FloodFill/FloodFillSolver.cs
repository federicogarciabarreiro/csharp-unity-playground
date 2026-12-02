// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.GraphsAndMazes
{
    public sealed class FloodFillResult
    {
        public int ReachableCount { get; }
        public int MaxStepWave { get; }
        private readonly int[,] _waveDistances;

        public FloodFillResult(int size, int[,] waveDistances, int reachableCount, int maxStepWave)
        {
            _waveDistances = waveDistances;
            ReachableCount = reachableCount;
            MaxStepWave = maxStepWave;
        }

        public int GetWaveAt(int x, int z)
        {
            if (_waveDistances == null) return -1;
            if (x < 0 || z < 0 || x >= _waveDistances.GetLength(0) || z >= _waveDistances.GetLength(1)) return -1;
            return _waveDistances[x, z];
        }
    }

    public static class FloodFillSolver
    {
        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        public static FloodFillResult ComputeFromStart(MazeGridData maze)
        {
            if (maze == null) return new FloodFillResult(0, new int[0, 0], 0, 0);

            int size = maze.Size;
            int[,] waves = new int[size, size];
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    waves[x, z] = -1;
                }
            }

            Vector2Int start = maze.StartCell;
            if (!IsWalkable(maze, start.x, start.y))
            {
                return new FloodFillResult(size, waves, 0, 0);
            }

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            waves[start.x, start.y] = 0;
            queue.Enqueue(start);

            int reachableCount = 0;
            int maxWave = 0;

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                int currentWave = waves[current.x, current.y];
                reachableCount++;
                if (currentWave > maxWave) maxWave = currentWave;

                for (int i = 0; i < Dirs.Length; i++)
                {
                    int nx = current.x + Dirs[i].x;
                    int nz = current.y + Dirs[i].y;

                    if (IsWalkable(maze, nx, nz) && waves[nx, nz] == -1)
                    {
                        waves[nx, nz] = currentWave + 1;
                        queue.Enqueue(new Vector2Int(nx, nz));
                    }
                }
            }

            return new FloodFillResult(size, waves, reachableCount, maxWave);
        }

        private static bool IsWalkable(MazeGridData maze, int x, int z)
        {
            if (x < 0 || z < 0 || x >= maze.Size || z >= maze.Size) return false;
            return maze.GetCell(x, z) != MazeCellKind.Wall;
        }
    }
}