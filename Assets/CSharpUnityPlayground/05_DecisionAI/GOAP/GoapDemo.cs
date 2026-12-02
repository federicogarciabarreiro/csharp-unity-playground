// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DecisionAI;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.DecisionAI.Demos
{
    public class GoapDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float maxForce = 9.5f;
        [SerializeField] private float duckSpeed = 1.45f;
        [SerializeField] private float firingRange = 4.2f;

        private readonly Vector3 _weaponPos = new Vector3(-2.3f, 0.16f, -2.0f);
        private readonly Vector3 _ammoPos = new Vector3(2.2f, 0.16f, -2.0f);
        private readonly Vector3 _doorPos = new Vector3(2.2f, 0.24f, 2.2f);

        private readonly Dictionary<WorldFact, bool> _worldState = new Dictionary<WorldFact, bool>();
        private readonly List<GoapActionSpec> _actions = new List<GoapActionSpec>();
        private readonly List<GoapActionSpec> _currentPlan = new List<GoapActionSpec>();

        private readonly List<GameObject> _duckObjs = new List<GameObject>();
        private readonly List<Vector3> _duckPos = new List<Vector3>();
        private readonly List<Vector3> _duckVel = new List<Vector3>();
        private readonly List<float> _duckWanderAngle = new List<float>();
        private readonly List<bool> _duckAlive = new List<bool>();

        private readonly Queue<GameObject> _bulletPool = new Queue<GameObject>();
        private readonly List<GameObject> _activeBullets = new List<GameObject>();
        private readonly List<Vector3> _activeBulletTargets = new List<Vector3>();
        private readonly List<bool> _activeBulletGrantsKey = new List<bool>();
        private readonly List<int> _activeBulletDuckIdx = new List<int>();


        private GameObject _playerObj;
        private GameObject _doorObj;
        private GameObject _keyObj;
        private Renderer _doorRenderer;
        private MaterialPropertyBlock _propBlock;

        private Vector3 _playerPos;
        private Vector3 _playerVel;
        private Vector3 _droppedKeyPos;
        private bool _keyDroppedOnGround;
        private int _ammoCount;
        private int _keyDuckIndex;
        private float _stepTimer;
        private float _shotCooldown;
        private string _lastActionLog = "GOAP activo: busca arma y balas, dispara a distancia a los patos, recoge la llave y abre la puerta.";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateSceneEntities();
            InitBulletPool(8);
            ResetSimulation();
        }

        private void OnDestroy()
        {
            if (_panelBgTex != null) Destroy(_panelBgTex);
            if (_cardBgTex != null) Destroy(_cardBgTex);
        }

        private void CreateTextures()
        {
            _panelBgTex = MakeColorTexture(new Color(0.10f, 0.11f, 0.14f, 0.96f));
            _cardBgTex = MakeColorTexture(new Color(0.16f, 0.18f, 0.22f, 0.98f));
        }

        private static Texture2D MakeColorTexture(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private void CreateSceneEntities()
        {
            GameObject weapon = CreateBox("Pickup_Weapon", new Vector3(0.62f, 0.14f, 0.62f), new Color(0.20f, 0.85f, 0.42f));
            weapon.transform.position = _weaponPos;

            GameObject ammo = CreateBox("Pickup_Ammo", new Vector3(0.62f, 0.14f, 0.62f), new Color(0.95f, 0.68f, 0.18f));
            ammo.transform.position = _ammoPos;

            _doorObj = CreateBox("Target_Door", new Vector3(0.85f, 0.45f, 0.35f), new Color(0.68f, 0.32f, 0.92f));
            _doorObj.transform.position = _doorPos;
            _doorRenderer = _doorObj.GetComponent<Renderer>();

            _keyObj = CreateBox("Dropped_Key", new Vector3(0.32f, 0.22f, 0.32f), new Color(1.0f, 0.84f, 0.15f));
            _keyObj.SetActive(false);

            Vector3[] spawns =
            {
                new Vector3(-0.9f, 0.18f, 0.3f),
                new Vector3(0.1f, 0.18f, 0.8f),
                new Vector3(1.0f, 0.18f, 0.1f)
            };

            for (int i = 0; i < spawns.Length; i++)
            {
                GameObject duck = CreateBox($"Duck_{i}", new Vector3(0.38f, 0.32f, 0.44f), new Color(0.95f, 0.42f, 0.22f));
                duck.transform.position = spawns[i];
                _duckObjs.Add(duck);
                _duckPos.Add(spawns[i]);
                _duckVel.Add(Vector3.forward);
                _duckWanderAngle.Add(i * 1.1f);
                _duckAlive.Add(true);
            }

            _playerObj = CreateBox("GoapHunter", Vector3.one * 0.46f, Color.cyan);
        }

        private void InitBulletPool(int size)
        {
            Color grayBullet = new Color(0.58f, 0.61f, 0.66f);
            for (int i = 0; i < size; i++)
            {
                GameObject bullet = CreateSphere($"PooledBullet_{i}", 0.22f, grayBullet);
                bullet.SetActive(false);
                _bulletPool.Enqueue(bullet);
            }
        }

        private GameObject RentBullet(Vector3 startPos)
        {
            Color grayBullet = new Color(0.58f, 0.61f, 0.66f);
            GameObject bullet = _bulletPool.Count > 0
                ? _bulletPool.Dequeue()
                : CreateSphere("PooledBullet_Extra", 0.22f, grayBullet);
            bullet.transform.position = startPos;
            bullet.SetActive(true);
            return bullet;
        }

        private void ReturnBullet(GameObject bullet)
        {
            if (bullet == null) return;
            bullet.SetActive(false);
            _bulletPool.Enqueue(bullet);
        }

        private void BuildActions()
        {
            _actions.Clear();

            _actions.Add(new GoapActionSpec(
                "Ir a Arma",
                1,
                _weaponPos,
                null,
                false,
                null,
                false,
                WorldFact.AtWeapon,
                true
            ));

            _actions.Add(new GoapActionSpec(
                "Recoger Arma",
                1,
                _weaponPos,
                WorldFact.AtWeapon,
                true,
                null,
                false,
                WorldFact.HasWeapon,
                true
            ));

            _actions.Add(new GoapActionSpec(
                "Ir a Balas",
                1,
                _ammoPos,
                null,
                false,
                null,
                false,
                WorldFact.AtAmmo,
                true
            ));

            _actions.Add(new GoapActionSpec(
                "Recoger Balas",
                1,
                _ammoPos,
                WorldFact.AtAmmo,
                true,
                null,
                false,
                WorldFact.HasAmmo,
                true
            ));

            if (_keyDroppedOnGround)
            {
                _actions.Add(new GoapActionSpec(
                    "Ir a Llave",
                    1,
                    _droppedKeyPos,
                    null,
                    false,
                    null,
                    false,
                    WorldFact.HasKey,
                    true
                ));
            }
            else
            {
                Vector3 huntPos = GetActiveDuckCenter();
                _actions.Add(new GoapActionSpec(
                    "Acercarse a Rango",
                    1,
                    huntPos,
                    WorldFact.HasWeapon,
                    true,
                    WorldFact.HasAmmo,
                    true,
                    WorldFact.AtDucks,
                    true
                ));

                _actions.Add(new GoapActionSpec(
                    "Disparar a Patos",
                    1,
                    huntPos,
                    WorldFact.AtDucks,
                    true,
                    WorldFact.HasAmmo,
                    true,
                    WorldFact.HasKey,
                    true
                ));
            }

            _actions.Add(new GoapActionSpec(
                "Ir a Puerta",
                1,
                _doorPos,
                WorldFact.HasKey,
                true,
                null,
                false,
                WorldFact.AtDoor,
                true
            ));

            _actions.Add(new GoapActionSpec(
                "Abrir Puerta",
                1,
                _doorPos,
                WorldFact.AtDoor,
                true,
                WorldFact.HasKey,
                true,
                WorldFact.DoorOpened,
                true
            ));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled && keyboard.spaceKey.wasPressedThisFrame)
            {
                ResetSimulation();
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                StepSimulation(dt);
                SyncVisuals();
            }
        }

        private void StepSimulation(float dt)
        {
            UpdateDucksWander(dt);
            UpdateActiveBullets(dt);

            if (_shotCooldown > 0f)
            {
                _shotCooldown = Mathf.Max(0f, _shotCooldown - dt);
            }

            _worldState[WorldFact.HasAmmo] = _ammoCount > 0;

            bool hasWeapon = _worldState.TryGetValue(WorldFact.HasWeapon, out bool hw) && hw;
            bool hasKey = _worldState.TryGetValue(WorldFact.HasKey, out bool hk) && hk;

            int nearestDuck = FindNearestAliveDuckInRange();
            if (hasWeapon && _ammoCount > 0 && !hasKey && !_keyDroppedOnGround && nearestDuck >= 0)
            {
                _worldState[WorldFact.AtDucks] = true;
                if (_shotCooldown <= 0f)
                {
                    FireBulletAtDuck(nearestDuck);
                    _shotCooldown = 0.75f;
                }
            }

            if (_worldState[WorldFact.DoorOpened])
            {
                _playerVel = Vector3.Lerp(_playerVel, Vector3.zero, dt * 8f);
                return;
            }

            BuildActions();

            if (_currentPlan.Count == 0)
            {
                RebuildPlan();
            }

            if (_currentPlan.Count > 0)
            {
                GoapActionSpec step = _currentPlan[0];
                if (!step.IsApplicable(_worldState))
                {
                    RebuildPlan();
                    if (_currentPlan.Count == 0) return;
                    step = _currentPlan[0];
                }

                Vector3 targetPos = ResolveStepTarget(step);
                Vector3 flatPos = new Vector3(_playerPos.x, 0f, _playerPos.z);
                Vector3 flatGoal = new Vector3(targetPos.x, 0f, targetPos.z);
                float dist = Vector3.Distance(flatPos, flatGoal);

                float stopDistance = (step.Name == "Acercarse a Rango" || step.Name == "Disparar a Patos")
                    ? Mathf.Max(1.0f, firingRange * 0.72f)
                    : 0.35f;

                if (dist > stopDistance)
                {
                    bool slowing;
                    Vector3 force = SteeringBehaviors.ComputeArrival(
                        _playerPos,
                        _playerVel,
                        targetPos,
                        moveSpeed,
                        maxForce,
                        0.75f,
                        out slowing
                    );
                    _playerVel += force * dt;
                    _playerVel.y = 0f;
                    _playerVel = Vector3.ClampMagnitude(_playerVel, moveSpeed);
                    _playerPos += _playerVel * dt;
                    _playerPos.y = 0.24f;
                    _playerPos.x = Mathf.Clamp(_playerPos.x, -arenaHalfExtent, arenaHalfExtent);
                    _playerPos.z = Mathf.Clamp(_playerPos.z, -arenaHalfExtent, arenaHalfExtent);
                    _stepTimer = 0f;
                }
                else
                {
                    _playerVel = Vector3.Lerp(_playerVel, Vector3.zero, dt * 10f);
                    _stepTimer += dt;
                    if (_stepTimer >= 0.35f)
                    {
                        _stepTimer = 0f;
                        ExecuteActionStep(step);
                    }
                }
            }
        }

        private int FindNearestAliveDuckInRange()
        {
            Vector3 flatPlayer = new Vector3(_playerPos.x, 0f, _playerPos.z);
            int bestIdx = -1;
            float bestDist = firingRange;

            for (int i = 0; i < _duckAlive.Count; i++)
            {
                if (!_duckAlive[i]) continue;
                Vector3 flatDuck = new Vector3(_duckPos[i].x, 0f, _duckPos[i].z);
                float d = Vector3.Distance(flatPlayer, flatDuck);
                if (d <= bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }

            return bestIdx;
        }

        private void FireBulletAtDuck(int duckIdx)
        {
            if (_ammoCount <= 0 || duckIdx < 0 || duckIdx >= _duckAlive.Count || !_duckAlive[duckIdx])
            {
                return;
            }

            _ammoCount--;
            _worldState[WorldFact.HasAmmo] = _ammoCount > 0;

            Vector3 origin = _playerPos + Vector3.up * 0.14f;
            Vector3 aimPoint = _duckPos[duckIdx] + Vector3.up * 0.14f;

            GameObject bullet = RentBullet(origin);
            _activeBullets.Add(bullet);
            _activeBulletTargets.Add(aimPoint);
            _activeBulletGrantsKey.Add(duckIdx == _keyDuckIndex);
            _activeBulletDuckIdx.Add(duckIdx);
            _lastActionLog = $"Bala gris disparada a distancia hacia pato #{duckIdx + 1}.";
        }

        private void UpdateDucksWander(float dt)
        {
            for (int i = 0; i < _duckPos.Count; i++)
            {
                if (!_duckAlive[i]) continue;

                float angle = _duckWanderAngle[i];
                float jitter = (Mathf.PerlinNoise(Time.time * 1.4f + i * 3.7f, i * 1.9f) - 0.5f) * 4.5f;
                angle += jitter * dt;
                _duckWanderAngle[i] = angle;

                Vector3 desiredDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;
                Vector3 steer = (desiredDir * duckSpeed - _duckVel[i]) * 2.5f;
                steer.y = 0f;

                Vector3 flatPos = new Vector3(_duckPos[i].x, 0f, _duckPos[i].z);
                float margin = arenaHalfExtent * 0.72f;
                if (Mathf.Abs(flatPos.x) > margin || Mathf.Abs(flatPos.z) > margin)
                {
                    steer += (-flatPos).normalized * 5.0f;
                }

                Vector3 vel = _duckVel[i] + steer * dt;
                vel.y = 0f;
                vel = Vector3.ClampMagnitude(vel, duckSpeed);

                Vector3 pos = _duckPos[i] + vel * dt;
                pos.y = 0.18f;
                pos.x = Mathf.Clamp(pos.x, -arenaHalfExtent * 0.82f, arenaHalfExtent * 0.82f);
                pos.z = Mathf.Clamp(pos.z, -arenaHalfExtent * 0.82f, arenaHalfExtent * 0.82f);

                _duckPos[i] = pos;
                _duckVel[i] = vel;
            }
        }

        private void UpdateActiveBullets(float dt)
        {
            for (int i = _activeBullets.Count - 1; i >= 0; i--)
            {
                GameObject bullet = _activeBullets[i];
                if (bullet == null)
                {
                    RemoveActiveBulletAt(i);
                    continue;
                }

                int duckIdx = _activeBulletDuckIdx[i];
                Vector3 target = (duckIdx >= 0 && duckIdx < _duckPos.Count && _duckAlive[duckIdx])
                    ? _duckPos[duckIdx] + Vector3.up * 0.14f
                    : _activeBulletTargets[i];

                Vector3 current = bullet.transform.position;
                Vector3 delta = target - current;
                float stepDist = 8.5f * dt;

                if (delta.magnitude <= stepDist)
                {
                    bool grantsKey = _activeBulletGrantsKey[i];
                    ReturnBullet(bullet);
                    RemoveActiveBulletAt(i);

                    if (duckIdx >= 0 && duckIdx < _duckAlive.Count && _duckAlive[duckIdx])
                    {
                        _duckAlive[duckIdx] = false;
                        if (grantsKey)
                        {
                            _droppedKeyPos = new Vector3(_duckPos[duckIdx].x, 0.14f, _duckPos[duckIdx].z);
                            _keyDroppedOnGround = true;
                            _lastActionLog = $"¡Pato #{duckIdx + 1} abatido y soltó la llave en el suelo!";
                        }
                        else
                        {
                            _worldState[WorldFact.AtDucks] = false;
                            _lastActionLog = $"Pato #{duckIdx + 1} abatido sin llave (balas restantes: {_ammoCount}).";
                        }
                    }
                    RebuildPlan();
                }
                else
                {
                    Vector3 dir = delta.normalized;
                    bullet.transform.position = current + dir * stepDist;
                }
            }
        }

        private void RemoveActiveBulletAt(int index)
        {
            _activeBullets.RemoveAt(index);
            _activeBulletTargets.RemoveAt(index);
            _activeBulletGrantsKey.RemoveAt(index);
            _activeBulletDuckIdx.RemoveAt(index);
        }

        private Vector3 ResolveStepTarget(GoapActionSpec step)
        {
            if (step.Name == "Acercarse a Rango" || step.Name == "Disparar a Patos")
            {
                return GetActiveDuckCenter();
            }
            if (step.Name == "Ir a Llave" && _keyDroppedOnGround)
            {
                return _droppedKeyPos;
            }
            return step.TargetPosition;
        }

        private void ExecuteActionStep(GoapActionSpec step)
        {
            if (step.EffectFact == WorldFact.HasWeapon)
            {
                _worldState[WorldFact.HasWeapon] = true;
                _lastActionLog = "Arma recogida.";
            }
            else if (step.EffectFact == WorldFact.HasAmmo)
            {
                _ammoCount = 2;
                _worldState[WorldFact.HasAmmo] = true;
                _lastActionLog = $"Balas recogidas ({_ammoCount} disparos).";
            }
            else if (step.Name == "Ir a Llave" && _keyDroppedOnGround)
            {
                _keyDroppedOnGround = false;
                _worldState[WorldFact.HasKey] = true;
                _lastActionLog = "Llave recogida del suelo: planificando apertura de puerta.";
            }
            else if (step.Name == "Disparar a Patos")
            {
                int targetDuck = FindNearestAliveDuckInRange();
                if (targetDuck < 0)
                {
                    targetDuck = FindNextAliveDuck();
                }

                if (_ammoCount <= 0)
                {
                    _worldState[WorldFact.HasAmmo] = false;
                    _worldState[WorldFact.AtDucks] = false;
                    RebuildPlan();
                    _lastActionLog = "Sin balas: el planificador envía a recoger munición.";
                    return;
                }

                if (targetDuck >= 0 && _shotCooldown <= 0f)
                {
                    FireBulletAtDuck(targetDuck);
                    _shotCooldown = 0.75f;
                }
            }
            else if (step.EffectFact == WorldFact.DoorOpened)
            {
                _worldState[WorldFact.DoorOpened] = true;
                _lastActionLog = "¡Puerta abierta con la llave! Objetivo GOAP completado.";
            }
            else
            {
                _worldState[step.EffectFact] = step.EffectValue;
                _lastActionLog = $"Acción: {step.Name}.";
            }

            if (_currentPlan.Count > 0)
            {
                _currentPlan.RemoveAt(0);
            }

            RebuildPlan();
        }

        private Vector3 GetActiveDuckCenter()
        {
            for (int i = 0; i < _duckAlive.Count; i++)
            {
                if (_duckAlive[i])
                {
                    return _duckPos[i];
                }
            }
            return new Vector3(0.0f, 0.18f, 0.4f);
        }

        private int FindNextAliveDuck()
        {
            for (int i = 0; i < _duckAlive.Count; i++)
            {
                if (_duckAlive[i])
                {
                    return i;
                }
            }
            return -1;
        }

        private void RebuildPlan()
        {
            _currentPlan.Clear();
            BuildActions();
            List<GoapActionSpec> plan = GoapPlanner.BuildPlan(_worldState, _actions, WorldFact.DoorOpened, true, 9);
            for (int i = 0; i < plan.Count; i++)
            {
                _currentPlan.Add(plan[i]);
            }
        }

        private void ResetSimulation()
        {
            for (int i = _activeBullets.Count - 1; i >= 0; i--)
            {
                ReturnBullet(_activeBullets[i]);
            }
            _activeBullets.Clear();
            _activeBulletTargets.Clear();
            _activeBulletGrantsKey.Clear();
            _activeBulletDuckIdx.Clear();

            _playerPos = new Vector3(-2.4f, 0.24f, 2.2f);
            _playerVel = Vector3.zero;
            _ammoCount = 0;
            _stepTimer = 0f;
            _shotCooldown = 0f;
            _keyDuckIndex = 1;
            _keyDroppedOnGround = false;

            Vector3[] spawns =
            {
                new Vector3(-0.9f, 0.18f, 0.3f),
                new Vector3(0.1f, 0.18f, 0.8f),
                new Vector3(1.0f, 0.18f, 0.1f)
            };

            for (int i = 0; i < _duckAlive.Count && i < spawns.Length; i++)
            {
                _duckAlive[i] = true;
                _duckPos[i] = spawns[i];
                _duckVel[i] = Vector3.forward * duckSpeed;
                _duckWanderAngle[i] = i * 1.1f;
            }

            _worldState[WorldFact.HasWeapon] = false;
            _worldState[WorldFact.HasAmmo] = false;
            _worldState[WorldFact.AtWeapon] = false;
            _worldState[WorldFact.AtAmmo] = false;
            _worldState[WorldFact.AtDucks] = false;
            _worldState[WorldFact.HasKey] = false;
            _worldState[WorldFact.AtDoor] = false;
            _worldState[WorldFact.DoorOpened] = false;

            RebuildPlan();
            SyncVisuals();
            _lastActionLog = "Simulación GOAP reiniciada.";
        }

        private void SyncVisuals()
        {
            if (_playerObj != null)
            {
                _playerObj.transform.position = _playerPos;
                if (_playerVel.sqrMagnitude > 0.01f)
                {
                    _playerObj.transform.rotation = Quaternion.LookRotation(_playerVel.normalized, Vector3.up);
                }
            }

            for (int i = 0; i < _duckObjs.Count && i < _duckAlive.Count; i++)
            {
                GameObject duck = _duckObjs[i];
                if (duck == null) continue;
                duck.SetActive(_duckAlive[i]);
                if (_duckAlive[i])
                {
                    duck.transform.position = _duckPos[i];
                    if (_duckVel[i].sqrMagnitude > 0.01f)
                    {
                        duck.transform.rotation = Quaternion.LookRotation(_duckVel[i].normalized, Vector3.up);
                    }
                }
            }

            if (_keyObj != null)
            {
                _keyObj.SetActive(_keyDroppedOnGround);
                if (_keyDroppedOnGround)
                {
                    _keyObj.transform.position = _droppedKeyPos;
                }
            }

            if (_doorRenderer != null && _propBlock != null)
            {
                bool opened = _worldState.TryGetValue(WorldFact.DoorOpened, out bool isOpen) && isOpen;
                Color doorColor = opened ? new Color(0.25f, 0.90f, 0.45f) : new Color(0.68f, 0.32f, 0.92f);
                _doorRenderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", doorColor);
                _propBlock.SetColor("_Color", doorColor);
                _doorRenderer.SetPropertyBlock(_propBlock);
            }
        }

        private void OnGUI()
        {
            const float margin = 18f;
            float panelWidth = Mathf.Min(560f, Screen.width * 0.45f);
            float panelHeight = Mathf.Max(420f, Screen.height - margin * 2f);

            GUIStyle outerStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelBgTex, textColor = Color.white },
                fontSize = 19,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter,
                padding = new RectOffset(14, 14, 12, 12)
            };

            GUIStyle sectionBoxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _cardBgTex, textColor = Color.white },
                padding = new RectOffset(12, 12, 10, 10)
            };

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 18,
                normal = { textColor = Color.white }
            };

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                fontSize = 16,
                normal = { textColor = new Color(0.86f, 0.88f, 0.92f) }
            };

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "GOAP (Arma, Balas, Patos, Llave y Puerta)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Space(10);

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }

            GUILayout.Label("Estado GOAP", titleStyle);
            string nextStep = _currentPlan.Count > 0 ? _currentPlan[0].Name : "Completado";
            bool hasKey = _worldState.TryGetValue(WorldFact.HasKey, out bool k) && k;
            GUILayout.Label(
                $"• Paso: {nextStep} | Balas: {_ammoCount} | Llave: {(hasKey ? "En mano" : (_keyDroppedOnGround ? "En suelo" : "No"))}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Cuando una meta requiere varios pasos, elegir acciones a mano puede dejar fuera algo necesario, como la llave.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "GOAP combina acciones disponibles para cumplir sus requisitos y llegar a la meta.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Elementos en la base", titleStyle);
            GUILayout.Label(
                "• Arma (verde) | Balas (ámbar + pool gris) | Patos (naranja) | Llave (dorado) | Puerta (violeta/verde).",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var plan = GoapPlanner.BuildPlan(\n" +
                "    worldState, actions, WorldFact.DoorOpened, true, 9);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private GameObject CreateBox(string objectName, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = scale;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && _propBlock != null)
            {
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", color);
                _propBlock.SetColor("_Color", color);
                rend.SetPropertyBlock(_propBlock);
            }

            return go;
        }

        private GameObject CreateSphere(string objectName, float diameter, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = objectName;
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = Vector3.one * diameter;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && _propBlock != null)
            {
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", color);
                _propBlock.SetColor("_Color", color);
                rend.SetPropertyBlock(_propBlock);
            }

            return go;
        }
    }
}