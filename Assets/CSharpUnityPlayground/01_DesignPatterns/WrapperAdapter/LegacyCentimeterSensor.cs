// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    /// <summary>
    /// Sistema antiguo / externo que trabaja en centímetros y con nombres propios.
    /// </summary>
    public sealed class LegacyCentimeterSensor
    {
        public float MeasureGapInCentimeters(Vector3 fromWorld, Vector3 toWorld)
        {
            return Vector3.Distance(fromWorld, toWorld) * 100f;
        }
    }
}