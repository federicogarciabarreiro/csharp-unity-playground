// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeBuildSpec
    {
        public string PresetName { get; set; } = "Compacto";
        public Vector3 Scale { get; set; } = Vector3.one;
        public float ElevationY { get; set; } = 0.5f;
        public float YawDegrees { get; set; }
        public Color TintColor { get; set; } = Color.cyan;
    }
}