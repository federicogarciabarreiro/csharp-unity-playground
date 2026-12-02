// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class BaseCubeNode : IStatNode
    {
        private readonly float _basePower;

        public BaseCubeNode(float basePower = 10f)
        {
            _basePower = basePower;
        }

        public string Describe() => "Cubo Base";

        public float GetPower() => _basePower;

        public float GetScaleMultiplier() => 1.0f;
    }
}