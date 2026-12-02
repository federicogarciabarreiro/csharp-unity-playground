// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeMotionSubsystem
    {
        private readonly Transform _centerCube;
        private readonly Transform _leftCube;
        private readonly Transform _rightCube;

        private readonly Vector3 _centerBasePos;
        private readonly Vector3 _leftBasePos;
        private readonly Vector3 _rightBasePos;

        public CubeMotionSubsystem(
            Transform centerCube,
            Transform leftCube,
            Transform rightCube,
            Vector3 centerBasePos,
            Vector3 leftBasePos,
            Vector3 rightBasePos)
        {
            _centerCube = centerCube;
            _leftCube = leftCube;
            _rightCube = rightCube;

            _centerBasePos = centerBasePos;
            _leftBasePos = leftBasePos;
            _rightBasePos = rightBasePos;
        }

        public void ArrangeFocusFormation()
        {
            if (_centerCube != null)
            {
                _centerCube.position = _centerBasePos + Vector3.up * 0.45f;
                _centerCube.rotation = Quaternion.Euler(0f, 45f, 0f);
            }

            if (_leftCube != null)
            {
                _leftCube.position = _leftBasePos + new Vector3(0.4f, 0f, 0.3f);
                _leftCube.rotation = Quaternion.Euler(0f, 25f, 0f);
            }

            if (_rightCube != null)
            {
                _rightCube.position = _rightBasePos + new Vector3(-0.4f, 0f, 0.3f);
                _rightCube.rotation = Quaternion.Euler(0f, -25f, 0f);
            }
        }

        public void ArrangeSpreadFormation()
        {
            if (_centerCube != null)
            {
                _centerCube.position = _centerBasePos;
                _centerCube.rotation = Quaternion.identity;
            }

            if (_leftCube != null)
            {
                _leftCube.position = _leftBasePos + new Vector3(-0.5f, 0f, -0.3f);
                _leftCube.rotation = Quaternion.Euler(0f, -35f, 0f);
            }

            if (_rightCube != null)
            {
                _rightCube.position = _rightBasePos + new Vector3(0.5f, 0f, -0.3f);
                _rightCube.rotation = Quaternion.Euler(0f, 35f, 0f);
            }
        }

        public void ResetFormation()
        {
            if (_centerCube != null)
            {
                _centerCube.position = _centerBasePos;
                _centerCube.rotation = Quaternion.identity;
            }

            if (_leftCube != null)
            {
                _leftCube.position = _leftBasePos;
                _leftCube.rotation = Quaternion.identity;
            }

            if (_rightCube != null)
            {
                _rightCube.position = _rightBasePos;
                _rightCube.rotation = Quaternion.identity;
            }
        }
    }
}