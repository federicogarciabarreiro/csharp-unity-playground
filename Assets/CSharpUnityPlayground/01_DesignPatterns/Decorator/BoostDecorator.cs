// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class BoostDecorator : CubeStatDecorator
    {
        private readonly float _powerMultiplier;
        private readonly float _bonusScale;

        public BoostDecorator(IStatNode inner, float powerMultiplier = 1.5f, float bonusScale = 0.2f)
            : base(inner)
        {
            _powerMultiplier = powerMultiplier;
            _bonusScale = bonusScale;
        }

        public override string Describe() => $"{Inner.Describe()} + Boost";

        public override float GetPower() => Inner.GetPower() * _powerMultiplier;

        public override float GetScaleMultiplier() => Inner.GetScaleMultiplier() + _bonusScale;
    }
}