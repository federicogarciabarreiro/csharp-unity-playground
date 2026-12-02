// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.Steering
{
    public static class WanderSteering
    {
        public static Vector3 ComputeWander(
            Vector3 currentPos,
            Vector3 currentVel,
            ref float wanderAngle,
            float maxSpeed,
            float maxForce,
            out Vector3 circleCenter,
            out Vector3 wanderTarget,
            float circleDistance = 1.4f,
            float circleRadius = 0.75f,
            float angleJitter = 0.65f)
        {
            Vector3 forward = currentVel;
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }
            else
            {
                forward.Normalize();
            }

            wanderAngle += Random.Range(-1f, 1f) * angleJitter;

            Vector3 flatPos = currentPos;
            flatPos.y = 0f;

            circleCenter = flatPos + forward * Mathf.Max(0.2f, circleDistance);
            Vector3 offsetOnCircle = new Vector3(
                Mathf.Cos(wanderAngle) * circleRadius,
                0f,
                Mathf.Sin(wanderAngle) * circleRadius
            );

            wanderTarget = circleCenter + offsetOnCircle;

            Vector3 desired = wanderTarget - flatPos;
            desired.y = 0f;
            if (desired.sqrMagnitude > 0.0001f)
            {
                desired = desired.normalized * Mathf.Max(0.01f, maxSpeed);
            }

            Vector3 steering = desired - new Vector3(currentVel.x, 0f, currentVel.z);
            steering.y = 0f;

            circleCenter.y = 0.12f;
            wanderTarget.y = 0.18f;

            return Vector3.ClampMagnitude(steering, Mathf.Max(0.01f, maxForce));
        }
    }
}