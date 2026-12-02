// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.GraphsAndMazes
{
    public sealed class AStarPathResult
    {
        public bool PathFound { get; }
        public int VisitedCount { get; }
        public float TotalPathCost { get; }
        public bool DiagonalsEnabled { get; }
        public IReadOnlyList<Vector2Int> OptimalPath { get; }

        private readonly float[,] _stepCosts;
        private readonly int[,] _visitOrder;
        private readonly HashSet<Vector2Int> _pathSet;

        public AStarPathResult(
            bool pathFound,
            int visitedCount,
            float totalPathCost,
            bool diagonalsEnabled,
            List<Vector2Int> optimalPath,
            float[,] stepCosts,
            int[,] visitOrder)
        {
            PathFound = pathFound;
            VisitedCount = visitedCount;
            TotalPathCost = totalPathCost;
            DiagonalsEnabled = diagonalsEnabled;
            OptimalPath = optimalPath;
            _stepCosts = stepCosts;
            _visitOrder = visitOrder;
            _pathSet = new HashSet<Vector2Int>(optimalPath);
        }

        public float GetStepCost(int x, int z)
        {
            if (_stepCosts == null) return 1f;
            if (x < 0 || z < 0 || x >= _stepCosts.GetLength(0) || z >= _stepCosts.GetLength(1)) return 1f;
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

    public static class AStarPathfinder
    {
        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        private static readonly Vector2Int[] DiagonalDirs =
        {
            new Vector2Int(1, 1),
            new Vector2Int(1, -1),
            new Vector2Int(-1, -1),
            new Vector2Int(-1, 1)
        };

        private const float CardinalCost = 1f;
        private const float DiagonalCost = 1.414f;

        public static AStarPathResult FindPath(MazeGridData maze, int heavyCost = 4, bool allowDiagonals = true)
        {
            if (maze == null)
            {
                return new AStarPathResult(false, 0, 0f, allowDiagonals, new List<Vector2Int>(), new float[0, 0], new int[0, 0]);
            }

            int size = maze.Size;
            float safeHeavyCost = Mathf.Max(2f, heavyCost);

            float[,] tileWeights = new float[size, size];
            float[,] gScore = new float[size, size];
            float[,] fScore = new float[size, size];
            int[,] visitOrder = new int[size, size];
            bool[,] closed = new bool[size, size];
            Vector2Int[,] parent = new Vector2Int[size, size];

            System.Random weightRng = new System.Random(maze.Seed ^ 0x27D4EB2D);

            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    MazeCellKind kind = maze.GetCell(x, z);
                    bool isHeavy = kind == MazeCellKind.Floor && weightRng.Next(100) < 22;
                    tileWeights[x, z] = isHeavy ? safeHeavyCost : CardinalCost;

                    gScore[x, z] = float.MaxValue;
                    fScore[x, z] = float.MaxValue;
                    visitOrder[x, z] = -1;
                    parent[x, z] = new Vector2Int(-1, -1);
                }
            }

            Vector2Int start = maze.StartCell;
            Vector2Int goal = maze.GoalCell;

            if (!IsWalkable(maze, start.x, start.y) || !IsWalkable(maze, goal.x, goal.y))
            {
                return new AStarPathResult(false, 0, 0f, allowDiagonals, new List<Vector2Int>(), tileWeights, visitOrder);
            }

            List<Vector2Int> open = new List<Vector2Int>();
            gScore[start.x, start.y] = 0f;
            fScore[start.x, start.y] = Heuristic(start, goal, allowDiagonals);
            open.Add(start);

            int visitedCount = 0;
            bool reachedGoal = false;

            while (open.Count > 0)
            {
                int bestIdx = 0;
                Vector2Int bestNode = open[0];
                float bestF = fScore[bestNode.x, bestNode.y];
                float bestH = Heuristic(bestNode, goal, allowDiagonals);

                for (int i = 1; i < open.Count; i++)
                {
                    Vector2Int candidate = open[i];
                    float cf = fScore[candidate.x, candidate.y];
                    float ch = Heuristic(candidate, goal, allowDiagonals);

                    if (cf < bestF || (Mathf.Approximately(cf, bestF) && ch < bestH))
                    {
                        bestF = cf;
                        bestH = ch;
                        bestNode = candidate;
                        bestIdx = i;
                    }
                }

                Vector2Int current = bestNode;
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

                    float stepCost = CardinalCost * tileWeights[nx, nz];
                    float tentativeG = gScore[current.x, current.y] + stepCost;

                    if (tentativeG < gScore[nx, nz])
                    {
                        Vector2Int next = new Vector2Int(nx, nz);
                        parent[nx, nz] = current;
                        gScore[nx, nz] = tentativeG;
                        fScore[nx, nz] = tentativeG + Heuristic(next, goal, allowDiagonals);

                        if (!open.Contains(next))
                        {
                            open.Add(next);
                        }
                    }
                }

                if (allowDiagonals)
                {
                    for (int i = 0; i < DiagonalDirs.Length; i++)
                    {
                        int dx = DiagonalDirs[i].x;
                        int dz = DiagonalDirs[i].y;
                        int nx = current.x + dx;
                        int nz = current.y + dz;

                        if (!IsWalkable(maze, nx, nz) || closed[nx, nz]) continue;

                        bool sideXWalkable = IsWalkable(maze, current.x + dx, current.y);
                        bool sideZWalkable = IsWalkable(maze, current.x, current.y + dz);
                        if (!sideXWalkable && !sideZWalkable) continue;

                        float stepCost = DiagonalCost * tileWeights[nx, nz];
                        float tentativeG = gScore[current.x, current.y] + stepCost;

                        if (tentativeG < gScore[nx, nz])
                        {
                            Vector2Int next = new Vector2Int(nx, nz);
                            parent[nx, nz] = current;
                            gScore[nx, nz] = tentativeG;
                            fScore[nx, nz] = tentativeG + Heuristic(next, goal, allowDiagonals);

                            if (!open.Contains(next))
                            {
                                open.Add(next);
                            }
                        }
                    }
                }
            }

            List<Vector2Int> path = new List<Vector2Int>();
            float totalCost = 0f;

            if (reachedGoal)
            {
                totalCost = gScore[goal.x, goal.y];
                Vector2Int trace = goal;
                while (trace.x >= 0 && trace.y >= 0)
                {
                    path.Add(trace);
                    if (trace == start) break;
                    trace = parent[trace.x, trace.y];
                }
                path.Reverse();
            }

            return new AStarPathResult(reachedGoal, visitedCount, totalCost, allowDiagonals, path, tileWeights, visitOrder);
        }

        private static float Heuristic(Vector2Int a, Vector2Int b, bool allowDiagonals)
        {
            int dx = Math.Abs(a.x - b.x);
            int dz = Math.Abs(a.y - b.y);

            if (!allowDiagonals)
            {
                return dx + dz;
            }

            int minD = Math.Min(dx, dz);
            int maxD = Math.Max(dx, dz);
            return DiagonalCost * minD + CardinalCost * (maxD - minD);
        }

        private static bool IsWalkable(MazeGridData maze, int x, int z)
        {
            if (x < 0 || z < 0 || x >= maze.Size || z >= maze.Size) return false;
            return maze.GetCell(x, z) != MazeCellKind.Wall;
        }
    }
}