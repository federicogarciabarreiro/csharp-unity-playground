// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.GraphsAndMazes
{
    public sealed class MergedRegion
    {
        public RectInt Bounds { get; }
        public int CellCount => Bounds.width * Bounds.height;

        public MergedRegion(RectInt bounds)
        {
            Bounds = bounds;
        }
    }

    public sealed class SpatialPartitionResult
    {
        public int GridDim { get; }
        public int BucketSize { get; }
        public float NearbyRadius { get; }
        public Vector2Int QueryCell { get; }
        public Vector2Int QueryBucket { get; }
        public int TotalEntities { get; }
        public int BucketCandidates { get; }
        public IReadOnlyList<Vector2Int> Entities { get; }
        public IReadOnlyList<Vector2Int> NearbyEntities { get; }

        public SpatialPartitionResult(
            int gridDim,
            int bucketSize,
            float nearbyRadius,
            Vector2Int queryCell,
            Vector2Int queryBucket,
            int totalEntities,
            int bucketCandidates,
            List<Vector2Int> entities,
            List<Vector2Int> nearbyEntities)
        {
            GridDim = gridDim;
            BucketSize = bucketSize;
            NearbyRadius = nearbyRadius;
            QueryCell = queryCell;
            QueryBucket = queryBucket;
            TotalEntities = totalEntities;
            BucketCandidates = bucketCandidates;
            Entities = entities;
            NearbyEntities = nearbyEntities;
        }
    }

    public static class MergeSpatialSolver
    {
        public static List<MergedRegion> ComputeMergedRegions(MazeGridData maze)
        {
            List<MergedRegion> regions = new List<MergedRegion>();
            if (maze == null || maze.Size <= 0) return regions;

            int size = maze.Size;
            bool[,] visited = new bool[size, size];

            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    if (visited[x, z]) continue;
                    if (maze.GetCell(x, z) != MazeCellKind.Wall) continue;

                    int width = 1;
                    while (x + width < size &&
                           !visited[x + width, z] &&
                           maze.GetCell(x + width, z) == MazeCellKind.Wall)
                    {
                        width++;
                    }

                    int height = 1;
                    bool canExpandZ = true;
                    while (z + height < size && canExpandZ)
                    {
                        for (int dx = 0; dx < width; dx++)
                        {
                            if (visited[x + dx, z + height] || maze.GetCell(x + dx, z + height) != MazeCellKind.Wall)
                            {
                                canExpandZ = false;
                                break;
                            }
                        }

                        if (canExpandZ)
                        {
                            height++;
                        }
                    }

                    for (int dx = 0; dx < width; dx++)
                    {
                        for (int dz = 0; dz < height; dz++)
                        {
                            visited[x + dx, z + dz] = true;
                        }
                    }

                    regions.Add(new MergedRegion(new RectInt(x, z, width, height)));
                }
            }

            return regions;
        }

        public static SpatialPartitionResult ComputeSpatialQuery(
            MazeGridData maze,
            int seed,
            int entityCount = 22,
            int bucketSize = 3,
            float nearbyRadius = 3.2f,
            int queryIndex = 0)
        {
            if (maze == null || maze.Size <= 0)
            {
                return new SpatialPartitionResult(0, 1, nearbyRadius, Vector2Int.zero, Vector2Int.zero, 0, 0, new List<Vector2Int>(), new List<Vector2Int>());
            }

            int dim = maze.Size;
            int safeBucket = Mathf.Clamp(bucketSize, 2, Mathf.Max(2, dim));
            float safeRadius = Mathf.Max(1f, nearbyRadius);

            List<Vector2Int> walkableCells = new List<Vector2Int>();
            for (int x = 0; x < dim; x++)
            {
                for (int z = 0; z < dim; z++)
                {
                    if (maze.GetCell(x, z) != MazeCellKind.Wall)
                    {
                        walkableCells.Add(new Vector2Int(x, z));
                    }
                }
            }

            System.Random rng = new System.Random(seed ^ 0x3C6EF372);
            List<Vector2Int> entities = new List<Vector2Int>();

            if (walkableCells.Count > 0)
            {
                int targetEntities = Mathf.Min(Mathf.Max(4, entityCount), walkableCells.Count);
                List<Vector2Int> pool = new List<Vector2Int>(walkableCells);

                for (int i = 0; i < targetEntities && pool.Count > 0; i++)
                {
                    int idx = rng.Next(pool.Count);
                    entities.Add(pool[idx]);
                    pool.RemoveAt(idx);
                }
            }

            Vector2Int queryCell = entities.Count > 0
                ? entities[Mathf.Abs(queryIndex) % entities.Count]
                : maze.StartCell;

            Vector2Int queryBucket = new Vector2Int(queryCell.x / safeBucket, queryCell.y / safeBucket);

            Dictionary<Vector2Int, List<Vector2Int>> buckets = new Dictionary<Vector2Int, List<Vector2Int>>();
            for (int i = 0; i < entities.Count; i++)
            {
                Vector2Int e = entities[i];
                Vector2Int bKey = new Vector2Int(e.x / safeBucket, e.y / safeBucket);
                if (!buckets.TryGetValue(bKey, out List<Vector2Int> list))
                {
                    list = new List<Vector2Int>();
                    buckets[bKey] = list;
                }
                list.Add(e);
            }

            int bucketCandidates = 0;
            List<Vector2Int> nearby = new List<Vector2Int>();

            for (int bx = queryBucket.x - 1; bx <= queryBucket.x + 1; bx++)
            {
                for (int bz = queryBucket.y - 1; bz <= queryBucket.y + 1; bz++)
                {
                    if (buckets.TryGetValue(new Vector2Int(bx, bz), out List<Vector2Int> list))
                    {
                        bucketCandidates += list.Count;
                        for (int i = 0; i < list.Count; i++)
                        {
                            Vector2Int candidate = list[i];
                            if (candidate == queryCell) continue;
                            if (Vector2Int.Distance(candidate, queryCell) <= safeRadius)
                            {
                                nearby.Add(candidate);
                            }
                        }
                    }
                }
            }

            return new SpatialPartitionResult(
                dim,
                safeBucket,
                safeRadius,
                queryCell,
                queryBucket,
                entities.Count,
                bucketCandidates,
                entities,
                nearby
            );
        }
    }
}