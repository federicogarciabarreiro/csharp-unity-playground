// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    /// <summary>
    /// Adaptador que traduce LegacyCentimeterSensor (cm) a IMetricDistanceSensor (m).
    /// </summary>
    public sealed class CentimeterToMeterAdapter : IMetricDistanceSensor
    {
        private readonly LegacyCentimeterSensor _legacySensor;

        public CentimeterToMeterAdapter(LegacyCentimeterSensor legacySensor)
        {
            _legacySensor = legacySensor ?? throw new ArgumentNullException(nameof(legacySensor));
        }

        public float GetDistanceMeters(Vector3 origin, Vector3 target)
        {
            float cm = _legacySensor.MeasureGapInCentimeters(origin, target);
            return cm * 0.01f;
        }

        public bool IsWithinRangeMeters(Vector3 origin, Vector3 target, float maxRangeMeters)
        {
            return GetDistanceMeters(origin, target) <= Mathf.Max(0f, maxRangeMeters);
        }
    }
}