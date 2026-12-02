// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.Steering
{
    public enum PursuitEvadeMode
    {
        Pursuit = 0,
        Evade = 1
    }

    public static class PursuitEvadeSteering
    {
        public static Vector3 PredictFuturePosition(
            Vector3 agentPos,
            Vector3 targetPos,
            Vector3 targetVel,
            float maxSpeed,
            float maxLookAheadTime = 1.2f)
        {
            Vector3 offset = targetPos - agentPos;
            offset.y = 0f;

            float distance = offset.magnitude;
            float safeSpeed = Mathf.Max(0.1f, maxSpeed);
            float lookAhead = Mathf.Min(Mathf.Max(0.05f, maxLookAheadTime), distance / safeSpeed);

            Vector3 flatTargetVel = targetVel;
            flatTargetVel.y = 0f;

            Vector3 predicted = targetPos + flatTargetVel * lookAhead;
            predicted.y = targetPos.y;
            return predicted;
        }

        public static Vector3 ComputePursuit(
            Vector3 agentPos,
            Vector3 agentVel,
            Vector3 targetPos,
            Vector3 targetVel,
            float maxSpeed,
            float maxForce,
            out Vector3 predictedPos)
        {
            predictedPos = PredictFuturePosition(agentPos, targetPos, targetVel, maxSpeed);
            return SteeringBehaviors.ComputeSeek(agentPos, agentVel, predictedPos, maxSpeed, maxForce);
        }

        public static Vector3 ComputeEvade(
            Vector3 agentPos,
            Vector3 agentVel,
            Vector3 threatPos,
            Vector3 threatVel,
            float maxSpeed,
            float maxForce,
            float panicRadius,
            out Vector3 predictedPos,
            out bool isEvading)
        {
            predictedPos = PredictFuturePosition(agentPos, threatPos, threatVel, maxSpeed);
            return SteeringBehaviors.ComputeFlee(agentPos, agentVel, predictedPos, maxSpeed, maxForce, panicRadius, out isEvading);
        }
    }
}