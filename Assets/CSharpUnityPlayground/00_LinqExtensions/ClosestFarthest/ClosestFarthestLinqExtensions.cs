// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.LinqExtensions
{
    public static class ClosestFarthestLinqExtensions
    {
        /// <summary>
        /// Devuelve el elemento más cercano a 'origin' según una función que extrae su posición.
        /// Usa distancia al cuadrado (sqrMagnitude) para evitar raíces cuadradas innecesarias.
        /// </summary>
        public static T GetClosestTo<T>(
            this IEnumerable<T> source,
            Vector3 origin,
            Func<T, Vector3> positionSelector)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (positionSelector == null)
                throw new ArgumentNullException(nameof(positionSelector));

            T bestItem = default;
            bool hasItem = false;
            float bestDistSqr = float.MaxValue;

            foreach (T item in source)
            {
                if (item == null) continue;

                Vector3 pos = positionSelector(item);
                float distSqr = (pos - origin).sqrMagnitude;

                if (!hasItem || distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestItem = item;
                    hasItem = true;
                }
            }

            return bestItem;
        }

        /// <summary>
        /// Devuelve el elemento más lejano a 'origin' según una función que extrae su posición.
        /// Usa distancia al cuadrado (sqrMagnitude) para evitar raíces cuadradas innecesarias.
        /// </summary>
        public static T GetFarthestFrom<T>(
            this IEnumerable<T> source,
            Vector3 origin,
            Func<T, Vector3> positionSelector)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (positionSelector == null)
                throw new ArgumentNullException(nameof(positionSelector));

            T bestItem = default;
            bool hasItem = false;
            float bestDistSqr = float.MinValue;

            foreach (T item in source)
            {
                if (item == null) continue;

                Vector3 pos = positionSelector(item);
                float distSqr = (pos - origin).sqrMagnitude;

                if (!hasItem || distSqr > bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestItem = item;
                    hasItem = true;
                }
            }

            return bestItem;
        }
    }
}