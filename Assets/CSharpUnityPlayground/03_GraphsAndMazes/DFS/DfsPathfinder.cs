// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.GraphsAndMazes
{
    public sealed class DfsPathResult
    {
        public bool PathFound { get; }
        public int VisitedCount { get; }
        public IReadOnlyList<Vector2Int> FoundPath { get; }
        private readonly int[,] _visitOrder;
        private readonly HashSet<Vector2Int> _pathSet;

        public DfsPathResult(
            bool pathFound,
            int visitedCount,
            List<Vector2Int> foundPath,
            int[,] visitOrder)
        {
            PathFound = pathFound;
            VisitedCount = visitedCount;
            FoundPath = foundPath;
            _visitOrder = visitOrder;
            _pathSet = new HashSet<Vector2Int>(foundPath);
        }

        public int GetVisitStep(int x, int z)
        {
            if (_visitOrder == null) return -1;
            if (x < 0 || z < 0 || x >= _visitOrder.GetLength(0) || z >= _visitOrder.GetLength(1)) return -1;
            return _visitOrder[x, z];
        }

        public bool IsInFoundPath(int x, int z)
        {
            return _pathSet.Contains(new Vector2Int(x, z));
        }
    }

    public static class DfsPathfinder
    {
        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        public static DfsPathResult FindPath(MazeGridData maze)
        {
            if (maze == null)
            {
                return new DfsPathResult(false, 0, new List<Vector2Int>(), new int[0, 0]);
            }

            int size = maze.Size;
            int[,] visitOrder = new int[size, size];
            Vector2Int[,] parent = new Vector2Int[size, size];

            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    visitOrder[x, z] = -1;
                    parent[x, z] = new Vector2Int(-1, -1);
                }
            }

            Vector2Int start = maze.StartCell;
            Vector2Int goal = maze.GoalCell;

            if (!IsWalkable(maze, start.x, start.y) || !IsWalkable(maze, goal.x, goal.y))
            {
                return new DfsPathResult(false, 0, new List<Vector2Int>(), visitOrder);
            }

            Stack<Vector2Int> stack = new Stack<Vector2Int>();
            int stepCounter = 0;
            visitOrder[start.x, start.y] = stepCounter++;
            stack.Push(start);

            bool reachedGoal = false;

            while (stack.Count > 0)
            {
                Vector2Int current = stack.Pop();
                if (current == goal)
                {
                    reachedGoal = true;
                    break;
                }

                for (int i = CardinalDirs.Length - 1; i >= 0; i--)
                {
                    int nx = current.x + CardinalDirs[i].x;
                    int nz = current.y + CardinalDirs[i].y;

                    if (IsWalkable(maze, nx, nz) && visitOrder[nx, nz] == -1)
                    {
                        Vector2Int next = new Vector2Int(nx, nz);
                        visitOrder[nx, nz] = stepCounter++;
                        parent[nx, nz] = current;
                        stack.Push(next);
                    }
                }
            }

            List<Vector2Int> path = new List<Vector2Int>();
            if (reachedGoal)
            {
                Vector2Int trace = goal;
                while (trace.x >= 0 && trace.y >= 0)
                {
                    path.Add(trace);
                    if (trace == start) break;
                    trace = parent[trace.x, trace.y];
                }
                path.Reverse();
            }

            return new DfsPathResult(reachedGoal, stepCounter, path, visitOrder);
        }

        private static bool IsWalkable(MazeGridData maze, int x, int z)
        {
            if (x < 0 || z < 0 || x >= maze.Size || z >= maze.Size) return false;
            return maze.GetCell(x, z) != MazeCellKind.Wall;
        }
    }
}