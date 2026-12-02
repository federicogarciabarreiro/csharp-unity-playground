// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class IdleCubeState : IPlaygroundState
    {
        public string StateName => "Idle";

        public void Enter(CubeStateContext context)
        {
            if (context?.Cube == null) return;
            context.Cube.position = new Vector3(context.Origin.x, context.FloorY, context.Origin.z);
            context.Cube.rotation = Quaternion.identity;
            context.Cube.localScale = Vector3.one;
            context.ApplyColor(Color.cyan);
        }

        public void Tick(CubeStateContext context, float deltaTime)
        {
            if (context?.Cube == null) return;
            float pulse = 1f + Mathf.Sin(context.StateTime * 3.0f) * 0.06f;
            context.Cube.localScale = Vector3.one * pulse;
            context.Cube.position = new Vector3(context.Origin.x, context.FloorY * pulse, context.Origin.z);
        }

        public void Exit(CubeStateContext context)
        {
            if (context?.Cube == null) return;
            context.Cube.localScale = Vector3.one;
        }
    }
}