// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.SimulationTools;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.SimulationTools.Demos
{
    public class TimeReplayDemo : MonoBehaviour
    {
        private const int MaxSnapshots = 15;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float maxForce = 9.0f;
        [SerializeField] private float snapshotInterval = 0.25f;

        private readonly Vector3[] _waypoints =
        {
            new Vector3(-2.0f, 0.24f, -2.0f),
            new Vector3(2.0f, 0.24f, -2.0f),
            new Vector3(2.0f, 0.24f, 2.0f),
            new Vector3(-2.0f, 0.24f, 2.0f)
        };

        private readonly List<GameObject> _markerPool = new List<GameObject>(MaxSnapshots);
        private readonly ReplayTimeline _timeline = new ReplayTimeline(MaxSnapshots);

        private GameObject _liveAgentObj;
        private GameObject _ghostAgentObj;
        private Renderer _ghostRenderer;
        private Material _ghostMaterial;
        private MaterialPropertyBlock _propBlock;

        private Vector3 _livePos;
        private Vector3 _liveVel;
        private Vector3 _ghostPos;
        private Vector3 _ghostVel;

        private int _liveWaypointIndex;
        private int _replayIndex;
        private float _simTime;
        private float _recordTimer;
        private float _replayStepTimer;
        private bool _isReplaying;
        private bool _manualPaused;
        private string _lastActionLog = "Grabando las últimas 15 snapshots espaciadas con marca verde.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateArena();
            InitGreenMarkerPool();
            ResetSimulation();
        }

        private void OnDestroy()
        {
            if (_panelBgTex != null) Destroy(_panelBgTex);
            if (_cardBgTex != null) Destroy(_cardBgTex);
            if (_ghostMaterial != null) Destroy(_ghostMaterial);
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
            Color wpColor = new Color(0.95f, 0.68f, 0.18f);
            for (int i = 0; i < _waypoints.Length; i++)
            {
                GameObject wp = CreateBox($"Replay_Wp_{i}", new Vector3(0.42f, 0.12f, 0.42f), wpColor);
                wp.transform.position = new Vector3(_waypoints[i].x, 0.06f, _waypoints[i].z);
            }

            _liveAgentObj = CreateBox("Live_Agent", Vector3.one * 0.46f, Color.cyan);

            _ghostAgentObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ghostAgentObj.name = "Ghost_Replay_Agent";
            _ghostAgentObj.transform.SetParent(transform, worldPositionStays: true);
            _ghostAgentObj.transform.localScale = Vector3.one * 0.48f;
            _ghostRenderer = _ghostAgentObj.GetComponent<Renderer>();
            _ghostMaterial = CreateTransparentGhostMaterial(new Color(0.25f, 0.85f, 1.0f, 0.42f));
            if (_ghostRenderer != null && _ghostMaterial != null)
            {
                _ghostRenderer.sharedMaterial = _ghostMaterial;
            }
            _ghostAgentObj.SetActive(false);
        }

        private void InitGreenMarkerPool()
        {
            Color greenMark = new Color(0.20f, 0.85f, 0.42f);
            for (int i = 0; i < MaxSnapshots; i++)
            {
                GameObject marker = CreateBox($"Snapshot_Green_{i}", Vector3.one * 0.14f, greenMark);
                marker.SetActive(false);
                _markerPool.Add(marker);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    ToggleReplay();
                }
                else if (keyboard.pKey.wasPressedThisFrame)
                {
                    ToggleManualPause();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            float dt = Time.deltaTime;
            if (dt <= 0f || _manualPaused)
            {
                SyncVisuals();
                return;
            }

            if (_isReplaying)
            {
                StepGhostReplay(dt);
            }
            else
            {
                StepLiveSimulation(dt);
            }

            SyncVisuals();
        }

        private void StepLiveSimulation(float dt)
        {
            _simTime += dt;

            Vector3 goal = _waypoints[_liveWaypointIndex % _waypoints.Length];
            Vector3 flatPos = new Vector3(_livePos.x, 0f, _livePos.z);
            Vector3 flatGoal = new Vector3(goal.x, 0f, goal.z);

            if (Vector3.Distance(flatPos, flatGoal) <= 0.35f)
            {
                _liveWaypointIndex = (_liveWaypointIndex + 1) % _waypoints.Length;
                goal = _waypoints[_liveWaypointIndex];
            }

            bool slowing;
            Vector3 force = SteeringBehaviors.ComputeArrival(
                _livePos,
                _liveVel,
                goal,
                moveSpeed,
                maxForce,
                0.75f,
                out slowing
            );

            _liveVel += force * dt;
            _liveVel.y = 0f;
            _liveVel = Vector3.ClampMagnitude(_liveVel, moveSpeed);
            _livePos += _liveVel * dt;
            _livePos.y = 0.24f;
            _livePos.x = Mathf.Clamp(_livePos.x, -arenaHalfExtent, arenaHalfExtent);
            _livePos.z = Mathf.Clamp(_livePos.z, -arenaHalfExtent, arenaHalfExtent);

            _recordTimer += dt;
            float interval = Mathf.Max(0.10f, snapshotInterval);
            if (_recordTimer >= interval)
            {
                _recordTimer -= interval;
                _timeline.Record(new ReplaySnapshot(_simTime, _livePos, _liveVel, _liveWaypointIndex));
                RefreshGreenMarkers();
            }
        }

        private void StepGhostReplay(float dt)
        {
            if (_timeline.Count == 0)
            {
                _isReplaying = false;
                _lastActionLog = "No hay snapshots guardados para reproducir.";
                return;
            }

            float stepDuration = Mathf.Max(0.10f, snapshotInterval);
            _replayStepTimer += dt;
            if (_replayStepTimer >= stepDuration)
            {
                _replayStepTimer -= stepDuration;
                if (_timeline.TryGetFrame(_replayIndex, out ReplaySnapshot snap))
                {
                    _ghostPos = snap.Position;
                    _ghostVel = snap.Velocity;
                    _replayIndex++;

                    if (_replayIndex >= _timeline.Count)
                    {
                        _replayIndex = 0;
                        _lastActionLog = "Fantasma completó las últimas snapshots; reiniciando ciclo.";
                    }
                }
            }
        }

        private void RefreshGreenMarkers()
        {
            int count = _timeline.Count;
            for (int i = 0; i < _markerPool.Count; i++)
            {
                GameObject marker = _markerPool[i];
                if (marker == null) continue;

                if (i < count && _timeline.TryGetFrame(i, out ReplaySnapshot snap))
                {
                    marker.transform.position = new Vector3(snap.Position.x, 0.07f, snap.Position.z);
                    marker.SetActive(true);
                }
                else
                {
                    marker.SetActive(false);
                }
            }
        }

        private void ToggleReplay()
        {
            if (!_isReplaying)
            {
                if (_timeline.Count == 0)
                {
                    _lastActionLog = "Espera un instante para registrar la primera snapshot.";
                    return;
                }

                _isReplaying = true;
                _manualPaused = false;
                _replayIndex = 0;
                _replayStepTimer = 0f;
                if (_timeline.TryGetFrame(0, out ReplaySnapshot first))
                {
                    _ghostPos = first.Position;
                    _ghostVel = first.Velocity;
                }
                _lastActionLog = $"Vivo en pausa. Fantasma recorriendo {_timeline.Count} snapshots.";
            }
            else
            {
                _isReplaying = false;
                _recordTimer = 0f;
                _lastActionLog = "Simulación en vivo reanudada.";
            }
        }

        private void ToggleManualPause()
        {
            _manualPaused = !_manualPaused;
            _lastActionLog = _manualPaused ? "Pausado." : "Reanudado.";
        }

        private void ResetSimulation()
        {
            _timeline.Clear();
            RefreshGreenMarkers();

            _livePos = _waypoints[0];
            _liveVel = Vector3.zero;
            _ghostPos = _waypoints[0];
            _ghostVel = Vector3.zero;
            _liveWaypointIndex = 1;
            _replayIndex = 0;
            _simTime = 0f;
            _recordTimer = 0f;
            _replayStepTimer = 0f;
            _isReplaying = false;
            _manualPaused = false;

            _timeline.Record(new ReplaySnapshot(_simTime, _livePos, _liveVel, _liveWaypointIndex));
            RefreshGreenMarkers();
            _lastActionLog = "Historial reiniciado (máx. 15 snapshots).";
        }

        private void SyncVisuals()
        {
            if (_liveAgentObj != null)
            {
                _liveAgentObj.transform.position = _livePos;
                if (_liveVel.sqrMagnitude > 0.01f)
                {
                    _liveAgentObj.transform.rotation = Quaternion.LookRotation(_liveVel.normalized, Vector3.up);
                }
            }

            if (_ghostAgentObj != null)
            {
                _ghostAgentObj.SetActive(_isReplaying);
                if (_isReplaying)
                {
                    _ghostAgentObj.transform.position = _ghostPos + Vector3.up * 0.04f;
                    if (_ghostVel.sqrMagnitude > 0.01f)
                    {
                        _ghostAgentObj.transform.rotation = Quaternion.LookRotation(_ghostVel.normalized, Vector3.up);
                    }
                }
            }
        }

        private static Material CreateTransparentGhostMaterial(Color rgba)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", rgba);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", rgba);
            }
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
            }
            if (mat.HasProperty("_Blend"))
            {
                mat.SetFloat("_Blend", 0f);
            }
            mat.renderQueue = 3000;
            return mat;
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

            string modeLabel = _isReplaying ? "Replay (Vivo en pausa)" : "En Vivo (Grabando)";

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Time / Replay (Historial y Memento)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_isReplaying ? "Volver a Vivo [R]" : "Replay [R]", buttonStyle, GUILayout.Height(38)))
            {
                ToggleReplay();
            }

            if (GUILayout.Button(_manualPaused ? "Reanudar [P]" : "Pausar [P]", buttonStyle, GUILayout.Height(38)))
            {
                ToggleManualPause();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Estado", titleStyle);
            GUILayout.Label(
                $"• {modeLabel} | Snapshots: {_timeline.Count}/{MaxSnapshots} | Paso: {_replayIndex}/{_timeline.Count}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Guardar cada estado sin límite hace crecer el historial; crear y destruir objetos al reproducirlo también añade trabajo.",
                infoStyle
            );

            GUILayout.Space(6);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Guarda un historial limitado y reutiliza un fantasma para reproducirlo sin cambiar el objeto en vivo. A diferencia de Memento, aquí no se restaura el estado original.",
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