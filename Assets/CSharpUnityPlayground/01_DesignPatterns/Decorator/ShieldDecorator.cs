// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class ShieldDecorator : CubeStatDecorator
    {
        private readonly float _bonusScale;
        private readonly float _bonusPower;

        public ShieldDecorator(IStatNode inner, float bonusPower = 5f, float bonusScale = 0.25f)
            : base(inner)
        {
            _bonusPower = bonusPower;
            _bonusScale = bonusScale;
        }

        public override string Describe() => $"{Inner.Describe()} + Escudo";

        public override float GetPower() => Inner.GetPower() + _bonusPower;

        public override float GetScaleMultiplier() => Inner.GetScaleMultiplier() + _bonusScale;
    }
}