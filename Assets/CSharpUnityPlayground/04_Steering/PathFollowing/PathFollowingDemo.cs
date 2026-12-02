// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.Steering.Demos
{
    public class PathFollowingDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float maxSpeed = 3.4f;
        [SerializeField] private float maxForce = 9.5f;
        [SerializeField] private float lookAheadOffset = 0.85f;
        [SerializeField] private float waypointAdvanceRadius = 0.55f;

        private Vector3 _agentPos;
        private Vector3 _agentVel;
        private int _segmentIndex;
        private int _routeIndex;
        private Vector3 _projectedTarget;

        private readonly List<Vector3> _waypoints = new List<Vector3>();
        private readonly List<GameObject> _waypointObjs = new List<GameObject>();
        private readonly List<GameObject> _connectorObjs = new List<GameObject>();

        private GameObject _agentObj;
        private GameObject _targetObj;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Seguimiento de ruta activo en circuito cerrado.";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateActors();
            BuildRoute(0);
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
            _agentObj = CreateBox("PathAgent", Vector3.one * 0.48f, Color.cyan);
            _targetObj = CreateBox("PathLookAheadTarget", Vector3.one * 0.28f, new Color(0.20f, 0.90f, 0.42f));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    CycleRoute();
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
            Vector3 steering = PathFollowingSteering.ComputePathFollow(
                _agentPos,
                _agentVel,
                _waypoints,
                ref _segmentIndex,
                maxSpeed,
                maxForce,
                lookAheadOffset,
                waypointAdvanceRadius,
                out _projectedTarget
            );

            _agentVel += steering * dt;
            _agentVel.y = 0f;
            _agentVel = Vector3.ClampMagnitude(_agentVel, maxSpeed);

            _agentPos += _agentVel * dt;
            _agentPos.y = 0.25f;

            _agentPos.x = Mathf.Clamp(_agentPos.x, -arenaHalfExtent, arenaHalfExtent);
            _agentPos.z = Mathf.Clamp(_agentPos.z, -arenaHalfExtent, arenaHalfExtent);
        }

        private void BuildRoute(int index)
        {
            for (int i = 0; i < _waypointObjs.Count; i++)
            {
                if (_waypointObjs[i] != null) Destroy(_waypointObjs[i]);
            }
            _waypointObjs.Clear();

            for (int i = 0; i < _connectorObjs.Count; i++)
            {
                if (_connectorObjs[i] != null) Destroy(_connectorObjs[i]);
            }
            _connectorObjs.Clear();

            _waypoints.Clear();
            _routeIndex = index % 2;

            if (_routeIndex == 0)
            {
                _waypoints.Add(new Vector3(-2.1f, 0.16f, -2.0f));
                _waypoints.Add(new Vector3(2.1f, 0.16f, -2.0f));
                _waypoints.Add(new Vector3(2.1f, 0.16f, 2.0f));
                _waypoints.Add(new Vector3(-2.1f, 0.16f, 2.0f));
            }
            else
            {
                _waypoints.Add(new Vector3(-2.2f, 0.16f, -1.8f));
                _waypoints.Add(new Vector3(0.4f, 0.16f, -2.2f));
                _waypoints.Add(new Vector3(2.2f, 0.16f, 0.2f));
                _waypoints.Add(new Vector3(0.2f, 0.16f, 2.2f));
                _waypoints.Add(new Vector3(-2.1f, 0.16f, 1.3f));
            }

            for (int i = 0; i < _waypoints.Count; i++)
            {
                GameObject wp = CreateBox($"Waypoint_{i}", Vector3.one * 0.26f, Color.yellow);
                wp.transform.position = _waypoints[i];
                _waypointObjs.Add(wp);
            }

            for (int i = 0; i < _waypoints.Count; i++)
            {
                Vector3 a = _waypoints[i];
                Vector3 b = _waypoints[(i + 1) % _waypoints.Count];
                Vector3 mid = (a + b) * 0.5f;
                mid.y = 0.06f;
                float len = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));

                GameObject seg = CreateBox(
                    $"PathSegment_{i}",
                    new Vector3(0.08f, 0.04f, Mathf.Max(0.1f, len)),
                    new Color(0.35f, 0.42f, 0.55f)
                );
                seg.transform.position = mid;
                Vector3 dir = b - a;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                {
                    seg.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }
                _connectorObjs.Add(seg);
            }
        }

        private void CycleRoute()
        {
            BuildRoute(_routeIndex + 1);
            _segmentIndex = 0;
            _agentPos = new Vector3(_waypoints[0].x, 0.25f, _waypoints[0].z);
            _agentVel = Vector3.zero;
            StepSimulation(0.016f);
            SyncVisuals();
            _lastActionLog = $"Circuito cambiado a Ruta {_routeIndex + 1} ({_waypoints.Count} puntos).";
        }

        private void ResetSimulation()
        {
            _segmentIndex = 0;
            _agentPos = new Vector3(_waypoints[0].x, 0.25f, _waypoints[0].z);
            Vector3 next = _waypoints[1];
            Vector3 initDir = (next - _agentPos);
            initDir.y = 0f;
            _agentVel = initDir.sqrMagnitude > 0.001f ? initDir.normalized * (maxSpeed * 0.65f) : Vector3.forward;
            StepSimulation(0.016f);
            SyncVisuals();
            _lastActionLog = "Seguimiento de ruta reiniciado desde el primer punto.";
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

            if (_targetObj != null)
            {
                _targetObj.transform.position = _projectedTarget;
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Path Following (Seguimiento de Ruta)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ruta [R]", buttonStyle, GUILayout.Height(38)))
            {
                CycleRoute();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Ruta", titleStyle);
            GUILayout.Label($"• Ruta {_routeIndex + 1} | Tramo {_segmentIndex + 1}/{_waypoints.Count} | Vel: {_agentVel.magnitude:0.00}/{maxSpeed:0.0}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Seguir cada waypoint por separado puede hacer que el agente frene o gire de golpe en cada esquina.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El agente apunta a un punto más adelante y sigue la ruta con giros más suaves.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Elementos en la base", titleStyle);
            GUILayout.Label(
                "• Agente (cian): sigue el circuito.\n" +
                "• Waypoints (amarillo) y punto proyectado (verde).",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "Vector3 force = PathFollowingSteering.ComputePathFollow(\n" +
                "    pos, vel, waypoints, ref segIdx, maxSpeed, maxForce, lookAhead, radius, out target);",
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