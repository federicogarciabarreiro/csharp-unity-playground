// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public interface ICubeFactory
    {
        string FactoryName { get; }
        GameObject CreateCube(Transform parent, Vector3 groundPosition, MaterialPropertyBlock propBlock);
    }
}