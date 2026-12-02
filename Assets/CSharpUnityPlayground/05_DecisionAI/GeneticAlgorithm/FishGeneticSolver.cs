// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DecisionAI
{
    public struct FishGenome
    {
        public float LaunchAngleDeg;
        public float SpeedScale;

        public FishGenome(float launchAngleDeg, float speedScale)
        {
            LaunchAngleDeg = Mathf.Repeat(launchAngleDeg, 360f);
            SpeedScale = Mathf.Clamp(speedScale, 0.65f, 1.35f);
        }
    }

    public static class FishGeneticSolver
    {
        public static float EvaluateStraightShotFitness(
            FishGenome genome,
            Vector3 spawnPoint,
            Vector3 endPoint,
            Vector3 desiredPoint,
            float maxArenaSpan)
        {
            Vector2 a = new Vector2(spawnPoint.x, spawnPoint.z);
            Vector2 b = new Vector2(endPoint.x, endPoint.z);
            Vector2 p = new Vector2(desiredPoint.x, desiredPoint.z);

            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float closestDist;

            if (lenSq < 0.0001f)
            {
                closestDist = Vector2.Distance(a, p);
            }
            else
            {
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                Vector2 closest = a + ab * t;
                closestDist = Vector2.Distance(closest, p);
            }

            float endDist = Vector2.Distance(b, p);
            float effectiveDist = closestDist * 0.75f + endDist * 0.25f;
            float hitBonus = closestDist < 0.35f ? 0.20f : 0f;

            float score = Mathf.Clamp01(1f - (effectiveDist / Mathf.Max(1f, maxArenaSpan * 0.65f))) + hitBonus;
            return Mathf.Clamp01(score);
        }

        public static List<FishGenome> EvolveGeneration(
            IList<FishGenome> currentGenomes,
            IList<float> fitnessScores,
            float mutationRate,
            float angleMutationDeg)
        {
            List<FishGenome> nextGen = new List<FishGenome>();
            if (currentGenomes == null || currentGenomes.Count == 0)
            {
                return nextGen;
            }

            int count = currentGenomes.Count;
            int bestIndex = 0;
            float bestFitness = float.MinValue;

            for (int i = 0; i < count; i++)
            {
                float fit = (fitnessScores != null && i < fitnessScores.Count) ? fitnessScores[i] : 0f;
                if (fit > bestFitness)
                {
                    bestFitness = fit;
                    bestIndex = i;
                }
            }

            nextGen.Add(currentGenomes[bestIndex]);

            while (nextGen.Count < count)
            {
                FishGenome parentA = SelectParent(currentGenomes, fitnessScores);
                FishGenome parentB = SelectParent(currentGenomes, fitnessScores);

                float deltaAngle = Mathf.DeltaAngle(parentA.LaunchAngleDeg, parentB.LaunchAngleDeg);
                float childAngle = parentA.LaunchAngleDeg + deltaAngle * Random.value;
                float childSpeed = Mathf.Lerp(parentA.SpeedScale, parentB.SpeedScale, Random.value);

                if (Random.value < mutationRate)
                {
                    childAngle += Random.Range(-angleMutationDeg, angleMutationDeg);
                }

                if (Random.value < mutationRate * 0.6f)
                {
                    childSpeed += Random.Range(-0.12f, 0.12f);
                }

                nextGen.Add(new FishGenome(childAngle, childSpeed));
            }

            return nextGen;
        }

        private static FishGenome SelectParent(IList<FishGenome> genomes, IList<float> fitnessScores)
        {
            int bestIdx = Random.Range(0, genomes.Count);
            float bestScore = (fitnessScores != null && bestIdx < fitnessScores.Count) ? fitnessScores[bestIdx] : 0f;

            for (int i = 0; i < 2; i++)
            {
                int idx = Random.Range(0, genomes.Count);
                float score = (fitnessScores != null && idx < fitnessScores.Count) ? fitnessScores[idx] : 0f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = idx;
                }
            }

            return genomes[bestIdx];
        }
    }
}