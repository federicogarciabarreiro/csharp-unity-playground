// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.Steering.Demos
{
    public class WanderDemo : MonoBehaviour
    {
        private const int RingSegments = 12;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float maxSpeed = 3.0f;
        [SerializeField] private float maxForce = 7.5f;
        [SerializeField] private float circleDistance = 1.35f;
        [SerializeField] private float circleRadius = 0.75f;
        [SerializeField] private float angleJitter = 0.55f;

        private Vector3 _agentPos;
        private Vector3 _agentVel;
        private float _wanderAngle;

        private Vector3 _circleCenter;
        private Vector3 _wanderTarget;

        private readonly List<GameObject> _ringDots = new List<GameObject>();
        private GameObject _agentObj;
        private GameObject _circleCenterObj;
        private GameObject _wanderTargetObj;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Wander activo: el agente gira hacia el punto amarillo sobre el círculo frontal.";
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
            _agentObj = CreateBox("WanderAgent", Vector3.one * 0.50f, Color.cyan);
            _circleCenterObj = CreateBox("CircleCenter", Vector3.one * 0.24f, new Color(0.28f, 0.56f, 0.92f));
            _wanderTargetObj = CreateBox("WanderCirclePoint", Vector3.one * 0.34f, Color.yellow);

            for (int i = 0; i < RingSegments; i++)
            {
                GameObject dot = CreateBox($"WanderRingDot_{i}", Vector3.one * 0.10f, new Color(0.24f, 0.44f, 0.72f));
                _ringDots.Add(dot);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.wKey.wasPressedThisFrame)
                {
                    NudgeWanderAngle();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                StepWander(dt);
                SyncVisuals();
            }
        }

        private void StepWander(float dt)
        {
            Vector3 steering = WanderSteering.ComputeWander(
                _agentPos,
                _agentVel,
                ref _wanderAngle,
                maxSpeed,
                maxForce,
                out _circleCenter,
                out _wanderTarget,
                circleDistance,
                circleRadius,
                angleJitter * dt * 6f
            );

            float marginZone = arenaHalfExtent * 0.78f;
            float denom = Mathf.Max(0.1f, arenaHalfExtent - marginZone);

            float excessX = Mathf.Max(0f, Mathf.Abs(_agentPos.x) - marginZone) / denom;
            float excessZ = Mathf.Max(0f, Mathf.Abs(_agentPos.z) - marginZone) / denom;
            float edgeFactor = Mathf.Clamp01(Mathf.Max(excessX, excessZ));

            if (edgeFactor > 0f)
            {
                Vector3 flatPos = new Vector3(_agentPos.x, 0f, _agentPos.z);
                Vector3 inwardDir = (-flatPos).normalized;
                Vector3 gentlePull = inwardDir * (maxForce * 0.22f * edgeFactor);
                steering = Vector3.ClampMagnitude(steering + gentlePull, maxForce);
            }

            _agentVel += steering * dt;
            _agentVel.y = 0f;
            _agentVel = Vector3.ClampMagnitude(_agentVel, maxSpeed);

            _agentPos += _agentVel * dt;
            _agentPos.y = 0.25f;

            _agentPos.x = Mathf.Clamp(_agentPos.x, -arenaHalfExtent, arenaHalfExtent);
            _agentPos.z = Mathf.Clamp(_agentPos.z, -arenaHalfExtent, arenaHalfExtent);
        }

        private void NudgeWanderAngle()
        {
            _wanderAngle += Random.Range(-1.4f, 1.4f);
            StepWander(0.016f);
            SyncVisuals();
            _lastActionLog = $"Punto amarillo desplazado en el círculo (ángulo {_wanderAngle:0.00} rad): el agente curvará hacia él.";
        }

        private void ResetSimulation()
        {
            _agentPos = new Vector3(0f, 0.25f, 0f);
            _agentVel = new Vector3(1.6f, 0f, 1.2f);
            _wanderAngle = 0.4f;
            StepWander(0.016f);
            SyncVisuals();
            _lastActionLog = "Wander reiniciado: el cubo amarillo marca el punto objetivo actual sobre el círculo azul.";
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
            }

            if (_circleCenterObj != null)
            {
                _circleCenterObj.transform.position = _circleCenter;
            }

            if (_wanderTargetObj != null)
            {
                _wanderTargetObj.transform.position = _wanderTarget;
            }

            for (int i = 0; i < _ringDots.Count; i++)
            {
                GameObject dot = _ringDots[i];
                if (dot == null) continue;

                float theta = (i / (float)RingSegments) * Mathf.PI * 2f;
                Vector3 ringPos = new Vector3(
                    _circleCenter.x + Mathf.Cos(theta) * circleRadius,
                    0.10f,
                    _circleCenter.z + Mathf.Sin(theta) * circleRadius
                );
                dot.transform.position = ringPos;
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Wander (Deambular)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mover Punto [W]", buttonStyle, GUILayout.Height(38)))
            {
                NudgeWanderAngle();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Wander", titleStyle);
            GUILayout.Label($"• Vel: {_agentVel.magnitude:0.00}/{maxSpeed:0.0} | Ángulo en círculo: {_wanderAngle:0.00} rad", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Elegir un punto aleatorio nuevo en cada frame hace que el agente cambie de rumbo bruscamente.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El objetivo se mueve poco a poco por un círculo delante del agente, así los giros tienen continuidad.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué hace cada pieza", titleStyle);
            GUILayout.Label(
                "• Agente (cian): avanza y gira hacia el punto amarillo.\n" +
                "• Centro (azul) y anillo: círculo proyectado delante del agente.\n" +
                "• Cubo amarillo: punto objetivo actual en el círculo al que apunta.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "Vector3 force = WanderSteering.ComputeWander(\n" +
                "    pos, vel, ref angle, maxSpeed, maxForce, out center, out target);",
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