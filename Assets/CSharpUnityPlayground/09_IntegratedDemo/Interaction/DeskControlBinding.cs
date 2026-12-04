// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using CSharpUnityPlayground.IntegratedDemo.Core;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Interaction
{
    public sealed class DeskControlBinding : MonoBehaviour
    {
        [SerializeField] private IntegratedDemoDirector director;

        private float _drone1Speed01 = 0.4f;
        private float _drone2Speed01 = 0.4f;
        private float _globalSpeed01 = 0.3f;
        private float _spawnRate01 = 0.0f;

        private void Awake()
        {
            if (director == null)
            {
                director = FindAnyObjectByType<IntegratedDemoDirector>();
            }
        }

        // --- DESK 1 y 2: Dron 1 y Dron 2 (Velocidad con botones - / +) ---
        public void StepSpeedDrone1(float delta)
        {
            _drone1Speed01 = Mathf.Clamp01(_drone1Speed01 + delta);
            SetSpeedDrone1FromNormalized(_drone1Speed01);
        }

        public void StepSpeedDrone2(float delta)
        {
            _drone2Speed01 = Mathf.Clamp01(_drone2Speed01 + delta);
            SetSpeedDrone2FromNormalized(_drone2Speed01);
        }

        public void SetSpeedDrone1FromNormalized(float value01)
        {
            _drone1Speed01 = Mathf.Clamp01(value01);
            director?.SetDroneIndependentSpeed(0, Mathf.Lerp(1.0f, 8.0f, _drone1Speed01));
        }

        public void SetSpeedDrone2FromNormalized(float value01)
        {
            _drone2Speed01 = Mathf.Clamp01(value01);
            director?.SetDroneIndependentSpeed(1, Mathf.Lerp(1.0f, 8.0f, _drone2Speed01));
        }

        public void CycleCameraDrone1() => director?.CycleDroneCamera(0);
        public void CycleCameraDrone2() => director?.CycleDroneCamera(1);

        // --- DESK 3: Coordinación de flota ---
        public void DispatchFleet() => director?.DispatchFleetParallel();

        // --- DESK 4: Patrones de movimiento ---
        public void SetPatternLinear() => director?.ApplyMovementPatternToAll(0);
        public void SetPatternCircular() => director?.ApplyMovementPatternToAll(1);
        public void SetPatternZigZag() => director?.ApplyMovementPatternToAll(2);
        public void ReturnToGoap() => director?.ApplyMovementPatternToAll(3);

        // --- DESK 5 y 6: Laberinto y Pathfinding ---
        public void RegenerateMaze() => director?.RegenerateMaze();
        public void TogglePathfinder() => director?.TogglePathfinderAlgorithm();

        // --- DESK 7: Contingencia GOAP ---
        public void TriggerGoapContingency() => director?.ForceGoapContingency();

        // --- DESK 8: Spawn en caliente ---
        public void SpawnBox() => director?.SpawnBox();
        public void SpawnObstacle() => director?.SpawnObstacle();

        // --- DESK 9: Rivales ---
        public void ToggleRivals() => director?.ToggleRivals();

        // --- DESK 10: Batería baja forzada ---
        public void ForceLowBatteryDrone1() => director?.TriggerLowBatteryOnDrone(0);
        public void ForceLowBatteryDrone2() => director?.TriggerLowBatteryOnDrone(1);

        // --- DESK 11: Parámetros globales con botones - / + ---
        public void StepGlobalSpeed(float delta)
        {
            _globalSpeed01 = Mathf.Clamp01(_globalSpeed01 + delta);
            director?.SetGlobalSpeedFromNormalized(_globalSpeed01);
        }

        public void StepSpawnRate(float delta)
        {
            _spawnRate01 = Mathf.Clamp01(_spawnRate01 + delta);
            director?.SetAutoSpawnRateFromNormalized(_spawnRate01);
        }

        public void SetGlobalSpeed(float value01)
        {
            _globalSpeed01 = Mathf.Clamp01(value01);
            director?.SetGlobalSpeedFromNormalized(_globalSpeed01);
        }

        public void SetSpawnRate(float value01)
        {
            _spawnRate01 = Mathf.Clamp01(value01);
            director?.SetAutoSpawnRateFromNormalized(_spawnRate01);
        }

        // --- DESK 12: Control maestro y Reset ---
        public void TogglePause() => director?.TogglePause();
        public void ResetSimulation()
        {
            _drone1Speed01 = 0.4f;
            _drone2Speed01 = 0.4f;
            _globalSpeed01 = 0.3f;
            _spawnRate01 = 0.0f;
            director?.ResetSimulation();
        }
    }
}