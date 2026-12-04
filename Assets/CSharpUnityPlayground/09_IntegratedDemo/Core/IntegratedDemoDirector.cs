// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using CSharpUnityPlayground.DesignPatterns;
using CSharpUnityPlayground.IntegratedDemo.AI;
using CSharpUnityPlayground.IntegratedDemo.Drones;
using CSharpUnityPlayground.SimulationTools;
using CSharpUnityPlayground.Steering;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Core
{
    public sealed class IntegratedDemoDirector : MonoBehaviour
    {
        [Header("Drones y Rivales")]
        [SerializeField] private List<DroneAgentController> drones = new List<DroneAgentController>();
        [SerializeField] private List<RivalDroneAgent> rivalDrones = new List<RivalDroneAgent>();

        [Header("Tablero, Laberinto y Logística")]
        [SerializeField] private BoardMazePathAdapter mazeAdapter;
        [SerializeField] private GameObject boxPrefab;
        [SerializeField] private GameObject obstaclePrefab;
        [SerializeField] private float obstacleRadius = 0.6f;

        [Header("Pool de Objetos")]
        [SerializeField][Min(0)] private int initialPoolSize = 8;
        [SerializeField][Min(1)] private int maxPoolSize = 64;

        [Header("Ritmo y Parámetros Globales (Mesas 11 y 12)")]
        [SerializeField] private float ticksPerSecond = 30f;
        [SerializeField][Range(0.2f, 3.0f)] private float globalSpeedMultiplier = 1.0f;
        [SerializeField] private float autoSpawnInterval = 6f;
        [SerializeField] private bool autoSpawnEnabled = false;
        [SerializeField] private bool isPaused = false;

        private Transform _dropZone;
        private FixedTickRunner _tickRunner;
        private readonly Queue<GameObject> _boxPool = new Queue<GameObject>();
        private readonly Queue<GameObject> _obstaclePool = new Queue<GameObject>();
        private readonly PlaygroundEventBus _eventBus = new PlaygroundEventBus();
        private readonly List<Transform> _activeBoxes = new List<Transform>();
        private readonly List<GameObject> _activeObstacles = new List<GameObject>();
        private readonly List<CircularObstacle2D> _obstacleBuffer = new List<CircularObstacle2D>();
        private readonly List<Vector3> _initialDronePositions = new List<Vector3>();
        private readonly List<Vector3> _initialRivalPositions = new List<Vector3>();

        private float _spawnTimer;
        private int _seedCounter = 100;

        public PlaygroundEventBus EventBus => _eventBus;
        public bool IsPaused => isPaused;

        private Transform Anchor => mazeAdapter != null ? mazeAdapter.CenterAnchor : transform;
        private float EffectiveStep => mazeAdapter != null ? mazeAdapter.EffectiveStep : 1.0f;

        private void Awake()
        {
            if (mazeAdapter == null) mazeAdapter = FindAnyObjectByType<BoardMazePathAdapter>();
            _tickRunner = new FixedTickRunner(ticksPerSecond);

            GameObject dropGo = new GameObject("DropZoneCenter");
            dropGo.transform.SetParent(Anchor, false);
            dropGo.transform.position = mazeAdapter != null ? mazeAdapter.GridCenterWorld : Anchor.position;
            _dropZone = dropGo.transform;

            PrewarmPool(_boxPool, boxPrefab);
            PrewarmPool(_obstaclePool, obstaclePrefab);

            for (int i = 0; i < drones.Count; i++)
            {
                _initialDronePositions.Add(drones[i] != null ? drones[i].transform.position : Vector3.zero);
            }

            for (int i = 0; i < rivalDrones.Count; i++)
            {
                _initialRivalPositions.Add(rivalDrones[i] != null ? rivalDrones[i].transform.position : Vector3.zero);
            }
        }

        private void Update()
        {
            if (_dropZone != null && mazeAdapter != null)
            {
                _dropZone.position = mazeAdapter.GridCenterWorld;
            }

            if (isPaused || _tickRunner == null) return;

            _tickRunner.Advance(Time.deltaTime, (tick, dt) =>
            {
                StepSimulation(dt);
            });

            if (autoSpawnEnabled && autoSpawnInterval > 0.1f)
            {
                _spawnTimer += Time.deltaTime * globalSpeedMultiplier;
                if (_spawnTimer >= autoSpawnInterval)
                {
                    _spawnTimer = 0f;
                    SpawnBox();
                }
            }
        }

        private void StepSimulation(float dt)
        {
            RebuildObstacleBuffer();

            for (int i = 0; i < drones.Count; i++)
            {
                if (drones[i] != null)
                {
                    drones[i].TickSimulation(dt, globalSpeedMultiplier, _obstacleBuffer);
                }
            }

            for (int i = 0; i < rivalDrones.Count; i++)
            {
                if (rivalDrones[i] != null && rivalDrones[i].gameObject.activeInHierarchy)
                {
                    Transform closestBox = FindClosestActiveBox(rivalDrones[i].transform.position);
                    rivalDrones[i].SetTarget(closestBox);
                    rivalDrones[i].TickRival(dt, globalSpeedMultiplier);
                }
            }
        }

        // --- API PÚBLICA PARA LAS 12 MESAS ---
        public void CycleDroneCamera(int droneIndex)
        {
            if (droneIndex >= 0 && droneIndex < drones.Count && drones[droneIndex] != null)
            {
                drones[droneIndex].CycleOnboardCamera();
            }
        }

        public void SetDroneIndependentSpeed(int droneIndex, float speed)
        {
            if (droneIndex >= 0 && droneIndex < drones.Count && drones[droneIndex] != null)
            {
                drones[droneIndex].SetIndependentSpeed(speed);
            }
        }

        public void DispatchFleetParallel()
        {
            if (_activeBoxes.Count == 0) return;

            var assignedBoxes = new HashSet<Transform>();
            for (int i = 0; i < drones.Count; i++)
            {
                if (drones[i] != null && drones[i].CurrentBoxTarget != null)
                {
                    assignedBoxes.Add(drones[i].CurrentBoxTarget);
                }
            }

            for (int i = 0; i < drones.Count; i++)
            {
                if (drones[i] == null) continue;
                if (drones[i].HasBox || (drones[i].CurrentBoxTarget != null && drones[i].CurrentBoxTarget.gameObject.activeInHierarchy))
                {
                    continue;
                }

                for (int b = 0; b < _activeBoxes.Count; b++)
                {
                    Transform candidate = _activeBoxes[b];
                    if (candidate != null && candidate.gameObject.activeInHierarchy && !assignedBoxes.Contains(candidate))
                    {
                        assignedBoxes.Add(candidate);
                        drones[i].AssignBoxTask(candidate, _dropZone, RecycleDeliveredBox);
                        break;
                    }
                }
            }

            PublishSignal(BusSignalType.Pulse, "Mesa3_Flota", Color.cyan);
        }

        public void ApplyMovementPatternToAll(int patternIndex)
        {
            float stepScale = EffectiveStep;

            for (int i = 0; i < drones.Count; i++)
            {
                if (drones[i] == null) continue;

                IMovementStrategy strategy = patternIndex switch
                {
                    1 => new CircularMovementStrategy((1.6f + i * 0.35f) * stepScale, 1.8f),
                    2 => new ZigZagMovementStrategy(1.5f * stepScale, 2.2f, 1.1f * stepScale, 4.0f),
                    0 => new LinearMovementStrategy(1.6f * stepScale, 2.4f),
                    _ => null
                };

                if (strategy != null)
                {
                    drones[i].SetMovementPattern(strategy);
                }
                else
                {
                    drones[i].ClearPatternToGoap();
                }
            }
        }

        public void RegenerateMaze()
        {
            if (mazeAdapter == null) return;
            _seedCounter += 17;
            mazeAdapter.GenerateMaze(_seedCounter);
            ReplanAllDrones();
            PublishSignal(BusSignalType.Pulse, "Mesa5_Laberinto", Color.yellow);
        }

        public void TogglePathfinderAlgorithm()
        {
            if (mazeAdapter == null) return;
            mazeAdapter.ToggleAlgorithm();
            ReplanAllDrones();
        }

        public void ForceGoapContingency()
        {
            SpawnObstacle();
            ReplanAllDrones();
            PublishSignal(BusSignalType.Alert, "Mesa7_GOAP", Color.magenta);
        }

        public void SpawnBox()
        {
            if (mazeAdapter == null || boxPrefab == null) return;

            Vector3 worldPos = mazeAdapter.GetRandomGridWorldPosition();
            GameObject go = AcquireFromPool(_boxPool, boxPrefab, worldPos, Anchor.rotation);
            if (go == null) return;

            go.transform.localScale = Vector3.one * EffectiveStep;
            if (!_activeBoxes.Contains(go.transform))
            {
                _activeBoxes.Add(go.transform);
            }

            DispatchFleetParallel();
        }

        public void SpawnObstacle()
        {
            if (mazeAdapter == null || obstaclePrefab == null) return;

            Vector3 worldPos = mazeAdapter.GetRandomGridWorldPosition();
            GameObject go = AcquireFromPool(_obstaclePool, obstaclePrefab, worldPos, Anchor.rotation);
            if (go == null) return;

            go.transform.localScale = Vector3.one * EffectiveStep;
            if (!_activeObstacles.Contains(go))
            {
                _activeObstacles.Add(go);
            }

            ReplanAllDrones();
        }

        public void ToggleRivals()
        {
            for (int i = 0; i < rivalDrones.Count; i++)
            {
                if (rivalDrones[i] != null)
                {
                    bool nextState = !rivalDrones[i].gameObject.activeSelf;
                    rivalDrones[i].gameObject.SetActive(nextState);
                }
            }
        }

        public void TriggerLowBatteryOnDrone(int droneIndex)
        {
            if (droneIndex >= 0 && droneIndex < drones.Count && drones[droneIndex] != null)
            {
                drones[droneIndex].ForceLowBattery();
            }
        }

        public void SetGlobalSpeedFromNormalized(float normalized)
        {
            globalSpeedMultiplier = Mathf.Lerp(0.25f, 3.0f, Mathf.Clamp01(normalized));
        }

        public void SetAutoSpawnRateFromNormalized(float normalized)
        {
            autoSpawnEnabled = normalized > 0.05f;
            autoSpawnInterval = Mathf.Lerp(10f, 1.5f, Mathf.Clamp01(normalized));
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        public void ResetSimulation()
        {
            isPaused = false;
            _spawnTimer = 0f;
            _tickRunner?.Reset(0);

            for (int i = 0; i < _activeBoxes.Count; i++)
            {
                Transform box = _activeBoxes[i];
                if (box != null) ReleaseToPool(_boxPool, box.gameObject);
            }
            _activeBoxes.Clear();

            for (int i = 0; i < _activeObstacles.Count; i++)
            {
                GameObject obs = _activeObstacles[i];
                if (obs != null) ReleaseToPool(_obstaclePool, obs);
            }
            _activeObstacles.Clear();

            for (int i = 0; i < drones.Count; i++)
            {
                if (drones[i] != null)
                {
                    Vector3 initPos = i < _initialDronePositions.Count ? _initialDronePositions[i] : Vector3.zero;
                    drones[i].ResetAgentState(initPos);
                }
            }

            for (int i = 0; i < rivalDrones.Count; i++)
            {
                if (rivalDrones[i] != null)
                {
                    Vector3 initPos = i < _initialRivalPositions.Count ? _initialRivalPositions[i] : Vector3.zero;
                    rivalDrones[i].ResetRival(initPos);
                }
            }

            PublishSignal(BusSignalType.Pulse, "Mesa12_Reset", Color.green);
        }

        private void PrewarmPool(Queue<GameObject> pool, GameObject prefab)
        {
            if (prefab == null || initialPoolSize <= 0) return;
            int count = Mathf.Min(initialPoolSize, maxPoolSize);
            for (int i = 0; i < count; i++)
            {
                GameObject go = Instantiate(prefab, Anchor);
                go.SetActive(false);
                pool.Enqueue(go);
            }
        }

        private GameObject AcquireFromPool(Queue<GameObject> pool, GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject go = null;
            while (pool.Count > 0 && go == null)
            {
                go = pool.Dequeue();
            }

            if (go == null)
            {
                go = Instantiate(prefab, position, rotation, Anchor);
            }
            else
            {
                go.transform.SetParent(Anchor, false);
                go.transform.SetPositionAndRotation(position, rotation);
            }

            go.SetActive(true);
            return go;
        }

        private void ReleaseToPool(Queue<GameObject> pool, GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(Anchor, false);

            if (pool.Count < maxPoolSize)
            {
                pool.Enqueue(obj);
            }
            else
            {
                Destroy(obj);
            }
        }

        private void RecycleDeliveredBox(Transform deliveredBox)
        {
            if (deliveredBox == null) return;

            _activeBoxes.Remove(deliveredBox);
            ReleaseToPool(_boxPool, deliveredBox.gameObject);
            DispatchFleetParallel();
        }

        private void ReplanAllDrones()
        {
            for (int i = 0; i < drones.Count; i++)
            {
                if (drones[i] != null)
                {
                    drones[i].ReplanLogistics();
                }
            }
        }

        private void RebuildObstacleBuffer()
        {
            _obstacleBuffer.Clear();
            if (mazeAdapter == null) return;

            Transform anchor = mazeAdapter.CenterAnchor;
            float step = EffectiveStep;
            float invStep = 1f / step;

            for (int i = 0; i < _activeObstacles.Count; i++)
            {
                if (_activeObstacles[i] != null && _activeObstacles[i].activeInHierarchy)
                {
                    Vector3 relLocal = anchor.InverseTransformPoint(_activeObstacles[i].transform.position) * invStep;
                    _obstacleBuffer.Add(new CircularObstacle2D(relLocal, obstacleRadius * step));
                }
            }
        }

        private Transform FindClosestActiveBox(Vector3 fromWorldPos)
        {
            Transform anchor = Anchor;
            Vector3 fromLocal = anchor.InverseTransformPoint(fromWorldPos);
            Transform best = null;
            float bestDistSqr = float.MaxValue;

            for (int i = 0; i < _activeBoxes.Count; i++)
            {
                Transform b = _activeBoxes[i];
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                Vector3 bLocal = anchor.InverseTransformPoint(b.position);
                float dSqr = (bLocal - fromLocal).sqrMagnitude;
                if (dSqr < bestDistSqr)
                {
                    bestDistSqr = dSqr;
                    best = b;
                }
            }
            return best;
        }

        private void PublishSignal(BusSignalType type, string source, Color color)
        {
            _eventBus.Publish(new PlaygroundBusSignal(type, source, color, 0.35f, 1.2f));
        }
    }
}