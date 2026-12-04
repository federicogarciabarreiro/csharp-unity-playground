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
        [Header("Anclaje y Dimensiones de Grilla")]
        [SerializeField] private Transform gridCenter;
        [SerializeField][Min(1)] private int gridCells = 10;
        [SerializeField][Min(0.0001f)] private float cellSize = 1.0f;
        [SerializeField] private float surfaceOffset = 0.1f;
        [SerializeField] private Vector2 gridOffset = Vector2.zero;

        [Header("Visualización de Grilla")]
        [SerializeField] private bool showGridOnGui = true;
        [SerializeField] private bool showGridGizmos = true;
        [SerializeField] private float dropZoneRadiusCells = 2f;
        [SerializeField] private Color gridLineColor = new Color(0.2f, 0.9f, 1f, 0.85f);
        [SerializeField] private Color dropZoneColor = new Color(0.2f, 1f, 0.4f, 0.95f);

        [Header("Laberinto y Prefabs")]
        [SerializeField] private float wallHeight = 0.8f;
        [SerializeField] private int initialSeed = 42;
        [SerializeField] private GameObject wallPrefab;
        [SerializeField] private Transform mazeContainer;

        [Header("Algoritmo Activo")]
        [SerializeField] private PathAlgorithmKind activeAlgorithm = PathAlgorithmKind.AStar;
        [SerializeField] private bool allowDiagonalsInAStar = false;
        [SerializeField] private int heavyCost = 4;

        private MazeGridData _currentMaze;
        private readonly List<GameObject> _spawnedWalls = new List<GameObject>();
        private Texture2D _pixelTex;

        public Transform CenterAnchor => gridCenter != null ? gridCenter : transform;
        public int GridCells => Mathf.Max(1, gridCells);
        public float EffectiveStep => Mathf.Max(0.0001f, cellSize);
        public float SurfaceOffset => surfaceOffset;
        public Vector2 GridOffset => gridOffset;
        public float GridCenterCoord => (GridCells - 1) * 0.5f;
        public Vector3 GridCenterWorld => CenterAnchor.TransformPoint(GridToAnchorLocal(GridCenterCoord, GridCenterCoord));

        public PathAlgorithmKind ActiveAlgorithm => activeAlgorithm;
        public int CurrentSeed { get; private set; }

        private void Awake()
        {
            if (gridCenter == null) gridCenter = transform;
            if (mazeContainer == null) mazeContainer = transform;

            _pixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _pixelTex.SetPixel(0, 0, Color.white);
            _pixelTex.Apply();

            GenerateMaze(initialSeed);
        }

        private void OnDestroy()
        {
            if (_pixelTex != null)
            {
                Destroy(_pixelTex);
                _pixelTex = null;
            }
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

            _currentMaze = MazeGridGenerator.Generate(GridCells, seed);
            if (_currentMaze == null || wallPrefab == null) return;

            float step = EffectiveStep;

            for (int x = 0; x < _currentMaze.Size; x++)
            {
                for (int z = 0; z < _currentMaze.Size; z++)
                {
                    if (_currentMaze.GetCell(x, z) == MazeCellKind.Wall)
                    {
                        Vector3 pos = CellToWorld(x, z, wallHeight * 0.5f);
                        GameObject wall = Instantiate(wallPrefab, pos, CenterAnchor.rotation, mazeContainer);
                        wall.transform.localScale = new Vector3(step * 0.95f, wallHeight, step * 0.95f);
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
                gridPath = res.OptimalPath;
            }
            else
            {
                AStarPathResult res = AStarPathfinder.FindPath(queryMaze, heavyCost, allowDiagonalsInAStar);
                gridPath = res.OptimalPath;
            }

            if (gridPath != null && gridPath.Count > 0)
            {
                for (int i = 0; i < gridPath.Count; i++)
                {
                    Vector3 wp = CellToWorld(gridPath[i].x, gridPath[i].y, 0f);
                    wp.y = flightY;
                    waypoints.Add(wp);
                }
            }

            waypoints.Add(new Vector3(goalWorld.x, flightY, goalWorld.z));
            return waypoints;
        }

        public Vector3 CellToWorld(int x, int z, float localYOffset = 0f)
        {
            float step = EffectiveStep;
            Vector3 localPos = new Vector3(
                gridOffset.x + x * step,
                surfaceOffset + localYOffset,
                gridOffset.y + z * step);
            return CenterAnchor.TransformPoint(localPos);
        }

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            int maxIdx = Mathf.Max(0, (_currentMaze != null ? _currentMaze.Size : GridCells) - 1);
            float step = EffectiveStep;

            Vector3 local = CenterAnchor.InverseTransformPoint(worldPos);
            int cx = Mathf.Clamp(Mathf.RoundToInt((local.x - gridOffset.x) / step), 0, maxIdx);
            int cz = Mathf.Clamp(Mathf.RoundToInt((local.z - gridOffset.y) / step), 0, maxIdx);
            return new Vector2Int(cx, cz);
        }

        public Vector3 GetRandomGridWorldPosition()
        {
            float minRadiusSqr = dropZoneRadiusCells * dropZoneRadiusCells;
            Transform anchor = CenterAnchor;
            float maxCoord = Mathf.Max(0, GridCells - 1);
            float center = GridCenterCoord;

            for (int i = 0; i < 20; i++)
            {
                float gx = Random.Range(0f, maxCoord);
                float gz = Random.Range(0f, maxCoord);
                float dx = gx - center;
                float dz = gz - center;
                if ((dx * dx + dz * dz) >= minRadiusSqr)
                {
                    return anchor.TransformPoint(GridToAnchorLocal(gx, gz));
                }
            }

            return anchor.TransformPoint(GridToAnchorLocal(0f, 0f));
        }

        private Vector3 GridToAnchorLocal(float gx, float gz)
        {
            float step = EffectiveStep;
            return new Vector3(gridOffset.x + gx * step, surfaceOffset, gridOffset.y + gz * step);
        }

        private void OnGUI()
        {
            if (!showGridOnGui || _pixelTex == null) return;
            if (Event.current.type != EventType.Repaint) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            int cells = GridCells;
            float maxCoord = Mathf.Max(0, cells - 1);

            for (int i = 0; i < cells; i++)
            {
                DrawGridLine(cam, i, 0f, i, maxCoord, gridLineColor, 1.5f);
                DrawGridLine(cam, 0f, i, maxCoord, i, gridLineColor, 1.5f);
            }
            DrawGridLine(cam, maxCoord, 0f, maxCoord, maxCoord, gridLineColor, 2f);
            DrawGridLine(cam, 0f, maxCoord, maxCoord, maxCoord, gridLineColor, 2f);

            const int segments = 24;
            float center = GridCenterCoord;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;

                float x0 = center + Mathf.Cos(a0) * dropZoneRadiusCells;
                float z0 = center + Mathf.Sin(a0) * dropZoneRadiusCells;
                float x1 = center + Mathf.Cos(a1) * dropZoneRadiusCells;
                float z1 = center + Mathf.Sin(a1) * dropZoneRadiusCells;

                DrawGridLine(cam, x0, z0, x1, z1, dropZoneColor, 2f);
            }
        }

        private void OnDrawGizmos()
        {
            if (!showGridGizmos) return;

            Transform anchor = CenterAnchor;
            int cells = GridCells;
            float maxCoord = Mathf.Max(0, cells - 1);

            Gizmos.color = gridLineColor;
            for (int i = 0; i < cells; i++)
            {
                Gizmos.DrawLine(
                    anchor.TransformPoint(GridToAnchorLocal(i, 0f)),
                    anchor.TransformPoint(GridToAnchorLocal(i, maxCoord)));
                Gizmos.DrawLine(
                    anchor.TransformPoint(GridToAnchorLocal(0f, i)),
                    anchor.TransformPoint(GridToAnchorLocal(maxCoord, i)));
            }
            Gizmos.DrawLine(
                anchor.TransformPoint(GridToAnchorLocal(maxCoord, 0f)),
                anchor.TransformPoint(GridToAnchorLocal(maxCoord, maxCoord)));
            Gizmos.DrawLine(
                anchor.TransformPoint(GridToAnchorLocal(0f, maxCoord)),
                anchor.TransformPoint(GridToAnchorLocal(maxCoord, maxCoord)));

            Gizmos.color = dropZoneColor;
            float center = GridCenterCoord;
            Gizmos.DrawSphere(anchor.TransformPoint(GridToAnchorLocal(center, center)), 0.08f);

            const int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p0 = anchor.TransformPoint(GridToAnchorLocal(
                    center + Mathf.Cos(a0) * dropZoneRadiusCells,
                    center + Mathf.Sin(a0) * dropZoneRadiusCells));
                Vector3 p1 = anchor.TransformPoint(GridToAnchorLocal(
                    center + Mathf.Cos(a1) * dropZoneRadiusCells,
                    center + Mathf.Sin(a1) * dropZoneRadiusCells));
                Gizmos.DrawLine(p0, p1);
            }
        }

        private void DrawGridLine(Camera cam, float gx0, float gz0, float gx1, float gz1, Color color, float thickness)
        {
            Vector3 w0 = CenterAnchor.TransformPoint(GridToAnchorLocal(gx0, gz0));
            Vector3 w1 = CenterAnchor.TransformPoint(GridToAnchorLocal(gx1, gz1));

            Vector3 s0 = cam.WorldToScreenPoint(w0);
            Vector3 s1 = cam.WorldToScreenPoint(w1);

            if (s0.z <= 0f || s1.z <= 0f) return;

            Vector2 p0 = new Vector2(s0.x, Screen.height - s0.y);
            Vector2 p1 = new Vector2(s1.x, Screen.height - s1.y);

            Vector2 diff = p1 - p0;
            float len = diff.magnitude;
            if (len < 0.5f) return;

            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            Color prevColor = GUI.color;
            GUI.color = color;

            Matrix4x4 prevMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, p0);
            GUI.DrawTexture(new Rect(p0.x, p0.y - thickness * 0.5f, len, thickness), _pixelTex);
            GUI.matrix = prevMatrix;

            GUI.color = prevColor;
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