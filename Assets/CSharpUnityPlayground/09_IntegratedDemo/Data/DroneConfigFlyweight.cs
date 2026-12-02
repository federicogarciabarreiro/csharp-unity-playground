// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Data
{
    [CreateAssetMenu(
        fileName = "DroneConfigFlyweight",
        menuName = "CSharpUnityPlayground/IntegratedDemo/Drone Config Flyweight")]
    public sealed class DroneConfigFlyweight : ScriptableObject
    {
        [Header("Movimiento y ruta")]
        [SerializeField, Min(0.1f)] private float moveSpeed = 4f;
        [SerializeField, Min(0.05f)] private float waypointReachDistance = 0.15f;
        [SerializeField, Min(0.1f)] private float obstacleAvoidanceRadius = 1.1f;

        [Header("Batería por tick")]
        [SerializeField, Min(0f)] private float batteryDrainPerTick = 0.35f;
        [SerializeField, Min(0f)] private float batteryRechargePerTick = 2.5f;
        [SerializeField, Range(5f, 80f)] private float lowBatteryThreshold = 25f;
        [SerializeField, Min(1f)] private float maxBattery = 100f;

        public float MoveSpeed => moveSpeed;
        public float WaypointReachDistance => waypointReachDistance;
        public float ObstacleAvoidanceRadius => obstacleAvoidanceRadius;
        public float BatteryDrainPerTick => batteryDrainPerTick;
        public float BatteryRechargePerTick => batteryRechargePerTick;
        public float LowBatteryThreshold => lowBatteryThreshold;
        public float MaxBattery => maxBattery;

        private void OnValidate()
        {
            moveSpeed = Mathf.Max(0.1f, moveSpeed);
            waypointReachDistance = Mathf.Max(0.05f, waypointReachDistance);
            obstacleAvoidanceRadius = Mathf.Max(0.1f, obstacleAvoidanceRadius);
            batteryDrainPerTick = Mathf.Max(0f, batteryDrainPerTick);
            batteryRechargePerTick = Mathf.Max(0f, batteryRechargePerTick);
            maxBattery = Mathf.Max(1f, maxBattery);
            lowBatteryThreshold = Mathf.Clamp(lowBatteryThreshold, 1f, maxBattery);
        }
    }
}