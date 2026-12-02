// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.LinqExtensions;

namespace CSharpUnityPlayground.LinqExtensions.Demos
{
    public class ShufflePickRandomLinqDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;
        private const int MaxGridSlots = GridColumns * GridRows;

        private sealed class WeightedCube
        {
            public Transform Transform;
            public string Label;
            public float Weight;
        }

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;

        private readonly List<WeightedCube> _cubes = new List<WeightedCube>();
        private WeightedCube _selectedCube;
        private bool _useWeights = true;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: 9 cubos con pesos distintos. Pulsa [S] para mezclar o [P] para elegir.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupScene();
            RefreshColors();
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
                if (keyboard.sKey.wasPressedThisFrame)
                {
                    ShuffleGrid();
                }

                if (keyboard.pKey.wasPressedThisFrame)
                {
                    PickRandomCube();
                }

                if (keyboard.wKey.wasPressedThisFrame)
                {
                    ToggleWeights();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
                }
            }

            RefreshColors();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Shuffle / PickRandom (LINQ)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mezclar [S]", buttonStyle, GUILayout.Height(42)))
            {
                ShuffleGrid();
            }

            if (GUILayout.Button("Elegir [P]", buttonStyle, GUILayout.Height(42)))
            {
                PickRandomCube();
            }

            if (GUILayout.Button("Pesos [W]", buttonStyle, GUILayout.Height(42)))
            {
                ToggleWeights();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Grilla 3x3", titleStyle);
            string modeLabel = _useWeights ? "Ponderado (más altos = más peso)" : "Uniforme (misma probabilidad)";
            GUILayout.Label($"• Modo: {modeLabel} | Verde = Elegido", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetDemo();
            }

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Sortear apariciones o recompensas y calcular probabilidades a mano repite código cada vez que necesitas una elección aleatoria.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Shuffle mezcla una secuencia; PickRandom elige un elemento con la misma probabilidad para todos o dando más opciones a algunos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada operador?", titleStyle);
            GUILayout.Label(
                "• Shuffle devuelve una secuencia mezclada sin cambiar la original.\n" +
                "• PickRandom permite elegir usando pesos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var mezclados = elementos.Shuffle();\n" +
                "var elegido = elementos.PickRandom(x => x.Weight);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            ClearCubes();
            _selectedCube = null;

            float[] presetWeights = { 1f, 2f, 3f, 1.5f, 4f, 2.5f, 1f, 3.5f, 2f };

            for (int i = 0; i < MaxGridSlots; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                string label = $"Cube_{i + 1}";
                cube.name = label;
                cube.transform.SetParent(transform, worldPositionStays: true);

                float w = presetWeights[i % presetWeights.Length];
                float heightScale = 0.7f + w * 0.25f;
                cube.transform.localScale = new Vector3(1f, heightScale, 1f);
                cube.transform.position = GetSlotWorldPosition(i, heightScale);

                _cubes.Add(new WeightedCube
                {
                    Transform = cube.transform,
                    Label = label,
                    Weight = w
                });
            }
        }

        private void ShuffleGrid()
        {
            List<WeightedCube> shuffled = _cubes.Shuffle();
            _cubes.Clear();
            _cubes.AddRange(shuffled);

            for (int i = 0; i < _cubes.Count; i++)
            {
                WeightedCube entry = _cubes[i];
                if (entry.Transform == null) continue;
                float h = entry.Transform.localScale.y;
                entry.Transform.position = GetSlotWorldPosition(i, h);
            }

            RefreshColors();
            _lastActionLog = "Grilla mezclada con Shuffle() sin alterar los cubos originales.";
        }

        private void PickRandomCube()
        {
            _selectedCube = _useWeights
                ? _cubes.PickRandom(c => c.Weight)
                : _cubes.PickRandom();

            RefreshColors();

            if (_selectedCube != null)
            {
                _lastActionLog = $"Elegido: {_selectedCube.Label} (peso {_selectedCube.Weight:F1}).";
            }
        }

        private void ToggleWeights()
        {
            _useWeights = !_useWeights;
            _lastActionLog = _useWeights
                ? "Selección ponderada activada."
                : "Selección uniforme activada.";
        }

        private void ResetDemo()
        {
            _useWeights = true;
            SetupScene();
            RefreshColors();
            _lastActionLog = "Escena reiniciada con los 9 cubos en orden inicial.";
        }

        private void RefreshColors()
        {
            foreach (WeightedCube entry in _cubes)
            {
                if (entry.Transform == null) continue;
                bool isSelected = entry == _selectedCube;
                SetRendererColor(entry.Transform, isSelected ? Color.green : Color.cyan);
            }
        }

        private Vector3 GetSlotWorldPosition(int slotIndex, float heightScale)
        {
            int clamped = Mathf.Clamp(slotIndex, 0, MaxGridSlots - 1);
            int row = clamped / GridColumns;
            int col = clamped % GridColumns;

            float offsetX = (col - 1) * cellSpacing;
            float offsetZ = (1 - row) * cellSpacing;
            float yOffset = (heightScale - 1f) * 0.5f;

            return gridCenter + new Vector3(offsetX, yOffset, offsetZ);
        }

        private void ClearCubes()
        {
            foreach (WeightedCube entry in _cubes)
            {
                if (entry.Transform != null)
                {
                    Destroy(entry.Transform.gameObject);
                }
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