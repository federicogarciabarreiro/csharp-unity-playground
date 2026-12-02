// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

namespace CSharpUnityPlayground.DesignPatterns
{
    public interface IPlaygroundPrototype<out T>
    {
        T Clone();
    }
}