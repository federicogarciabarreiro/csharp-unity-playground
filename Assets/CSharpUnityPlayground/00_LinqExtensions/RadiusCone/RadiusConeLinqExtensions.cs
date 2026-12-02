// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.LinqExtensions
{
    public static class RadiusConeLinqExtensions
    {
        /// <summary>
        /// Filtra los elementos cuya posición está dentro de 'radius' respecto a 'origin'.
        /// Usa distancia al cuadrado para evitar raíces cuadradas.
        /// </summary>
        public static IEnumerable<T> FilterInRadius<T>(
            this IEnumerable<T> source,
            Vector3 origin,
            float radius,
            Func<T, Vector3> positionSelector)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (positionSelector == null)
                throw new ArgumentNullException(nameof(positionSelector));

            float clampedRadius = Mathf.Max(0f, radius);
            float radiusSqr = clampedRadius * clampedRadius;

            foreach (T item in source)
            {
                if (item == null) continue;

                Vector3 pos = positionSelector(item);
                if ((pos - origin).sqrMagnitude <= radiusSqr)
                {
                    yield return item;
                }
            }
        }

        /// <summary>
        /// Filtra los elementos dentro de un cono definido por 'origin', dirección normalizada 'forward'
        /// y ángulo total 'coneAngleDegrees' (opcionalmente limitado también por 'maxRadius').
        /// </summary>
        public static IEnumerable<T> FilterInCone<T>(
            this IEnumerable<T> source,
            Vector3 origin,
            Vector3 forward,
            float coneAngleDegrees,
            Func<T, Vector3> positionSelector,
            float maxRadius = float.PositiveInfinity)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (positionSelector == null)
                throw new ArgumentNullException(nameof(positionSelector));

            Vector3 dirForward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            float halfAngleRad = Mathf.Clamp(coneAngleDegrees, 0f, 360f) * 0.5f * Mathf.Deg2Rad;
            float minDot = Mathf.Cos(halfAngleRad);

            bool hasMaxRadius = !float.IsInfinity(maxRadius);
            float maxRadiusSqr = hasMaxRadius ? Mathf.Max(0f, maxRadius) * Mathf.Max(0f, maxRadius) : float.PositiveInfinity;

            foreach (T item in source)
            {
                if (item == null) continue;

                Vector3 toTarget = positionSelector(item) - origin;
                float distSqr = toTarget.sqrMagnitude;

                if (hasMaxRadius && distSqr > maxRadiusSqr)
                    continue;

                if (distSqr <= 0.000001f)
                {
                    yield return item;
                    continue;
                }

                Vector3 dirToTarget = toTarget / Mathf.Sqrt(distSqr);
                float dot = Vector3.Dot(dirForward, dirToTarget);

                if (dot >= minDot)
                {
                    yield return item;
                }
            }
        }
    }
}