// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.GraphsAndMazes
{
    public enum MazeCellKind
    {
        Wall = 0,
        Floor = 1,
        Start = 2,
        Goal = 3
    }

    public sealed class MazeGridData
    {
        public int Size { get; }
        public int Seed { get; }
        public Vector2Int StartCell { get; }
        public Vector2Int GoalCell { get; }
        private readonly MazeCellKind[,] _cells;

        public MazeGridData(int size, int seed, MazeCellKind[,] cells, Vector2Int startCell, Vector2Int goalCell)
        {
            Size = size;
            Seed = seed;
            _cells = cells;
            StartCell = startCell;
            GoalCell = goalCell;
        }

        public MazeCellKind GetCell(int x, int z)
        {
            if (x < 0 || z < 0 || x >= Size || z >= Size) return MazeCellKind.Wall;
            return _cells[x, z];
        }
    }

    public static class MazeGridGenerator
    {
        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        public static MazeGridData Generate(int size, int seed)
        {
            int oddSize = Mathf.Max(5, size | 1);
            MazeCellKind[,] grid = new MazeCellKind[oddSize, oddSize];

            for (int x = 0; x < oddSize; x++)
            {
                for (int z = 0; z < oddSize; z++)
                {
                    grid[x, z] = MazeCellKind.Wall;
                }
            }

            System.Random rng = new System.Random(seed);
            Vector2Int start = new Vector2Int(1, 1);
            grid[start.x, start.y] = MazeCellKind.Floor;

            Stack<Vector2Int> stack = new Stack<Vector2Int>();
            stack.Push(start);

            while (stack.Count > 0)
            {
                Vector2Int current = stack.Peek();
                List<Vector2Int> unvisitedDirs = new List<Vector2Int>(4);

                for (int i = 0; i < CardinalDirs.Length; i++)
                {
                    Vector2Int dir = CardinalDirs[i];
                    int nx = current.x + dir.x * 2;
                    int nz = current.y + dir.y * 2;

                    if (nx > 0 && nz > 0 && nx < oddSize - 1 && nz < oddSize - 1 && grid[nx, nz] == MazeCellKind.Wall)
                    {
                        unvisitedDirs.Add(dir);
                    }
                }

                if (unvisitedDirs.Count > 0)
                {
                    Vector2Int chosenDir = unvisitedDirs[rng.Next(unvisitedDirs.Count)];
                    int wx = current.x + chosenDir.x;
                    int wz = current.y + chosenDir.y;
                    int nx = current.x + chosenDir.x * 2;
                    int nz = current.y + chosenDir.y * 2;

                    grid[wx, wz] = MazeCellKind.Floor;
                    grid[nx, nz] = MazeCellKind.Floor;
                    stack.Push(new Vector2Int(nx, nz));
                }
                else
                {
                    stack.Pop();
                }
            }

            Vector2Int goal = new Vector2Int(oddSize - 2, oddSize - 2);
            grid[goal.x, goal.y] = MazeCellKind.Floor;
            grid[start.x, start.y] = MazeCellKind.Start;
            grid[goal.x, goal.y] = MazeCellKind.Goal;

            return new MazeGridData(oddSize, seed, grid, start, goal);
        }
    }
}