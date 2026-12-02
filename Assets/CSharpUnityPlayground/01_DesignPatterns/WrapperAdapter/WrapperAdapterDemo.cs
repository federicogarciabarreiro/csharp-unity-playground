// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class WrapperAdapterDemo : MonoBehaviour
    {
        [Header("Posiciones de los 3 cubos (cerca -> lejos)")]
        [SerializeField]
        private Vector3[] cubePositions =
        {
            new Vector3(-1.8f, 0.45f, -1.2f), // 1. Pequeño (más cerca)
            new Vector3(0.2f, 0.75f, 0.4f),   // 2. Mediano (distancia media)
            new Vector3(2.4f, 1.05f, 2.2f)    // 3. Grande (más lejos)
        };

        [Header("Tamaños de los 3 cubos (escala)")]
        [SerializeField] private float[] cubeScales = { 0.9f, 1.5f, 2.1f };

        [Header("Origen de referencia para medir")]
        [SerializeField] private Vector3 referenceOrigin = new Vector3(-3.5f, 0.5f, -3.0f);

        private readonly List<Transform> _cubes = new List<Transform>();
        private int _selectedIndex;

        private LegacyCentimeterSensor _legacySensor;
        private IMetricDistanceSensor _metricSensor;

        private float _lastCm;
        private float _lastMeters;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: cubo #1 seleccionado. Pulsa [C] para cambiar de cubo.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();

            _legacySensor = new LegacyCentimeterSensor();
            _metricSensor = new CentimeterToMeterAdapter(_legacySensor);

            SetupScene();
            MeasureSelectedCube();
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
                if (keyboard.cKey.wasPressedThisFrame)
                {
                    SelectNextCube();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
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
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Wrapper / Adapter", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Cambiar cubo [C]", buttonStyle, GUILayout.Height(42)))
            {
                SelectNextCube();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(42)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Medición actual", titleStyle);
            float activeScale = _cubes.Count > 0 ? _cubes[_selectedIndex].localScale.x : 1f;
            GUILayout.Label($"• Cubo activo: #{_selectedIndex + 1} (tamaño {activeScale:F1})", infoStyle);
            GUILayout.Label($"• Sensor legado: {_lastCm:F0} cm  ->  Adapter: {_lastMeters:F2} m", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "El sensor legado devuelve centímetros, pero el resto de la demo espera trabajar en metros.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El adaptador convierte la medida en un solo sitio y deja que el resto use una interfaz común.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• LegacyCentimeterSensor: mide la distancia en centímetros.\n" +
                "• CentimeterToMeterAdapter: convierte ese valor a metros mediante IMetricDistanceSensor.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "IMetricDistanceSensor sensor = new CentimeterToMeterAdapter(legacy);\n" +
                "float metros = sensor.GetDistanceMeters(origen, objetivo.position);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            ClearCubes();
            _selectedIndex = 0;

            int count = Mathf.Min(3, Mathf.Min(cubePositions.Length, cubeScales.Length));
            for (int i = 0; i < count; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"Cube_{i + 1}";
                cube.transform.SetParent(transform, worldPositionStays: true);

                float scale = Mathf.Max(0.2f, cubeScales[i]);
                cube.transform.localScale = Vector3.one * scale;
                Vector3 pos = cubePositions[i];
                pos.y = scale * 0.5f;
                cube.transform.position = pos;

                _cubes.Add(cube.transform);
            }
        }

        private void SelectNextCube()
        {
            if (_cubes.Count == 0) return;

            _selectedIndex = (_selectedIndex + 1) % _cubes.Count;
            MeasureSelectedCube();
            _lastActionLog = $"Cubo #{_selectedIndex + 1}: {_lastCm:F0} cm -> {_lastMeters:F2} m.";
        }

        private void ResetDemo()
        {
            SetupScene();
            MeasureSelectedCube();
            _lastActionLog = $"Reiniciado en cubo #1: {_lastCm:F0} cm -> {_lastMeters:F2} m.";
        }

        private void MeasureSelectedCube()
        {
            if (_cubes.Count == 0 || _legacySensor == null || _metricSensor == null) return;

            for (int i = 0; i < _cubes.Count; i++)
            {
                Transform cube = _cubes[i];
                if (cube == null) continue;
                SetRendererColor(cube, i == _selectedIndex ? Color.green : Color.cyan);
            }

            Transform activeCube = _cubes[_selectedIndex];
            if (activeCube == null) return;

            _lastCm = _legacySensor.MeasureGapInCentimeters(referenceOrigin, activeCube.position);
            _lastMeters = _metricSensor.GetDistanceMeters(referenceOrigin, activeCube.position);
        }

        private void ClearCubes()
        {
            foreach (Transform cube in _cubes)
            {
                if (cube != null) Destroy(cube.gameObject);
            }
            _cubes.Clear();
        }

        private void SetRendererColor(Transform target, Color color)
        {
            Renderer rend = target.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}