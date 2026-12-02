// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.IntegratedDemo.CommandsAndHistory;
using CSharpUnityPlayground.IntegratedDemo.Data;
using CSharpUnityPlayground.IntegratedDemo.Simulation;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Agents
{
    public enum DroneWorkState
    {
        SeekingPickup = 0,
        Delivering = 1,
        Recharging = 2,
        Disabled = 3
    }

    public sealed class LogisticsDroneAgent : MonoBehaviour, ILogisticsDroneRuntime
    {
        private readonly struct AStarNode
        {
            public readonly Vector2Int Coord;
            public readonly int GCost;
            public readonly int FCost;

            public AStarNode(Vector2Int coord, int gCost, int fCost)
            {
                Coord = coord;
                GCost = gCost;
                FCost = fCost;
            }
        }

        private static readonly Vector2Int[] CardinalDirections =
        {
            new(1, 0),
            new(-1, 0),
            new(0, 1),
            new(0, -1)
        };

        [Header("Identidad y referencias")]
        [SerializeField, Min(0)] private int droneIndex;
        [SerializeField] private DroneConfigFlyweight config;
        [SerializeField] private LogisticsSimulationController simulationController;

        private readonly List<Vector2Int> _currentPath = new();
        private int _pathIndex;
        private DroneWorkState _state = DroneWorkState.SeekingPickup;
        private float _battery = 100f;
        private int _pickupCursor;
        private int _dropoffCursor;

        public int DroneIndex => droneIndex;
        public Vector3 WorldPosition => transform.position;
        public float Battery => _battery;
        public bool CarryingPackage => _state == DroneWorkState.Delivering;
        public Vector2Int TargetCell { get; private set; }
        public DroneWorkState State => _state;

        public void ResetForShift(Vector3 startWorldPos, float maxBattery, LogisticsGridModel grid)
        {
            transform.position = startWorldPos;
            _battery = maxBattery;
            _state = DroneWorkState.SeekingPickup;
            _currentPath.Clear();
            _pathIndex = 0;
            AssignObjectiveAndPath(grid, forceNewObjective: true);
        }

        public void NotifyGridChanged(LogisticsGridModel grid)
        {
            if (_state == DroneWorkState.Disabled || grid == null)
            {
                return;
            }

            Vector2Int currentCell = grid.WorldToCell(transform.position, GetCellSize());
            if (!IsPathStillValid(grid, currentCell))
            {
                RebuildPathToCurrentTarget(grid, currentCell);
            }
        }

        public void ApplyBatteryDelta(float delta)
        {
            float maxBattery = config != null ? config.MaxBattery : 100f;
            _battery = Mathf.Clamp(_battery + delta, 0f, maxBattery);

            if (_battery <= 0.01f)
            {
                _battery = 0f;
                _state = DroneWorkState.Disabled;
                _currentPath.Clear();
                return;
            }

            float threshold = config != null ? config.LowBatteryThreshold : 25f;
            if (_battery <= threshold && _state != DroneWorkState.Recharging)
            {
                _state = DroneWorkState.Recharging;
                LogisticsGridModel grid = simulationController != null ? simulationController.Grid : null;
                if (grid != null)
                {
                    AssignChargerTarget(grid);
                }
            }
        }

        public void SetBatteryDirect(float battery)
        {
            float maxBattery = config != null ? config.MaxBattery : 100f;
            _battery = Mathf.Clamp(battery, 0f, maxBattery);

            if (_battery > 0.01f && _state == DroneWorkState.Disabled)
            {
                _state = DroneWorkState.SeekingPickup;
                LogisticsGridModel grid = simulationController != null ? simulationController.Grid : null;
                if (grid != null)
                {
                    AssignObjectiveAndPath(grid, forceNewObjective: true);
                }
            }
        }

        public void ApplySnapshot(DroneSnapshotData snapshot, LogisticsGridModel grid)
        {
            transform.position = snapshot.WorldPosition;
            _battery = snapshot.Battery;
            TargetCell = snapshot.TargetCell;

            if (_battery <= 0.01f)
            {
                _state = DroneWorkState.Disabled;
                _currentPath.Clear();
                return;
            }

            _state = snapshot.CarryingPackage ? DroneWorkState.Delivering : DroneWorkState.SeekingPickup;
            if (grid != null && TargetCell != Vector2Int.zero)
            {
                Vector2Int currentCell = grid.WorldToCell(transform.position, GetCellSize());
                RebuildPathToCurrentTarget(grid, currentCell);
            }
        }

        public void SimulationTick(
            float deltaTime,
            LogisticsGridModel grid,
            float drainPerTick,
            float rechargePerTick,
            float lowBatteryThreshold)
        {
            if (grid == null || _state == DroneWorkState.Disabled)
            {
                return;
            }

            float maxBattery = config != null ? config.MaxBattery : 100f;
            Vector2Int currentCell = grid.WorldToCell(transform.position, GetCellSize());

            if (_state == DroneWorkState.Recharging)
            {
                if (currentCell == TargetCell)
                {
                    _battery = Mathf.Min(maxBattery, _battery + rechargePerTick);
                    if (_battery >= maxBattery * 0.95f)
                    {
                        _battery = maxBattery;
                        _state = DroneWorkState.SeekingPickup;
                        AssignObjectiveAndPath(grid, forceNewObjective: true);
                    }

                    return;
                }
            }
            else
            {
                _battery = Mathf.Max(0f, _battery - drainPerTick);
                if (_battery <= 0.01f)
                {
                    _battery = 0f;
                    _state = DroneWorkState.Disabled;
                    _currentPath.Clear();
                    return;
                }

                if (_battery <= lowBatteryThreshold)
                {
                    _state = DroneWorkState.Recharging;
                    AssignChargerTarget(grid);
                }
            }

            if (_currentPath.Count == 0 || _pathIndex >= _currentPath.Count)
            {
                RebuildPathToCurrentTarget(grid, currentCell);
            }

            MoveAlongPath(deltaTime, grid);
            HandleCellArrival(grid);
        }

        private void MoveAlongPath(float deltaTime, LogisticsGridModel grid)
        {
            if (_pathIndex < 0 || _pathIndex >= _currentPath.Count)
            {
                return;
            }

            float cellSize = GetCellSize();
            float speed = config != null ? config.MoveSpeed : 4f;
            float reachDist = config != null ? config.WaypointReachDistance : 0.15f;
            float avoidanceRadius = config != null ? config.ObstacleAvoidanceRadius : 1.1f;

            Vector3 targetPos = grid.CellToWorldCenter(_currentPath[_pathIndex], cellSize, transform.position.y);
            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude <= reachDist)
            {
                transform.position = new Vector3(targetPos.x, transform.position.y, targetPos.z);
                _pathIndex++;
                return;
            }

            Vector3 desiredDir = toTarget.normalized;
            Vector3 avoidanceOffset = ComputeAvoidanceOffset(desiredDir, avoidanceRadius);
            Vector3 moveDir = (desiredDir + avoidanceOffset).normalized;

            transform.position += moveDir * (speed * deltaTime);
            if (moveDir.sqrMagnitude > 0.0001f)
            {
                transform.forward = moveDir;
            }
        }

        private Vector3 ComputeAvoidanceOffset(Vector3 desiredDir, float radius)
        {
            LogisticsDroneAgent[] allDrones = FindObjectsByType<LogisticsDroneAgent>(FindObjectsSortMode.None);
            Vector3 push = Vector3.zero;

            for (int i = 0; i < allDrones.Length; i++)
            {
                LogisticsDroneAgent other = allDrones[i];
                if (other == null || other == this || other._state == DroneWorkState.Disabled)
                {
                    continue;
                }

                Vector3 delta = transform.position - other.transform.position;
                delta.y = 0f;
                float dist = delta.magnitude;
                if (dist > 0.001f && dist < radius)
                {
                    Vector3 away = delta / dist;
                    float weight = (radius - dist) / radius;
                    if (Vector3.Dot(desiredDir, -away) > 0.25f)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, desiredDir).normalized;
                        push += (away * 0.7f + side * 0.5f) * weight;
                    }
                }
            }

            return push;
        }

        private void HandleCellArrival(LogisticsGridModel grid)
        {
            Vector2Int cell = grid.WorldToCell(transform.position, GetCellSize());
            if (cell != TargetCell)
            {
                return;
            }

            if (_state == DroneWorkState.SeekingPickup)
            {
                _state = DroneWorkState.Delivering;
                AssignDropoffTarget(grid, cell);
            }
            else if (_state == DroneWorkState.Delivering)
            {
                if (simulationController != null)
                {
                    simulationController.RegisterCompletedDelivery();
                }

                _state = DroneWorkState.SeekingPickup;
                AssignPickupTarget(grid, cell);
            }
        }

        private void AssignObjectiveAndPath(LogisticsGridModel grid, bool forceNewObjective)
        {
            Vector2Int currentCell = grid.WorldToCell(transform.position, GetCellSize());
            if (forceNewObjective || TargetCell == Vector2Int.zero)
            {
                if (_state == DroneWorkState.Recharging)
                {
                    AssignChargerTarget(grid);
                }
                else if (_state == DroneWorkState.Delivering)
                {
                    AssignDropoffTarget(grid, currentCell);
                }
                else
                {
                    AssignPickupTarget(grid, currentCell);
                }
            }

            RebuildPathToCurrentTarget(grid, currentCell);
        }

        private void AssignPickupTarget(LogisticsGridModel grid, Vector2Int fromCell)
        {
            List<Vector2Int> candidates = grid.FindCellsOfType(LogisticsCellType.Pickup);
            TargetCell = PickCandidate(candidates, fromCell, ref _pickupCursor);
        }

        private void AssignDropoffTarget(LogisticsGridModel grid, Vector2Int fromCell)
        {
            List<Vector2Int> candidates = grid.FindCellsOfType(LogisticsCellType.Dropoff);
            TargetCell = PickCandidate(candidates, fromCell, ref _dropoffCursor);
        }

        private void AssignChargerTarget(LogisticsGridModel grid)
        {
            List<Vector2Int> chargers = grid.FindCellsOfType(LogisticsCellType.Charger);
            if (chargers.Count == 0)
            {
                return;
            }

            Vector2Int current = grid.WorldToCell(transform.position, GetCellSize());
            Vector2Int best = chargers[0];
            int bestDist = Mathf.Abs(best.x - current.x) + Mathf.Abs(best.y - current.y);

            for (int i = 1; i < chargers.Count; i++)
            {
                int dist = Mathf.Abs(chargers[i].x - current.x) + Mathf.Abs(chargers[i].y - current.y);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = chargers[i];
                }
            }

            TargetCell = best;
            RebuildPathToCurrentTarget(grid, current);
        }

        private Vector2Int PickCandidate(List<Vector2Int> candidates, Vector2Int fromCell, ref int cursor)
        {
            if (candidates.Count == 0)
            {
                return fromCell;
            }

            int index = (cursor + droneIndex) % candidates.Count;
            cursor++;
            return candidates[index];
        }

        private bool IsPathStillValid(LogisticsGridModel grid, Vector2Int currentCell)
        {
            if (_currentPath.Count == 0 || _pathIndex >= _currentPath.Count)
            {
                return false;
            }

            if (!grid.IsWalkable(TargetCell))
            {
                return false;
            }

            for (int i = _pathIndex; i < _currentPath.Count; i++)
            {
                if (!grid.IsWalkable(_currentPath[i]))
                {
                    return false;
                }
            }

            return grid.IsWalkable(currentCell);
        }

        private void RebuildPathToCurrentTarget(LogisticsGridModel grid, Vector2Int startCell)
        {
            _currentPath.Clear();
            _pathIndex = 0;

            if (!grid.IsInsideBounds(startCell) || !grid.IsInsideBounds(TargetCell))
            {
                Debug.LogWarning($"[Drone#{droneIndex}] Fuera de límites: start={startCell}, target={TargetCell}", this);
                return;
            }

            if (!grid.IsWalkable(TargetCell))
            {
                Debug.LogWarning($"[Drone#{droneIndex}] Target {TargetCell} no transitable", this);
                return;
            }

            if (startCell == TargetCell)
            {
                _currentPath.Add(TargetCell);
                return;
            }

            List<AStarNode> open = new();
            HashSet<Vector2Int> closed = new();
            Dictionary<Vector2Int, Vector2Int> cameFrom = new();
            Dictionary<Vector2Int, int> gScore = new();

            gScore[startCell] = 0;
            open.Add(new AStarNode(startCell, 0, Heuristic(startCell, TargetCell)));

            while (open.Count > 0)
            {
                int bestIdx = 0;
                for (int i = 1; i < open.Count; i++)
                {
                    if (open[i].FCost < open[bestIdx].FCost)
                    {
                        bestIdx = i;
                    }
                }

                AStarNode current = open[bestIdx];
                open.RemoveAt(bestIdx);

                if (current.Coord == TargetCell)
                {
                    ReconstructPath(cameFrom, current.Coord);
                    return;
                }

                if (!closed.Add(current.Coord))
                {
                    continue;
                }

                for (int d = 0; d < CardinalDirections.Length; d++)
                {
                    Vector2Int neighbor = current.Coord + CardinalDirections[d];
                    if (closed.Contains(neighbor) || !grid.IsWalkable(neighbor))
                    {
                        continue;
                    }

                    int tentativeG = current.GCost + 1;
                    if (!gScore.TryGetValue(neighbor, out int existingG) || tentativeG < existingG)
                    {
                        gScore[neighbor] = tentativeG;
                        cameFrom[neighbor] = current.Coord;
                        int f = tentativeG + Heuristic(neighbor, TargetCell);
                        open.Add(new AStarNode(neighbor, tentativeG, f));
                    }
                }
            }

            if (_currentPath.Count == 0)
            {
                Debug.LogWarning($"[Drone#{droneIndex}] No hay ruta A* de {startCell} a {TargetCell} (Estado={_state})", this);
            }
        }

        private void ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int end)
        {
            List<Vector2Int> reversed = new() { end };
            Vector2Int curr = end;
            while (cameFrom.TryGetValue(curr, out Vector2Int prev))
            {
                reversed.Add(prev);
                curr = prev;
            }

            for (int i = reversed.Count - 1; i >= 0; i--)
            {
                _currentPath.Add(reversed[i]);
            }

            if (_currentPath.Count > 1 && _currentPath[0] == _currentPath[1])
            {
                _pathIndex = 1;
            }
        }

        private static int Heuristic(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        private float GetCellSize()
        {
            return simulationController != null ? simulationController.CellSize : 1f;
        }
    }
}