// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.DesignPatterns;
using CSharpUnityPlayground.IntegratedDemo.AI;
using CSharpUnityPlayground.Steering;
using Unity.Cinemachine;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Drones
{
    public enum DroneControlMode
    {
        LogisticsGoap = 0,
        PatternStrategy = 1,
        ManualHold = 2
    }

    public sealed class DroneAgentController : MonoBehaviour
    {
        [Header("Identidad y Cámaras Embarcadas (3 Cámaras)")]
        [SerializeField] private string droneId = "Dron-1";
        [SerializeField] private List<CinemachineCamera> onboardCameras = new List<CinemachineCamera>();
        [SerializeField] private int onboardActivePriority = 25;
        [SerializeField] private int onboardInactivePriority = 5;

        [Header("Parámetros Independientes de Unidad")]
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private float maxForce = 10f;
        [SerializeField] private float agentRadius = 0.45f;
        [SerializeField] private float lookAheadDistance = 2.0f;
        [Range(0f, 100f)][SerializeField] private float batteryPercent = 100f;
        [SerializeField] private float lowBatteryThreshold = 25f;
        [SerializeField] private float batteryDrainPerMeter = 0.35f;
        [SerializeField] private float batteryRechargePerSecond = 25f;

        [Header("Referencias de Entorno")]
        [SerializeField] private Transform chargerStation;
        [SerializeField] private Transform defaultDropZone;
        [SerializeField] private BoardMazePathAdapter pathAdapter;
        public float MoveSpeed => moveSpeed;
        private IMovementStrategy _activePatternStrategy;
        private DroneControlMode _mode = DroneControlMode.LogisticsGoap;
        private int _currentCameraIndex;
        private Vector3 _velocity;
        private Vector3 _patternOrigin;
        private float _patternElapsed;
        private bool _hasBox;
        private Transform _currentBoxTarget;
        private readonly Queue<Vector3> _currentWaypoints = new Queue<Vector3>();
        private string _currentActionName = "Idle";

        public string DroneId => droneId;
        public float BatteryPercent => batteryPercent;
        public bool IsLowBattery => batteryPercent <= lowBatteryThreshold;
        public bool HasBox => _hasBox;
        public string CurrentActionName => _currentActionName;
        public int CurrentCameraIndex => _currentCameraIndex;

        private void Awake()
        {
            _patternOrigin = transform.position;
            SetOnboardCamera(0);
        }

        public void SetOnboardCamera(int index)
        {
            if (onboardCameras == null || onboardCameras.Count == 0) return;
            _currentCameraIndex = ((index % onboardCameras.Count) + onboardCameras.Count) % onboardCameras.Count;

            for (int i = 0; i < onboardCameras.Count; i++)
            {
                if (onboardCameras[i] != null)
                {
                    onboardCameras[i].Priority = (i == _currentCameraIndex) ? onboardActivePriority : onboardInactivePriority;
                }
            }
        }

        public void CycleOnboardCamera()
        {
            SetOnboardCamera(_currentCameraIndex + 1);
        }

        public void SetIndependentSpeed(float speed)
        {
            moveSpeed = Mathf.Max(0.2f, speed);
        }

        public void SetBatteryPercent(float value)
        {
            batteryPercent = Mathf.Clamp(value, 0f, 100f);
        }

        public void ForceLowBattery()
        {
            batteryPercent = Mathf.Min(batteryPercent, lowBatteryThreshold * 0.5f);
            ReplanLogistics();
        }

        public void SetMovementPattern(IMovementStrategy strategy)
        {
            _activePatternStrategy = strategy;
            _patternOrigin = transform.position;
            _patternElapsed = 0f;
            _mode = strategy != null ? DroneControlMode.PatternStrategy : DroneControlMode.LogisticsGoap;
            _currentActionName = strategy != null ? $"Patrón: {strategy.StrategyName}" : "GOAP";
        }

        public void ClearPatternToGoap()
        {
            _activePatternStrategy = null;
            _mode = DroneControlMode.LogisticsGoap;
            ReplanLogistics();
        }

        public void AssignBoxTask(Transform boxTransform, Transform dropZone = null)
        {
            _currentBoxTarget = boxTransform;
            if (dropZone != null) defaultDropZone = dropZone;
            _mode = DroneControlMode.LogisticsGoap;
            ReplanLogistics();
        }

        public void ReplanLogistics()
        {
            _currentWaypoints.Clear();

            var state = new Dictionary<DroneWorldFact, bool>
            {
                { DroneWorldFact.BatteryHealthy, !IsLowBattery },
                { DroneWorldFact.AtCharger, chargerStation != null && Vector3.Distance(transform.position, chargerStation.position) < 1.2f },
                { DroneWorldFact.HasBox, _hasBox },
                { DroneWorldFact.AtBox, _currentBoxTarget != null && Vector3.Distance(transform.position, _currentBoxTarget.position) < 1.2f },
                { DroneWorldFact.AtDropZone, defaultDropZone != null && Vector3.Distance(transform.position, defaultDropZone.position) < 1.2f },
                { DroneWorldFact.BoxDelivered, false }
            };

            var actions = new List<LogisticsGoapAction>();

            if (chargerStation != null)
            {
                actions.Add(new LogisticsGoapAction(
                    "Ir a Recarga", 1, chargerStation.position,
                    DroneWorldFact.BatteryHealthy, false, DroneWorldFact.AtCharger, true));

                actions.Add(new LogisticsGoapAction(
                    "Recargar Batería", 1, chargerStation.position,
                    DroneWorldFact.AtCharger, true, DroneWorldFact.BatteryHealthy, true));
            }

            if (_currentBoxTarget != null)
            {
                actions.Add(new LogisticsGoapAction(
                    "Ir a Caja", 2, _currentBoxTarget.position,
                    DroneWorldFact.BatteryHealthy, true, DroneWorldFact.AtBox, true));

                actions.Add(new LogisticsGoapAction(
                    "Recoger Caja", 1, _currentBoxTarget.position,
                    DroneWorldFact.AtBox, true, DroneWorldFact.HasBox, true));
            }

            if (defaultDropZone != null)
            {
                actions.Add(new LogisticsGoapAction(
                    "Ir a Entrega", 2, defaultDropZone.position,
                    DroneWorldFact.HasBox, true, DroneWorldFact.AtDropZone, true));

                actions.Add(new LogisticsGoapAction(
                    "Entregar Caja", 1, defaultDropZone.position,
                    DroneWorldFact.AtDropZone, true, DroneWorldFact.BoxDelivered, true));
            }

            List<LogisticsGoapAction> plan = LogisticsGoapPlanner.Plan(state, actions, DroneWorldFact.BoxDelivered, true);
            if (plan.Count > 0)
            {
                LogisticsGoapAction nextStep = plan[0];
                _currentActionName = nextStep.Name;
                EnqueuePathTo(nextStep.TargetWorldPosition);
            }
            else if (IsLowBattery && chargerStation != null)
            {
                _currentActionName = "Emergencia Batería -> Recarga";
                EnqueuePathTo(chargerStation.position);
            }
            else
            {
                _currentActionName = "En Espera";
            }
        }

        public void TickSimulation(float deltaTime, float globalSpeedMultiplier, IList<CircularObstacle2D> obstacles)
        {
            if (deltaTime <= 0f) return;

            float effectiveSpeed = moveSpeed * Mathf.Max(0.1f, globalSpeedMultiplier);
            Vector3 previousPos = transform.position;

            if (_mode == DroneControlMode.PatternStrategy && _activePatternStrategy != null)
            {
                _patternElapsed += deltaTime * Mathf.Max(0.1f, globalSpeedMultiplier);
                Vector3 desiredPos = _activePatternStrategy.EvaluatePosition(_patternElapsed, _patternOrigin, transform.position.y);
                Vector3 toDesired = desiredPos - transform.position;
                Vector3 desiredVel = toDesired.sqrMagnitude > 0.001f
                    ? Vector3.ClampMagnitude(toDesired / Mathf.Max(0.01f, deltaTime), effectiveSpeed)
                    : Vector3.zero;

                ApplySteeringAndMove(desiredVel, effectiveSpeed, deltaTime, obstacles);
            }
            else if (_mode == DroneControlMode.LogisticsGoap)
            {
                if (_currentWaypoints.Count == 0)
                {
                    HandleArrivalOrRecharge(deltaTime);
                }
                else
                {
                    Vector3 wp = _currentWaypoints.Peek();
                    Vector3 toWp = wp - transform.position;
                    toWp.y = 0f;

                    if (toWp.magnitude <= 0.35f)
                    {
                        _currentWaypoints.Dequeue();
                        if (_currentWaypoints.Count == 0)
                        {
                            HandleArrivalOrRecharge(deltaTime);
                        }
                    }
                    else
                    {
                        Vector3 desiredVel = toWp.normalized * effectiveSpeed;
                        ApplySteeringAndMove(desiredVel, effectiveSpeed, deltaTime, obstacles);
                    }
                }
            }

            float movedDist = Vector3.Distance(previousPos, transform.position);
            if (movedDist > 0.0001f)
            {
                float loadFactor = _hasBox ? 1.35f : 1.0f;
                batteryPercent = Mathf.Max(0f, batteryPercent - movedDist * batteryDrainPerMeter * loadFactor);

                if (batteryPercent <= lowBatteryThreshold && _currentActionName != "Ir a Recarga" && _currentActionName != "Recargar Batería")
                {
                    ReplanLogistics();
                }
            }
        }

        public void ResetAgentState(Vector3 initialPosition)
        {
            _hasBox = false;
            _currentBoxTarget = null;
            _currentWaypoints.Clear();
            _velocity = Vector3.zero;
            batteryPercent = 100f;
            _activePatternStrategy = null;
            _mode = DroneControlMode.LogisticsGoap;
            _currentActionName = "Listo";
            transform.position = initialPosition;
            _patternOrigin = initialPosition;
        }

        private void EnqueuePathTo(Vector3 targetPos)
        {
            _currentWaypoints.Clear();
            if (pathAdapter != null)
            {
                List<Vector3> path = pathAdapter.ComputeWorldPath(transform.position, targetPos, transform.position.y);
                for (int i = 0; i < path.Count; i++)
                {
                    _currentWaypoints.Enqueue(path[i]);
                }
            }
            else
            {
                _currentWaypoints.Enqueue(new Vector3(targetPos.x, transform.position.y, targetPos.z));
            }
        }

        private void HandleArrivalOrRecharge(float deltaTime)
        {
            if (chargerStation != null && Vector3.Distance(transform.position, chargerStation.position) < 1.3f && batteryPercent < 99f)
            {
                _currentActionName = "Cargando...";
                batteryPercent = Mathf.Min(100f, batteryPercent + batteryRechargePerSecond * deltaTime);
                if (batteryPercent >= 95f)
                {
                    ReplanLogistics();
                }
                return;
            }

            if (!_hasBox && _currentBoxTarget != null && Vector3.Distance(transform.position, _currentBoxTarget.position) < 1.3f)
            {
                _hasBox = true;
                _currentBoxTarget.gameObject.SetActive(false);
                ReplanLogistics();
                return;
            }

            if (_hasBox && defaultDropZone != null && Vector3.Distance(transform.position, defaultDropZone.position) < 1.3f)
            {
                _hasBox = false;
                _currentBoxTarget = null;
                ReplanLogistics();
            }
        }

        private void ApplySteeringAndMove(Vector3 desiredVel, float effectiveSpeed, float deltaTime, IList<CircularObstacle2D> obstacles)
        {
            Vector3 seekForce = SteeringBehaviors.ComputeSeek(transform.position, _velocity, transform.position + desiredVel, effectiveSpeed, maxForce);
            Vector3 avoidForce = ObstacleAvoidanceSteering.ComputeAvoidance(
                transform.position, _velocity, obstacles, effectiveSpeed, maxForce, lookAheadDistance, agentRadius, out _);

            _velocity += (seekForce + avoidForce) * deltaTime;
            _velocity.y = 0f;
            _velocity = Vector3.ClampMagnitude(_velocity, effectiveSpeed);

            transform.position += _velocity * deltaTime;

            if (_velocity.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(_velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 10f * deltaTime);
            }
        }
    }
}