// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.SimulationTools;

namespace CSharpUnityPlayground.SimulationTools.Demos
{
    public class TickSimulationDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float ticksPerSecond = 4f;
        [SerializeField] private float stepPerTick = 0.22f;

        private readonly Vector3 _stationPos = new Vector3(-2.2f, 0.16f, -2.0f);
        private readonly Vector3 _targetPos = new Vector3(2.2f, 0.16f, 2.0f);

        private FixedTickRunner _runner;

        private GameObject _moverObj;
        private GameObject _packetObj;
        private Renderer _moverRenderer;
        private MaterialPropertyBlock _propBlock;

        private Vector3 _moverPos;
        private bool _paused;
        private bool _carryingPacket;
        private int _deliveredCount;
        private string _lastActionLog = "Simulación por ticks activa: avanza a ritmo fijo independiente de los FPS.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            _runner = new FixedTickRunner(ticksPerSecond);
            CreateTextures();
            CreateArena();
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
            GameObject station = CreateBox("Tick_Station", new Vector3(0.72f, 0.14f, 0.72f), new Color(0.20f, 0.85f, 0.42f));
            station.transform.position = _stationPos;

            GameObject goal = CreateBox("Tick_Goal", new Vector3(0.72f, 0.14f, 0.72f), new Color(0.95f, 0.68f, 0.18f));
            goal.transform.position = _targetPos;

            _moverObj = CreateBox("Tick_Mover", Vector3.one * 0.46f, Color.cyan);
            _moverRenderer = _moverObj.GetComponent<Renderer>();

            _packetObj = CreateBox("Tick_Packet", Vector3.one * 0.22f, new Color(1.0f, 0.85f, 0.25f));
            _packetObj.SetActive(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.pKey.wasPressedThisFrame)
                {
                    TogglePause();
                }
                else if (keyboard.tKey.wasPressedThisFrame)
                {
                    StepOneTick();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            float dt = Time.deltaTime;
            if (dt > 0f && !_paused)
            {
                _runner.Advance(dt, OnSimulationTick);
            }

            SyncVisuals();
        }

        private void OnSimulationTick(int tickNumber, float tickDt)
        {
            Vector3 destination = _carryingPacket ? _targetPos : _stationPos;
            Vector3 flatPos = new Vector3(_moverPos.x, 0f, _moverPos.z);
            Vector3 flatDest = new Vector3(destination.x, 0f, destination.z);
            Vector3 toDest = flatDest - flatPos;

            if (toDest.magnitude <= stepPerTick)
            {
                _moverPos = new Vector3(flatDest.x, 0.24f, flatDest.z);
                if (!_carryingPacket)
                {
                    _carryingPacket = true;
                    _lastActionLog = $"Tick #{tickNumber}: paquete recogido en estación.";
                }
                else
                {
                    _carryingPacket = false;
                    _deliveredCount++;
                    _lastActionLog = $"Tick #{tickNumber}: entrega #{_deliveredCount} completada.";
                }
            }
            else
            {
                Vector3 nextFlat = flatPos + toDest.normalized * stepPerTick;
                _moverPos = new Vector3(
                    Mathf.Clamp(nextFlat.x, -arenaHalfExtent, arenaHalfExtent),
                    0.24f,
                    Mathf.Clamp(nextFlat.z, -arenaHalfExtent, arenaHalfExtent)
                );
            }
        }

        private void TogglePause()
        {
            _paused = !_paused;
            _lastActionLog = _paused ? "Ticks en pausa." : "Ticks reanudados.";
        }

        private void StepOneTick()
        {
            _paused = true;
            _runner.StepSingleTick(OnSimulationTick);
        }

        private void ResetSimulation()
        {
            _runner = new FixedTickRunner(ticksPerSecond);
            _runner.Reset(0);
            _moverPos = new Vector3(-2.2f, 0.24f, -2.0f);
            _carryingPacket = false;
            _deliveredCount = 0;
            _paused = false;
            _lastActionLog = "Simulación por ticks reiniciada.";
        }

        private void SyncVisuals()
        {
            if (_moverObj != null)
            {
                _moverObj.transform.position = _moverPos;
                if (_moverRenderer != null && _propBlock != null)
                {
                    Color col = _carryingPacket ? new Color(0.20f, 0.85f, 0.42f) : Color.cyan;
                    _moverRenderer.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", col);
                    _propBlock.SetColor("_Color", col);
                    _moverRenderer.SetPropertyBlock(_propBlock);
                }
            }

            if (_packetObj != null)
            {
                _packetObj.SetActive(_carryingPacket);
                _packetObj.transform.position = _moverPos + Vector3.up * 0.36f;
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Simulación por Ticks", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_paused ? "Reanudar [P]" : "Pausar [P]", buttonStyle, GUILayout.Height(38)))
            {
                TogglePause();
            }

            if (GUILayout.Button("+1 Tick [T]", buttonStyle, GUILayout.Height(38)))
            {
                StepOneTick();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Estado de ticks", titleStyle);
            GUILayout.Label(
                $"• Tick actual: {_runner.TickCount} | Ritmo: {ticksPerSecond:0} Hz | Entregas: {_deliveredCount}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si cada paso depende del tiempo entre frames, la simulación puede avanzar a ritmos distintos según el rendimiento.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Los ticks usan intervalos fijos; así puedes pausar, avanzar de a uno y mantener un ritmo estable.",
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