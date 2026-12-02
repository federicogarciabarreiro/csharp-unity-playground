// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class AlertCubeState : IPlaygroundState
    {
        private readonly float _spinSpeed;
        private readonly float _bobHeight;

        public string StateName => "Alert";

        public AlertCubeState(float spinSpeed = 240f, float bobHeight = 0.65f)
        {
            _spinSpeed = spinSpeed;
            _bobHeight = bobHeight;
        }

        public void Enter(CubeStateContext context)
        {
            if (context?.Cube == null) return;
            context.ApplyColor(new Color(0.95f, 0.52f, 0.12f));
        }

        public void Tick(CubeStateContext context, float deltaTime)
        {
            if (context?.Cube == null) return;
            context.Cube.Rotate(0f, _spinSpeed * deltaTime, 0f, Space.World);
            float bob = Mathf.Abs(Mathf.Sin(context.StateTime * 5.0f)) * _bobHeight;
            context.Cube.position = new Vector3(context.Origin.x, context.FloorY + bob, context.Origin.z);
        }

        public void Exit(CubeStateContext context)
        {
            if (context?.Cube == null) return;
            context.Cube.rotation = Quaternion.identity;
        }
    }
}