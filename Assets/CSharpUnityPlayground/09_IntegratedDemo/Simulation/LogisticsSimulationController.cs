// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.IntegratedDemo.CommandsAndHistory;
using CSharpUnityPlayground.IntegratedDemo.Data;
using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.IntegratedDemo.Simulation
{
    public interface ILogisticsDroneRuntime
    {
        int DroneIndex { get; }
        Vector3 WorldPosition { get; }
        float Battery { get; }
        bool CarryingPackage { get; }
        Vector2Int TargetCell { get; }

        void SimulationTick(
            float deltaTime,
            LogisticsGridModel grid,
            float drainPerTick,
            float rechargePerTick,
            float lowBatteryThreshold);

        void NotifyGridChanged(LogisticsGridModel grid);
        void ApplyBatteryDelta(float delta);
        void SetBatteryDirect(float battery);
        void ApplySnapshot(DroneSnapshotData snapshot, LogisticsGridModel grid);
        void ResetForShift(Vector3 startWorldPos, float maxBattery, LogisticsGridModel grid);
    }

    public sealed class LogisticsSimulationController : MonoBehaviour
    {
        [Header("Configuración del turno")]
        [SerializeField] private DroneConfigFlyweight droneConfig;
        [SerializeField, Min(1f)] private float tickIntervalSeconds = 0.1f;
        [SerializeField, Min(1)] private int totalShiftTicks = 1200; // 120s a 10 ticks/s
        [SerializeField, Min(1)] private int snapshotEveryTicks = 5;
        [SerializeField, Min(1)] private int rewindSteps = 10;
        [SerializeField, Min(1f)] private float cellSize = 1f;

        [Header("Agentes y eventos")]
        [SerializeField] private List<MonoBehaviour> droneBehaviours = new();
        [SerializeField] private UnityEvent<int> onDeliveriesChanged;
        [SerializeField] private UnityEvent<int, int> onTickChanged;
        [SerializeField] private UnityEvent<string> onShiftLog;

        private readonly List<ILogisticsDroneRuntime> _drones = new();
        private readonly ShiftCommandHistory _commandHistory = new();
        private readonly ShiftHistoryBuffer _snapshotHistory = new(maxSnapshots: 240);

        private float _tickAccumulator;
        private bool _isRunning;

        public LogisticsGridModel Grid { get; private set; }
        public int CurrentTick { get; private set; }
        public int CompletedDeliveries { get; private set; }
        public bool IsRunning => _isRunning;
        public bool IsShiftFinished => CurrentTick >= totalShiftTicks;
        public float CellSize => cellSize;

        private void Awake()
        {
            Grid = new LogisticsGridModel(LogisticsGridModel.DefaultSize, LogisticsGridModel.DefaultSize);
            CacheDrones();
            ResetShift();
        }

        private void Update()
        {
            if (!_isRunning || IsShiftFinished)
            {
                return;
            }

            _tickAccumulator += Time.deltaTime;
            while (_tickAccumulator >= tickIntervalSeconds && !IsShiftFinished)
            {
                _tickAccumulator -= tickIntervalSeconds;
                AdvanceSingleTick();
            }
        }

        public void StartOrPause()
        {
            if (IsShiftFinished)
            {
                ResetShift();
                _isRunning = true;
                onShiftLog?.Invoke("Turno reiniciado y en marcha.");
                return;
            }

            _isRunning = !_isRunning;
            onShiftLog?.Invoke(_isRunning ? "Turno en marcha." : "Turno en pausa.");
        }

        private void ExecuteCommand(IShiftCommand command)
        {
            _commandHistory.ExecuteCommand(command);
        }

        public void ToggleGate1() => ExecuteCommand(new ToggleGateCommand(this, GateId.Gate1));
        public void ToggleGate2() => ExecuteCommand(new ToggleGateCommand(this, GateId.Gate2));
        public void ToggleGate3() => ExecuteCommand(new ToggleGateCommand(this, GateId.Gate3));

        public void InjectBatteryIncident()
        {
            ExecuteCommand(new InjectBatteryIncidentCommand(this, 35f));
        }

        public void Undo()
        {
            if (_commandHistory.TryUndoLast())
            {
                onShiftLog?.Invoke("Última acción deshecha.");
            }
        }

        public void Rewind()
        {
            if (!_snapshotHistory.TryRewindSteps(rewindSteps, out ShiftSnapshot snap))
            {
                return;
            }

            CurrentTick = snap.Tick;
            CompletedDeliveries = snap.CompletedDeliveries;
            Grid.SetGateOpen(GateId.Gate1, snap.Gate1Open);
            Grid.SetGateOpen(GateId.Gate2, snap.Gate2Open);
            Grid.SetGateOpen(GateId.Gate3, snap.Gate3Open);

            foreach (DroneSnapshotData dSnap in snap.Drones)
            {
                if (dSnap.DroneIndex >= 0 && dSnap.DroneIndex < _drones.Count)
                {
                    _drones[dSnap.DroneIndex].ApplySnapshot(dSnap, Grid);
                }
            }

            onTickChanged?.Invoke(CurrentTick, totalShiftTicks);
            onDeliveriesChanged?.Invoke(CompletedDeliveries);
            onShiftLog?.Invoke($"Rebobinado al tick {CurrentTick}.");
        }

        public void ResetShift()
        {
            _isRunning = false;
            _tickAccumulator = 0f;
            CurrentTick = 0;
            CompletedDeliveries = 0;

            Grid = new LogisticsGridModel(LogisticsGridModel.DefaultSize, LogisticsGridModel.DefaultSize);
            _commandHistory.Clear();
            _snapshotHistory.Clear();

            float maxBattery = droneConfig != null ? droneConfig.MaxBattery : 100f;
            List<Vector2Int> chargers = Grid.FindCellsOfType(LogisticsCellType.Charger);

            for (int i = 0; i < _drones.Count; i++)
            {
                Vector2Int spawnCell = chargers.Count > 0
                    ? chargers[i % chargers.Count]
                    : new Vector2Int(1, 1 + i);
                Vector3 worldPos = Grid.CellToWorldCenter(spawnCell, cellSize, 0.5f);
                _drones[i].ResetForShift(worldPos, maxBattery, Grid);
            }

            RecordSnapshot();
            onTickChanged?.Invoke(CurrentTick, totalShiftTicks);
            onDeliveriesChanged?.Invoke(CompletedDeliveries);
            onShiftLog?.Invoke("Turno listo.");
        }

        public void RegisterCompletedDelivery()
        {
            CompletedDeliveries++;
            onDeliveriesChanged?.Invoke(CompletedDeliveries);
        }

        internal void SetGateStateInternal(GateId gateId, bool isOpen)
        {
            Grid.SetGateOpen(gateId, isOpen);
            foreach (ILogisticsDroneRuntime drone in _drones)
            {
                drone.NotifyGridChanged(Grid);
            }

            onShiftLog?.Invoke($"{gateId}: {(isOpen ? "abierta" : "cerrada")}.");
        }

        internal void ApplyBatteryIncidentInternal(
            float amount,
            List<(int droneIndex, float previousBattery)> recorded)
        {
            for (int i = 0; i < _drones.Count; i++)
            {
                recorded.Add((i, _drones[i].Battery));
                _drones[i].ApplyBatteryDelta(-amount);
            }

            onShiftLog?.Invoke($"Incidencia de batería (-{amount:0}).");
        }

        internal void RestoreBatteriesInternal(List<(int droneIndex, float previousBattery)> recorded)
        {
            foreach ((int index, float prev) in recorded)
            {
                if (index >= 0 && index < _drones.Count)
                {
                    _drones[index].SetBatteryDirect(prev);
                }
            }
        }

        private void AdvanceSingleTick()
        {
            CurrentTick++;

            float drain = droneConfig != null ? droneConfig.BatteryDrainPerTick : 0.35f;
            float recharge = droneConfig != null ? droneConfig.BatteryRechargePerTick : 2.5f;
            float lowThreshold = droneConfig != null ? droneConfig.LowBatteryThreshold : 25f;

            foreach (ILogisticsDroneRuntime drone in _drones)
            {
                drone.SimulationTick(tickIntervalSeconds, Grid, drain, recharge, lowThreshold);
            }

            if (CurrentTick % snapshotEveryTicks == 0 || IsShiftFinished)
            {
                RecordSnapshot();
            }

            onTickChanged?.Invoke(CurrentTick, totalShiftTicks);

            if (IsShiftFinished)
            {
                _isRunning = false;
                onShiftLog?.Invoke($"Turno finalizado. Entregas: {CompletedDeliveries}.");
            }
        }

        private void RecordSnapshot()
        {
            List<DroneSnapshotData> droneStates = new(_drones.Count);
            foreach (ILogisticsDroneRuntime drone in _drones)
            {
                droneStates.Add(new DroneSnapshotData(
                    drone.DroneIndex,
                    drone.WorldPosition,
                    drone.Battery,
                    drone.CarryingPackage,
                    drone.TargetCell));
            }

            _snapshotHistory.Record(new ShiftSnapshot(
                CurrentTick,
                CompletedDeliveries,
                Grid.IsGateOpen(GateId.Gate1),
                Grid.IsGateOpen(GateId.Gate2),
                Grid.IsGateOpen(GateId.Gate3),
                droneStates));
        }

        private void CacheDrones()
        {
            _drones.Clear();
            foreach (MonoBehaviour mb in droneBehaviours)
            {
                if (mb is ILogisticsDroneRuntime runtime)
                {
                    _drones.Add(runtime);
                }
            }
        }
    }
}