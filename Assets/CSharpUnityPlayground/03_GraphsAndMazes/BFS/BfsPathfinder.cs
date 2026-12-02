// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.GraphsAndMazes
{
    public sealed class BfsPathResult
    {
        public bool PathFound { get; }
        public int VisitedCount { get; }
        public IReadOnlyList<Vector2Int> ShortestPath { get; }
        private readonly int[,] _visitOrder;
        private readonly HashSet<Vector2Int> _pathSet;

        public BfsPathResult(
            bool pathFound,
            int visitedCount,
            List<Vector2Int> shortestPath,
            int[,] visitOrder)
        {
            PathFound = pathFound;
            VisitedCount = visitedCount;
            ShortestPath = shortestPath;
            _visitOrder = visitOrder;
            _pathSet = new HashSet<Vector2Int>(shortestPath);
        }

        public bool WasVisited(int x, int z)
        {
            if (_visitOrder == null) return false;
            if (x < 0 || z < 0 || x >= _visitOrder.GetLength(0) || z >= _visitOrder.GetLength(1)) return false;
            return _visitOrder[x, z] >= 0;
        }

        public int GetVisitStep(int x, int z)
        {
            if (_visitOrder == null) return -1;
            if (x < 0 || z < 0 || x >= _visitOrder.GetLength(0) || z >= _visitOrder.GetLength(1)) return -1;
            return _visitOrder[x, z];
        }

        public bool IsInShortestPath(int x, int z)
        {
            return _pathSet.Contains(new Vector2Int(x, z));
        }
    }

    public static class BfsPathfinder
    {
        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        public static BfsPathResult FindShortestPath(MazeGridData maze)
        {
            if (maze == null)
            {
                return new BfsPathResult(false, 0, new List<Vector2Int>(), new int[0, 0]);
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
                return new BfsPathResult(false, 0, new List<Vector2Int>(), visitOrder);
            }

            Queue<Vector2Int> frontier = new Queue<Vector2Int>();
            int stepCounter = 0;
            visitOrder[start.x, start.y] = stepCounter++;
            frontier.Enqueue(start);

            bool reachedGoal = false;

            while (frontier.Count > 0)
            {
                Vector2Int current = frontier.Dequeue();
                if (current == goal)
                {
                    reachedGoal = true;
                    break;
                }

                for (int i = 0; i < CardinalDirs.Length; i++)
                {
                    int nx = current.x + CardinalDirs[i].x;
                    int nz = current.y + CardinalDirs[i].y;

                    if (IsWalkable(maze, nx, nz) && visitOrder[nx, nz] == -1)
                    {
                        Vector2Int next = new Vector2Int(nx, nz);
                        visitOrder[nx, nz] = stepCounter++;
                        parent[nx, nz] = current;
                        frontier.Enqueue(next);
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

            return new BfsPathResult(reachedGoal, stepCounter, path, visitOrder);
        }

        private static bool IsWalkable(MazeGridData maze, int x, int z)
        {
            if (x < 0 || z < 0 || x >= maze.Size || z >= maze.Size) return false;
            return maze.GetCell(x, z) != MazeCellKind.Wall;
        }
    }
}