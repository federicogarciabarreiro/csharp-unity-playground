// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class MoveCubeCommand : IPlaygroundCommand
    {
        private readonly Transform _target;
        private readonly Vector2Int _targetCell;
        private readonly Vector3 _targetWorldPos;

        private Vector2Int _previousCell;
        private Vector3 _previousWorldPos;
        private readonly Action<Vector2Int> _onCellChanged;

        public string Description => $"Mover -> ({_targetCell.x}, {_targetCell.y})";

        public MoveCubeCommand(
            Transform target,
            Vector2Int previousCell,
            Vector2Int targetCell,
            Vector3 targetWorldPos,
            Action<Vector2Int> onCellChanged = null)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _previousCell = previousCell;
            _targetCell = targetCell;
            _targetWorldPos = targetWorldPos;
            _onCellChanged = onCellChanged;
        }

        public void Execute()
        {
            if (_target == null) return;
            _previousWorldPos = _target.position;
            _target.position = _targetWorldPos;
            _onCellChanged?.Invoke(_targetCell);
        }

        public void Undo()
        {
            if (_target == null) return;
            _target.position = _previousWorldPos;
            _onCellChanged?.Invoke(_previousCell);
        }
    }
}