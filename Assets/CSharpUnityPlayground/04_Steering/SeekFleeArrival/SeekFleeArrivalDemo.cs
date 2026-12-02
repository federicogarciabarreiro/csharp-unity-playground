// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.Steering.Demos
{
    public class SeekFleeArrivalDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float maxSpeed = 3.6f;
        [SerializeField] private float maxForce = 9.0f;
        [SerializeField] private float slowingRadius = 2.2f;
        [SerializeField] private float panicRadius = 4.2f;

        private SeekFleeArrivalMode _mode = SeekFleeArrivalMode.Arrival;
        private Vector3 _agentPos = new Vector3(-2.0f, 0.25f, -2.0f);
        private Vector3 _agentVel = Vector3.zero;
        private Vector3 _targetPos = new Vector3(1.8f, 0.25f, 1.6f);

        private bool _isSlowingDown;
        private bool _isFleeing;
        private Color _currentAgentColor = Color.cyan;

        private GameObject _agentObj;
        private GameObject _targetObj;
        private Renderer _agentRenderer;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Modo Arrival activo: frena suavemente al acercarse al objetivo. Pulsa [1/2/3] o [M].";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateSceneActors();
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

        private void CreateSceneActors()
        {
            _agentObj = CreateBox("SteeringAgent", Vector3.one * 0.5f, Color.cyan);
            _agentRenderer = _agentObj != null ? _agentObj.GetComponent<Renderer>() : null;
            _targetObj = CreateBox("SteeringTarget", Vector3.one * 0.45f, new Color(0.95f, 0.52f, 0.12f));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                {
                    SetMode(SeekFleeArrivalMode.Seek);
                }
                else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    SetMode(SeekFleeArrivalMode.Flee);
                }
                else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                {
                    SetMode(SeekFleeArrivalMode.Arrival);
                }
                else if (keyboard.mKey.wasPressedThisFrame)
                {
                    SetMode((SeekFleeArrivalMode)(((int)_mode + 1) % 3));
                }
                else if (keyboard.tKey.wasPressedThisFrame)
                {
                    MoveTargetRandomly();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            StepSteering(Time.deltaTime);
            SyncVisuals();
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
            }
        }

        private void SetMode(SeekFleeArrivalMode newMode)
        {
            _mode = newMode;
            StepSteering(0.016f);
            SyncVisuals();

            _lastActionLog = _mode switch
            {
                SeekFleeArrivalMode.Seek => "Seek (verde): acelera hacia el objetivo.",
                SeekFleeArrivalMode.Flee => _isFleeing
                    ? "Flee (rojo): objetivo dentro del radio, huyendo."
                    : "Flee (azul): objetivo fuera del radio de pánico.",
                _ => _isSlowingDown
                    ? "Arrival (amarillo): dentro del radio, frenando suavemente."
                    : "Arrival (cian): avanzando hacia la zona de frenado."
            };
        }

        private void StepSteering(float dt)
        {
            if (dt <= 0f) return;

            _isSlowingDown = false;
            _isFleeing = false;

            Vector3 steering;
            if (_mode == SeekFleeArrivalMode.Seek)
            {
                steering = SteeringBehaviors.ComputeSeek(_agentPos, _agentVel, _targetPos, maxSpeed, maxForce);
                _currentAgentColor = new Color(0.18f, 0.88f, 0.36f);
            }
            else if (_mode == SeekFleeArrivalMode.Flee)
            {
                steering = SteeringBehaviors.ComputeFlee(_agentPos, _agentVel, _targetPos, maxSpeed, maxForce, panicRadius, out _isFleeing);
                _currentAgentColor = _isFleeing
                    ? new Color(0.95f, 0.28f, 0.24f)
                    : new Color(0.45f, 0.65f, 0.88f);
            }
            else
            {
                steering = SteeringBehaviors.ComputeArrival(_agentPos, _agentVel, _targetPos, maxSpeed, maxForce, slowingRadius, out _isSlowingDown);
                _currentAgentColor = _isSlowingDown
                    ? Color.yellow
                    : Color.cyan;
            }

            _agentVel += steering * dt;
            _agentVel.y = 0f;
            _agentVel = Vector3.ClampMagnitude(_agentVel, maxSpeed);

            float distToTarget = Vector3.Distance(
                new Vector3(_agentPos.x, 0f, _agentPos.z),
                new Vector3(_targetPos.x, 0f, _targetPos.z)
            );

            if (_mode == SeekFleeArrivalMode.Arrival && distToTarget < 0.08f && _agentVel.magnitude < 0.15f)
            {
                _agentVel = Vector3.zero;
            }

            _agentPos += _agentVel * dt;
            _agentPos.y = 0.25f;

            if (_agentPos.x < -arenaHalfExtent || _agentPos.x > arenaHalfExtent)
            {
                _agentPos.x = Mathf.Clamp(_agentPos.x, -arenaHalfExtent, arenaHalfExtent);
                if (_isFleeing && Mathf.Abs(_agentVel.z) < maxSpeed * 0.5f)
                {
                    float signZ = _agentPos.z <= 0f ? 1f : -1f;
                    _agentVel = new Vector3(0f, 0f, signZ * maxSpeed * 0.75f);
                }
                else
                {
                    _agentVel.x = 0f;
                }
            }

            if (_agentPos.z < -arenaHalfExtent || _agentPos.z > arenaHalfExtent)
            {
                _agentPos.z = Mathf.Clamp(_agentPos.z, -arenaHalfExtent, arenaHalfExtent);
                if (_isFleeing && Mathf.Abs(_agentVel.x) < maxSpeed * 0.5f)
                {
                    float signX = _agentPos.x <= 0f ? 1f : -1f;
                    _agentVel = new Vector3(signX * maxSpeed * 0.75f, 0f, 0f);
                }
                else
                {
                    _agentVel.z = 0f;
                }
            }
        }

        private void MoveTargetRandomly()
        {
            float x = Random.Range(-arenaHalfExtent * 0.85f, arenaHalfExtent * 0.85f);
            float z = Random.Range(-arenaHalfExtent * 0.85f, arenaHalfExtent * 0.85f);
            _targetPos = new Vector3(x, 0.25f, z);

            StepSteering(0.05f);
            SyncVisuals();

            float dist = Vector3.Distance(
                new Vector3(_agentPos.x, 0f, _agentPos.z),
                new Vector3(_targetPos.x, 0f, _targetPos.z)
            );

            if (_mode == SeekFleeArrivalMode.Flee)
            {
                _lastActionLog = _isFleeing
                    ? $"Objetivo movido a ({x:0.1}, {z:0.1}) [dist {dist:0.1}m <= {panicRadius:0.1}m]: ¡huyendo (rojo)!"
                    : $"Objetivo movido a ({x:0.1}, {z:0.1}) [dist {dist:0.1}m > {panicRadius:0.1}m]: fuera de peligro (azul).";
            }
            else if (_mode == SeekFleeArrivalMode.Arrival)
            {
                _lastActionLog = $"Objetivo movido a ({x:0.1}, {z:0.1}): recalculando aproximación y frenado.";
            }
            else
            {
                _lastActionLog = $"Objetivo movido a ({x:0.1}, {z:0.1}): recalculando persecución (verde).";
            }
        }

        private void ResetSimulation()
        {
            _agentPos = new Vector3(-2.0f, 0.25f, -2.0f);
            _agentVel = Vector3.zero;
            _targetPos = new Vector3(1.8f, 0.25f, 1.6f);
            StepSteering(0.016f);
            SyncVisuals();
            _lastActionLog = $"Simulación reiniciada en modo {_mode}.";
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Seek, Flee y Arrival", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Seek [1]", buttonStyle, GUILayout.Height(38)))
            {
                SetMode(SeekFleeArrivalMode.Seek);
            }

            if (GUILayout.Button("Flee [2]", buttonStyle, GUILayout.Height(38)))
            {
                SetMode(SeekFleeArrivalMode.Flee);
            }

            if (GUILayout.Button("Arrival [3]", buttonStyle, GUILayout.Height(38)))
            {
                SetMode(SeekFleeArrivalMode.Arrival);
            }

            if (GUILayout.Button("Objetivo [T]", buttonStyle, GUILayout.Height(38)))
            {
                MoveTargetRandomly();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Steering", titleStyle);
            float speed = _agentVel.magnitude;
            float dist = Vector3.Distance(
                new Vector3(_agentPos.x, 0f, _agentPos.z),
                new Vector3(_targetPos.x, 0f, _targetPos.z)
            );
            GUILayout.Label($"• Modo: {_mode} | Vel: {speed:0.00}/{maxSpeed:0.0} | Dist: {dist:0.0}m", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "A velocidad fija, el agente puede pasarse del destino o temblar al intentar quedarse en él.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "• Seek (verde): persigue con inercia y giros suaves.\n" +
                "• Flee (rojo/azul): huye al detectar amenaza cerca; frena si está lejos.\n" +
                "• Arrival (cian → amarillo): frena al entrar en el radio y se detiene en el destino.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "Vector3 force = SteeringBehaviors.ComputeArrival(\n" +
                "    pos, vel, targetPos, maxSpeed, maxForce, slowingRadius, out slowing);",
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