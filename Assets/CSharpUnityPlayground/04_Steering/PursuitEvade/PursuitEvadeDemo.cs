// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.Steering.Demos
{
    public class PursuitEvadeDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float patrolRadius = 2.1f;
        [SerializeField] private float targetAngularSpeed = 1.25f;
        [SerializeField] private float agentMaxSpeed = 3.8f;
        [SerializeField] private float agentMaxForce = 9.5f;
        [SerializeField] private float panicRadius = 4.6f;

        private PursuitEvadeMode _mode = PursuitEvadeMode.Pursuit;
        private float _patrolAngle;
        private bool _isEvading;
        private Color _currentAgentColor = new Color(0.18f, 0.88f, 0.36f);

        private Vector3 _agentPos;
        private Vector3 _agentVel;
        private Vector3 _targetPos;
        private Vector3 _targetVel;
        private Vector3 _predictedPos;

        private GameObject _agentObj;
        private GameObject _targetObj;
        private GameObject _predictionObj;
        private Renderer _agentRenderer;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Modo Pursuit activo (verde): anticipa el punto futuro (amarillo). Pulsa [1/2], [T] o [Space].";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateActors();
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
            _agentObj = CreateBox("PursuitEvadeAgent", Vector3.one * 0.50f, _currentAgentColor);
            _agentRenderer = _agentObj != null ? _agentObj.GetComponent<Renderer>() : null;
            _targetObj = CreateBox("MovingTarget", Vector3.one * 0.46f, new Color(0.95f, 0.52f, 0.12f));
            _predictionObj = CreateBox("PredictedPoint", Vector3.one * 0.28f, Color.yellow);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                {
                    SetMode(PursuitEvadeMode.Pursuit);
                }
                else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    SetMode(PursuitEvadeMode.Evade);
                }
                else if (keyboard.mKey.wasPressedThisFrame)
                {
                    SetMode(_mode == PursuitEvadeMode.Pursuit ? PursuitEvadeMode.Evade : PursuitEvadeMode.Pursuit);
                }
                else if (keyboard.tKey.wasPressedThisFrame)
                {
                    RelocateTargetAndRecalculate();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                StepTargetPatrol(dt);
                StepAgent(dt);
                SyncVisuals();
            }
        }

        private void StepTargetPatrol(float dt)
        {
            _patrolAngle += targetAngularSpeed * dt;
            float x = Mathf.Cos(_patrolAngle) * patrolRadius;
            float z = Mathf.Sin(_patrolAngle) * patrolRadius;

            Vector3 nextPos = new Vector3(x, 0.25f, z);
            _targetVel = (nextPos - _targetPos) / dt;
            _targetVel.y = 0f;
            _targetPos = nextPos;
        }

        private void StepAgent(float dt)
        {
            _isEvading = false;
            Vector3 steering;

            if (_mode == PursuitEvadeMode.Pursuit)
            {
                steering = PursuitEvadeSteering.ComputePursuit(
                    _agentPos,
                    _agentVel,
                    _targetPos,
                    _targetVel,
                    agentMaxSpeed,
                    agentMaxForce,
                    out _predictedPos
                );
                _currentAgentColor = new Color(0.18f, 0.88f, 0.36f); // Verde: persiguiendo predicción
            }
            else
            {
                steering = PursuitEvadeSteering.ComputeEvade(
                    _agentPos,
                    _agentVel,
                    _targetPos,
                    _targetVel,
                    agentMaxSpeed,
                    agentMaxForce,
                    panicRadius,
                    out _predictedPos,
                    out _isEvading
                );
                _currentAgentColor = _isEvading
                    ? new Color(0.95f, 0.28f, 0.24f) // Rojo: evadiendo predicción
                    : new Color(0.45f, 0.65f, 0.88f); // Azul suave: fuera del radio de pánico
            }

            _agentVel += steering * dt;
            _agentVel.y = 0f;
            _agentVel = Vector3.ClampMagnitude(_agentVel, agentMaxSpeed);

            _agentPos += _agentVel * dt;
            _agentPos.y = 0.25f;

            if (_agentPos.x < -arenaHalfExtent) { _agentPos.x = -arenaHalfExtent; if (_agentVel.x < 0f) _agentVel.x = 0f; }
            if (_agentPos.x > arenaHalfExtent) { _agentPos.x = arenaHalfExtent; if (_agentVel.x > 0f) _agentVel.x = 0f; }
            if (_agentPos.z < -arenaHalfExtent) { _agentPos.z = -arenaHalfExtent; if (_agentVel.z < 0f) _agentVel.z = 0f; }
            if (_agentPos.z > arenaHalfExtent) { _agentPos.z = arenaHalfExtent; if (_agentVel.z > 0f) _agentVel.z = 0f; }

            _predictedPos.x = Mathf.Clamp(_predictedPos.x, -arenaHalfExtent, arenaHalfExtent);
            _predictedPos.z = Mathf.Clamp(_predictedPos.z, -arenaHalfExtent, arenaHalfExtent);
            _predictedPos.y = 0.16f;
        }

        private void RelocateTargetAndRecalculate()
        {
            _patrolAngle = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(0.7f, patrolRadius);
            float x = Mathf.Cos(_patrolAngle) * r;
            float z = Mathf.Sin(_patrolAngle) * r;

            Vector3 prevPos = _targetPos;
            _targetPos = new Vector3(x, 0.25f, z);
            Vector3 tangent = new Vector3(-Mathf.Sin(_patrolAngle), 0f, Mathf.Cos(_patrolAngle));
            _targetVel = tangent * (r * targetAngularSpeed);

            // Recalcula de inmediato la predicción y reacción del agente ante la nueva posición del objetivo
            StepAgent(0.016f);
            SyncVisuals();

            float dist = Vector3.Distance(
                new Vector3(_agentPos.x, 0f, _agentPos.z),
                new Vector3(_targetPos.x, 0f, _targetPos.z)
            );

            if (_mode == PursuitEvadeMode.Evade)
            {
                _lastActionLog = _isEvading
                    ? $"Objetivo reubicado a ({x:0.1}, {z:0.1}) [dist {dist:0.1}m <= {panicRadius:0.1}m]: ¡evadiendo (rojo)!"
                    : $"Objetivo reubicado a ({x:0.1}, {z:0.1}) [dist {dist:0.1}m > {panicRadius:0.1}m]: fuera de peligro (azul).";
            }
            else
            {
                _lastActionLog = $"Objetivo reubicado a ({x:0.1}, {z:0.1}): recalculando persecución predictiva (verde).";
            }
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
                    _agentRenderer.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", _currentAgentColor);
                    _propBlock.SetColor("_Color", _currentAgentColor);
                    _agentRenderer.SetPropertyBlock(_propBlock);
                }
            }

            if (_targetObj != null)
            {
                _targetObj.transform.position = _targetPos;
                if (_targetVel.sqrMagnitude > 0.01f)
                {
                    _targetObj.transform.rotation = Quaternion.LookRotation(_targetVel.normalized, Vector3.up);
                }
            }

            if (_predictionObj != null)
            {
                _predictionObj.transform.position = _predictedPos;
            }
        }

        private void SetMode(PursuitEvadeMode newMode)
        {
            _mode = newMode;
            StepAgent(0.016f);
            SyncVisuals();

            _lastActionLog = _mode == PursuitEvadeMode.Pursuit
                ? "Pursuit (verde): persigue el punto futuro estimado (amarillo)."
                : _isEvading
                    ? "Evade (rojo): objetivo dentro del radio, esquivando predicción."
                    : "Evade (azul): objetivo fuera del radio de pánico.";
        }

        private void ResetSimulation()
        {
            _patrolAngle = 0f;
            _targetPos = new Vector3(patrolRadius, 0.25f, 0f);
            _targetVel = new Vector3(0f, 0f, patrolRadius * targetAngularSpeed);
            _agentPos = new Vector3(-2.4f, 0.25f, -2.4f);
            _agentVel = Vector3.zero;
            _predictedPos = _targetPos;
            StepAgent(0.016f);
            SyncVisuals();
            _lastActionLog = $"Reiniciado en modo {_mode}.";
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Pursuit y Evade", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Pursuit [1]", buttonStyle, GUILayout.Height(38)))
            {
                SetMode(PursuitEvadeMode.Pursuit);
            }

            if (GUILayout.Button("Evade [2]", buttonStyle, GUILayout.Height(38)))
            {
                SetMode(PursuitEvadeMode.Evade);
            }

            if (GUILayout.Button("Objetivo [T]", buttonStyle, GUILayout.Height(38)))
            {
                RelocateTargetAndRecalculate();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Pursuit / Evade", titleStyle);
            float dist = Vector3.Distance(
                new Vector3(_agentPos.x, 0f, _agentPos.z),
                new Vector3(_targetPos.x, 0f, _targetPos.z)
            );
            GUILayout.Label($"• Modo: {_mode} | Dist: {dist:0.0}m | Vel: {_agentVel.magnitude:0.00}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si el objetivo se mueve, perseguir su posición actual deja al agente siempre detrás.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "• Pursuit (verde): predice dónde estará el objetivo (amarillo) para interceptarlo.\n" +
                "• Evade (rojo/azul): anticipa la trayectoria futura de la amenaza para esquivarla antes.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "Vector3 force = PursuitEvadeSteering.ComputePursuit(\n" +
                "    agentPos, agentVel, targetPos, targetVel, maxSpeed, maxForce, out futurePos);",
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