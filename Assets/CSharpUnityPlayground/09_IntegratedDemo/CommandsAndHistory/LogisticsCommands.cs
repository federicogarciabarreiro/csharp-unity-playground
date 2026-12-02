// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using CSharpUnityPlayground.IntegratedDemo.Data;
using CSharpUnityPlayground.IntegratedDemo.Simulation;

namespace CSharpUnityPlayground.IntegratedDemo.CommandsAndHistory
{
    public interface IShiftCommand
    {
        string Label { get; }
        void Execute();
        void Undo();
    }

    public sealed class ShiftCommandHistory
    {
        private readonly Stack<IShiftCommand> _undoStack = new();

        public int Count => _undoStack.Count;

        public void ExecuteCommand(IShiftCommand command)
        {
            if (command == null)
            {
                return;
            }

            command.Execute();
            _undoStack.Push(command);
        }

        public bool TryUndoLast()
        {
            if (_undoStack.Count == 0)
            {
                return false;
            }

            IShiftCommand command = _undoStack.Pop();
            command.Undo();
            return true;
        }

        public void Clear()
        {
            _undoStack.Clear();
        }
    }

    public sealed class ToggleGateCommand : IShiftCommand
    {
        private readonly LogisticsSimulationController _controller;
        private readonly GateId _gateId;
        private bool _previousState;

        public string Label => $"Toggle {_gateId}";

        public ToggleGateCommand(LogisticsSimulationController controller, GateId gateId)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
            _gateId = gateId;
        }

        public void Execute()
        {
            _previousState = _controller.Grid.IsGateOpen(_gateId);
            _controller.SetGateStateInternal(_gateId, !_previousState);
        }

        public void Undo()
        {
            _controller.SetGateStateInternal(_gateId, _previousState);
        }
    }

    public sealed class InjectBatteryIncidentCommand : IShiftCommand
    {
        private readonly LogisticsSimulationController _controller;
        private readonly float _batteryDropAmount;
        private readonly List<(int droneIndex, float previousBattery)> _previousBatteries = new();

        public string Label => "Battery Incident";

        public InjectBatteryIncidentCommand(
            LogisticsSimulationController controller,
            float batteryDropAmount = 35f)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
            _batteryDropAmount = Math.Max(0f, batteryDropAmount);
        }

        public void Execute()
        {
            _previousBatteries.Clear();
            _controller.ApplyBatteryIncidentInternal(_batteryDropAmount, _previousBatteries);
        }

        public void Undo()
        {
            _controller.RestoreBatteriesInternal(_previousBatteries);
        }
    }
}