// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class PooledProjectileCube : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _maxDistance;
        private Vector3 _startPos;
        private float _traveled;
        private bool _isActive;
        private Action<PooledProjectileCube> _onExpired;

        public void Launch(Vector3 origin, Vector3 direction, float speed, float maxDistance, Action<PooledProjectileCube> onExpired)
        {
            _startPos = origin;
            _traveled = 0f;
            _maxDistance = Mathf.Max(0.5f, maxDistance);
            _velocity = direction.normalized * Mathf.Max(0.5f, speed);
            _onExpired = onExpired;
            _isActive = true;

            transform.position = origin;
            gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            _isActive = false;
            _velocity = Vector3.zero;
            _onExpired = null;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_isActive) return;

            Vector3 step = _velocity * Time.deltaTime;
            transform.position += step;
            _traveled += step.magnitude;

            if (_traveled >= _maxDistance || Vector3.Distance(_startPos, transform.position) >= _maxDistance)
            {
                Action<PooledProjectileCube> callback = _onExpired;
                Deactivate();
                callback?.Invoke(this);
            }
        }
    }
}