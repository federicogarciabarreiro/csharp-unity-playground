// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DecisionAI;

namespace CSharpUnityPlayground.DecisionAI.Demos
{
    public class BehaviorTreeDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float moveSpeed = 3.2f;

        private readonly Vector3 _chargerPos = new Vector3(-2.2f, 0.16f, 2.0f);
        private readonly Vector3[] _patrolPoints =
        {
            new Vector3(-2.0f, 0.16f, -2.0f),
            new Vector3(2.0f, 0.16f, -2.0f),
            new Vector3(2.0f, 0.16f, 2.0f)
        };

        private BtNode _rootNode;

        private GameObject _agentObj;
        private GameObject _incidentObj;
        private Renderer _agentRenderer;
        private Renderer _incidentRenderer;
        private MaterialPropertyBlock _propBlock;

        private Vector3 _agentPos;
        private Vector3 _incidentPos = new Vector3(0.0f, 0.24f, 0.0f);
        private float _battery = 85f;
        private float _scanTimer;
        private bool _isCharging;
        private bool _hasIncident = true;
        private int _patrolIndex;
        private int _resolvedIncidents;
        private string _activeNodePath = "Raíz -> Patrulla";
        private string _lastActionLog = "Behavior Tree: prioriza Batería Baja, luego Incidencia, luego Patrulla.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateArena();
            BuildBehaviorTree();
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

        private void CreateArena()
        {
            GameObject charger = CreateBox("BT_Charger", new Vector3(0.72f, 0.14f, 0.72f), new Color(0.95f, 0.68f, 0.18f));
            charger.transform.position = _chargerPos;

            for (int i = 0; i < _patrolPoints.Length; i++)
            {
                GameObject wp = CreateBox($"BT_Patrol_{i}", new Vector3(0.45f, 0.12f, 0.45f), new Color(0.28f, 0.56f, 0.90f));
                wp.transform.position = _patrolPoints[i];
            }

            _incidentObj = CreateBox("BT_Incident", Vector3.one * 0.42f, new Color(0.92f, 0.28f, 0.28f));
            _incidentObj.transform.position = _incidentPos;
            _incidentRenderer = _incidentObj.GetComponent<Renderer>();

            _agentObj = CreateBox("BT_Inspector", Vector3.one * 0.46f, Color.cyan);
            _agentRenderer = _agentObj.GetComponent<Renderer>();
        }

