// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    /// <summary>
    /// Interfaz limpia que espera el juego: distancias en metros.
    /// </summary>
    public interface IMetricDistanceSensor
    {
        float GetDistanceMeters(Vector3 origin, Vector3 target);
        bool IsWithinRangeMeters(Vector3 origin, Vector3 target, float maxRangeMeters);
    }
}