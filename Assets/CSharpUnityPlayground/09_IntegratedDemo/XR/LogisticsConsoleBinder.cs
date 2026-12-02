// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using CSharpUnityPlayground.IntegratedDemo.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CSharpUnityPlayground.IntegratedDemo.XR
{
    public sealed class LogisticsConsoleBinder : MonoBehaviour
    {
        [Header("Conexión principal")]
        [SerializeField] private XrConsoleInputAdapter consoleInput;
        [SerializeField] private LogisticsSimulationController simulationController;

        [Header("Atajos de teclado en PC / Editor")]
        [SerializeField] private bool enableKeyboardShortcuts = true;

        private void OnEnable()
        {
            BindEvents(subscribe: true);
        }

        private void OnDisable()
        {
            BindEvents(subscribe: false);
        }

        private void Update()
        {
            if (!enableKeyboardShortcuts || consoleInput == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                consoleInput.StartOrPause();
            }
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                consoleInput.ToggleGate1();
            }
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                consoleInput.ToggleGate2();
            }
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                consoleInput.ToggleGate3();
            }
            else if (keyboard.bKey.wasPressedThisFrame)
            {
                consoleInput.InjectBatteryIncident();
            }
            else if (keyboard.zKey.wasPressedThisFrame)
            {
                consoleInput.Undo();
            }
            else if (keyboard.rKey.wasPressedThisFrame)
            {
                consoleInput.Rewind();
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                consoleInput.ResetShift();
            }
        }

        private void BindEvents(bool subscribe)
        {
            if (consoleInput == null || simulationController == null)
            {
                return;
            }

            if (subscribe)
            {
                consoleInput.OnStartOrPause.AddListener(simulationController.StartOrPause);
                consoleInput.OnToggleGate1.AddListener(simulationController.ToggleGate1);
                consoleInput.OnToggleGate2.AddListener(simulationController.ToggleGate2);
                consoleInput.OnToggleGate3.AddListener(simulationController.ToggleGate3);
                consoleInput.OnInjectBatteryIncident.AddListener(simulationController.InjectBatteryIncident);
                consoleInput.OnUndo.AddListener(simulationController.Undo);
                consoleInput.OnRewind.AddListener(simulationController.Rewind);
                consoleInput.OnReset.AddListener(simulationController.ResetShift);
            }
            else
            {
                consoleInput.OnStartOrPause.RemoveListener(simulationController.StartOrPause);
                consoleInput.OnToggleGate1.RemoveListener(simulationController.ToggleGate1);
                consoleInput.OnToggleGate2.RemoveListener(simulationController.ToggleGate2);
                consoleInput.OnToggleGate3.RemoveListener(simulationController.ToggleGate3);
                consoleInput.OnInjectBatteryIncident.RemoveListener(simulationController.InjectBatteryIncident);
                consoleInput.OnUndo.RemoveListener(simulationController.Undo);
                consoleInput.OnRewind.RemoveListener(simulationController.Rewind);
                consoleInput.OnReset.RemoveListener(simulationController.ResetShift);
            }
        }
    }
}