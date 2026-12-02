// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.GraphsAndMazes;

namespace CSharpUnityPlayground.GraphsAndMazes.Demos
{
    public class FloodFillDemo : MonoBehaviour
    {
        private const int DefaultSeed = 42;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private int gridSize = 7;
        [SerializeField] private float mazeSpan = 6.3f;
        [SerializeField] private float wallHeight = 0.65f;
        [SerializeField] private float stepDelay = 0.12f;

        private readonly List<GameObject> _spawnedPieces = new List<GameObject>();
        private readonly Dictionary<int, List<GameObject>> _wavePieces = new Dictionary<int, List<GameObject>>();

        private MazeGridData _currentMaze;
        private FloodFillResult _lastResult;
        private Coroutine _stepRoutine;
        private int _currentSeed = DefaultSeed;
        private int _seedStep;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: Flood Fill calculado desde Start. Pulsa [F] para ver paso a paso o [G] para nuevo laberinto.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            GenerateAndFillImmediate(_currentSeed);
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

            if (keyboard.fKey.wasPressedThisFrame)
            {
                StartAnimatedFloodFill();
            }

            if (keyboard.gKey.wasPressedThisFrame)
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 909;
                GenerateAndFillImmediate(nextSeed);
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                _seedStep = 0;
                GenerateAndFillImmediate(DefaultSeed);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Flood Fill", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flood Fill [F]", buttonStyle, GUILayout.Height(38)))
            {
                StartAnimatedFloodFill();
            }

            if (GUILayout.Button("Nuevo Laberinto [G]", buttonStyle, GUILayout.Height(38)))
            {
                _seedStep++;
                int nextSeed = unchecked(_currentSeed * 1103515245 + 12345 + _seedStep);
                if (nextSeed < 0) nextSeed = -nextSeed;
                if (nextSeed == 0) nextSeed = 909;
                GenerateAndFillImmediate(nextSeed);
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                _seedStep = 0;
                GenerateAndFillImmediate(DefaultSeed);
                _lastActionLog = $"Reiniciado a semilla {DefaultSeed}.";
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Resultado Flood Fill", titleStyle);
            int reachable = _lastResult != null ? _lastResult.ReachableCount : 0;
            int maxWave = _lastResult != null ? _lastResult.MaxStepWave : 0;
            GUILayout.Label($"• Semilla: {_currentSeed} | Celdas alcanzadas: {reachable} | Oleada máx.: {maxWave}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Para saber qué parte de la grilla está conectada, hay que evitar muros y no visitar la misma celda una y otra vez.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Flood Fill avanza por las celdas libres y marca cada una al visitarla.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• FloodFillSolver: propaga oleadas desde Start por pasillos conectados.\n" +
                "• FloodFillDemo: colorea celdas alcanzadas en cian y la última oleada en naranja.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "FloodFillResult res = FloodFillSolver.ComputeFromStart(maze);\n" +
                "int wave = res.GetWaveAt(x, z);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void GenerateAndFillImmediate(int seed)
        {
            StopStepRoutine();
            _currentSeed = seed;
            _currentMaze = MazeGridGenerator.Generate(gridSize, seed);
            _lastResult = FloodFillSolver.ComputeFromStart(_currentMaze);
            RebuildVisuals(upToWave: _lastResult.MaxStepWave);
            _lastActionLog = $"Flood Fill completado: {_lastResult.ReachableCount} celdas conectadas ({_lastResult.MaxStepWave} oleadas).";
        }

        private void StartAnimatedFloodFill()
        {
            if (_currentMaze == null)
            {
                _currentMaze = MazeGridGenerator.Generate(gridSize, _currentSeed);
            }

            StopStepRoutine();
            _lastResult = FloodFillSolver.ComputeFromStart(_currentMaze);
            _stepRoutine = StartCoroutine(AnimateWavesRoutine(_lastResult));
        }

        private IEnumerator AnimateWavesRoutine(FloodFillResult result)
        {
            float wait = Mathf.Max(0.03f, stepDelay);
            int maxWave = result != null ? result.MaxStepWave : 0;

            for (int wave = 0; wave <= maxWave; wave++)
            {
                RebuildVisuals(upToWave: wave);
                _lastActionLog = $"Expandiendo Flood Fill... oleada {wave}/{maxWave}.";
                yield return new WaitForSeconds(wait);
            }

            RebuildVisuals(upToWave: maxWave);
            _lastActionLog = $"Flood Fill completado: {result.ReachableCount} celdas conectadas ({maxWave} oleadas).";
            _stepRoutine = null;
        }

        private void RebuildVisuals(int upToWave)
        {
            if (_currentMaze == null || _lastResult == null) return;

            ClearVisuals();

            int dim = _currentMaze.Size;
            float cellSize = mazeSpan / dim;
            float halfSpan = (dim - 1) * 0.5f * cellSize;
            int maxWave = _lastResult.MaxStepWave;

            for (int x = 0; x < dim; x++)
            {
                for (int z = 0; z < dim; z++)
                {
                    MazeCellKind kind = _currentMaze.GetCell(x, z);
                    int wave = _lastResult.GetWaveAt(x, z);

                    float worldX = -halfSpan + x * cellSize;
                    float worldZ = -halfSpan + z * cellSize;

                    if (kind == MazeCellKind.Wall)
                    {
                        CreateCellCube(
                            $"FillWall_{x}_{z}",
                            new Vector3(worldX, wallHeight * 0.5f, worldZ),
                            new Vector3(cellSize * 0.96f, wallHeight, cellSize * 0.96f),
                            new Color(0.26f, 0.29f, 0.34f),
                            waveIndex: -1
                        );
                    }
                    else if (kind == MazeCellKind.Start)
                    {
                        CreateCellCube(
                            $"FillStart_{x}_{z}",
                            new Vector3(worldX, 0.14f, worldZ),
                            new Vector3(cellSize * 0.78f, 0.28f, cellSize * 0.78f),
                            Color.green,
                            waveIndex: 0
                        );
                    }
                    else if (wave >= 0 && wave <= upToWave)
                    {
                        Color col = (wave == upToWave && upToWave > 0 && upToWave < maxWave)
                            ? new Color(0.95f, 0.52f, 0.12f)
                            : (wave == maxWave && maxWave > 0 ? new Color(0.95f, 0.52f, 0.12f) : Color.cyan);

                        CreateCellCube(
                            $"FillReachable_{x}_{z}",
                            new Vector3(worldX, 0.08f, worldZ),
                            new Vector3(cellSize * 0.68f, 0.16f, cellSize * 0.68f),
                            col,
                            waveIndex: wave
                        );
                    }
                }
            }
        }

        private void CreateCellCube(string objectName, Vector3 position, Vector3 scale, Color color, int waveIndex)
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
            if (waveIndex >= 0)
            {
                if (!_wavePieces.TryGetValue(waveIndex, out List<GameObject> list))
                {
                    list = new List<GameObject>();
                    _wavePieces[waveIndex] = list;
                }
                list.Add(go);
            }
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
            _wavePieces.Clear();
        }
    }
}