// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class FactoryMethodDemo : MonoBehaviour
    {
        private const int MaxCubes = 9;

        [Header("Distribución compacta en la base (máx. 9)")]
        [SerializeField] private float spacingX = 1.45f;
        [SerializeField] private float spacingZ = 1.45f;
        [SerializeField] private int columns = 3;

        private readonly List<GameObject> _createdCubes = new List<GameObject>();
        private ICubeFactory _standardFactory;
        private ICubeFactory _tallFactory;
        private ICubeFactory _wideFactory;
        private MaterialPropertyBlock _propBlock;

        private string _lastFactoryUsed = "Ninguna";
        private string _lastActionLog = "Listo: máx. 9 cubos en la base. Pulsa [1] Estándar, [2] Alto o [3] Ancho.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();

            _standardFactory = new StandardCubeFactory();
            _tallFactory = new TallCubeFactory();
            _wideFactory = new WideCubeFactory();

            SpawnUsingFactory(_standardFactory);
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
                    SpawnUsingFactory(_standardFactory);
                }

                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    SpawnUsingFactory(_tallFactory);
                }

                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                {
                    SpawnUsingFactory(_wideFactory);
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetCreatedCubes();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Factory Method", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Estándar [1]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnUsingFactory(_standardFactory);
            }

            if (GUILayout.Button("Alto [2]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnUsingFactory(_tallFactory);
            }

            if (GUILayout.Button("Ancho [3]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnUsingFactory(_wideFactory);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Creación por fábrica", titleStyle);
            GUILayout.Label($"• Cubos: {_createdCubes.Count}/{MaxCubes} | Última fábrica: {_lastFactoryUsed}", infoStyle);

            GUILayout.Space(10);

            GUI.enabled = _createdCubes.Count < MaxCubes;
            GUI.enabled = true;

            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetCreatedCubes();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si cada parte del juego crea las variantes por su cuenta, las reglas de tamaño y color se repiten.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "La fábrica concentra la creación y entrega variantes mediante la misma interfaz.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• ICubeFactory: define CreateCube(...) para construir cada tipo de cubo.\n" +
                "• Standard / Tall / Wide Factories: configuran escala, color y posición sobre el suelo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "ICubeFactory factory = new TallCubeFactory();\n" +
                "var cubo = factory.CreateCube(transform, pos, propBlock);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SpawnUsingFactory(ICubeFactory factory)
        {
            if (factory == null) return;

            if (_createdCubes.Count >= MaxCubes)
            {
                _lastActionLog = $"Límite de {MaxCubes} cubos alcanzado en la base. Pulsa Reiniciar [Space].";
                return;
            }

            Vector3 slotPos = GetNextSlotPosition(_createdCubes.Count);
            GameObject created = factory.CreateCube(transform, slotPos, _propBlock);
            if (created == null) return;

            _createdCubes.Add(created);
            _lastFactoryUsed = factory.FactoryName;
            _lastActionLog = $"Creado cubo '{factory.FactoryName}' ({_createdCubes.Count}/{MaxCubes}).";
        }

        private Vector3 GetNextSlotPosition(int index)
        {
            int cols = Mathf.Clamp(columns, 1, 3);
            int maxRows = Mathf.CeilToInt(MaxCubes / (float)cols);

            int col = index % cols;
            int row = index / cols;

            float offsetX = (col - (cols - 1) * 0.5f) * spacingX;
            float offsetZ = ((maxRows - 1) * 0.5f - row) * spacingZ;
            return new Vector3(offsetX, 0f, offsetZ);
        }

        private void ResetCreatedCubes()
        {
            for (int i = 0; i < _createdCubes.Count; i++)
            {
                if (_createdCubes[i] != null)
                {
                    Destroy(_createdCubes[i]);
                }
            }
            _createdCubes.Clear();
            _lastFactoryUsed = "Ninguna";
            _lastActionLog = $"Cubos limpiados ({MaxCubes} huecos libres). Pulsa [1], [2] o [3] para crear.";
        }
    }
}