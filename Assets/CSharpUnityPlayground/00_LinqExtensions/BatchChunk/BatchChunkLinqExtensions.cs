// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.LinqExtensions
{
    public static class BatchChunkLinqExtensions
    {
        /// <summary>
        /// Divide una secuencia en lotes (batches) de tamaño 'batchSize' sin alterar la original.
        /// </summary>
        public static IEnumerable<List<T>> Batch<T>(this IEnumerable<T> source, int batchSize)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (batchSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(batchSize), "El tamaño del lote debe ser mayor que cero.");

            List<T> currentBatch = new List<T>(batchSize);

            foreach (T item in source)
            {
                if (item == null) continue;

                currentBatch.Add(item);
                if (currentBatch.Count >= batchSize)
                {
                    yield return currentBatch;
                    currentBatch = new List<T>(batchSize);
                }
            }

            if (currentBatch.Count > 0)
            {
                yield return currentBatch;
            }
        }

        /// <summary>
        /// Ejecuta una acción sobre cada lote repartiendo un lote por frame.
        /// </summary>
        public static IEnumerable<int> ChunkByFrame<T>(
            this IEnumerable<T> source,
            int batchSize,
            Action<IReadOnlyList<T>, int> onBatchProcessed)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (batchSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(batchSize), "El tamaño del lote debe ser mayor que cero.");
            if (onBatchProcessed == null)
                throw new ArgumentNullException(nameof(onBatchProcessed));

            int batchIndex = 0;
            foreach (List<T> batch in source.Batch(batchSize))
            {
                onBatchProcessed(batch, batchIndex);
                yield return batchIndex;
                batchIndex++;
            }
        }
    }
}