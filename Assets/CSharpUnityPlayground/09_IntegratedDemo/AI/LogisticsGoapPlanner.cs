// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.AI
{
    public enum DroneWorldFact
    {
        BatteryHealthy,
        AtCharger,
        HasBox,
        AtBox,
        AtDropZone,
        BoxDelivered
    }

    public sealed class LogisticsGoapAction
    {
        public string Name { get; }
        public int Cost { get; }
        public Vector3 TargetWorldPosition { get; }
        public DroneWorldFact? PreconditionFact { get; }
        public bool PreconditionValue { get; }
        public DroneWorldFact EffectFact { get; }
        public bool EffectValue { get; }

        public LogisticsGoapAction(
            string name,
            int cost,
            Vector3 targetWorldPosition,
            DroneWorldFact? preconditionFact,
            bool preconditionValue,
            DroneWorldFact effectFact,
            bool effectValue)
        {
            Name = name;
            Cost = Mathf.Max(1, cost);
            TargetWorldPosition = targetWorldPosition;
            PreconditionFact = preconditionFact;
            PreconditionValue = preconditionValue;
            EffectFact = effectFact;
            EffectValue = effectValue;
        }

        public bool IsApplicable(Dictionary<DroneWorldFact, bool> state)
        {
            if (!PreconditionFact.HasValue) return true;
            return state.TryGetValue(PreconditionFact.Value, out bool val) && val == PreconditionValue;
        }

        public Dictionary<DroneWorldFact, bool> Apply(Dictionary<DroneWorldFact, bool> state)
        {
            var next = new Dictionary<DroneWorldFact, bool>(state);
            next[EffectFact] = EffectValue;
            return next;
        }
    }

    public static class LogisticsGoapPlanner
    {
        private sealed class Node
        {
            public readonly Dictionary<DroneWorldFact, bool> State;
            public readonly Node Parent;
            public readonly LogisticsGoapAction Action;
            public readonly int Cost;
            public readonly int Depth;

            public Node(Dictionary<DroneWorldFact, bool> state, Node parent, LogisticsGoapAction action, int cost, int depth)
            {
                State = state;
                Parent = parent;
                Action = action;
                Cost = cost;
                Depth = depth;
            }
        }

        public static List<LogisticsGoapAction> Plan(
            Dictionary<DroneWorldFact, bool> currentState,
            IList<LogisticsGoapAction> actions,
            DroneWorldFact goalFact,
            bool goalValue,
            int maxDepth = 7)
        {
            var result = new List<LogisticsGoapAction>();
            if (currentState == null || actions == null || actions.Count == 0) return result;
            if (currentState.TryGetValue(goalFact, out bool already) && already == goalValue) return result;

            var queue = new Queue<Node>();
            queue.Enqueue(new Node(new Dictionary<DroneWorldFact, bool>(currentState), null, null, 0, 0));

            Node bestGoal = null;

            while (queue.Count > 0)
            {
                Node current = queue.Dequeue();
                if (bestGoal != null && current.Cost >= bestGoal.Cost) continue;
                if (current.Depth >= maxDepth) continue;

                for (int i = 0; i < actions.Count; i++)
                {
                    LogisticsGoapAction act = actions[i];
                    if (act == null || !act.IsApplicable(current.State)) continue;

                    var nextState = act.Apply(current.State);
                    int nextCost = current.Cost + act.Cost;
                    var child = new Node(nextState, current, act, nextCost, current.Depth + 1);

                    if (nextState.TryGetValue(goalFact, out bool achieved) && achieved == goalValue)
                    {
                        if (bestGoal == null || nextCost < bestGoal.Cost)
                        {
                            bestGoal = child;
                        }
                    }
                    else
                    {
                        queue.Enqueue(child);
                    }
                }
            }

            if (bestGoal == null) return result;

            var stack = new Stack<LogisticsGoapAction>();
            for (Node cursor = bestGoal; cursor != null && cursor.Action != null; cursor = cursor.Parent)
            {
                stack.Push(cursor.Action);
            }

            while (stack.Count > 0)
            {
                result.Add(stack.Pop());
            }

            return result;
        }
    }
}