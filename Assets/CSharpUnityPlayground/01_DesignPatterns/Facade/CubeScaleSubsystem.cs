// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeScaleSubsystem
    {
        private readonly Transform _centerCube;
        private readonly Transform _leftCube;
        private readonly Transform _rightCube;

        public CubeScaleSubsystem(Transform centerCube, Transform leftCube, Transform rightCube)
        {
            _centerCube = centerCube;
            _leftCube = leftCube;
            _rightCube = rightCube;
        }

        public void ApplyFocusScales()
        {
            if (_centerCube != null) _centerCube.localScale = Vector3.one * 1.3f;
            if (_leftCube != null) _leftCube.localScale = Vector3.one * 0.85f;
            if (_rightCube != null) _rightCube.localScale = Vector3.one * 0.85f;
        }

        public void ApplySpreadScales()
        {
            if (_centerCube != null) _centerCube.localScale = Vector3.one * 0.9f;
            if (_leftCube != null) _leftCube.localScale = Vector3.one * 1.15f;
            if (_rightCube != null) _rightCube.localScale = Vector3.one * 1.15f;
        }

        public void ResetScales()
        {
            if (_centerCube != null) _centerCube.localScale = Vector3.one;
            if (_leftCube != null) _leftCube.localScale = Vector3.one * 0.8f;
            if (_rightCube != null) _rightCube.localScale = Vector3.one * 0.8f;
        }
    }
}