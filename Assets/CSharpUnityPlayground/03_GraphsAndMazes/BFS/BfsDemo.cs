// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.GraphsAndMazes;

namespace CSharpUnityPlayground.GraphsAndMazes.Demos
{
    public class BfsDemo : MonoBehaviour
    {
        private const int DefaultSeed = 42;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private int gridSize = 7;
        [SerializeField] private float mazeSpan = 6.3f;
        [SerializeField] private float wallHeight = 0.65f;
        [SerializeField] private float stepDelay = 0.04f;

        private readonly List<GameObject> _spawnedPieces = new List<GameObject>();
        private MazeGridData _currentMaze;
        private BfsPathResult _lastResult;
        private Coroutine _stepRoutine;
        private int _currentSeed = DefaultSeed;
        private int _seedStep;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: ruta BFS calculada. Pulsa [B] para ver exploración o [G] para nuevo laberinto.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            GenerateAndSolveImmediate(_currentSeed);
        }

        private void OnDestroy()
        {
            StopStepRoutine();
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

            if (keyboard.bKey.wasPressedThisFrame)
            {
                StartAnimatedBfs();
            }

            if (keyboard.gKey.wasPressedThisFrame)
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 1337;
                GenerateAndSolveImmediate(nextSeed);
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                _seedStep = 0;
                GenerateAndSolveImmediate(DefaultSeed);
                _lastActionLog = $"Reiniciado a semilla {DefaultSeed}.";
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "BFS (Breadth-First Search)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("BFS [B]", buttonStyle, GUILayout.Height(38)))
            {
                StartAnimatedBfs();
            }

            if (GUILayout.Button("Nuevo Laberinto [G]", buttonStyle, GUILayout.Height(38)))
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 1337;
                GenerateAndSolveImmediate(nextSeed);
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                _seedStep = 0;
                GenerateAndSolveImmediate(DefaultSeed);
                _lastActionLog = $"Reiniciado a semilla {DefaultSeed}.";
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Resultado BFS", titleStyle);
            int visited = _lastResult != null ? _lastResult.VisitedCount : 0;
            int steps = (_lastResult != null && _lastResult.PathFound) ? _lastResult.ShortestPath.Count : 0;
            GUILayout.Label($"• Semilla: {_currentSeed} | Visitadas: {visited} | Pasos ruta: {steps}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "En una grilla sin costes distintos, interesa saber qué ruta llega con menos pasos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "BFS revisa primero las celdas cercanas y guarda de dónde llegó para reconstruir el camino.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• BfsPathfinder: recorre vecinos por niveles y reconstruye el camino más corto.\n" +
                "• BfsDemo: muestra visitados en cian y la ruta final destacada en amarillo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "BfsPathResult res = BfsPathfinder.FindShortestPath(maze);\n" +
                "int pasos = res.ShortestPath.Count;",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void GenerateAndSolveImmediate(int seed)
        {
            StopStepRoutine();
            _currentSeed = seed;
            _currentMaze = MazeGridGenerator.Generate(gridSize, seed);
            _lastResult = BfsPathfinder.FindShortestPath(_currentMaze);
            RebuildVisuals(maxVisitStep: int.MaxValue, showShortestPath: true);

            _lastActionLog = _lastResult.PathFound
                ? $"BFS halló ruta de {_lastResult.ShortestPath.Count} celdas ({_lastResult.VisitedCount} visitadas)."
                : $"BFS no encontró ruta ({_lastResult.VisitedCount} visitadas).";
        }

        private void StartAnimatedBfs()
        {
            if (_currentMaze == null)
            {
                _currentMaze = MazeGridGenerator.Generate(gridSize, _currentSeed);
            }

            StopStepRoutine();
            _lastResult = BfsPathfinder.FindShortestPath(_currentMaze);
            _stepRoutine = StartCoroutine(AnimateBfsRoutine(_lastResult));
        }

        private IEnumerator AnimateBfsRoutine(BfsPathResult result)
        {
            if (result == null) yield break;

            float wait = Mathf.Max(0.015f, stepDelay);
            int totalSteps = Mathf.Max(1, result.VisitedCount);

            for (int step = 0; step < totalSteps; step++)
            {
                RebuildVisuals(maxVisitStep: step, showShortestPath: false);
                _lastActionLog = $"Explorando BFS... paso {step + 1}/{totalSteps}.";
                yield return new WaitForSeconds(wait);
            }

            RebuildVisuals(maxVisitStep: int.MaxValue, showShortestPath: true);
            _lastActionLog = result.PathFound
                ? $"BFS completado: ruta más corta de {result.ShortestPath.Count} celdas."
                : $"BFS completado sin ruta ({result.VisitedCount} celdas visitadas).";
            _stepRoutine = null;
        }

        private void RebuildVisuals(int maxVisitStep, bool showShortestPath)
        {
            if (_currentMaze == null || _lastResult == null) return;

            ClearVisuals();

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
                            $"BfsWall_{x}_{z}",
                            new Vector3(worldX, wallHeight * 0.5f, worldZ),
                            new Vector3(cellSize * 0.96f, wallHeight, cellSize * 0.96f),
                            new Color(0.26f, 0.29f, 0.34f)
                        );
                    }
                    else if (kind == MazeCellKind.Start)
                    {
                        CreateCellCube(
                            $"BfsStart_{x}_{z}",
                            new Vector3(worldX, 0.16f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.32f, cellSize * 0.78f),
                            Color.green
                        );
                    }
                    else if (kind == MazeCellKind.Goal)
                    {
                        CreateCellCube(
                            $"BfsGoal_{x}_{z}",
                            new Vector3(worldX, 0.16f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.32f, cellSize * 0.78f),
                            new Color(0.95f, 0.52f, 0.12f)
                        );
                    }
                    else
                    {
                        int visitStep = _lastResult.GetVisitStep(x, z);
                        if (visitStep >= 0 && visitStep <= maxVisitStep)
                        {
                            bool onPath = showShortestPath && _lastResult.IsInShortestPath(x, z);
                            Color col = onPath ? Color.yellow : Color.cyan;
                            float height = onPath ? 0.22f : 0.12f;

                            CreateCellCube(
                                onPath ? $"BfsPath_{x}_{z}" : $"BfsVisited_{x}_{z}",
                                new Vector3(worldX, height * 0.5f, worldZ),
                                new Vector3(cellSize * (onPath ? 0.74f : 0.62f), height, cellSize * (onPath ? 0.74f : 0.62f)),
                                col
                            );
                        }
                    }
                }
            }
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

        private void StopStepRoutine()
        {
            if (_stepRoutine != null)
            {
                StopCoroutine(_stepRoutine);
                _stepRoutine = null;
            }
        }

        private void ClearVisuals()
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