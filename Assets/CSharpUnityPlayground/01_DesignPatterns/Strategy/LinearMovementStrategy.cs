// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class LinearMovementStrategy : IMovementStrategy
    {
        private readonly float _speed;
        private readonly float _maxTravel;

        public string StrategyName => "Lineal";
        public Color TintColor => Color.green;

        public LinearMovementStrategy(float speed = 1.6f, float maxTravel = 2.6f)
        {
            _speed = speed;
            _maxTravel = maxTravel;
        }

        public Vector3 EvaluatePosition(float elapsedTime, Vector3 origin, float floorY)
        {
            float offsetX = Mathf.PingPong(elapsedTime * _speed, _maxTravel * 2f) - _maxTravel;
            return new Vector3(origin.x + offsetX, floorY, origin.z);
        }
    }

}