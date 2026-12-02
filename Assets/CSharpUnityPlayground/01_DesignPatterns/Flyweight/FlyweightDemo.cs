// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class FlyweightDemo : MonoBehaviour
    {
        private const int MaxCubesInBase = 9;

        [Header("Distribución compacta en la base (máx. 9)")]
        [SerializeField] private float spacingX = 1.45f;
        [SerializeField] private float spacingZ = 1.45f;
        [SerializeField] private int columns = 3;

        private readonly List<GameObject> _spawnedCubes = new List<GameObject>();
        private readonly CubeFlyweightFactory _flyweightFactory = new CubeFlyweightFactory();

        private CubeFlyweightType _cyanFlyweight;
        private CubeFlyweightType _greenFlyweight;
        private CubeFlyweightType _orangeFlyweight;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: 3 tipos Flyweight compartidos. Pulsa [1], [2] o [3] para añadir cubos.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            InitSharedFlyweights();
            SpawnWithFlyweight(_cyanFlyweight);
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
                    SpawnWithFlyweight(_cyanFlyweight);
                }

                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    SpawnWithFlyweight(_greenFlyweight);
                }

                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                {
                    SpawnWithFlyweight(_orangeFlyweight);
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetCubes();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Flyweight", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            GUI.enabled = _spawnedCubes.Count < MaxCubesInBase;
            if (GUILayout.Button("Cian [1]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnWithFlyweight(_cyanFlyweight);
            }

            if (GUILayout.Button("Verde [2]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnWithFlyweight(_greenFlyweight);
            }

            if (GUILayout.Button("Naranja [3]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnWithFlyweight(_orangeFlyweight);
            }
            GUI.enabled = true;

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetCubes();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Flyweight", titleStyle);
            GUILayout.Label($"• Cubos en base: {_spawnedCubes.Count}/{MaxCubesInBase} | Flyweights compartidos: {_flyweightFactory.SharedTypeCount}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Muchos objetos iguales no necesitan guardar cada uno una copia de su tamaño y color.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Flyweight comparte la configuración común; cada cubo conserva lo que sí cambia, como su posición.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• CubeFlyweightType: almacena escala y color compartidos y aplica la posición de cada cubo.\n" +
                "• CubeFlyweightFactory: reutiliza las instancias compartidas por clave sin duplicarlas.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var fw = factory.GetOrCreate(\"Cian\", scale, color);\n" +
                "fw.ApplyExtrinsicState(cube.transform, slotPos, propBlock);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void InitSharedFlyweights()
        {
            _flyweightFactory.Clear();
            _cyanFlyweight = _flyweightFactory.GetOrCreate("Cian", Vector3.one, Color.cyan);
            _greenFlyweight = _flyweightFactory.GetOrCreate("Verde", new Vector3(0.85f, 1.45f, 0.85f), Color.green);
            _orangeFlyweight = _flyweightFactory.GetOrCreate("Naranja", new Vector3(1.35f, 0.75f, 1.35f), new Color(0.95f, 0.52f, 0.12f));
        }

        private void SpawnWithFlyweight(CubeFlyweightType flyweight)
        {
            if (flyweight == null) return;

            if (_spawnedCubes.Count >= MaxCubesInBase)
            {
                _lastActionLog = $"Máximo de {MaxCubesInBase} cubos en la base alcanzado. Pulsa Reiniciar [Space].";
                return;
            }

            Vector3 slotPos = GetNextSlotPosition(_spawnedCubes.Count);
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"FlyweightCube_{flyweight.TypeKey}_{_spawnedCubes.Count + 1}";
            go.transform.SetParent(transform, worldPositionStays: true);

            flyweight.ApplyExtrinsicState(go.transform, slotPos, _propBlock);
            _spawnedCubes.Add(go);

            _lastActionLog = $"Añadido cubo con Flyweight '{flyweight.TypeKey}' ({_spawnedCubes.Count}/{MaxCubesInBase}).";
        }

        private Vector3 GetNextSlotPosition(int index)
        {
            int cols = Mathf.Clamp(columns, 1, 3);
            int maxRows = Mathf.CeilToInt(MaxCubesInBase / (float)cols);

            int col = index % cols;
            int row = index / cols;

            float offsetX = (col - (cols - 1) * 0.5f) * spacingX;
            float offsetZ = ((maxRows - 1) * 0.5f - row) * spacingZ;
            return new Vector3(offsetX, 0f, offsetZ);
        }

        private void ResetCubes()
        {
            for (int i = 0; i < _spawnedCubes.Count; i++)
            {
                if (_spawnedCubes[i] != null)
                {
                    Destroy(_spawnedCubes[i]);
                }
            }
            _spawnedCubes.Clear();
            _lastActionLog = $"Cubos limpiados ({_flyweightFactory.SharedTypeCount} tipos Flyweight siguen compartidos).";
        }
    }
}