        private void BuildBehaviorTree()
        {
            BtSequenceNode chargeSeq = new BtSequenceNode(
                "Secuencia Recarga",
                new BtConditionNode("Batería Baja", () => _isCharging || _battery < 25f),
                new BtActionNode("Ir y Cargar", TickChargeAction)
            );

            BtSequenceNode incidentSeq = new BtSequenceNode(
                "Secuencia Incidencia",
                new BtConditionNode("Hay Incidencia", () => _hasIncident),
                new BtActionNode("Ir y Escanear", TickIncidentAction)
            );

            BtActionNode patrolAct = new BtActionNode("Patrullar", TickPatrolAction);

            _rootNode = new BtSelectorNode("Selector Raíz", chargeSeq, incidentSeq, patrolAct);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.bKey.wasPressedThisFrame)
                {
                    TriggerLowBattery();
                }
                else if (keyboard.iKey.wasPressedThisFrame)
                {
                    SpawnNewIncident();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                if (!_isCharging)
                {
                    _battery = Mathf.Max(0f, _battery - dt * 4.0f);
                }
                _rootNode?.Tick(dt);
                SyncVisuals();
            }
        }

        private BtStatus TickChargeAction(float dt)
        {
            _activeNodePath = "Raíz -> Recarga";
            _isCharging = true;

            if (!StepMoveTo(_chargerPos, dt, 0.28f))
            {
                return BtStatus.Running;
            }

            _battery = Mathf.Min(100f, _battery + dt * 50f);
            if (_battery >= 100f)
            {
                _isCharging = false;
                _lastActionLog = "Batería cargada al 100%: el árbol vuelve a evaluar.";
                return BtStatus.Success;
            }

            return BtStatus.Running;
        }

        private BtStatus TickIncidentAction(float dt)
        {
            _activeNodePath = "Raíz -> Incidencia";

            if (!StepMoveTo(_incidentPos, dt, 0.32f))
            {
                return BtStatus.Running;
            }

            _scanTimer += dt;
            if (_scanTimer < 1.1f)
            {
                return BtStatus.Running;
            }

            _scanTimer = 0f;
            _hasIncident = false;
            _resolvedIncidents++;
            _lastActionLog = $"Incidencia #{_resolvedIncidents} resuelta por el árbol.";
            return BtStatus.Success;
        }

        private BtStatus TickPatrolAction(float dt)
        {
            _activeNodePath = "Raíz -> Patrulla";
            Vector3 wp = _patrolPoints[_patrolIndex % _patrolPoints.Length];

            if (!StepMoveTo(wp, dt, 0.28f))
            {
                return BtStatus.Running;
            }

            _patrolIndex = (_patrolIndex + 1) % _patrolPoints.Length;
            return BtStatus.Success;
        }

        private bool StepMoveTo(Vector3 target, float dt, float arriveDist)
        {
            Vector3 flatPos = new Vector3(_agentPos.x, 0f, _agentPos.z);
            Vector3 flatTarget = new Vector3(target.x, 0f, target.z);
            Vector3 diff = flatTarget - flatPos;

            if (diff.magnitude <= arriveDist)
            {
                return true;
            }

            Vector3 dir = diff.normalized;
            _agentPos += dir * (moveSpeed * dt);
            _agentPos.y = 0.24f;
            _agentPos.x = Mathf.Clamp(_agentPos.x, -arenaHalfExtent, arenaHalfExtent);
            _agentPos.z = Mathf.Clamp(_agentPos.z, -arenaHalfExtent, arenaHalfExtent);
            return false;
        }

        private void TriggerLowBattery()
        {
            _battery = 15f;
            _isCharging = false;
            _lastActionLog = "Batería al 15%: rama de Recarga toma control.";
        }

        private void SpawnNewIncident()
        {
            float x = Random.Range(-1.8f, 1.8f);
            float z = Random.Range(-1.8f, 1.8f);
            _incidentPos = new Vector3(x, 0.24f, z);
            _hasIncident = true;
            _scanTimer = 0f;
            _lastActionLog = $"Nueva incidencia en ({x:0.1}, {z:0.1}).";
        }

        private void ResetSimulation()
        {
            _agentPos = new Vector3(-2.0f, 0.24f, -2.0f);
            _battery = 85f;
            _isCharging = false;
            _hasIncident = true;
            _incidentPos = new Vector3(0.0f, 0.24f, 0.0f);
            _scanTimer = 0f;
            _patrolIndex = 0;
            _resolvedIncidents = 0;
            _activeNodePath = "Raíz -> Incidencia";
            _lastActionLog = "Behavior Tree reiniciado.";
        }

        private void SyncVisuals()
        {
            if (_agentObj != null)
            {
                _agentObj.transform.position = _agentPos;
                if (_agentRenderer != null && _propBlock != null)
                {
                    Color col = _activeNodePath.Contains("Recarga")
                        ? new Color(0.95f, 0.68f, 0.18f)
                        : (_activeNodePath.Contains("Incidencia") ? new Color(0.92f, 0.28f, 0.28f) : Color.cyan);
                    _agentRenderer.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", col);
                    _propBlock.SetColor("_Color", col);
                    _agentRenderer.SetPropertyBlock(_propBlock);
                }
            }

            if (_incidentObj != null)
            {
                _incidentObj.transform.position = _incidentPos;
                if (_incidentRenderer != null && _propBlock != null)
                {
                    Color incCol = _hasIncident ? new Color(0.92f, 0.28f, 0.28f) : new Color(0.35f, 0.38f, 0.44f);
                    _incidentRenderer.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", incCol);
                    _propBlock.SetColor("_Color", incCol);
                    _incidentRenderer.SetPropertyBlock(_propBlock);
                }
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Behavior Trees (Árbol de Comportamiento)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Batería Baja [B]", buttonStyle, GUILayout.Height(38)))
            {
                TriggerLowBattery();
            }

            if (GUILayout.Button("Incidencia [I]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnNewIncident();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Rama activa y estado", titleStyle);
            GUILayout.Label(
                $"• Rama activa: {_activeNodePath} | Batería: {_battery:0}% | Incidencias resueltas: {_resolvedIncidents}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Cuando un agente tiene que vigilar varias prioridades a la vez, una cadena de condicionales acaba siendo difícil de leer y modificar.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El árbol revisa las ramas por orden y ejecuta la primera que encaja con la situación.",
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