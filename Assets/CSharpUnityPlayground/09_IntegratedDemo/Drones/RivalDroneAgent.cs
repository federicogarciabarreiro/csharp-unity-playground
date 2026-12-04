// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using CSharpUnityPlayground.Steering;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Drones
{
    public sealed class RivalDroneAgent : MonoBehaviour
    {
        [SerializeField] private Transform targetToPursue;
        [SerializeField] private float maxSpeed = 3.0f;
        [SerializeField] private float maxForce = 8f;

        private Vector3 _velocity;

        public void SetTarget(Transform target)
        {
            targetToPursue = target;
        }

        public void TickRival(float deltaTime, float globalSpeedMultiplier)
        {
            if (!gameObject.activeInHierarchy || deltaTime <= 0f) return;

            float speed = maxSpeed * Mathf.Max(0.1f, globalSpeedMultiplier);
            Vector3 desiredVel = Vector3.zero;

            if (targetToPursue != null && targetToPursue.gameObject.activeInHierarchy)
            {
                Vector3 targetVel = Vector3.zero;
                Vector3 force = PursuitEvadeSteering.ComputePursuit(
                    transform.position, _velocity, targetToPursue.position, targetVel, speed, maxForce, out _);
                _velocity += force * deltaTime;
                _velocity.y = 0f;
                desiredVel = Vector3.ClampMagnitude(_velocity, speed);
            }

            _velocity = desiredVel;
            transform.position += _velocity * deltaTime;

            if (_velocity.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(_velocity.normalized, Vector3.up), 8f * deltaTime);
            }
        }

        public void ResetRival(Vector3 startPos)
        {
            _velocity = Vector3.zero;
            transform.position = startPos;
        }
    }
}