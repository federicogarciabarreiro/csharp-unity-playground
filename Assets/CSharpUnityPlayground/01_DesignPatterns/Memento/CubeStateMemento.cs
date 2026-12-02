// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    /// <summary>
    /// Instantánea del estado físico simulado del cubo (posición, rotación, velocidades, rebotes y color).
    /// </summary>
    public sealed class CubeStateMemento
    {
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public float VerticalVelocity { get; }
        public Vector3 AngularVelocity { get; }
        public int BounceCount { get; }
        public Color TintColor { get; }

        public CubeStateMemento(
            Vector3 position,
            Quaternion rotation,
            float verticalVelocity,
            Vector3 angularVelocity,
            int bounceCount,
            Color tintColor)
        {
            Position = position;
            Rotation = rotation;
            VerticalVelocity = verticalVelocity;
            AngularVelocity = angularVelocity;
            BounceCount = bounceCount;
            TintColor = tintColor;
        }
    }
}