// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using UnityEngine;

namespace CSharpUnityPlayground.SimulationTools
{
    public sealed class FixedTickRunner
    {
        private readonly float _tickInterval;
        private float _accumulator;
        private int _tickCount;

        public float TickInterval => _tickInterval;
        public int TickCount => _tickCount;
        public float InterpolationAlpha => _tickInterval > 0.0001f ? Mathf.Clamp01(_accumulator / _tickInterval) : 0f;

        public FixedTickRunner(float ticksPerSecond)
        {
            float safeRate = Mathf.Clamp(ticksPerSecond, 1f, 60f);
            _tickInterval = 1f / safeRate;
        }

        public void Reset(int initialTick = 0)
        {
            _accumulator = 0f;
            _tickCount = Mathf.Max(0, initialTick);
        }

        public int Advance(float deltaTime, Action<int, float> onTick)
        {
            if (deltaTime <= 0f)
            {
                return 0;
            }

            _accumulator += Mathf.Min(deltaTime, 0.25f);
            int executed = 0;

            while (_accumulator >= _tickInterval)
            {
                _accumulator -= _tickInterval;
                _tickCount++;
                executed++;
                onTick?.Invoke(_tickCount, _tickInterval);
            }

            return executed;
        }

        public void StepSingleTick(Action<int, float> onTick)
        {
            _accumulator = 0f;
            _tickCount++;
            onTick?.Invoke(_tickCount, _tickInterval);
        }
    }
}