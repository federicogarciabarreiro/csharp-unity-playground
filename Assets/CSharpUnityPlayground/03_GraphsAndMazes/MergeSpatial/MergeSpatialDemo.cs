// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.GraphsAndMazes;

namespace CSharpUnityPlayground.GraphsAndMazes.Demos
{
    public class MergeSpatialDemo : MonoBehaviour
    {
        private enum ActiveSystem
        {
            Spatial = 0,
            Merge = 1
        }

        private const int FixedSeed = 42;

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private int gridSize = 7;
        [SerializeField] private float mazeSpan = 6.2f;
        [SerializeField] private float wallHeight = 0.65f;
        [SerializeField] private int entityCount = 22;
        [SerializeField] private int bucketSize = 3;
        [SerializeField] private float nearbyRadius = 3.2f;

        private readonly List<GameObject> _spawnedPieces = new List<GameObject>();
        private MazeGridData _currentMaze;
        private List<MergedRegion> _mergedRegions;
        private SpatialPartitionResult _spatialResult;
        private int _rawWallCount;

        private ActiveSystem _activeSystem = ActiveSystem.Spatial;
        private int _queryIndex;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Spatial activo (muros sin fusionar). Pulsa [M] para alternar a Merge o [Q] para cambiar consulta.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            BuildData();
            RebuildVisuals();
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

            if (keyboard.mKey.wasPressedThisFrame)
            {
                ToggleSystem();
            }

            if (keyboard.qKey.wasPressedThisFrame)
            {
                CycleQueryPoint();
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                _activeSystem = ActiveSystem.Spatial;
                _queryIndex = 0;
                BuildData();
                RebuildVisuals();
                _lastActionLog = "Reiniciado a Spatial (muros sin fusionar).";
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Merge y Spatial Partition", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            string toggleLabel = _activeSystem == ActiveSystem.Spatial
                ? "Sistema: Spatial [M]"
                : "Sistema: Merge [M]";

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(toggleLabel, buttonStyle, GUILayout.Height(38)))
            {
                ToggleSystem();
            }

