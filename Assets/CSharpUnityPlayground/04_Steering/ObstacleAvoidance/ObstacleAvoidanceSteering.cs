// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.Steering
{
    public struct CircularObstacle2D
    {
        public Vector3 Center;
        public float Radius;

        public CircularObstacle2D(Vector3 center, float radius)
        {
            Center = center;
            Radius = radius;
        }
    }

    public static class ObstacleAvoidanceSteering
    {
        public static Vector3 ComputeAvoidance(
            Vector3 currentPos,
            Vector3 currentVel,
            IList<CircularObstacle2D> obstacles,
            float maxSpeed,
            float maxForce,
            float lookAheadDistance,
            float agentRadius,
            out bool isAvoiding)
        {
            isAvoiding = false;
            if (obstacles == null || obstacles.Count == 0)
            {
                return Vector3.zero;
            }

            Vector3 flatPos = new Vector3(currentPos.x, 0f, currentPos.z);
            Vector3 flatVel = new Vector3(currentVel.x, 0f, currentVel.z);

            Vector3 forward = flatVel.sqrMagnitude > 0.01f
                ? flatVel.normalized
                : Vector3.forward;

            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            float safeMaxSpeed = Mathf.Max(0.1f, maxSpeed);
            float safeMaxForce = Mathf.Max(0.1f, maxForce);
            float activeLookAhead = Mathf.Max(1.2f, lookAheadDistance);

            bool hasThreat = false;
            float bestScore = float.MaxValue;
            Vector3 bestAvoidForce = Vector3.zero;

            for (int i = 0; i < obstacles.Count; i++)
            {
                CircularObstacle2D obs = obstacles[i];
                Vector3 flatCenter = new Vector3(obs.Center.x, 0f, obs.Center.z);
                Vector3 toObs = flatCenter - flatPos;

                float distToCenter = toObs.magnitude;
                float clearanceRadius = obs.Radius + agentRadius + 0.45f;

                float alongForward = Vector3.Dot(toObs, forward);
                if (alongForward < -0.25f || alongForward > activeLookAhead + obs.Radius)
                {
                    continue;
                }

                float lateralSigned = Vector3.Dot(toObs, right);
                float lateralAbs = Mathf.Abs(lateralSigned);

                if (lateralAbs < clearanceRadius || distToCenter < clearanceRadius)
                {
                    float score = Mathf.Max(0f, alongForward) * 0.7f + lateralAbs * 0.3f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        hasThreat = true;

                        float sideSign = lateralSigned >= 0f ? -1f : 1f;
                        if (Mathf.Abs(lateralSigned) < 0.05f)
                        {
                            sideSign = (i % 2 == 0) ? 1f : -1f;
                        }

                        Vector3 awayRadial = distToCenter > 0.001f
                            ? (flatPos - flatCenter) / distToCenter
                            : right * sideSign;

                        Vector3 steerDir = (forward * 0.35f + right * (sideSign * 1.15f) + awayRadial * 0.45f).normalized;
                        Vector3 desiredVel = steerDir * safeMaxSpeed;
                        Vector3 steer = desiredVel - flatVel;
                        steer.y = 0f;

                        bestAvoidForce = Vector3.ClampMagnitude(steer * 1.4f, safeMaxForce * 1.5f);
                    }
                }
            }

            isAvoiding = hasThreat;
            return bestAvoidForce;
        }
    }
}