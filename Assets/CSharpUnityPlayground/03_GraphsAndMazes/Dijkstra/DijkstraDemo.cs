// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.GraphsAndMazes;

namespace CSharpUnityPlayground.GraphsAndMazes.Demos
{
    public class DijkstraDemo : MonoBehaviour
    {
        private const int DefaultSeed = 42;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private int gridSize = 7;
        [SerializeField] private float mazeSpan = 6.3f;
        [SerializeField] private float wallHeight = 0.65f;
        [SerializeField] private int heavyTileCost = 4;
        [SerializeField] private float stepDelay = 0.04f;

        private readonly List<GameObject> _spawnedPieces = new List<GameObject>();
        private MazeGridData _currentMaze;
        private DijkstraPathResult _lastResult;
        private Coroutine _stepRoutine;
        private int _currentSeed = DefaultSeed;
        private int _seedStep;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: ruta de menor costo calculada. Pulsa [K] para animar o [G] para nuevo laberinto.";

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

            if (keyboard.kKey.wasPressedThisFrame)
            {
                StartAnimatedDijkstra();
            }

            if (keyboard.gKey.wasPressedThisFrame)
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 4040;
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Dijkstra", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Dijkstra [K]", buttonStyle, GUILayout.Height(38)))
            {
                StartAnimatedDijkstra();
            }

            if (GUILayout.Button("Nuevo Laberinto [G]", buttonStyle, GUILayout.Height(38)))
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 4040;
                GenerateAndSolveImmediate(nextSeed);
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                _seedStep = 0;
                GenerateAndSolveImmediate(DefaultSeed);
                _lastActionLog = $"Reiniciado a semilla {DefaultSeed}.";
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Resultado Dijkstra", titleStyle);
            int visited = _lastResult != null ? _lastResult.VisitedCount : 0;
            int cost = (_lastResult != null && _lastResult.PathFound) ? _lastResult.TotalPathCost : 0;
            int steps = (_lastResult != null && _lastResult.PathFound) ? _lastResult.OptimalPath.Count : 0;
            GUILayout.Label($"• Semilla: {_currentSeed} | Visitadas: {visited} | Pasos: {steps} | Costo: {cost}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "La ruta con menos celdas no siempre tiene el menor coste si los tramos tienen pesos distintos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Dijkstra elige la celda con menor coste acumulado y actualiza el coste de sus vecinas.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• DijkstraPathfinder: asigna pesos (1 o " + heavyTileCost + ") y calcula el camino de menor costo.\n" +
                "• DijkstraDemo: muestra celdas pesadas (morado), visitadas (cian) y ruta óptima (amarillo).",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "DijkstraPathResult res = DijkstraPathfinder.FindLowestCostPath(maze, 4);\n" +
                "int costo = res.TotalPathCost;",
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
            _lastResult = DijkstraPathfinder.FindLowestCostPath(_currentMaze, heavyTileCost);
            RebuildVisuals(maxVisitStep: int.MaxValue, showOptimalPath: true);

            _lastActionLog = _lastResult.PathFound
                ? $"Dijkstra halló ruta de costo {_lastResult.TotalPathCost} ({_lastResult.OptimalPath.Count} celdas, {_lastResult.VisitedCount} visitadas)."
                : $"Dijkstra no halló ruta ({_lastResult.VisitedCount} visitadas).";
        }

        private void StartAnimatedDijkstra()
        {
            if (_currentMaze == null)
            {
                _currentMaze = MazeGridGenerator.Generate(gridSize, _currentSeed);
            }

            StopStepRoutine();
            _lastResult = DijkstraPathfinder.FindLowestCostPath(_currentMaze, heavyTileCost);
            _stepRoutine = StartCoroutine(AnimateDijkstraRoutine(_lastResult));
        }

        private IEnumerator AnimateDijkstraRoutine(DijkstraPathResult result)
        {
            if (result == null) yield break;

            float wait = Mathf.Max(0.015f, stepDelay);
            int totalSteps = Mathf.Max(1, result.VisitedCount);

            for (int step = 0; step < totalSteps; step++)
            {
                RebuildVisuals(maxVisitStep: step, showOptimalPath: false);
                _lastActionLog = $"Explorando Dijkstra... paso {step + 1}/{totalSteps}.";
                yield return new WaitForSeconds(wait);
            }

            RebuildVisuals(maxVisitStep: int.MaxValue, showOptimalPath: true);
            _lastActionLog = result.PathFound
                ? $"Dijkstra completado: costo mínimo {result.TotalPathCost} en {result.OptimalPath.Count} celdas."
                : $"Dijkstra completado sin ruta ({result.VisitedCount} visitadas).";
            _stepRoutine = null;
        }

        private void RebuildVisuals(int maxVisitStep, bool showOptimalPath)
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
                            $"DijkstraWall_{x}_{z}",
                            new Vector3(worldX, wallHeight * 0.5f, worldZ),
                            new Vector3(cellSize * 0.96f, wallHeight, cellSize * 0.96f),
                            new Color(0.26f, 0.29f, 0.34f)
                        );
                    }
                    else if (kind == MazeCellKind.Start)
                    {
                        CreateCellCube(
                            $"DijkstraStart_{x}_{z}",
                            new Vector3(worldX, 0.16f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.32f, cellSize * 0.78f),
                            Color.green
                        );
                    }
                    else if (kind == MazeCellKind.Goal)
                    {
                        CreateCellCube(
                            $"DijkstraGoal_{x}_{z}",
                            new Vector3(worldX, 0.16f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.32f, cellSize * 0.78f),
                            new Color(0.95f, 0.52f, 0.12f)
                        );
                    }
                    else
                    {
                        int stepCost = _lastResult.GetStepCost(x, z);
                        bool isHeavy = stepCost > 1;
                        int visitStep = _lastResult.GetVisitStep(x, z);
                        bool visitedNow = visitStep >= 0 && visitStep <= maxVisitStep;
                        bool onPath = showOptimalPath && _lastResult.IsInOptimalPath(x, z);

                        if (onPath)
                        {
                            CreateCellCube(
                                $"DijkstraPath_{x}_{z}",
                                new Vector3(worldX, 0.11f, worldZ),
                                new Vector3(cellSize * 0.74f, 0.22f, cellSize * 0.74f),
                                Color.yellow
                            );
                        }
                        else if (visitedNow)
                        {
                            Color col = isHeavy ? new Color(0.62f, 0.38f, 0.92f) : Color.cyan;
                            float h = isHeavy ? 0.17f : 0.12f;

                            CreateCellCube(
                                $"DijkstraVisited_{x}_{z}",
                                new Vector3(worldX, h * 0.5f, worldZ),
                                new Vector3(cellSize * 0.64f, h, cellSize * 0.64f),
                                col
                            );
                        }
                        else if (isHeavy)
                        {
                            CreateCellCube(
                                $"DijkstraHeavy_{x}_{z}",
                                new Vector3(worldX, 0.08f, worldZ),
                                new Vector3(cellSize * 0.56f, 0.16f, cellSize * 0.56f),
                                new Color(0.36f, 0.26f, 0.52f)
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