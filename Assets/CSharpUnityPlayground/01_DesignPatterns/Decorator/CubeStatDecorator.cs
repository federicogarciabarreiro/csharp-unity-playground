// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;

namespace CSharpUnityPlayground.DesignPatterns
{
    public abstract class CubeStatDecorator : IStatNode
    {
        protected readonly IStatNode Inner;

        protected CubeStatDecorator(IStatNode inner)
        {
            Inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        public virtual string Describe() => Inner.Describe();
        public virtual float GetPower() => Inner.GetPower();
        public virtual float GetScaleMultiplier() => Inner.GetScaleMultiplier();
    }
}