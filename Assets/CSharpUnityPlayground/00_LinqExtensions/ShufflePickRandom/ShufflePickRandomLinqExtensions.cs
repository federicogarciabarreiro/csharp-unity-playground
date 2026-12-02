// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using System.Linq;

namespace CSharpUnityPlayground.LinqExtensions
{
    public static class ShufflePickRandomLinqExtensions
    {
        /// <summary>
        /// Devuelve una nueva lista mezclada aleatoriamente con Fisher-Yates
        /// sin modificar la colección original.
        /// </summary>
        public static List<T> Shuffle<T>(this IEnumerable<T> source, Random rng = null)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            List<T> copy = source.Where(x => x != null).ToList();
            Random random = rng ?? new Random();

            for (int i = copy.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (copy[i], copy[j]) = (copy[j], copy[i]);
            }

            return copy;
        }

        /// <summary>
        /// Selecciona un elemento aleatorio de la secuencia.
        /// Si se provee 'weightSelector', aplica selección ponderada por peso (> 0).
        /// </summary>
        public static T PickRandom<T>(
            this IEnumerable<T> source,
            Func<T, float> weightSelector = null,
            Random rng = null)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            List<T> candidates = source.Where(x => x != null).ToList();
            if (candidates.Count == 0)
                return default;

            Random random = rng ?? new Random();

            if (weightSelector == null)
            {
                int index = random.Next(candidates.Count);
                return candidates[index];
            }

            float totalWeight = 0f;
            float[] weights = new float[candidates.Count];

            for (int i = 0; i < candidates.Count; i++)
            {
                float w = Math.Max(0f, weightSelector(candidates[i]));
                weights[i] = w;
                totalWeight += w;
            }

            if (totalWeight <= 0f)
            {
                return candidates[random.Next(candidates.Count)];
            }

            float roll = (float)(random.NextDouble() * totalWeight);
            float cumulative = 0f;

            for (int i = 0; i < candidates.Count; i++)
            {
                cumulative += weights[i];
                if (roll <= cumulative)
                {
                    return candidates[i];
                }
            }

            return candidates[candidates.Count - 1];
        }
    }
}