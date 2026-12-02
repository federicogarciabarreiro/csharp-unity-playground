// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.IntegratedDemo.Data;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.CommandsAndHistory
{
    public readonly struct DroneSnapshotData
    {
        public readonly int DroneIndex;
        public readonly Vector3 WorldPosition;
        public readonly float Battery;
        public readonly bool CarryingPackage;
        public readonly Vector2Int TargetCell;

        public DroneSnapshotData(
            int droneIndex,
            Vector3 worldPosition,
            float battery,
            bool carryingPackage,
            Vector2Int targetCell)
        {
            DroneIndex = droneIndex;
            WorldPosition = worldPosition;
            Battery = battery;
            CarryingPackage = carryingPackage;
            TargetCell = targetCell;
        }
    }

    public sealed class ShiftSnapshot
    {
        public int Tick { get; }
        public int CompletedDeliveries { get; }
        public bool Gate1Open { get; }
        public bool Gate2Open { get; }
        public bool Gate3Open { get; }
        public IReadOnlyList<DroneSnapshotData> Drones { get; }

        public ShiftSnapshot(
            int tick,
            int completedDeliveries,
            bool gate1Open,
            bool gate2Open,
            bool gate3Open,
            List<DroneSnapshotData> drones)
        {
            Tick = tick;
            CompletedDeliveries = completedDeliveries;
            Gate1Open = gate1Open;
            Gate2Open = gate2Open;
            Gate3Open = gate3Open;
            Drones = drones;
        }
    }

    public sealed class ShiftHistoryBuffer
    {
        private readonly int _maxSnapshots;
        private readonly LinkedList<ShiftSnapshot> _snapshots = new();

        public int Count => _snapshots.Count;

        public ShiftHistoryBuffer(int maxSnapshots = 120)
        {
            _maxSnapshots = maxSnapshots < 1 ? 1 : maxSnapshots;
        }

        public void Record(ShiftSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            if (_snapshots.Count >= _maxSnapshots)
            {
                _snapshots.RemoveFirst();
            }

            _snapshots.AddLast(snapshot);
        }

        public bool TryRewindSteps(int stepsBack, out ShiftSnapshot targetSnapshot)
        {
            targetSnapshot = null;
            if (_snapshots.Count == 0)
            {
                return false;
            }

            int stepsToDrop = stepsBack < 1 ? 1 : stepsBack;
            while (stepsToDrop > 0 && _snapshots.Count > 1)
            {
                _snapshots.RemoveLast();
                stepsToDrop--;
            }

            targetSnapshot = _snapshots.Last.Value;
            return true;
        }

        public void Clear()
        {
            _snapshots.Clear();
        }
    }
}