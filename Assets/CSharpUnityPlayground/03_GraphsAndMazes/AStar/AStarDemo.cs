// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.GraphsAndMazes;

namespace CSharpUnityPlayground.GraphsAndMazes.Demos
{
    public class AStarDemo : MonoBehaviour
    {
        private const int DefaultSeed = 42;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private int gridSize = 7;
        [SerializeField] private float mazeSpan = 6.2f;
        [SerializeField] private float wallHeight = 0.65f;
        [SerializeField] private int heavyTileCost = 4;
        [SerializeField] private bool allowDiagonals = true;
        [SerializeField] private int openClearingsCount = 5;
        [SerializeField] private float stepDelay = 0.04f;

        private readonly List<GameObject> _spawnedPieces = new List<GameObject>();
        private MazeGridData _currentMaze;
        private AStarPathResult _lastResult;
        private Coroutine _stepRoutine;
        private int _currentSeed = DefaultSeed;
        private int _seedStep;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: mapa con zonas abiertas y A* con diagonales. Pulsa [X] para alternar diagonales.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            GenerateMazeAndSolve(DefaultSeed, resetSeedStep: true);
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

            if (keyboard.aKey.wasPressedThisFrame)
            {
                StartAnimatedAStar();
            }

            if (keyboard.xKey.wasPressedThisFrame)
            {
                ToggleDiagonalsOnly();
            }

            if (keyboard.gKey.wasPressedThisFrame)
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 5050;
                GenerateMazeAndSolve(nextSeed, resetSeedStep: false);
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                allowDiagonals = true;
                GenerateMazeAndSolve(DefaultSeed, resetSeedStep: true);
                _lastActionLog = $"Reiniciado a semilla {DefaultSeed} con diagonales activadas.";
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "A* (A-Star)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            string diagLabel = allowDiagonals ? "ON" : "OFF";
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("A* [A]", buttonStyle, GUILayout.Height(38)))
            {
                StartAnimatedAStar();
            }

            if (GUILayout.Button($"Diag: {diagLabel} [X]", buttonStyle, GUILayout.Height(38)))
            {
                ToggleDiagonalsOnly();
            }

            if (GUILayout.Button("Nuevo [G]", buttonStyle, GUILayout.Height(38)))
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 5050;
                GenerateMazeAndSolve(nextSeed, resetSeedStep: false);
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                allowDiagonals = true;
                GenerateMazeAndSolve(DefaultSeed, resetSeedStep: true);
                _lastActionLog = $"Reiniciado a semilla {DefaultSeed} con diagonales activadas.";
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Resultado A*", titleStyle);
            int visited = _lastResult != null ? _lastResult.VisitedCount : 0;
            float cost = (_lastResult != null && _lastResult.PathFound) ? _lastResult.TotalPathCost : 0f;
            int steps = (_lastResult != null && _lastResult.PathFound) ? _lastResult.OptimalPath.Count : 0;
            GUILayout.Label($"• Semilla: {_currentSeed} | Diag: {diagLabel} | Pasos: {steps} | Costo: {cost:0.0} | Visitadas: {visited}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Dijkstra puede visitar muchas celdas antes de acercarse a la meta, aunque ya sepamos dónde está.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "A* suma el coste recorrido y una estimación hasta la meta para decidir qué celda explorar después.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• AStarPathfinder: evalúa f = g + h con pasos cardinales (1.0) y diagonales (1.414).\n" +
                "• AStarDemo: genera zonas abiertas al crear el mapa para que las diagonales se aprecien.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "AStarPathResult res = AStarPathfinder.FindPath(maze, 4, allowDiagonals: true);\n" +
                "float costo = res.TotalPathCost;",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private MazeGridData BuildMazeWithOpenAreas(int seed)
        {
            MazeGridData baseMaze = MazeGridGenerator.Generate(gridSize, seed);
            int size = baseMaze.Size;
            MazeCellKind[,] cells = new MazeCellKind[size, size];

            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    cells[x, z] = baseMaze.GetCell(x, z);
                }
            }

            if (size >= 7 && openClearingsCount > 0)
            {
                System.Random rng = new System.Random(seed ^ 0x6A09E667);
                List<Vector2Int> placedCenters = new List<Vector2Int>();
                int attempts = 0;

                while (placedCenters.Count < openClearingsCount && attempts < 120)
                {
                    attempts++;
                    int span = (placedCenters.Count % 2 == 0) ? 3 : 2;
                    int maxCoord = size - span - 1;
                    if (maxCoord < 1) continue;

                    int ox = rng.Next(1, maxCoord + 1);
                    int oz = rng.Next(1, maxCoord + 1);
                    Vector2Int center = new Vector2Int(ox + span / 2, oz + span / 2);

                    if (AreaTouchesProtectedOrNearClearing(cells, ox, oz, span, baseMaze.StartCell, baseMaze.GoalCell, placedCenters))
                    {
                        continue;
                    }

                    for (int dx = 0; dx < span; dx++)
                    {
                        for (int dz = 0; dz < span; dz++)
                        {
                            cells[ox + dx, oz + dz] = MazeCellKind.Floor;
                        }
                    }

                    placedCenters.Add(center);
                }
            }

