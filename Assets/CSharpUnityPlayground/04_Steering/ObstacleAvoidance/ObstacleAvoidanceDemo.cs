// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.Steering.Demos
{
    public class ObstacleAvoidanceDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float maxSpeed = 3.8f;
        [SerializeField] private float maxForce = 11.5f;
        [SerializeField] private float slowingRadius = 1.15f;
        [SerializeField] private float lookAheadDistance = 1.85f;
        [SerializeField] private float agentRadius = 0.30f;

        private Vector3 _agentPos;
        private Vector3 _agentVel;
        private Vector3 _targetPos;
        private bool _isAvoiding;
        private float _avoidHoldTimer;
        private Vector3 _latchedAvoidForce;
        private int _layoutIndex;

        private readonly List<CircularObstacle2D> _obstacles = new List<CircularObstacle2D>();
        private readonly List<GameObject> _obstacleObjs = new List<GameObject>();

        private GameObject _agentObj;
        private GameObject _targetObj;
        private Renderer _agentRenderer;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Evasión estable activa: rodea obstáculos sin parpadeo ni atascos.";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateActors();
            BuildObstacleLayout(0);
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

        private void CreateActors()
        {
            _agentObj = CreateBox("AvoidanceAgent", Vector3.one * 0.48f, new Color(0.18f, 0.88f, 0.36f));
            _agentRenderer = _agentObj != null ? _agentObj.GetComponent<Renderer>() : null;
            _targetObj = CreateBox("AvoidanceTarget", Vector3.one * 0.36f, Color.yellow);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.tKey.wasPressedThisFrame)
                {
                    MoveTargetRandomly();
                }
                else if (keyboard.oKey.wasPressedThisFrame)
                {
                    CycleObstacleLayout();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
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
            bool dummySlowing;
            Vector3 goalForce = SteeringBehaviors.ComputeArrival(
                _agentPos,
                _agentVel,
                _targetPos,
                maxSpeed,
                maxForce,
                slowingRadius,
                out dummySlowing
            );

            bool detectedThreat;
            Vector3 rawAvoid = ObstacleAvoidanceSteering.ComputeAvoidance(
                _agentPos,
                _agentVel,
                _obstacles,
                maxSpeed,
                maxForce,
                lookAheadDistance,
                agentRadius,
                out detectedThreat
            );

            if (detectedThreat)
            {
                _avoidHoldTimer = 0.24f;
                _latchedAvoidForce = rawAvoid;
                _isAvoiding = true;
            }
            else if (_avoidHoldTimer > 0f)
            {
                _avoidHoldTimer -= dt;
                _isAvoiding = true;
            }
            else
            {
                _isAvoiding = false;
                _latchedAvoidForce = Vector3.zero;
            }

            Vector3 totalForce = _isAvoiding
                ? Vector3.ClampMagnitude(_latchedAvoidForce * 1.15f + goalForce * 0.25f, maxForce * 1.45f)
                : goalForce;

            _agentVel += totalForce * dt;
            _agentVel.y = 0f;
            _agentVel = Vector3.ClampMagnitude(_agentVel, maxSpeed);

            float distToTarget = Vector3.Distance(
                new Vector3(_agentPos.x, 0f, _agentPos.z),
                new Vector3(_targetPos.x, 0f, _targetPos.z)
            );

            if (!_isAvoiding && distToTarget < 0.12f && _agentVel.magnitude < 0.25f)
            {
                _agentVel = Vector3.zero;
            }

            _agentPos += _agentVel * dt;
            _agentPos.y = 0.25f;

            _agentPos.x = Mathf.Clamp(_agentPos.x, -arenaHalfExtent, arenaHalfExtent);
            _agentPos.z = Mathf.Clamp(_agentPos.z, -arenaHalfExtent, arenaHalfExtent);

            for (int i = 0; i < _obstacles.Count; i++)
            {
                CircularObstacle2D obs = _obstacles[i];
                Vector3 flatAgent = new Vector3(_agentPos.x, 0f, _agentPos.z);
                Vector3 flatObs = new Vector3(obs.Center.x, 0f, obs.Center.z);
                float minSep = obs.Radius + agentRadius;
                Vector3 delta = flatAgent - flatObs;
                float d = delta.magnitude;

                if (d < minSep && d > 0.0001f)
                {
                    Vector3 normal = delta / d;
                    Vector3 resolved = flatObs + normal * minSep;
                    _agentPos.x = Mathf.Clamp(resolved.x, -arenaHalfExtent, arenaHalfExtent);
                    _agentPos.z = Mathf.Clamp(resolved.z, -arenaHalfExtent, arenaHalfExtent);
                }
            }
        }

        private void BuildObstacleLayout(int index)
        {
            for (int i = 0; i < _obstacleObjs.Count; i++)
            {
                if (_obstacleObjs[i] != null)
                {
                    Destroy(_obstacleObjs[i]);
                }
            }
            _obstacleObjs.Clear();
            _obstacles.Clear();

            _layoutIndex = index % 2;

            List<CircularObstacle2D> specs = new List<CircularObstacle2D>();
            if (_layoutIndex == 0)
            {
                specs.Add(new CircularObstacle2D(new Vector3(-0.75f, 0.35f, -0.55f), 0.48f));
                specs.Add(new CircularObstacle2D(new Vector3(0.85f, 0.35f, 0.65f), 0.50f));
                specs.Add(new CircularObstacle2D(new Vector3(0.35f, 0.35f, -1.55f), 0.45f));
            }
            else
            {
                specs.Add(new CircularObstacle2D(new Vector3(-1.15f, 0.35f, 0.65f), 0.50f));
                specs.Add(new CircularObstacle2D(new Vector3(0.45f, 0.35f, -0.25f), 0.52f));
                specs.Add(new CircularObstacle2D(new Vector3(1.45f, 0.35f, 1.15f), 0.46f));
            }

            for (int i = 0; i < specs.Count; i++)
            {
                CircularObstacle2D obs = specs[i];
                _obstacles.Add(obs);

                float diameter = obs.Radius * 2f;
                GameObject obsObj = CreateBox(
                    $"Obstacle_{i}",
                    new Vector3(diameter, 0.70f, diameter),
                    new Color(0.32f, 0.35f, 0.42f)
                );
                obsObj.transform.position = obs.Center;
                _obstacleObjs.Add(obsObj);
            }
        }

        private void MoveTargetRandomly()
        {
            for (int attempt = 0; attempt < 15; attempt++)
            {
                float x = Random.Range(-arenaHalfExtent * 0.85f, arenaHalfExtent * 0.85f);
                float z = Random.Range(-arenaHalfExtent * 0.85f, arenaHalfExtent * 0.85f);
                Vector3 candidate = new Vector3(x, 0.20f, z);

                bool insideObstacle = false;
                for (int i = 0; i < _obstacles.Count; i++)
                {
                    float d = Vector3.Distance(
                        new Vector3(candidate.x, 0f, candidate.z),
                        new Vector3(_obstacles[i].Center.x, 0f, _obstacles[i].Center.z)
                    );
                    if (d < _obstacles[i].Radius + 0.50f)
                    {
                        insideObstacle = true;
                        break;
                    }
                }

                if (!insideObstacle)
                {
                    _targetPos = candidate;
                    SyncVisuals();
                    _lastActionLog = $"Objetivo movido a ({x:0.1}, {z:0.1}).";
                    return;
                }
            }
        }

        private void CycleObstacleLayout()
        {
            BuildObstacleLayout(_layoutIndex + 1);
            _lastActionLog = $"Disposición de obstáculos cambiada (patrón {_layoutIndex + 1}).";
        }

        private void ResetSimulation()
        {
            _agentPos = new Vector3(-2.3f, 0.25f, -2.1f);
            _agentVel = new Vector3(1.8f, 0f, 1.5f);
            _targetPos = new Vector3(2.2f, 0.20f, 1.9f);
            _isAvoiding = false;
            _avoidHoldTimer = 0f;
            _latchedAvoidForce = Vector3.zero;
            StepSimulation(0.016f);
            SyncVisuals();
            _lastActionLog = "Simulación de evasión reiniciada.";
        }

        private void SyncVisuals()
        {
            if (_agentObj != null)
            {
                _agentObj.transform.position = _agentPos;
                if (_agentVel.sqrMagnitude > 0.01f)
                {
                    _agentObj.transform.rotation = Quaternion.LookRotation(_agentVel.normalized, Vector3.up);
                }

                if (_agentRenderer != null && _propBlock != null)
                {
                    Color col = _isAvoiding
                        ? new Color(0.95f, 0.34f, 0.20f)
                        : new Color(0.18f, 0.88f, 0.36f);
                    _agentRenderer.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", col);
                    _propBlock.SetColor("_Color", col);
                    _agentRenderer.SetPropertyBlock(_propBlock);
                }
            }

            if (_targetObj != null)
            {
                _targetObj.transform.position = _targetPos;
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Obstacle Avoidance (Evasión)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Objetivo [T]", buttonStyle, GUILayout.Height(38)))
            {
                MoveTargetRandomly();
            }

            if (GUILayout.Button("Obstáculos [O]", buttonStyle, GUILayout.Height(38)))
            {
                CycleObstacleLayout();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Evasión", titleStyle);
            string stateLabel = _isAvoiding ? "Esquivando" : "Rumbo libre";
            GUILayout.Label($"• Estado: {stateLabel} | Vel: {_agentVel.magnitude:0.00}/{maxSpeed:0.0}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Ir directo al objetivo puede acabar en un choque o en cambios de rumbo constantes al esquivar.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El agente detecta lo que tiene delante y se desvía para rodearlo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Colores en la base", titleStyle);
            GUILayout.Label(
                "• Agente verde: rumbo libre hacia el objetivo (amarillo).\n" +
                "• Agente rojo/naranja: esquivando obstáculo (gris).",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "Vector3 avoid = ObstacleAvoidanceSteering.ComputeAvoidance(\n" +
                "    pos, vel, obstacles, maxSpeed, maxForce, lookAhead, radius, out avoiding);",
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
    }
}