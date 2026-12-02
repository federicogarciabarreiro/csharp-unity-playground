// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.Steering
{
    public enum SeekFleeArrivalMode
    {
        Seek = 0,
        Flee = 1,
        Arrival = 2
    }

    public static class SteeringBehaviors
    {
        public static Vector3 ComputeSeek(
            Vector3 currentPos,
            Vector3 currentVel,
            Vector3 targetPos,
            float maxSpeed,
            float maxForce)
        {
            Vector3 toTarget = targetPos - currentPos;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < 0.0001f)
            {
                return -currentVel;
            }

            Vector3 desired = toTarget.normalized * Mathf.Max(0.01f, maxSpeed);
            Vector3 steering = desired - currentVel;
            steering.y = 0f;
            return Vector3.ClampMagnitude(steering, Mathf.Max(0.01f, maxForce));
        }

        public static Vector3 ComputeFlee(
            Vector3 currentPos,
            Vector3 currentVel,
            Vector3 threatPos,
            float maxSpeed,
            float maxForce,
            float panicRadius,
            out bool isFleeing)
        {
            Vector3 away = currentPos - threatPos;
            away.y = 0f;

            float dist = away.magnitude;
            float safePanic = Mathf.Max(0.25f, panicRadius);

            if (dist > safePanic)
            {
                isFleeing = false;
                Vector3 brake = -currentVel * 4.5f;
                brake.y = 0f;
                return Vector3.ClampMagnitude(brake, Mathf.Max(0.01f, maxForce));
            }

            isFleeing = true;
            Vector3 awayDir = dist > 0.0001f ? (away / dist) : Vector3.right;
            float urgency = Mathf.Clamp01(1.4f - (dist / safePanic) * 0.4f);
            Vector3 desired = awayDir * (Mathf.Max(0.01f, maxSpeed) * urgency);
            Vector3 steering = desired - currentVel;
            steering.y = 0f;
            return Vector3.ClampMagnitude(steering, Mathf.Max(0.01f, maxForce) * 1.5f);
        }

        public static Vector3 ComputeArrival(
            Vector3 currentPos,
            Vector3 currentVel,
            Vector3 targetPos,
            float maxSpeed,
            float maxForce,
            float slowingRadius,
            out bool isSlowingDown)
        {
            Vector3 toTarget = targetPos - currentPos;
            toTarget.y = 0f;

            float dist = toTarget.magnitude;
            float safeMaxSpeed = Mathf.Max(0.01f, maxSpeed);
            float safeSlowRadius = Mathf.Max(0.25f, slowingRadius);

            if (dist <= 0.08f)
            {
                isSlowingDown = true;
                return -currentVel * 12f;
            }

            if (dist < safeSlowRadius)
            {
                isSlowingDown = true;
                float ratio = Mathf.Clamp01(dist / safeSlowRadius);
                float desiredSpeed = safeMaxSpeed * Mathf.Pow(ratio, 1.15f);
                Vector3 desired = (toTarget / dist) * desiredSpeed;
                Vector3 steering = desired - currentVel;
                steering.y = 0f;
                return Vector3.ClampMagnitude(steering, Mathf.Max(0.01f, maxForce) * 1.4f);
            }

            isSlowingDown = false;
            Vector3 fullDesired = (toTarget / dist) * safeMaxSpeed;
            Vector3 fullSteering = fullDesired - currentVel;
            fullSteering.y = 0f;
            return Vector3.ClampMagnitude(fullSteering, Mathf.Max(0.01f, maxForce));
        }
    }
}