// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.IntegratedDemo.AI;
using CSharpUnityPlayground.IntegratedDemo.Core;
using CSharpUnityPlayground.IntegratedDemo.Drones;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CSharpUnityPlayground.IntegratedDemo.UI
{
    public sealed class IntegratedDemoTelemetryOnGui : MonoBehaviour
    {
        [SerializeField] private IntegratedDemoDirector director;
        [SerializeField] private BoardMazePathAdapter mazeAdapter;
        [SerializeField] private List<DroneAgentController> monitoredDrones = new List<DroneAgentController>();
        [SerializeField] private bool showTelemetry = true;
        [SerializeField] private Key toggleKey = Key.F2;

        private void Awake()
        {
            if (director == null) director = FindAnyObjectByType<IntegratedDemoDirector>();
            if (mazeAdapter == null) mazeAdapter = FindAnyObjectByType<BoardMazePathAdapter>();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && toggleKey != Key.None && kb[toggleKey].wasPressedThisFrame)
            {
                showTelemetry = !showTelemetry;
            }
        }

        private void OnGUI()
        {
            if (!showTelemetry) return;

            const float width = 340f;
            float x = Mathf.Max(12f, Screen.width - width - 12f);
            GUILayout.BeginArea(new Rect(x, 12f, width, 340f), GUI.skin.box);

            GUILayout.Label($"<b>TELEMETRÍA 09_INTEGRATED ({toggleKey})</b>");

            if (director != null)
            {
                GUILayout.Label($"Estado: {(director.IsPaused ? "PAUSADO" : "ACTIVO")} | Eventos Bus: {director.EventBus.PublishedCount}");
            }

            if (mazeAdapter != null)
            {
                GUILayout.Label($"Ruta: {mazeAdapter.ActiveAlgorithm} | Visitados: {mazeAdapter.LastVisitedCount} | Coste: {mazeAdapter.LastTotalCost:0.0}");
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Drones</b>");

            for (int i = 0; i < monitoredDrones.Count; i++)
            {
                DroneAgentController d = monitoredDrones[i];
                if (d == null) continue;
                string boxFlag = d.HasBox ? " [CAJA]" : "";
                GUILayout.Label($"{d.DroneId}: {d.CurrentActionName} | Bat: {d.BatteryPercent:0}% | Cam {d.CurrentCameraIndex + 1}{boxFlag}");
            }

            GUILayout.EndArea();
        }
    }
}