// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

namespace CSharpUnityPlayground.DesignPatterns
{
    public interface IPlaygroundState
    {
        string StateName { get; }
        void Enter(CubeStateContext context);
        void Tick(CubeStateContext context, float deltaTime);
        void Exit(CubeStateContext context);
    }
}