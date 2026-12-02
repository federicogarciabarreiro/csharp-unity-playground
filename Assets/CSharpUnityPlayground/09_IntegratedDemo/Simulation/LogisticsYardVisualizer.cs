// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.IntegratedDemo.Agents;
using CSharpUnityPlayground.IntegratedDemo.Data;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Simulation
{
    public sealed class LogisticsYardVisualizer : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private LogisticsSimulationController simulationController;
        [SerializeField] private List<LogisticsDroneAgent> drones = new();

        [Header("Visualización en escena")]
        [SerializeField] private bool drawSceneGizmos = true;
        [SerializeField] private bool spawnRuntimeTileCubes = true;
        [SerializeField] private float tileHeight = 0.08f;

        [Header("Debug en Consola")]
        [SerializeField] private bool enableConsoleLogs = true;
        [SerializeField, Min(0.1f)] private float logIntervalSeconds = 1f;

        private readonly Dictionary<Vector2Int, Renderer> _cellRenderers = new();
        private Transform _tilesRoot;
        private bool _builtVisuals;
        private float _debugLogTimer;

        private void Start()
        {
            if (spawnRuntimeTileCubes && simulationController != null && simulationController.Grid != null)
            {
                BuildTileVisuals();
            }

            if (enableConsoleLogs)
            {
                LogSimulationDebug();
            }
        }

        private void Update()
        {
            if (!_builtVisuals && spawnRuntimeTileCubes && simulationController != null && simulationController.Grid != null)
            {
                BuildTileVisuals();
            }

            if (_builtVisuals && simulationController != null && simulationController.Grid != null)
            {
                RefreshTileColors();
            }

            if (enableConsoleLogs)
            {
                _debugLogTimer += Time.deltaTime;
                if (_debugLogTimer >= logIntervalSeconds)
                {
                    _debugLogTimer = 0f;
                    LogSimulationDebug();
                }
            }
        }

        private void LogSimulationDebug()
        {
            if (simulationController == null)
            {
                Debug.LogWarning("[YardVisualizer] simulationController no asignado.", this);
                return;
            }

            Debug.Log(
                $"[YardVisualizer] Running={simulationController.IsRunning} | " +
                $"Tick={simulationController.CurrentTick} | " +
                $"Entregas={simulationController.CompletedDeliveries} | " +
                $"Drones={drones.Count}",
                this);

            for (int i = 0; i < drones.Count; i++)
            {
                LogisticsDroneAgent d = drones[i];
                if (d == null)
                {
                    Debug.LogWarning($"[YardVisualizer] Drone en slot {i} es null.", this);
                    continue;
                }

                Debug.Log(
                    $"[Drone#{d.DroneIndex}] Estado={d.State} | Bat={d.Battery:0.0} | " +
                    $"Target={d.TargetCell} | Pos=({d.transform.position.x:0.2f}, {d.transform.position.z:0.2f})",
                    d);
            }
        }

        private void BuildTileVisuals()
        {
            LogisticsGridModel grid = simulationController.Grid;
            float cellSize = simulationController.CellSize;

            if (_tilesRoot == null)
            {
                GameObject rootObj = new("YardTiles_Runtime");
                rootObj.transform.SetParent(transform, worldPositionStays: false);
                _tilesRoot = rootObj.transform;
            }

            _cellRenderers.Clear();

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Vector2Int coord = new(x, y);
                    GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    quad.name = $"Cell_{x}_{y}";
                    quad.transform.SetParent(_tilesRoot, worldPositionStays: false);

                    float inset = 0.06f;
                    quad.transform.localScale = new Vector3(
                        Mathf.Max(0.1f, cellSize - inset),
                        tileHeight,
                        Mathf.Max(0.1f, cellSize - inset));

                    Vector3 center = grid.CellToWorldCenter(coord, cellSize, -tileHeight * 0.5f);
                    quad.transform.position = center;

                    Collider col = quad.GetComponent<Collider>();
                    if (col != null)
                    {
                        Destroy(col);
                    }

                    Renderer rend = quad.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        _cellRenderers[coord] = rend;
                    }
                }
            }

            _builtVisuals = true;
            RefreshTileColors();
        }

        private void RefreshTileColors()
        {
            LogisticsGridModel grid = simulationController.Grid;

            foreach (KeyValuePair<Vector2Int, Renderer> kvp in _cellRenderers)
            {
                if (kvp.Value == null)
                {
                    continue;
                }

                LogisticsCellType type = grid.GetCell(kvp.Key);
                Color color = GetColorForCell(type, grid);
                kvp.Value.sharedMaterial.color = color;
            }
        }

        private static Color GetColorForCell(LogisticsCellType type, LogisticsGridModel grid)
        {
            return type switch
            {
                LogisticsCellType.Wall => new Color(0.22f, 0.22f, 0.26f),
                LogisticsCellType.Pickup => new Color(0.18f, 0.65f, 0.95f),
                LogisticsCellType.Dropoff => new Color(0.20f, 0.80f, 0.40f),
                LogisticsCellType.Charger => new Color(0.95f, 0.78f, 0.18f),
                LogisticsCellType.Gate1 => grid.IsGateOpen(GateId.Gate1)
                    ? new Color(0.55f, 0.85f, 0.75f)
                    : new Color(0.88f, 0.25f, 0.25f),
                LogisticsCellType.Gate2 => grid.IsGateOpen(GateId.Gate2)
                    ? new Color(0.55f, 0.85f, 0.75f)
                    : new Color(0.88f, 0.25f, 0.25f),
                LogisticsCellType.Gate3 => grid.IsGateOpen(GateId.Gate3)
                    ? new Color(0.55f, 0.85f, 0.75f)
                    : new Color(0.88f, 0.25f, 0.25f),
                _ => new Color(0.35f, 0.37f, 0.40f)
            };
        }

        private void OnDrawGizmos()
        {
            if (!drawSceneGizmos || simulationController == null || simulationController.Grid == null)
            {
                return;
            }

            LogisticsGridModel grid = simulationController.Grid;
            float cellSize = simulationController.CellSize;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Vector2Int coord = new(x, y);
                    Vector3 center = grid.CellToWorldCenter(coord, cellSize, 0.05f);
                    Gizmos.color = GetColorForCell(grid.GetCell(coord), grid);
                    Gizmos.DrawWireCube(center, new Vector3(cellSize * 0.9f, 0.05f, cellSize * 0.9f));
                }
            }

            foreach (LogisticsDroneAgent drone in drones)
            {
                if (drone == null)
                {
                    continue;
                }

                Vector3 targetWorld = grid.CellToWorldCenter(drone.TargetCell, cellSize, 0.35f);
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(drone.transform.position, targetWorld);
                Gizmos.DrawWireSphere(targetWorld, 0.22f);
            }
        }
    }
}