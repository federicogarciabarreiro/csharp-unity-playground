// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class StrategyDemo : MonoBehaviour
    {
        [Header("Configuración del cubo y movimiento")]
        [SerializeField] private Vector3 arenaCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cubeScale = 1.0f;

        private readonly List<IMovementStrategy> _strategies = new List<IMovementStrategy>();
        private Transform _cube;
        private int _strategyIndex;
        private float _simTime;
        private bool _isPaused;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: estrategia Lineal activa. Pulsa [1], [2] o [3] para cambiar.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private IMovementStrategy CurrentStrategy =>
            _strategies.Count > 0 ? _strategies[_strategyIndex] : null;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();

            _strategies.Add(new LinearMovementStrategy());
            _strategies.Add(new ZigZagMovementStrategy());
            _strategies.Add(new CircularMovementStrategy());

            SetupCube();
            SelectStrategy(0, updateLog: false);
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

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                {
                    SelectStrategy(0, updateLog: true);
                }

                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    SelectStrategy(1, updateLog: true);
                }

                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                {
                    SelectStrategy(2, updateLog: true);
                }

                if (keyboard.pKey.wasPressedThisFrame)
                {
                    TogglePause();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
                }
            }

            if (!_isPaused && _cube != null && CurrentStrategy != null)
            {
                _simTime += Time.deltaTime;
                float floorY = _cube.localScale.y * 0.5f;
                _cube.position = CurrentStrategy.EvaluatePosition(_simTime, arenaCenter, floorY);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Strategy", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lineal [1]", buttonStyle, GUILayout.Height(38)))
            {
                SelectStrategy(0, updateLog: true);
            }

            if (GUILayout.Button("ZigZag [2]", buttonStyle, GUILayout.Height(38)))
            {
                SelectStrategy(1, updateLog: true);
            }

            if (GUILayout.Button("Circular [3]", buttonStyle, GUILayout.Height(38)))
            {
                SelectStrategy(2, updateLog: true);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estrategia activa", titleStyle);
            string activeName = CurrentStrategy != null ? CurrentStrategy.StrategyName : "Ninguna";
            string stateLabel = _isPaused ? "Pausado" : "Activo";
            GUILayout.Label($"• Algoritmo: {activeName} | Estado: {stateLabel} | t: {_simTime:F1}s", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            string pauseLabel = _isPaused ? "Reanudar [P]" : "Pausar [P]";
            if (GUILayout.Button(pauseLabel, buttonStyle, GUILayout.Height(38)))
            {
                TogglePause();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Elegir el movimiento con una cadena de condiciones mezcla la decisión con cada algoritmo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Cada estrategia implementa la misma interfaz y se puede cambiar sin reescribir el objeto que la usa.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• Linear / ZigZag / Circular: calculan la posición según el tiempo transcurrido.\n" +
                "• StrategyDemo: delega el movimiento a la estrategia activa sin cambiar el cubo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "IMovementStrategy estrategia = new ZigZagMovementStrategy();\n" +
                "cubo.position = estrategia.EvaluatePosition(tiempo, origen, sueloY);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupCube()
        {
            if (_cube != null)
            {
                Destroy(_cube.gameObject);
                _cube = null;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "StrategyCube";
            go.transform.SetParent(transform, worldPositionStays: true);
            float safeScale = Mathf.Max(0.25f, cubeScale);
            go.transform.localScale = Vector3.one * safeScale;
            go.transform.position = new Vector3(arenaCenter.x, safeScale * 0.5f, arenaCenter.z);
            _cube = go.transform;
        }

        private void SelectStrategy(int index, bool updateLog)
        {
            if (_strategies.Count == 0) return;

            _strategyIndex = Mathf.Clamp(index, 0, _strategies.Count - 1);
            IMovementStrategy current = CurrentStrategy;
            if (current != null && _cube != null)
            {
                ApplyCubeColor(current.TintColor);
                float floorY = _cube.localScale.y * 0.5f;
                _cube.position = current.EvaluatePosition(_simTime, arenaCenter, floorY);

                if (updateLog)
                {
                    _lastActionLog = $"Estrategia cambiada a {current.StrategyName} en caliente.";
                }
            }
        }

        private void TogglePause()
        {
            _isPaused = !_isPaused;
            _lastActionLog = _isPaused ? "Simulación pausada." : "Simulación reanudada.";
        }

        private void ResetDemo()
        {
            _simTime = 0f;
            _isPaused = false;
            SelectStrategy(0, updateLog: false);
            _lastActionLog = "Reiniciado en t = 0.0s con estrategia Lineal.";
        }

        private void ApplyCubeColor(Color color)
        {
            if (_cube == null) return;
            Renderer rend = _cube.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}