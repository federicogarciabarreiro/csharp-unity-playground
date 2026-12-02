// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.Steering
{
    public static class PathFollowingSteering
    {
        public static Vector3 ComputePathFollow(
            Vector3 currentPos,
            Vector3 currentVel,
            IList<Vector3> waypoints,
            ref int currentSegmentIndex,
            float maxSpeed,
            float maxForce,
            float lookAheadOffset,
            float waypointAdvanceRadius,
            out Vector3 projectedTarget)
        {
            projectedTarget = currentPos;

            if (waypoints == null || waypoints.Count == 0)
            {
                return Vector3.zero;
            }

            int count = waypoints.Count;
            if (currentSegmentIndex < 0 || currentSegmentIndex >= count)
            {
                currentSegmentIndex = 0;
            }

            if (count == 1)
            {
                Vector3 single = new Vector3(waypoints[0].x, 0.22f, waypoints[0].z);
                projectedTarget = single;
                return SteeringBehaviors.ComputeSeek(currentPos, currentVel, single, maxSpeed, maxForce);
            }

            Vector3 flatPos = new Vector3(currentPos.x, 0f, currentPos.z);
            Vector3 flatVel = new Vector3(currentVel.x, 0f, currentVel.z);

            int nextIndex = (currentSegmentIndex + 1) % count;
            Vector3 a = new Vector3(waypoints[currentSegmentIndex].x, 0f, waypoints[currentSegmentIndex].z);
            Vector3 b = new Vector3(waypoints[nextIndex].x, 0f, waypoints[nextIndex].z);

            Vector3 ab = b - a;
            float segLength = ab.magnitude;
            Vector3 segDir = segLength > 0.0001f ? ab / segLength : Vector3.forward;

            float distToEnd = Vector3.Distance(flatPos, b);
            if (distToEnd <= Mathf.Max(0.25f, waypointAdvanceRadius))
            {
                currentSegmentIndex = nextIndex;
                nextIndex = (currentSegmentIndex + 1) % count;
                a = new Vector3(waypoints[currentSegmentIndex].x, 0f, waypoints[currentSegmentIndex].z);
                b = new Vector3(waypoints[nextIndex].x, 0f, waypoints[nextIndex].z);
                ab = b - a;
                segLength = ab.magnitude;
                segDir = segLength > 0.0001f ? ab / segLength : Vector3.forward;
            }

            float projOnSeg = Mathf.Clamp(Vector3.Dot(flatPos - a, segDir), 0f, segLength);
            float targetDist = Mathf.Min(segLength, projOnSeg + Mathf.Max(0.2f, lookAheadOffset));
            Vector3 targetFlat = a + segDir * targetDist;

            projectedTarget = new Vector3(targetFlat.x, 0.22f, targetFlat.z);

            Vector3 desired = (targetFlat - flatPos).normalized * Mathf.Max(0.01f, maxSpeed);
            Vector3 steer = desired - flatVel;
            steer.y = 0f;

            return Vector3.ClampMagnitude(steer, Mathf.Max(0.01f, maxForce));
        }
    }
}