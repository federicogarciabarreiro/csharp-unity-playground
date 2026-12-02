// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeSpecBuilder
    {
        private CubeBuildSpec _spec = new CubeBuildSpec();

        public CubeSpecBuilder Reset()
        {
            _spec = new CubeBuildSpec();
            return this;
        }

        public CubeSpecBuilder WithName(string presetName)
        {
            _spec.PresetName = string.IsNullOrWhiteSpace(presetName) ? "Cubo" : presetName;
            return this;
        }

        public CubeSpecBuilder WithScale(Vector3 scale)
        {
            _spec.Scale = scale;
            return this;
        }

        public CubeSpecBuilder WithElevation(float elevationY)
        {
            _spec.ElevationY = elevationY;
            return this;
        }

        public CubeSpecBuilder WithYaw(float yawDegrees)
        {
            _spec.YawDegrees = yawDegrees;
            return this;
        }

        public CubeSpecBuilder WithColor(Color tintColor)
        {
            _spec.TintColor = tintColor;
            return this;
        }

        public CubeBuildSpec Build()
        {
            CubeBuildSpec result = _spec;
            _spec = new CubeBuildSpec();
            return result;
        }
    }
}