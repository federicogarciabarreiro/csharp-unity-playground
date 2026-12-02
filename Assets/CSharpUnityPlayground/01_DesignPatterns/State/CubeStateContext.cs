// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeStateContext
    {
        public Transform Cube { get; }
        public Vector3 Origin { get; }
        public float FloorY { get; }
        public float StateTime { get; set; }
        public IPlaygroundState CurrentState { get; private set; }

        private readonly MaterialPropertyBlock _propBlock;

        public CubeStateContext(Transform cube, Vector3 origin, float floorY, MaterialPropertyBlock propBlock)
        {
            Cube = cube;
            Origin = origin;
            FloorY = floorY;
            _propBlock = propBlock;
        }

        public void SetState(IPlaygroundState nextState)
        {
            if (nextState == null) return;

            CurrentState?.Exit(this);
            CurrentState = nextState;
            StateTime = 0f;
            CurrentState.Enter(this);
        }

        public void Tick(float deltaTime)
        {
            StateTime += deltaTime;
            CurrentState?.Tick(this, deltaTime);
        }

        public void ApplyColor(Color color)
        {
            if (Cube == null || _propBlock == null) return;
            Renderer rend = Cube.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}