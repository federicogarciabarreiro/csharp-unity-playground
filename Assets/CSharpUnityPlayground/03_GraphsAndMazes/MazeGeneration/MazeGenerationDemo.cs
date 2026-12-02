// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.GraphsAndMazes;

namespace CSharpUnityPlayground.GraphsAndMazes.Demos
{
    public class MazeGenerationDemo : MonoBehaviour
    {
        private const int DefaultSeed = 42;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private int gridSize = 7;
        [SerializeField] private float mazeSpan = 6.3f;
        [SerializeField] private float wallHeight = 0.7f;

        private readonly List<GameObject> _spawnedPieces = new List<GameObject>();
        private MazeGridData _currentMaze;
        private int _currentSeed = DefaultSeed;
        private int _generationCount;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: pulsa [G] para generar un laberinto nuevo o [R] para repetir semilla.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            GenerateMaze(_currentSeed);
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
            if (keyboard == null || !keyboard.enabled) return;

            if (keyboard.gKey.wasPressedThisFrame)
            {
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _generationCount + 1);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 777;
                GenerateMaze(nextSeed);
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                GenerateMaze(_currentSeed);
                _lastActionLog = $"Laberinto regenerado con la misma semilla ({_currentSeed}).";
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                _generationCount = 0;
                GenerateMaze(DefaultSeed);
                _lastActionLog = $"Reiniciado a semilla inicial ({DefaultSeed}).";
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Generación de Laberintos", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Generar [G]", buttonStyle, GUILayout.Height(38)))
            {
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _generationCount + 1);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 777;
                GenerateMaze(nextSeed);
            }

            if (GUILayout.Button("Misma semilla [R]", buttonStyle, GUILayout.Height(38)))
            {
                GenerateMaze(_currentSeed);
                _lastActionLog = $"Laberinto regenerado con la misma semilla ({_currentSeed}).";
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                _generationCount = 0;
                GenerateMaze(DefaultSeed);
                _lastActionLog = $"Reiniciado a semilla inicial ({DefaultSeed}).";
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado del laberinto", titleStyle);
            int dim = _currentMaze != null ? _currentMaze.Size : gridSize;
            GUILayout.Label($"• Grilla: {dim}x{dim} | Semilla: {_currentSeed} | Generaciones: {_generationCount}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si se colocan muros sin revisar la conexión entre celdas, el inicio puede quedar aislado de la meta.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El generador abre pasillos conectados y usa una semilla para repetir el mismo laberinto.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• MazeGridGenerator: genera paredes, pasillos conectados, Start (verde) y Goal (naranja).\n" +
                "• MazeGenerationDemo: instancia las celdas a escala dentro de la base de 8x8.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "MazeGridData maze = MazeGridGenerator.Generate(7, seed);\n" +
                "BuildMazeVisuals(maze);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void GenerateMaze(int seed)
        {
            ClearMazeVisuals();

            _currentSeed = seed;
            _currentMaze = MazeGridGenerator.Generate(gridSize, seed);
            _generationCount++;

            int dim = _currentMaze.Size;
            float cellSize = mazeSpan / dim;
            float halfSpan = (dim - 1) * 0.5f * cellSize;

            for (int x = 0; x < dim; x++)
            {
                for (int z = 0; z < dim; z++)
                {
                    MazeCellKind kind = _currentMaze.GetCell(x, z);
                    float worldX = -halfSpan + x * cellSize;
                    float worldZ = -halfSpan + z * cellSize;

                    if (kind == MazeCellKind.Wall)
                    {
                        CreateCellCube(
                            $"MazeWall_{x}_{z}",
                            new Vector3(worldX, wallHeight * 0.5f, worldZ),
                            new Vector3(cellSize * 0.96f, wallHeight, cellSize * 0.96f),
                            new Color(0.28f, 0.31f, 0.36f)
                        );
                    }
                    else if (kind == MazeCellKind.Start)
                    {
                        CreateCellCube(
                            $"MazeStart_{x}_{z}",
                            new Vector3(worldX, 0.12f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.24f, cellSize * 0.78f),
                            Color.green
                        );
                    }
                    else if (kind == MazeCellKind.Goal)
                    {
                        CreateCellCube(
                            $"MazeGoal_{x}_{z}",
                            new Vector3(worldX, 0.12f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.24f, cellSize * 0.78f),
                            new Color(0.95f, 0.52f, 0.12f)
                        );
                    }
                }
            }

            _lastActionLog = $"Laberinto {_currentMaze.Size}x{_currentMaze.Size} generado (semilla {_currentSeed}).";
        }

        private void CreateCellCube(string objectName, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.position = position;
            go.transform.localScale = scale;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && _propBlock != null)
            {
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", color);
                _propBlock.SetColor("_Color", color);
                rend.SetPropertyBlock(_propBlock);
            }

            _spawnedPieces.Add(go);
        }

        private void ClearMazeVisuals()
        {
            for (int i = 0; i < _spawnedPieces.Count; i++)
            {
                if (_spawnedPieces[i] != null)
                {
                    Destroy(_spawnedPieces[i]);
                }
            }
            _spawnedPieces.Clear();
        }
    }
}