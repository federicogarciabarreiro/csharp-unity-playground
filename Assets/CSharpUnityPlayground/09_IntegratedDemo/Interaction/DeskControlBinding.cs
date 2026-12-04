// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.IntegratedDemo.AI;
using CSharpUnityPlayground.IntegratedDemo.Core;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Interaction
{
    public sealed class DeskControlBinding : MonoBehaviour
    {
        [SerializeField] private IntegratedDemoDirector director;
        [SerializeField] private BoardMazePathAdapter mazeAdapter;

        [Header("Displays de Botones (Opcional - Se actualizan al pulsar)")]
        [SerializeField] private List<ButtonDisplayPresenter> drone1SpeedDisplays = new List<ButtonDisplayPresenter>();
        [SerializeField] private List<ButtonDisplayPresenter> drone2SpeedDisplays = new List<ButtonDisplayPresenter>();
        [SerializeField] private List<ButtonDisplayPresenter> globalSpeedDisplays = new List<ButtonDisplayPresenter>();
        [SerializeField] private List<ButtonDisplayPresenter> spawnRateDisplays = new List<ButtonDisplayPresenter>();
        [SerializeField] private ButtonDisplayPresenter patternDisplay;
        [SerializeField] private ButtonDisplayPresenter mazeSeedDisplay;
        [SerializeField] private ButtonDisplayPresenter pathfinderDisplay;
        [SerializeField] private ButtonDisplayPresenter boxesCountDisplay;
        [SerializeField] private ButtonDisplayPresenter obstaclesCountDisplay;
        [SerializeField] private ButtonDisplayPresenter rivalsDisplay;
        [SerializeField] private ButtonDisplayPresenter pauseDisplay;

        private float _drone1Speed01 = 0.4f;
        private float _drone2Speed01 = 0.4f;
        private float _globalSpeed01 = 0.3f;
        private float _spawnRate01 = 0.0f;
        private int _boxesSpawnedCount;
        private int _obstaclesSpawnedCount;
        private bool _rivalsActive;

        private void Awake()
        {
            if (director == null) director = FindAnyObjectByType<IntegratedDemoDirector>();
            if (mazeAdapter == null) mazeAdapter = FindAnyObjectByType<BoardMazePathAdapter>();
        }

        private void Start()
        {
            RefreshAllDisplays();
        }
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
            float realSpeed = Mathf.Lerp(1.0f, 8.0f, _drone1Speed01);
            director?.SetDroneIndependentSpeed(0, realSpeed);
            UpdateDisplayList(drone1SpeedDisplays, $"{realSpeed:0.0}");
        }

        public void SetSpeedDrone2FromNormalized(float value01)
        {
            _drone2Speed01 = Mathf.Clamp01(value01);
            float realSpeed = Mathf.Lerp(1.0f, 8.0f, _drone2Speed01);
            director?.SetDroneIndependentSpeed(1, realSpeed);
            UpdateDisplayList(drone2SpeedDisplays, $"{realSpeed:0.0}");
        }

        public void CycleCameraDrone1() => director?.CycleDroneCamera(0);
        public void CycleCameraDrone2() => director?.CycleDroneCamera(1);

        public void DispatchFleet() => director?.DispatchFleetParallel();

        public void SetPatternLinear()
        {
            director?.ApplyMovementPatternToAll(0);
            patternDisplay?.SetDisplayText("Lineal");
        }

        public void SetPatternCircular()
        {
            director?.ApplyMovementPatternToAll(1);
            patternDisplay?.SetDisplayText("Circular");
        }

        public void SetPatternZigZag()
        {
            director?.ApplyMovementPatternToAll(2);
            patternDisplay?.SetDisplayText("ZigZag");
        }

        public void ReturnToGoap()
        {
            director?.ApplyMovementPatternToAll(3);
            patternDisplay?.SetDisplayText("GOAP");
        }

        public void RegenerateMaze()
        {
            director?.RegenerateMaze();
            if (mazeAdapter != null)
            {
                mazeSeedDisplay?.SetDisplayText($"#{mazeAdapter.CurrentSeed}");
            }
        }

        public void TogglePathfinder()
        {
            director?.TogglePathfinderAlgorithm();
            if (mazeAdapter != null)
            {
                pathfinderDisplay?.SetDisplayText(mazeAdapter.ActiveAlgorithm.ToString());
            }
        }

        public void TriggerGoapContingency()
        {
            director?.ForceGoapContingency();
            _obstaclesSpawnedCount++;
            obstaclesCountDisplay?.SetDisplayInt(_obstaclesSpawnedCount);
        }

        public void SpawnBox()
        {
            director?.SpawnBox();
            _boxesSpawnedCount++;
            boxesCountDisplay?.SetDisplayInt(_boxesSpawnedCount);
        }

        public void SpawnObstacle()
        {
            director?.SpawnObstacle();
            _obstaclesSpawnedCount++;
            obstaclesCountDisplay?.SetDisplayInt(_obstaclesSpawnedCount);
        }

        public void ToggleRivals()
        {
            director?.ToggleRivals();
            _rivalsActive = !_rivalsActive;
            rivalsDisplay?.SetDisplayText(_rivalsActive ? "ON" : "OFF");
        }

        public void ForceLowBatteryDrone1() => director?.TriggerLowBatteryOnDrone(0);
        public void ForceLowBatteryDrone2() => director?.TriggerLowBatteryOnDrone(1);

        public void StepGlobalSpeed(float delta)
        {
            _globalSpeed01 = Mathf.Clamp01(_globalSpeed01 + delta);
            SetGlobalSpeed(_globalSpeed01);
        }

        public void StepSpawnRate(float delta)
        {
            _spawnRate01 = Mathf.Clamp01(_spawnRate01 + delta);
            SetSpawnRate(_spawnRate01);
        }

        public void SetGlobalSpeed(float value01)
        {
            _globalSpeed01 = Mathf.Clamp01(value01);
            float mult = Mathf.Lerp(0.25f, 3.0f, _globalSpeed01);
            director?.SetGlobalSpeedFromNormalized(_globalSpeed01);
            UpdateDisplayList(globalSpeedDisplays, $"{mult:0.0}x");
        }

        public void SetSpawnRate(float value01)
        {
            _spawnRate01 = Mathf.Clamp01(value01);
            director?.SetAutoSpawnRateFromNormalized(_spawnRate01);
            string label = _spawnRate01 <= 0.05f ? "OFF" : $"{Mathf.RoundToInt(_spawnRate01 * 100f)}%";
            UpdateDisplayList(spawnRateDisplays, label);
        }

        public void TogglePause()
        {
            director?.TogglePause();
            pauseDisplay?.SetDisplayText(director != null && director.IsPaused ? "PAUSA" : "ACTIVO");
        }

        public void ResetSimulation()
        {
            _drone1Speed01 = 0.4f;
            _drone2Speed01 = 0.4f;
            _globalSpeed01 = 0.3f;
            _spawnRate01 = 0.0f;
            _boxesSpawnedCount = 0;
            _obstaclesSpawnedCount = 0;
            _rivalsActive = false;

            director?.ResetSimulation();
            RefreshAllDisplays();
        }

        private void RefreshAllDisplays()
        {
            UpdateDisplayList(drone1SpeedDisplays, $"{Mathf.Lerp(1.0f, 8.0f, _drone1Speed01):0.0}");
            UpdateDisplayList(drone2SpeedDisplays, $"{Mathf.Lerp(1.0f, 8.0f, _drone2Speed01):0.0}");
            UpdateDisplayList(globalSpeedDisplays, $"{Mathf.Lerp(0.25f, 3.0f, _globalSpeed01):0.0}x");
            UpdateDisplayList(spawnRateDisplays, _spawnRate01 <= 0.05f ? "OFF" : $"{Mathf.RoundToInt(_spawnRate01 * 100f)}%");

            patternDisplay?.SetDisplayText("GOAP");
            if (mazeAdapter != null)
            {
                mazeSeedDisplay?.SetDisplayText($"#{mazeAdapter.CurrentSeed}");
                pathfinderDisplay?.SetDisplayText(mazeAdapter.ActiveAlgorithm.ToString());
            }
            boxesCountDisplay?.SetDisplayInt(_boxesSpawnedCount);
            obstaclesCountDisplay?.SetDisplayInt(_obstaclesSpawnedCount);
            rivalsDisplay?.SetDisplayText(_rivalsActive ? "ON" : "OFF");
            pauseDisplay?.SetDisplayText(director != null && director.IsPaused ? "PAUSA" : "ACTIVO");
        }

        private static void UpdateDisplayList(List<ButtonDisplayPresenter> list, string text)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    list[i].SetDisplayText(text);
                }
            }
        }
    }
}