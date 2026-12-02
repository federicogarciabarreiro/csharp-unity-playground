// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.Steering
{
    public struct BoidAgentState
    {
        public Vector3 Position;
        public Vector3 Velocity;

        public BoidAgentState(Vector3 position, Vector3 velocity)
        {
            Position = position;
            Velocity = velocity;
        }
    }

    public static class FlockingSteering
    {
        public static Vector3 ComputeFlocking(
            int selfIndex,
            IList<BoidAgentState> allAgents,
            float maxSpeed,
            float maxForce,
            float neighborRadius,
            float separationRadius,
            float separationWeight,
            float alignmentWeight,
            float cohesionWeight)
        {
            if (allAgents == null || allAgents.Count <= 1 || selfIndex < 0 || selfIndex >= allAgents.Count)
            {
                return Vector3.zero;
            }

            BoidAgentState self = allAgents[selfIndex];
            Vector3 selfPos = new Vector3(self.Position.x, 0f, self.Position.z);
            Vector3 selfVel = new Vector3(self.Velocity.x, 0f, self.Velocity.z);

            float safeMaxSpeed = Mathf.Max(0.1f, maxSpeed);
            float safeMaxForce = Mathf.Max(0.1f, maxForce);
            float nRadius = Mathf.Max(0.25f, neighborRadius);
            float sRadius = Mathf.Clamp(separationRadius, 0.15f, nRadius);

            Vector3 sepSum = Vector3.zero;
            int sepCount = 0;

            Vector3 alignSum = Vector3.zero;
            Vector3 cohSum = Vector3.zero;
            int neighborCount = 0;

            for (int i = 0; i < allAgents.Count; i++)
            {
                if (i == selfIndex)
                {
                    continue;
                }

                Vector3 otherPos = new Vector3(allAgents[i].Position.x, 0f, allAgents[i].Position.z);
                Vector3 otherVel = new Vector3(allAgents[i].Velocity.x, 0f, allAgents[i].Velocity.z);

                Vector3 offset = selfPos - otherPos;
                float dist = offset.magnitude;

                if (dist > 0.0001f && dist < sRadius)
                {
                    Vector3 push = (offset / dist) * ((sRadius - dist) / sRadius);
                    sepSum += push;
                    sepCount++;
                }

                if (dist < nRadius)
                {
                    alignSum += otherVel;
                    cohSum += otherPos;
                    neighborCount++;
                }
            }

            Vector3 separationForce = Vector3.zero;
            if (sepCount > 0)
            {
                Vector3 avgSep = sepSum / sepCount;
                if (avgSep.sqrMagnitude > 0.0001f)
                {
                    Vector3 desired = avgSep.normalized * safeMaxSpeed;
                    separationForce = desired - selfVel;
                    separationForce.y = 0f;
                }
            }

            Vector3 alignmentForce = Vector3.zero;
            Vector3 cohesionForce = Vector3.zero;
            if (neighborCount > 0)
            {
                Vector3 avgVel = alignSum / neighborCount;
                if (avgVel.sqrMagnitude > 0.0001f)
                {
                    Vector3 desiredAlign = avgVel.normalized * safeMaxSpeed;
                    alignmentForce = desiredAlign - selfVel;
                    alignmentForce.y = 0f;
                }

                Vector3 centerOfMass = cohSum / neighborCount;
                Vector3 toCenter = centerOfMass - selfPos;
                if (toCenter.sqrMagnitude > 0.0001f)
                {
                    Vector3 desiredCoh = toCenter.normalized * safeMaxSpeed;
                    cohesionForce = desiredCoh - selfVel;
                    cohesionForce.y = 0f;
                }
            }

            Vector3 total =
                separationForce * separationWeight +
                alignmentForce * alignmentWeight +
                cohesionForce * cohesionWeight;
            total.y = 0f;

            return Vector3.ClampMagnitude(total, safeMaxForce);
        }
    }
}