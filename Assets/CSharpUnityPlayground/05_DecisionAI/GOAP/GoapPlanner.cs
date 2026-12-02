// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DecisionAI
{
    public enum WorldFact
    {
        HasWeapon,
        HasAmmo,
        AtWeapon,
        AtAmmo,
        AtDucks,
        HasKey,
        AtDoor,
        DoorOpened
    }

    public sealed class GoapActionSpec
    {
        public string Name { get; }
        public int Cost { get; }
        public Vector3 TargetPosition { get; }
        public WorldFact? RequiredFact { get; }
        public bool RequiredValue { get; }
        public WorldFact? SecondaryRequiredFact { get; }
        public bool SecondaryRequiredValue { get; }
        public WorldFact EffectFact { get; }
        public bool EffectValue { get; }

        public GoapActionSpec(
            string name,
            int cost,
            Vector3 targetPosition,
            WorldFact? requiredFact,
            bool requiredValue,
            WorldFact? secondaryRequiredFact,
            bool secondaryRequiredValue,
            WorldFact effectFact,
            bool effectValue)
        {
            Name = name;
            Cost = Mathf.Max(1, cost);
            TargetPosition = targetPosition;
            RequiredFact = requiredFact;
            RequiredValue = requiredValue;
            SecondaryRequiredFact = secondaryRequiredFact;
            SecondaryRequiredValue = secondaryRequiredValue;
            EffectFact = effectFact;
            EffectValue = effectValue;
        }

        public bool IsApplicable(Dictionary<WorldFact, bool> state)
        {
            if (RequiredFact.HasValue)
            {
                if (!state.TryGetValue(RequiredFact.Value, out bool v1) || v1 != RequiredValue)
                {
                    return false;
                }
            }

            if (SecondaryRequiredFact.HasValue)
            {
                if (!state.TryGetValue(SecondaryRequiredFact.Value, out bool v2) || v2 != SecondaryRequiredValue)
                {
                    return false;
                }
            }

            return true;
        }

        public Dictionary<WorldFact, bool> ApplyTo(Dictionary<WorldFact, bool> state)
        {
            Dictionary<WorldFact, bool> next = new Dictionary<WorldFact, bool>(state);
            next[EffectFact] = EffectValue;
            return next;
        }
    }

    public static class GoapPlanner
    {
        private sealed class PlanNode
        {
            public readonly Dictionary<WorldFact, bool> State;
            public readonly PlanNode Parent;
            public readonly GoapActionSpec Action;
            public readonly int AccumulatedCost;
            public readonly int Depth;

            public PlanNode(
                Dictionary<WorldFact, bool> state,
                PlanNode parent,
                GoapActionSpec action,
                int accumulatedCost,
                int depth)
            {
                State = state;
                Parent = parent;
                Action = action;
                AccumulatedCost = accumulatedCost;
                Depth = depth;
            }
        }

        public static List<GoapActionSpec> BuildPlan(
            Dictionary<WorldFact, bool> currentState,
            IList<GoapActionSpec> availableActions,
            WorldFact goalFact,
            bool goalValue,
            int maxDepth = 8)
        {
            List<GoapActionSpec> result = new List<GoapActionSpec>();
            if (currentState == null || availableActions == null || availableActions.Count == 0)
            {
                return result;
            }

            if (currentState.TryGetValue(goalFact, out bool already) && already == goalValue)
            {
                return result;
            }

            Queue<PlanNode> queue = new Queue<PlanNode>();
            queue.Enqueue(new PlanNode(new Dictionary<WorldFact, bool>(currentState), null, null, 0, 0));

            PlanNode bestGoalNode = null;

            while (queue.Count > 0)
            {
                PlanNode node = queue.Dequeue();
                if (bestGoalNode != null && node.AccumulatedCost >= bestGoalNode.AccumulatedCost)
                {
                    continue;
                }

                if (node.Depth >= maxDepth)
                {
                    continue;
                }

                for (int i = 0; i < availableActions.Count; i++)
                {
                    GoapActionSpec action = availableActions[i];
                    if (action == null || !action.IsApplicable(node.State))
                    {
                        continue;
                    }

                    Dictionary<WorldFact, bool> nextState = action.ApplyTo(node.State);
                    int nextCost = node.AccumulatedCost + action.Cost;
                    PlanNode child = new PlanNode(nextState, node, action, nextCost, node.Depth + 1);

                    if (nextState.TryGetValue(goalFact, out bool achieved) && achieved == goalValue)
                    {
                        if (bestGoalNode == null || nextCost < bestGoalNode.AccumulatedCost)
                        {
                            bestGoalNode = child;
                        }
                    }
                    else
                    {
                        queue.Enqueue(child);
                    }
                }
            }

            if (bestGoalNode == null)
            {
                return result;
            }

            Stack<GoapActionSpec> stack = new Stack<GoapActionSpec>();
            PlanNode cursor = bestGoalNode;
            while (cursor != null && cursor.Action != null)
            {
                stack.Push(cursor.Action);
                cursor = cursor.Parent;
            }

            while (stack.Count > 0)
            {
                result.Add(stack.Pop());
            }

            return result;
        }
    }
}