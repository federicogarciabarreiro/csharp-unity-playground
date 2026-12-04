// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.GraphsAndMazes;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.AI
{
    public enum PathAlgorithmKind
    {
        AStar = 0,
        Dijkstra = 1
    }

    public sealed class BoardMazePathAdapter : MonoBehaviour
    {
        [Header("Configuración del Tablero y Laberinto")]
        [SerializeField] private Transform boardOrigin;
        [SerializeField] private float cellSize = 1.0f;
        [SerializeField] private float wallHeight = 0.8f;
        [SerializeField] private int mazeSize = 11;
        [SerializeField] private int initialSeed = 42;
        [SerializeField] private GameObject wallPrefab;
        [SerializeField] private Transform mazeContainer;

        [Header("Algoritmo Activo")]
        [SerializeField] private PathAlgorithmKind activeAlgorithm = PathAlgorithmKind.AStar;
        [SerializeField] private bool allowDiagonalsInAStar = false;
        [SerializeField] private int heavyCost = 4;

        private MazeGridData _currentMaze;
        private readonly List<GameObject> _spawnedWalls = new List<GameObject>();

        public PathAlgorithmKind ActiveAlgorithm => activeAlgorithm;
        public int LastVisitedCount { get; private set; }
        public float LastTotalCost { get; private set; }
        public int CurrentSeed { get; private set; }

        private void Awake()
        {
            if (boardOrigin == null) boardOrigin = transform;
            if (mazeContainer == null) mazeContainer = transform;
            GenerateMaze(initialSeed);
        }

        public void SetAlgorithm(PathAlgorithmKind algorithm)
        {
            activeAlgorithm = algorithm;
        }

        public void ToggleAlgorithm()
        {
            activeAlgorithm = activeAlgorithm == PathAlgorithmKind.AStar
                ? PathAlgorithmKind.Dijkstra
                : PathAlgorithmKind.AStar;
        }

        public void GenerateMaze(int seed)
        {
            CurrentSeed = seed;
            ClearWalls();

            _currentMaze = MazeGridGenerator.Generate(mazeSize, seed);
            if (_currentMaze == null || wallPrefab == null) return;

            for (int x = 0; x < _currentMaze.Size; x++)
            {
                for (int z = 0; z < _currentMaze.Size; z++)
                {
                    if (_currentMaze.GetCell(x, z) == MazeCellKind.Wall)
                    {
                        Vector3 pos = CellToWorld(x, z, wallHeight * 0.5f);
                        GameObject wall = Instantiate(wallPrefab, pos, Quaternion.identity, mazeContainer);
                        wall.transform.localScale = new Vector3(cellSize * 0.95f, wallHeight, cellSize * 0.95f);
                        _spawnedWalls.Add(wall);
                    }
                }
            }
        }

        public void ClearWalls()
        {
            for (int i = 0; i < _spawnedWalls.Count; i++)
            {
                if (_spawnedWalls[i] != null)
                {
                    Destroy(_spawnedWalls[i]);
                }
            }
            _spawnedWalls.Clear();
        }

        public List<Vector3> ComputeWorldPath(Vector3 startWorld, Vector3 goalWorld, float flightY)
        {
            var waypoints = new List<Vector3>();
            if (_currentMaze == null)
            {
                waypoints.Add(new Vector3(goalWorld.x, flightY, goalWorld.z));
                return waypoints;
            }

            Vector2Int startCell = WorldToCell(startWorld);
            Vector2Int goalCell = WorldToCell(goalWorld);

            startCell = FindNearestWalkable(startCell);
            goalCell = FindNearestWalkable(goalCell);

            MazeGridData queryMaze = new MazeGridData(
                _currentMaze.Size,
                _currentMaze.Seed,
                BuildQueryGrid(startCell, goalCell),
                startCell,
                goalCell);

            IReadOnlyList<Vector2Int> gridPath;

            if (activeAlgorithm == PathAlgorithmKind.Dijkstra)
            {
                DijkstraPathResult res = DijkstraPathfinder.FindLowestCostPath(queryMaze, heavyCost);
                LastVisitedCount = res.VisitedCount;
                LastTotalCost = res.TotalPathCost;
                gridPath = res.OptimalPath;
            }
            else
            {
                AStarPathResult res = AStarPathfinder.FindPath(queryMaze, heavyCost, allowDiagonalsInAStar);
                LastVisitedCount = res.VisitedCount;
                LastTotalCost = res.TotalPathCost;
                gridPath = res.OptimalPath;
            }

            if (gridPath != null && gridPath.Count > 0)
            {
                for (int i = 0; i < gridPath.Count; i++)
                {
                    Vector3 wp = CellToWorld(gridPath[i].x, gridPath[i].y, flightY);
                    waypoints.Add(wp);
                }
            }

            waypoints.Add(new Vector3(goalWorld.x, flightY, goalWorld.z));
            return waypoints;
        }

        public Vector3 CellToWorld(int x, int z, float y)
        {
            Vector3 origin = boardOrigin != null ? boardOrigin.position : Vector3.zero;
            return new Vector3(origin.x + x * cellSize, y, origin.z + z * cellSize);
        }

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            Vector3 origin = boardOrigin != null ? boardOrigin.position : Vector3.zero;
            int maxIdx = Mathf.Max(0, (_currentMaze != null ? _currentMaze.Size : mazeSize) - 1);
            int cx = Mathf.Clamp(Mathf.RoundToInt((worldPos.x - origin.x) / Mathf.Max(0.01f, cellSize)), 0, maxIdx);
            int cz = Mathf.Clamp(Mathf.RoundToInt((worldPos.z - origin.z) / Mathf.Max(0.01f, cellSize)), 0, maxIdx);
            return new Vector2Int(cx, cz);
        }

        private MazeCellKind[,] BuildQueryGrid(Vector2Int start, Vector2Int goal)
        {
            int size = _currentMaze.Size;
            var grid = new MazeCellKind[size, size];
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    grid[x, z] = _currentMaze.GetCell(x, z);
                }
            }
            grid[start.x, start.y] = MazeCellKind.Start;
            grid[goal.x, goal.y] = MazeCellKind.Goal;
            return grid;
        }

        private Vector2Int FindNearestWalkable(Vector2Int candidate)
        {
            if (_currentMaze == null) return candidate;
            if (_currentMaze.GetCell(candidate.x, candidate.y) != MazeCellKind.Wall) return candidate;

            int size = _currentMaze.Size;
            for (int radius = 1; radius < size; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dz = -radius; dz <= radius; dz++)
                    {
                        int nx = candidate.x + dx;
                        int nz = candidate.y + dz;
                        if (nx >= 0 && nz >= 0 && nx < size && nz < size &&
                            _currentMaze.GetCell(nx, nz) != MazeCellKind.Wall)
                        {
                            return new Vector2Int(nx, nz);
                        }
                    }
                }
            }
            return candidate;
        }
    }
}