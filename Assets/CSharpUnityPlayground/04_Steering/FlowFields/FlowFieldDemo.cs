// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.Steering.Demos
{
    public class FlowFieldDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private int gridSize = 8;
        [SerializeField] private int agentCount = 10;
        [SerializeField] private float maxSpeed = 3.2f;
        [SerializeField] private float maxForce = 10.0f;

        private FlowFieldGrid _field;
        private Vector3 _targetPos;
        private int _obstaclePreset;

        private readonly List<Vector3> _agentPos = new List<Vector3>();
        private readonly List<Vector3> _agentVel = new List<Vector3>();
        private readonly List<GameObject> _agentObjs = new List<GameObject>();
        private readonly List<GameObject> _blockedObjs = new List<GameObject>();
        private readonly List<GameObject> _arrowObjs = new List<GameObject>();

        private GameObject _targetObj;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Flow Field activo: todas las unidades siguen el campo de vectores hacia el objetivo.";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            InitGrid();
            CreateActors();
            ApplyObstaclePreset(0);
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

        private void InitGrid()
        {
            int cols = Mathf.Clamp(gridSize, 6, 12);
            int rows = cols;
            float totalSpan = arenaHalfExtent * 2f;
            float cellSize = totalSpan / cols;
            Vector3 origin = new Vector3(-arenaHalfExtent, 0f, -arenaHalfExtent);

            _field = new FlowFieldGrid(cols, rows, cellSize, origin);

            for (int r = 0; r < _field.Rows; r++)
            {
                for (int c = 0; c < _field.Columns; c++)
                {
                    GameObject arrow = CreateBox($"FlowArrow_{c}_{r}", new Vector3(0.06f, 0.03f, cellSize * 0.42f), new Color(0.28f, 0.56f, 0.90f));
                    arrow.transform.position = _field.GetCellCenter(c, r);
                    _arrowObjs.Add(arrow);
                }
            }
        }

        private void CreateActors()
        {
            _targetObj = CreateBox("FlowTarget", Vector3.one * 0.36f, Color.yellow);

            int count = Mathf.Clamp(agentCount, 4, 20);
            for (int i = 0; i < count; i++)
            {
                GameObject obj = CreateBox($"FlowAgent_{i}", Vector3.one * 0.34f, Color.cyan);
                _agentObjs.Add(obj);
                _agentPos.Add(Vector3.zero);
                _agentVel.Add(Vector3.zero);
            }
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
                else if (keyboard.bKey.wasPressedThisFrame)
                {
                    CycleObstaclePreset();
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
            for (int i = 0; i < _agentPos.Count; i++)
            {
                Vector3 pos = _agentPos[i];
                Vector3 vel = _agentVel[i];

                Vector3 flatPos = new Vector3(pos.x, 0f, pos.z);
                Vector3 flatTarget = new Vector3(_targetPos.x, 0f, _targetPos.z);
                float distToTarget = Vector3.Distance(flatPos, flatTarget);

                Vector3 steering;
                if (distToTarget < 0.35f)
                {
                    steering = -vel * 4.0f;
                }
                else
                {
                    Vector3 flowDir = _field.SampleDirection(pos);
                    if (flowDir.sqrMagnitude > 0.001f)
                    {
                        Vector3 desired = flowDir.normalized * maxSpeed;
                        steering = Vector3.ClampMagnitude(desired - new Vector3(vel.x, 0f, vel.z), maxForce);
                    }
                    else
                    {
                        steering = SteeringBehaviors.ComputeSeek(pos, vel, _targetPos, maxSpeed, maxForce * 0.6f);
                    }
                }

                for (int j = 0; j < _agentPos.Count; j++)
                {
                    if (i == j) continue;
                    Vector3 diff = flatPos - new Vector3(_agentPos[j].x, 0f, _agentPos[j].z);
                    float d = diff.magnitude;
                    if (d > 0.0001f && d < 0.55f)
                    {
                        steering += (diff / d) * ((0.55f - d) / 0.55f) * (maxForce * 0.65f);
                    }
                }

                steering = Vector3.ClampMagnitude(steering, maxForce * 1.25f);

                Vector3 nextVel = vel + steering * dt;
                nextVel.y = 0f;
                if (distToTarget < 0.25f && nextVel.magnitude < 0.2f)
                {
                    nextVel = Vector3.zero;
                }
                else
                {
                    nextVel = Vector3.ClampMagnitude(nextVel, maxSpeed);
                }

                Vector3 nextPos = pos + nextVel * dt;
                nextPos.y = 0.22f;
                nextPos.x = Mathf.Clamp(nextPos.x, -arenaHalfExtent, arenaHalfExtent);
                nextPos.z = Mathf.Clamp(nextPos.z, -arenaHalfExtent, arenaHalfExtent);

                if (_field.WorldToCell(nextPos, out int c, out int r) && _field.IsBlocked(c, r))
                {
                    Vector3 cellCenter = _field.GetCellCenter(c, r);
                    Vector3 pushOut = (new Vector3(nextPos.x, 0f, nextPos.z) - new Vector3(cellCenter.x, 0f, cellCenter.z));
                    if (pushOut.sqrMagnitude > 0.0001f)
                    {
                        pushOut.y = 0f;
                        nextPos.x += pushOut.normalized.x * (_field.CellSize * 0.45f);
                        nextPos.z += pushOut.normalized.z * (_field.CellSize * 0.45f);
                        nextPos.x = Mathf.Clamp(nextPos.x, -arenaHalfExtent, arenaHalfExtent);
                        nextPos.z = Mathf.Clamp(nextPos.z, -arenaHalfExtent, arenaHalfExtent);
                    }
                }

                _agentPos[i] = nextPos;
                _agentVel[i] = nextVel;
            }
        }

        private void ApplyObstaclePreset(int index)
        {
            for (int i = 0; i < _blockedObjs.Count; i++)
            {
                if (_blockedObjs[i] != null) Destroy(_blockedObjs[i]);
            }
            _blockedObjs.Clear();
            _field.ClearBlocked();

            _obstaclePreset = index % 2;

            if (_obstaclePreset == 0)
            {
                BlockCell(3, 2);
                BlockCell(3, 3);
                BlockCell(3, 4);
            }
            else
            {
                BlockCell(2, 4);
                BlockCell(3, 4);
                BlockCell(5, 2);
                BlockCell(5, 3);
            }

            _field.Recalculate(_targetPos);
            SyncFlowArrows();
        }

        private void BlockCell(int col, int row)
        {
            if (!_field.IsInside(col, row)) return;
            _field.SetBlocked(col, row, true);

            Vector3 center = _field.GetCellCenter(col, row);
            float size = _field.CellSize * 0.88f;
            GameObject block = CreateBox($"BlockedCell_{col}_{row}", new Vector3(size, 0.55f, size), new Color(0.32f, 0.35f, 0.42f));
            block.transform.position = new Vector3(center.x, 0.275f, center.z);
            _blockedObjs.Add(block);
        }

        private void MoveTargetRandomly()
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int c = Random.Range(0, _field.Columns);
                int r = Random.Range(0, _field.Rows);
                if (!_field.IsBlocked(c, r))
                {
                    Vector3 center = _field.GetCellCenter(c, r);
                    _targetPos = new Vector3(center.x, 0.20f, center.z);
                    _field.Recalculate(_targetPos);
                    SyncFlowArrows();
                    SyncVisuals();
                    _lastActionLog = $"Objetivo movido a celda ({c}, {r}): campo recalculado.";
                    return;
                }
            }
        }

        private void CycleObstaclePreset()
        {
            ApplyObstaclePreset(_obstaclePreset + 1);
            SyncVisuals();
            _lastActionLog = $"Bloqueos actualizados (patrón {_obstaclePreset + 1}): campo recalculado.";
        }

        private void ResetSimulation()
        {
            Vector3 startTarget = _field.GetCellCenter(_field.Columns - 2, _field.Rows - 2);
            _targetPos = new Vector3(startTarget.x, 0.20f, startTarget.z);
            ApplyObstaclePreset(_obstaclePreset);

            for (int i = 0; i < _agentPos.Count; i++)
            {
                int col = i % 2;
                int row = i / 2;
                Vector3 cPos = _field.GetCellCenter(col, row);
                if (_field.IsBlocked(col, row))
                {
                    cPos = _field.GetCellCenter(0, Mathf.Min(_field.Rows - 1, row + 1));
                }
                _agentPos[i] = new Vector3(cPos.x, 0.22f, cPos.z);
                _agentVel[i] = Vector3.zero;
            }

            _field.Recalculate(_targetPos);
            SyncFlowArrows();
            SyncVisuals();
            _lastActionLog = "Flow Field reiniciado.";
        }

        private void SyncFlowArrows()
        {
            int idx = 0;
            for (int r = 0; r < _field.Rows; r++)
            {
                for (int c = 0; c < _field.Columns; c++)
                {
                    if (idx >= _arrowObjs.Count) break;
                    GameObject arrow = _arrowObjs[idx++];
                    if (arrow == null) continue;

                    bool blocked = _field.IsBlocked(c, r);
                    Vector3 dir = _field.SampleDirection(_field.GetCellCenter(c, r));
                    bool active = !blocked && dir.sqrMagnitude > 0.001f;
                    arrow.SetActive(active);

                    if (active)
                    {
                        arrow.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    }
                }
            }
        }

        private void SyncVisuals()
        {
            for (int i = 0; i < _agentPos.Count && i < _agentObjs.Count; i++)
            {
                GameObject obj = _agentObjs[i];
                if (obj == null) continue;

                obj.transform.position = _agentPos[i];
                if (_agentVel[i].sqrMagnitude > 0.01f)
                {
                    obj.transform.rotation = Quaternion.LookRotation(_agentVel[i].normalized, Vector3.up);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Flow Fields (Campos de Flujo)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Objetivo [T]", buttonStyle, GUILayout.Height(38)))
            {
                MoveTargetRandomly();
            }

            if (GUILayout.Button("Bloqueos [B]", buttonStyle, GUILayout.Height(38)))
            {
                CycleObstaclePreset();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Flow Field", titleStyle);
            GUILayout.Label(
                $"• Cuadrícula: {_field.Columns}x{_field.Rows} | Unidades: {_agentPos.Count} | Patrón: {_obstaclePreset + 1}",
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
                "Si muchas unidades van al mismo destino, calcularles la ruta una por una repite trabajo y puede formar atascos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Un mapa de direcciones compartido guía a cada unidad desde la celda en la que está.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Elementos en la base", titleStyle);
            GUILayout.Label(
                "• Unidades (cian): siguen el campo de vectores.\n" +
                "• Objetivo (amarillo) y bloqueos (gris): al cambiar, el campo se recalcula.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "field.Recalculate(targetPos);\n" +
                "Vector3 dir = field.SampleDirection(agentPos);",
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