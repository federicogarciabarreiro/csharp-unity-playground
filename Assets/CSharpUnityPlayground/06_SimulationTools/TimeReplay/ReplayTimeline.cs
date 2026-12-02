// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.SimulationTools
{
    public struct ReplaySnapshot
    {
        public float TimeStamp;
        public Vector3 Position;
        public Vector3 Velocity;
        public int WaypointIndex;

        public ReplaySnapshot(float timeStamp, Vector3 position, Vector3 velocity, int waypointIndex)
        {
            TimeStamp = timeStamp;
            Position = position;
            Velocity = velocity;
            WaypointIndex = waypointIndex;
        }
    }

    public sealed class ReplayTimeline
    {
        private readonly int _maxFrames;
        private readonly List<ReplaySnapshot> _frames;

        public int Count => _frames.Count;
        public int MaxFrames => _maxFrames;

        public ReplayTimeline(int maxFrames = 15)
        {
            _maxFrames = Mathf.Clamp(maxFrames, 1, 15);
            _frames = new List<ReplaySnapshot>(_maxFrames);
        }

        public void Clear()
        {
            _frames.Clear();
        }

        public void Record(ReplaySnapshot snapshot)
        {
            if (_frames.Count >= _maxFrames)
            {
                _frames.RemoveAt(0);
            }
            _frames.Add(snapshot);
        }

        public bool TryGetFrame(int index, out ReplaySnapshot snapshot)
        {
            if (index >= 0 && index < _frames.Count)
            {
                snapshot = _frames[index];
                return true;
            }

            snapshot = default;
            return false;
        }
    }
}