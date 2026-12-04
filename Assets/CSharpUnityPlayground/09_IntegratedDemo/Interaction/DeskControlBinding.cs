// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using CSharpUnityPlayground.IntegratedDemo.Core;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Interaction
{
    public sealed class DeskControlBinding : MonoBehaviour
    {
        [SerializeField] private IntegratedDemoDirector director;

        private void Awake()
        {
            if (director == null)
            {
                director = FindAnyObjectByType<IntegratedDemoDirector>();
            }
        }

        public void CycleCameraDrone1() => director?.CycleDroneCamera(0);
        public void CycleCameraDrone2() => director?.CycleDroneCamera(1);

        public void SetSpeedDrone1FromNormalized(float value01)
        {
            director?.SetDroneIndependentSpeed(0, Mathf.Lerp(1.0f, 8.0f, Mathf.Clamp01(value01)));
        }

        public void SetSpeedDrone2FromNormalized(float value01)
        {
            director?.SetDroneIndependentSpeed(1, Mathf.Lerp(1.0f, 8.0f, Mathf.Clamp01(value01)));
        }

        public void DispatchFleet() => director?.DispatchFleetParallel();
        public void SetPatternLinear() => director?.ApplyMovementPatternToAll(0);
        public void SetPatternCircular() => director?.ApplyMovementPatternToAll(1);
        public void SetPatternZigZag() => director?.ApplyMovementPatternToAll(2);
        public void ReturnToGoap() => director?.ApplyMovementPatternToAll(3);
        public void RegenerateMaze() => director?.RegenerateMaze();
        public void TogglePathfinder() => director?.TogglePathfinderAlgorithm();
        public void TriggerGoapContingency() => director?.ForceGoapContingency();
        public void SpawnBox() => director?.SpawnBox();
        public void SpawnObstacle() => director?.SpawnObstacle();
        public void ToggleRivals() => director?.ToggleRivals();
        public void ForceLowBatteryDrone1() => director?.TriggerLowBatteryOnDrone(0);
        public void ForceLowBatteryDrone2() => director?.TriggerLowBatteryOnDrone(1);
        public void SetGlobalSpeed(float value01) => director?.SetGlobalSpeedFromNormalized(value01);
        public void SetSpawnRate(float value01) => director?.SetAutoSpawnRateFromNormalized(value01);
        public void TogglePause() => director?.TogglePause();
        public void ResetSimulation() => director?.ResetSimulation();
    }
}