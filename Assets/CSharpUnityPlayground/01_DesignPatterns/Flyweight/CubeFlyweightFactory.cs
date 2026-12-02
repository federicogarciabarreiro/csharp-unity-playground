// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeFlyweightFactory
    {
        private readonly Dictionary<string, CubeFlyweightType> _flyweights = new Dictionary<string, CubeFlyweightType>();

        public int SharedTypeCount => _flyweights.Count;

        public CubeFlyweightType GetOrCreate(string key, Vector3 sharedScale, Color sharedColor)
        {
            if (_flyweights.TryGetValue(key, out CubeFlyweightType existing))
            {
                return existing;
            }

            CubeFlyweightType created = new CubeFlyweightType(key, sharedScale, sharedColor);
            _flyweights[key] = created;
            return created;
        }

        public void Clear()
        {
            _flyweights.Clear();
        }
    }
}