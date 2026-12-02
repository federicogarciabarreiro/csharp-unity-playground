// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DecisionAI
{
    public enum UtilityActionKind
    {
        Recharge,
        EvadeHazard,
        DeliverCargo
    }

    public struct UtilityContext
    {
        public float Energy01;
        public float HazardProximity01;
        public float CargoReady01;

        public UtilityContext(float energy01, float hazardProximity01, float cargoReady01)
        {
            Energy01 = Mathf.Clamp01(energy01);
            HazardProximity01 = Mathf.Clamp01(hazardProximity01);
            CargoReady01 = Mathf.Clamp01(cargoReady01);
        }
    }

    public sealed class UtilityOption
    {
        public UtilityActionKind Kind { get; }
        public string Label { get; }
        public float Weight { get; }
        public Vector3 TargetPosition { get; }

        public UtilityOption(UtilityActionKind kind, string label, float weight, Vector3 targetPosition)
        {
            Kind = kind;
            Label = label;
            Weight = Mathf.Max(0.1f, weight);
            TargetPosition = targetPosition;
        }

        public float Score(UtilityContext ctx)
        {
            float raw = Kind switch
            {
                UtilityActionKind.Recharge => Mathf.Pow(1f - ctx.Energy01, 1.4f),
                UtilityActionKind.EvadeHazard => Mathf.Pow(ctx.HazardProximity01, 1.25f),
                UtilityActionKind.DeliverCargo => Mathf.Lerp(0.35f, 1.0f, ctx.CargoReady01) * Mathf.Lerp(0.3f, 1.0f, ctx.Energy01),
                _ => 0f
            };

            return Mathf.Clamp01(raw) * Weight;
        }
    }

    public static class UtilityEvaluator
    {
        public static UtilityOption SelectBest(IList<UtilityOption> options, UtilityContext context, out float bestScore)
        {
            bestScore = -1f;
            UtilityOption winner = null;

            if (options == null || options.Count == 0)
            {
                return null;
            }

            for (int i = 0; i < options.Count; i++)
            {
                UtilityOption opt = options[i];
                if (opt == null) continue;

                float s = opt.Score(context);
                if (s > bestScore)
                {
                    bestScore = s;
                    winner = opt;
                }
            }

            return winner;
        }
    }
}