            if (GUILayout.Button("Consulta [Q]", buttonStyle, GUILayout.Height(38)))
            {
                CycleQueryPoint();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado actual", titleStyle);
            int regionCount = _mergedRegions != null ? _mergedRegions.Count : 0;
            int totalEnt = _spatialResult != null ? _spatialResult.TotalEntities : 0;
            int candEnt = _spatialResult != null ? _spatialResult.BucketCandidates : 0;
            int nearEnt = _spatialResult != null ? _spatialResult.NearbyEntities.Count : 0;

            string activeLabel = _activeSystem == ActiveSystem.Spatial ? "Spatial" : "Merge";

            GUILayout.Label($"• Sistema: {activeLabel} | Bloques: {regionCount}/{_rawWallCount} | Sector: {candEnt}/{totalEnt} | Cercanos: {nearEnt}", infoStyle);

            GUILayout.Space(10);

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Buscar entre todos los objetos cada vez o dejar cada tramo de muro como una pieza separada añade trabajo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "La partición limita la búsqueda a sectores próximos; Merge junta los tramos de muro contiguos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué ves en la base?", titleStyle);
            GUILayout.Label(
                "• Spatial (inicio): muros sin fusionar (cubos grises) + sectores, consulta (naranja) y cercanos (amarillo).\n" +
                "• Merge [M]: muros unidos en bloques (azul/cian).",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var spatial = MergeSpatialSolver.ComputeSpatialQuery(maze, seed, 22, 3, 3.2f, idx);\n" +
                "var regions = MergeSpatialSolver.ComputeMergedRegions(maze);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void BuildData()
        {
            _currentMaze = MazeGridGenerator.Generate(gridSize, FixedSeed);
            _rawWallCount = CountWallCells(_currentMaze);
            _mergedRegions = MergeSpatialSolver.ComputeMergedRegions(_currentMaze);
            _spatialResult = MergeSpatialSolver.ComputeSpatialQuery(
                _currentMaze,
                FixedSeed,
                entityCount,
                bucketSize,
                nearbyRadius,
                _queryIndex
            );
        }

        private void ToggleSystem()
        {
            _activeSystem = _activeSystem == ActiveSystem.Spatial ? ActiveSystem.Merge : ActiveSystem.Spatial;
            RebuildVisuals();

            if (_activeSystem == ActiveSystem.Spatial && _spatialResult != null)
            {
                _lastActionLog = $"Sistema activo: Spatial (muros sin fusionar) — {_spatialResult.BucketCandidates}/{_spatialResult.TotalEntities} en sector, {_spatialResult.NearbyEntities.Count} cercanos.";
            }
            else
            {
                int count = _mergedRegions != null ? _mergedRegions.Count : 0;
                _lastActionLog = $"Sistema activo: Merge ({count} bloques de {_rawWallCount} celdas).";
            }
        }

        private void CycleQueryPoint()
        {
            _queryIndex++;
            if (_currentMaze != null)
            {
                _spatialResult = MergeSpatialSolver.ComputeSpatialQuery(
                    _currentMaze,
                    FixedSeed,
                    entityCount,
                    bucketSize,
                    nearbyRadius,
                    _queryIndex
                );
            }

            RebuildVisuals();
            if (_spatialResult != null)
            {
                _lastActionLog = $"Consulta en ({_spatialResult.QueryCell.x}, {_spatialResult.QueryCell.y}) — cercanos: {_spatialResult.NearbyEntities.Count}.";
            }
        }

        private static int CountWallCells(MazeGridData maze)
        {
            if (maze == null) return 0;
            int count = 0;
            for (int x = 0; x < maze.Size; x++)
            {
                for (int z = 0; z < maze.Size; z++)
                {
                    if (maze.GetCell(x, z) == MazeCellKind.Wall) count++;
                }
            }
            return count;
        }

        private void RebuildVisuals()
        {
            ClearVisuals();
            if (_currentMaze == null) return;

            int dim = _currentMaze.Size;
            float cellSize = mazeSpan / dim;
            float halfSpan = (dim - 1) * 0.5f * cellSize;

            if (_activeSystem == ActiveSystem.Merge)
            {
                for (int x = 0; x < dim; x++)
                {
                    for (int z = 0; z < dim; z++)
                    {
                        if (_currentMaze.GetCell(x, z) == MazeCellKind.Wall)
                        {
                            float wx = -halfSpan + x * cellSize;
                            float wz = -halfSpan + z * cellSize;
                            CreateBox(
                                $"RawWallRef_{x}_{z}",
                                new Vector3(wx, 0.02f, wz),
                                new Vector3(cellSize * 0.88f, 0.04f, cellSize * 0.88f),
                                new Color(0.22f, 0.25f, 0.30f)
                            );
                        }
                    }
                }

                if (_mergedRegions != null)
                {
                    for (int i = 0; i < _mergedRegions.Count; i++)
                    {
                        RectInt b = _mergedRegions[i].Bounds;
                        float minX = -halfSpan + b.x * cellSize;
                        float minZ = -halfSpan + b.y * cellSize;
                        float centerX = minX + (b.width - 1) * 0.5f * cellSize;
                        float centerZ = minZ + (b.height - 1) * 0.5f * cellSize;

                        Color col = (i % 2 == 0)
                            ? new Color(0.24f, 0.58f, 0.78f)
                            : new Color(0.18f, 0.42f, 0.62f);

                        CreateBox(
                            $"MergedBlock_{i}_{b.width}x{b.height}",
                            new Vector3(centerX, wallHeight * 0.5f, centerZ),
                            new Vector3(b.width * cellSize * 0.94f, wallHeight, b.height * cellSize * 0.94f),
                            col
                        );
                    }
                }
            }
            else if (_spatialResult != null)
            {
                for (int x = 0; x < dim; x++)
                {
                    for (int z = 0; z < dim; z++)
                    {
                        if (_currentMaze.GetCell(x, z) == MazeCellKind.Wall)
                        {
                            float wx = -halfSpan + x * cellSize;
                            float wz = -halfSpan + z * cellSize;
                            CreateBox(
                                $"UnmergedWall_{x}_{z}",
                                new Vector3(wx, wallHeight * 0.5f, wz),
                                new Vector3(cellSize * 0.90f, wallHeight, cellSize * 0.90f),
                                new Color(0.26f, 0.29f, 0.34f)
                            );
                        }
                    }
                }

                DrawSpatialSectorTiles(dim, cellSize, halfSpan);
            }

            DrawQueryMarkers(cellSize, halfSpan, baseY: wallHeight + 0.04f);
        }

        private void DrawQueryMarkers(float cellSize, float halfSpan, float baseY)
        {
            if (_spatialResult == null) return;

            HashSet<Vector2Int> nearbySet = new HashSet<Vector2Int>(_spatialResult.NearbyEntities);

            for (int i = 0; i < _spatialResult.Entities.Count; i++)
            {
                Vector2Int ent = _spatialResult.Entities[i];
                bool isQuery = ent == _spatialResult.QueryCell;
                bool isNearby = !isQuery && nearbySet.Contains(ent);

                if (!isQuery && !isNearby) continue;

                float wx = -halfSpan + ent.x * cellSize;
                float wz = -halfSpan + ent.y * cellSize;

                Color col = isQuery
                    ? new Color(0.95f, 0.52f, 0.12f)
                    : Color.yellow;

                float h = isQuery ? 0.30f : 0.22f;
                float s = isQuery ? cellSize * 0.64f : cellSize * 0.52f;

                CreateBox(
                    isQuery ? $"QueryMarker_{i}" : $"NearbyMarker_{i}",
                    new Vector3(wx, baseY + h * 0.5f, wz),
                    new Vector3(s, h, s),
                    col
                );
            }
        }

        private void DrawSpatialSectorTiles(int dim, float cellSize, float halfSpan)
        {
            int bSize = Mathf.Max(1, _spatialResult.BucketSize);
            Vector2Int qBucket = _spatialResult.QueryBucket;
            Vector2Int qCell = _spatialResult.QueryCell;

            for (int x = 0; x < dim; x++)
            {
                for (int z = 0; z < dim; z++)
                {
                    int bx = x / bSize;
                    int bz = z / bSize;

                    bool isCenterWindow = (Mathf.Abs(x - qCell.x) <= 1 && Mathf.Abs(z - qCell.y) <= 1);
                    bool isNeighborBucket = (Mathf.Abs(bx - qBucket.x) <= 1 && Mathf.Abs(bz - qBucket.y) <= 1);

                    Color tileColor = isCenterWindow
                        ? new Color(0.92f, 0.68f, 0.24f, 0.85f)
                        : (isNeighborBucket
                            ? new Color(0.32f, 0.48f, 0.66f, 0.65f)
                            : new Color(0.20f, 0.23f, 0.28f, 0.45f));

                    float wx = -halfSpan + x * cellSize;
                    float wz = -halfSpan + z * cellSize;

                    CreateBox(
                        $"SectorCell_{x}_{z}",
                        new Vector3(wx, 0.015f, wz),
                        new Vector3(cellSize * 0.84f, 0.03f, cellSize * 0.84f),
                        tileColor
                    );
                }
            }
        }

        private void CreateBox(string objectName, Vector3 position, Vector3 scale, Color color)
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