            return new MazeGridData(size, seed, cells, baseMaze.StartCell, baseMaze.GoalCell);
        }

        private static bool AreaTouchesProtectedOrNearClearing(
            MazeCellKind[,] grid,
            int ox,
            int oz,
            int span,
            Vector2Int start,
            Vector2Int goal,
            List<Vector2Int> existingCenters)
        {
            int size = grid.GetLength(0);

            for (int dx = 0; dx < span; dx++)
            {
                for (int dz = 0; dz < span; dz++)
                {
                    int x = ox + dx;
                    int z = oz + dz;

                    if (x <= 0 || z <= 0 || x >= size - 1 || z >= size - 1) return true;
                    if (grid[x, z] == MazeCellKind.Start || grid[x, z] == MazeCellKind.Goal) return true;

                    if (Mathf.Abs(x - start.x) + Mathf.Abs(z - start.y) <= 1) return true;
                    if (Mathf.Abs(x - goal.x) + Mathf.Abs(z - goal.y) <= 1) return true;
                }
            }

            Vector2Int candidateCenter = new Vector2Int(ox + span / 2, oz + span / 2);
            for (int i = 0; i < existingCenters.Count; i++)
            {
                if (Vector2Int.Distance(candidateCenter, existingCenters[i]) < 3.2f)
                {
                    return true;
                }
            }

            return false;
        }

        private void GenerateMazeAndSolve(int seed, bool resetSeedStep)
        {
            StopStepRoutine();
            if (resetSeedStep)
            {
                _seedStep = 0;
            }

            _currentSeed = seed;
            _currentMaze = BuildMazeWithOpenAreas(seed);
            _lastResult = AStarPathfinder.FindPath(_currentMaze, heavyTileCost, allowDiagonals);
            RebuildVisuals(maxVisitStep: int.MaxValue, showOptimalPath: true);

            _lastActionLog = _lastResult.PathFound
                ? $"A* ({(allowDiagonals ? "diagonales ON" : "diagonales OFF")}): costo {_lastResult.TotalPathCost:0.0} en {_lastResult.OptimalPath.Count} celdas."
                : $"A* no halló ruta ({_lastResult.VisitedCount} visitadas).";
        }

        private void ToggleDiagonalsOnly()
        {
            if (_currentMaze == null)
            {
                _currentMaze = BuildMazeWithOpenAreas(_currentSeed);
            }

            allowDiagonals = !allowDiagonals;
            StopStepRoutine();
            _lastResult = AStarPathfinder.FindPath(_currentMaze, heavyTileCost, allowDiagonals);
            RebuildVisuals(maxVisitStep: int.MaxValue, showOptimalPath: true);

            _lastActionLog = allowDiagonals
                ? $"Diagonales ON sobre mismo mapa: costo {_lastResult.TotalPathCost:0.0} en {_lastResult.OptimalPath.Count} celdas."
                : $"Diagonales OFF sobre mismo mapa: costo {_lastResult.TotalPathCost:0.0} en {_lastResult.OptimalPath.Count} celdas.";
        }

        private void StartAnimatedAStar()
        {
            if (_currentMaze == null)
            {
                _currentMaze = BuildMazeWithOpenAreas(_currentSeed);
            }

            StopStepRoutine();
            _lastResult = AStarPathfinder.FindPath(_currentMaze, heavyTileCost, allowDiagonals);
            _stepRoutine = StartCoroutine(AnimateAStarRoutine(_lastResult));
        }

        private IEnumerator AnimateAStarRoutine(AStarPathResult result)
        {
            if (result == null) yield break;

            float wait = Mathf.Max(0.015f, stepDelay);
            int totalSteps = Mathf.Max(1, result.VisitedCount);

            for (int step = 0; step < totalSteps; step++)
            {
                RebuildVisuals(maxVisitStep: step, showOptimalPath: false);
                _lastActionLog = $"Explorando A* ({(allowDiagonals ? "diag" : "4-dir")})... paso {step + 1}/{totalSteps}.";
                yield return new WaitForSeconds(wait);
            }

            RebuildVisuals(maxVisitStep: int.MaxValue, showOptimalPath: true);
            _lastActionLog = result.PathFound
                ? $"A* completado: costo {result.TotalPathCost:0.0} en {result.OptimalPath.Count} celdas."
                : $"A* completado sin ruta ({result.VisitedCount} visitadas).";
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
                            $"AStarWall_{x}_{z}",
                            new Vector3(worldX, wallHeight * 0.5f, worldZ),
                            new Vector3(cellSize * 0.96f, wallHeight, cellSize * 0.96f),
                            new Color(0.26f, 0.29f, 0.34f)
                        );
                    }
                    else if (kind == MazeCellKind.Start)
                    {
                        CreateCellCube(
                            $"AStarStart_{x}_{z}",
                            new Vector3(worldX, 0.16f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.32f, cellSize * 0.78f),
                            Color.green
                        );
                    }
                    else if (kind == MazeCellKind.Goal)
                    {
                        CreateCellCube(
                            $"AStarGoal_{x}_{z}",
                            new Vector3(worldX, 0.16f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.32f, cellSize * 0.78f),
                            new Color(0.95f, 0.52f, 0.12f)
                        );
                    }
                    else
                    {
                        float stepCost = _lastResult.GetStepCost(x, z);
                        bool isHeavy = stepCost > 1.05f;
                        int visitStep = _lastResult.GetVisitStep(x, z);
                        bool visitedNow = visitStep >= 0 && visitStep <= maxVisitStep;
                        bool onPath = showOptimalPath && _lastResult.IsInOptimalPath(x, z);

                        if (onPath)
                        {
                            CreateCellCube(
                                $"AStarPath_{x}_{z}",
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
                                $"AStarVisited_{x}_{z}",
                                new Vector3(worldX, h * 0.5f, worldZ),
                                new Vector3(cellSize * 0.64f, h, cellSize * 0.64f),
                                col
                            );
                        }
                        else if (isHeavy)
                        {
                            CreateCellCube(
                                $"AStarHeavy_{x}_{z}",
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