// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.GraphsAndMazes
{
    public sealed class DijkstraPathResult
    {
        public bool PathFound { get; }
        public int VisitedCount { get; }
        public int TotalPathCost { get; }
        public IReadOnlyList<Vector2Int> OptimalPath { get; }

        private readonly int[,] _stepCosts;
        private readonly int[,] _visitOrder;
        private readonly HashSet<Vector2Int> _pathSet;

        public DijkstraPathResult(
            bool pathFound,
            int visitedCount,
            int totalPathCost,
            List<Vector2Int> optimalPath,
            int[,] stepCosts,
            int[,] visitOrder)
        {
            PathFound = pathFound;
            VisitedCount = visitedCount;
            TotalPathCost = totalPathCost;
            OptimalPath = optimalPath;
            _stepCosts = stepCosts;
            _visitOrder = visitOrder;
            _pathSet = new HashSet<Vector2Int>(optimalPath);
        }

        public int GetStepCost(int x, int z)
        {
            if (_stepCosts == null) return 1;
            if (x < 0 || z < 0 || x >= _stepCosts.GetLength(0) || z >= _stepCosts.GetLength(1)) return 1;
            return _stepCosts[x, z];
        }

        public int GetVisitStep(int x, int z)
        {
            if (_visitOrder == null) return -1;
            if (x < 0 || z < 0 || x >= _visitOrder.GetLength(0) || z >= _visitOrder.GetLength(1)) return -1;
            return _visitOrder[x, z];
        }

        public bool IsInOptimalPath(int x, int z)
        {
            return _pathSet.Contains(new Vector2Int(x, z));
        }
    }

    public static class DijkstraPathfinder
    {
        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        public static DijkstraPathResult FindLowestCostPath(MazeGridData maze, int heavyCost = 4)
        {
            if (maze == null)
            {
                return new DijkstraPathResult(false, 0, 0, new List<Vector2Int>(), new int[0, 0], new int[0, 0]);
            }

            int size = maze.Size;
            int safeHeavyCost = Mathf.Max(2, heavyCost);

            int[,] stepCosts = new int[size, size];
            int[,] dist = new int[size, size];
            int[,] visitOrder = new int[size, size];
            bool[,] closed = new bool[size, size];
            Vector2Int[,] parent = new Vector2Int[size, size];

            System.Random weightRng = new System.Random(maze.Seed ^ 0x27D4EB2D);

            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    MazeCellKind kind = maze.GetCell(x, z);
                    bool isHeavy = kind == MazeCellKind.Floor && weightRng.Next(100) < 28;
                    stepCosts[x, z] = isHeavy ? safeHeavyCost : 1;

                    dist[x, z] = int.MaxValue;
                    visitOrder[x, z] = -1;
                    parent[x, z] = new Vector2Int(-1, -1);
                }
            }

            Vector2Int start = maze.StartCell;
            Vector2Int goal = maze.GoalCell;

            if (!IsWalkable(maze, start.x, start.y) || !IsWalkable(maze, goal.x, goal.y))
            {
                return new DijkstraPathResult(false, 0, 0, new List<Vector2Int>(), stepCosts, visitOrder);
            }

            List<Vector2Int> open = new List<Vector2Int>();
            dist[start.x, start.y] = 0;
            open.Add(start);

            int visitedCount = 0;
            bool reachedGoal = false;

            while (open.Count > 0)
            {
                int bestIdx = 0;
                int bestCost = dist[open[0].x, open[0].y];

                for (int i = 1; i < open.Count; i++)
                {
                    Vector2Int candidate = open[i];
                    int c = dist[candidate.x, candidate.y];
                    if (c < bestCost)
                    {
                        bestCost = c;
                        bestIdx = i;
                    }
                }

                Vector2Int current = open[bestIdx];
                open.RemoveAt(bestIdx);

                if (closed[current.x, current.y]) continue;
                closed[current.x, current.y] = true;
                visitOrder[current.x, current.y] = visitedCount++;

                if (current == goal)
                {
                    reachedGoal = true;
                    break;
                }

                for (int i = 0; i < CardinalDirs.Length; i++)
                {
                    int nx = current.x + CardinalDirs[i].x;
                    int nz = current.y + CardinalDirs[i].y;

                    if (!IsWalkable(maze, nx, nz) || closed[nx, nz]) continue;

                    int newCost = dist[current.x, current.y] + stepCosts[nx, nz];
                    if (newCost < dist[nx, nz])
                    {
                        dist[nx, nz] = newCost;
                        parent[nx, nz] = current;

                        Vector2Int next = new Vector2Int(nx, nz);
                        if (!open.Contains(next))
                        {
                            open.Add(next);
                        }
                    }
                }
            }

            List<Vector2Int> path = new List<Vector2Int>();
            int totalCost = 0;

            if (reachedGoal)
            {
                totalCost = dist[goal.x, goal.y];
                Vector2Int trace = goal;
                while (trace.x >= 0 && trace.y >= 0)
                {
                    path.Add(trace);
                    if (trace == start) break;
                    trace = parent[trace.x, trace.y];
                }
                path.Reverse();
            }

            return new DijkstraPathResult(reachedGoal, visitedCount, totalCost, path, stepCosts, visitOrder);
        }

        private static bool IsWalkable(MazeGridData maze, int x, int z)
        {
            if (x < 0 || z < 0 || x >= maze.Size || z >= maze.Size) return false;
            return maze.GetCell(x, z) != MazeCellKind.Wall;
        }
    }
}