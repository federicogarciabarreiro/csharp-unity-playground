// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubePrototypeSpec : IPlaygroundPrototype<CubePrototypeSpec>
    {
        public string Label { get; set; }
        public Vector3 Scale { get; set; }
        public Quaternion Rotation { get; set; }
        public Color TintColor { get; set; }
        public int Generation { get; set; }

        public CubePrototypeSpec(string label, Vector3 scale, Quaternion rotation, Color tintColor, int generation = 0)
        {
            Label = label;
            Scale = scale;
            Rotation = rotation;
            TintColor = tintColor;
            Generation = generation;
        }

        public CubePrototypeSpec Clone()
        {
            return new CubePrototypeSpec(
                $"{Label}_Clone",
                Scale,
                Rotation,
                TintColor,
                Generation + 1
            );
        }
    }
}