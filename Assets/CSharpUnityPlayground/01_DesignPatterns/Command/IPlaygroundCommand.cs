// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

namespace CSharpUnityPlayground.DesignPatterns
{
    public interface IPlaygroundCommand
    {
        string Description { get; }
        void Execute();
        void Undo();
    }
}