// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.Steering.Demos
{
    public class FlockingDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private int boidCount = 12;
        [SerializeField] private float maxSpeed = 3.1f;
        [SerializeField] private float maxForce = 8.5f;
        [SerializeField] private float neighborRadius = 1.85f;
        [SerializeField] private float separationRadius = 0.72f;

        private float _separationWeight = 1.45f;
        private float _alignmentWeight = 1.00f;
        private float _cohesionWeight = 0.90f;
        private int _presetIndex;

        private Vector3 _targetPos;
        private bool _hasTarget = true;

        private readonly List<BoidAgentState> _boids = new List<BoidAgentState>();
        private readonly List<GameObject> _boidObjs = new List<GameObject>();

        private GameObject _targetObj;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Flocking activo: separación, alineación y cohesión coordinan la bandada.";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateActors();
            ApplyPreset(0);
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
            _targetObj = CreateBox("FlockTarget", Vector3.one * 0.34f, Color.yellow);

            int count = Mathf.Clamp(boidCount, 4, 24);
            for (int i = 0; i < count; i++)
            {
                GameObject obj = CreateBox($"Boid_{i}", Vector3.one * 0.36f, Color.cyan);
                _boidObjs.Add(obj);
                _boids.Add(new BoidAgentState(Vector3.zero, Vector3.forward));
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.tKey.wasPressedThisFrame)
                {
                    CycleOrMoveTarget();
                }
                else if (keyboard.fKey.wasPressedThisFrame)
                {
                    CyclePreset();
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
            for (int i = 0; i < _boids.Count; i++)
            {
                BoidAgentState state = _boids[i];

                Vector3 flockForce = FlockingSteering.ComputeFlocking(
                    i,
                    _boids,
                    maxSpeed,
                    maxForce,
                    neighborRadius,
                    separationRadius,
                    _separationWeight,
                    _alignmentWeight,
                    _cohesionWeight
                );

                Vector3 goalForce = Vector3.zero;
                if (_hasTarget)
                {
                    goalForce = SteeringBehaviors.ComputeSeek(
                        state.Position,
                        state.Velocity,
                        _targetPos,
                        maxSpeed,
                        maxForce * 0.55f
                    );
                }

                Vector3 totalForce = Vector3.ClampMagnitude(flockForce + goalForce * 0.55f, maxForce * 1.25f);

                Vector3 flatPos = new Vector3(state.Position.x, 0f, state.Position.z);
                float softMargin = arenaHalfExtent * 0.80f;
                if (Mathf.Abs(flatPos.x) > softMargin || Mathf.Abs(flatPos.z) > softMargin)
                {
                    Vector3 pullIn = (-flatPos).normalized * (maxForce * 0.85f);
                    totalForce = Vector3.ClampMagnitude(totalForce + pullIn, maxForce * 1.35f);
                }

                Vector3 nextVel = state.Velocity + totalForce * dt;
                nextVel.y = 0f;
                if (nextVel.sqrMagnitude < 0.04f)
                {
                    nextVel = Vector3.forward * (maxSpeed * 0.35f);
                }
                nextVel = Vector3.ClampMagnitude(nextVel, maxSpeed);

                Vector3 nextPos = state.Position + nextVel * dt;
                nextPos.y = 0.22f;
                nextPos.x = Mathf.Clamp(nextPos.x, -arenaHalfExtent, arenaHalfExtent);
                nextPos.z = Mathf.Clamp(nextPos.z, -arenaHalfExtent, arenaHalfExtent);

                _boids[i] = new BoidAgentState(nextPos, nextVel);
            }
        }

        private void ApplyPreset(int index)
        {
            _presetIndex = index % 3;
            if (_presetIndex == 0)
            {
                _separationWeight = 1.45f;
                _alignmentWeight = 1.00f;
                _cohesionWeight = 0.90f;
                _lastActionLog = "Perfil Equilibrado: bandada cohesionada con separación limpia.";
            }
            else if (_presetIndex == 1)
            {
                _separationWeight = 2.10f;
                _alignmentWeight = 1.15f;
                _cohesionWeight = 0.55f;
                _lastActionLog = "Perfil Disperso: mayor separación entre agentes.";
            }
            else
            {
                _separationWeight = 1.15f;
                _alignmentWeight = 1.30f;
                _cohesionWeight = 1.45f;
                _lastActionLog = "Perfil Compacto: fuerte cohesión y alineación en grupo.";
            }
        }

        private void CyclePreset()
        {
            ApplyPreset(_presetIndex + 1);
        }

        private void CycleOrMoveTarget()
        {
            if (!_hasTarget)
            {
                _hasTarget = true;
                _targetPos = new Vector3(1.8f, 0.20f, 1.4f);
                _lastActionLog = "Objetivo activado: la bandada orienta su rumbo hacia él.";
                return;
            }

            float x = Random.Range(-arenaHalfExtent * 0.78f, arenaHalfExtent * 0.78f);
            float z = Random.Range(-arenaHalfExtent * 0.78f, arenaHalfExtent * 0.78f);
            _targetPos = new Vector3(x, 0.20f, z);
            _lastActionLog = $"Objetivo movido a ({x:0.1}, {z:0.1}).";
        }

        private void ResetSimulation()
        {
            _targetPos = new Vector3(1.6f, 0.20f, 1.2f);
            _hasTarget = true;

            for (int i = 0; i < _boids.Count; i++)
            {
                float angle = (i / (float)Mathf.Max(1, _boids.Count)) * Mathf.PI * 2f;
                float radius = 1.1f + (i % 3) * 0.35f;
                Vector3 pos = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0.22f,
                    Mathf.Sin(angle) * radius
                );
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)).normalized * (maxSpeed * 0.65f);
                _boids[i] = new BoidAgentState(pos, tangent);
            }

            SyncVisuals();
            _lastActionLog = "Bandada reiniciada sobre la base.";
        }

        private void SyncVisuals()
        {
            for (int i = 0; i < _boids.Count && i < _boidObjs.Count; i++)
            {
                GameObject obj = _boidObjs[i];
                if (obj == null) continue;

                BoidAgentState state = _boids[i];
                obj.transform.position = state.Position;
                if (state.Velocity.sqrMagnitude > 0.01f)
                {
                    obj.transform.rotation = Quaternion.LookRotation(state.Velocity.normalized, Vector3.up);
                }
            }

            if (_targetObj != null)
            {
                _targetObj.transform.position = _targetPos;
                _targetObj.SetActive(_hasTarget);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Flocking (Boids)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Objetivo [T]", buttonStyle, GUILayout.Height(38)))
            {
                CycleOrMoveTarget();
            }

            if (GUILayout.Button("Perfil [F]", buttonStyle, GUILayout.Height(38)))
            {
                CyclePreset();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Bandada", titleStyle);
            GUILayout.Label(
                $"• Unidades: {_boids.Count} | Sep:{_separationWeight:0.0} Ali:{_alignmentWeight:0.0} Coh:{_cohesionWeight:0.0}",
                infoStyle
            );

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si cada agente solo va hacia su objetivo, el grupo puede amontonarse o dispersarse.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Separación, alineación y cohesión ayudan a que los agentes se muevan como grupo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Elementos en la base", titleStyle);
            GUILayout.Label(
                "• Boids (cian): agentes coordinados en grupo.\n" +
                "• Objetivo (amarillo): punto de atracción opcional para la bandada.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "Vector3 force = FlockingSteering.ComputeFlocking(\n" +
                "    i, boids, maxSpeed, maxForce, neighborR, sepR, sepW, alignW, cohW);",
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