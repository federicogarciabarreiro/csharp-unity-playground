// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public interface IMovementStrategy
    {
        string StrategyName { get; }
        Color TintColor { get; }
        Vector3 EvaluatePosition(float elapsedTime, Vector3 origin, float floorY);
    }
}