
using CSharpUnityPlayground.DesignPatterns;
using UnityEngine;

public sealed class ZigZagMovementStrategy : IMovementStrategy
{
    private readonly float _forwardSpeed;
    private readonly float _maxTravel;
    private readonly float _zigAmplitude;
    private readonly float _zigFrequency;

    public string StrategyName => "ZigZag";
    public Color TintColor => Color.yellow;

    public ZigZagMovementStrategy(
        float forwardSpeed = 1.5f,
        float maxTravel = 2.4f,
        float zigAmplitude = 1.3f,
        float zigFrequency = 4.5f)
    {
        _forwardSpeed = forwardSpeed;
        _maxTravel = maxTravel;
        _zigAmplitude = zigAmplitude;
        _zigFrequency = zigFrequency;
    }

    public Vector3 EvaluatePosition(float elapsedTime, Vector3 origin, float floorY)
    {
        float offsetX = Mathf.PingPong(elapsedTime * _forwardSpeed, _maxTravel * 2f) - _maxTravel;
        float offsetZ = Mathf.Sin(elapsedTime * _zigFrequency) * _zigAmplitude;
        return new Vector3(origin.x + offsetX, floorY, origin.z + offsetZ);
    }
}