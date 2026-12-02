// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class PatrolCubeState : IPlaygroundState
    {
        private readonly float _speed;
        private readonly float _rangeX;

        public string StateName => "Patrol";

        public PatrolCubeState(float speed = 2.0f, float rangeX = 2.4f)
        {
            _speed = speed;
            _rangeX = rangeX;
        }

        public void Enter(CubeStateContext context)
        {
            if (context?.Cube == null) return;
            context.Cube.rotation = Quaternion.identity;
            context.Cube.localScale = Vector3.one;
            context.ApplyColor(Color.green);
        }

        public void Tick(CubeStateContext context, float deltaTime)
        {
            if (context?.Cube == null) return;
            float x = context.Origin.x + Mathf.Sin(context.StateTime * _speed) * _rangeX;
            context.Cube.position = new Vector3(x, context.FloorY, context.Origin.z);
        }

        public void Exit(CubeStateContext context)
        {
        }
    }
}