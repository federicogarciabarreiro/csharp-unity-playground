// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class ScaleCubeCommand : IPlaygroundCommand
    {
        private readonly Transform _target;
        private readonly float _scaleStep;
        private readonly float _floorY;

        private Vector3 _previousScale;
        private Vector3 _previousPosition;

        public string Description => $"Escalar ({_scaleStep:+0.00;-0.00;0.00})";

        public ScaleCubeCommand(Transform target, float scaleStep, float floorY = 0f)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _scaleStep = scaleStep;
            _floorY = floorY;
        }

        public void Execute()
        {
            if (_target == null) return;
            _previousScale = _target.localScale;
            _previousPosition = _target.position;

            float nextSize = Mathf.Clamp(_target.localScale.x + _scaleStep, 0.55f, 1.85f);
            _target.localScale = Vector3.one * nextSize;
            _target.position = new Vector3(_target.position.x, _floorY + nextSize * 0.5f, _target.position.z);
        }

        public void Undo()
        {
            if (_target == null) return;
            _target.localScale = _previousScale;
            _target.position = _previousPosition;
        }
    }
}