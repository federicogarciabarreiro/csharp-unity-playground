
using CSharpUnityPlayground.DesignPatterns;
using UnityEngine;

public sealed class CircularMovementStrategy : IMovementStrategy
{
    private readonly float _radius;
    private readonly float _angularSpeed;

    public string StrategyName => "Circular";
    public Color TintColor => new Color(0.25f, 0.75f, 1.0f);

    public CircularMovementStrategy(float radius = 1.8f, float angularSpeed = 2.0f)
    {
        _radius = radius;
        _angularSpeed = angularSpeed;
    }

    public Vector3 EvaluatePosition(float elapsedTime, Vector3 origin, float floorY)
    {
        float angle = elapsedTime * _angularSpeed;
        float x = origin.x + Mathf.Cos(angle) * _radius;
        float z = origin.z + Mathf.Sin(angle) * _radius;
        return new Vector3(x, floorY, z);
    }
}