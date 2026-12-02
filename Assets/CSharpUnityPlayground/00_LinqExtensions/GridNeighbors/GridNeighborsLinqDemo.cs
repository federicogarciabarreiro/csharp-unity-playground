// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.LinqExtensions;

namespace CSharpUnityPlayground.LinqExtensions.Demos
{
    public class GridNeighborsLinqDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;
        [SerializeField] private bool includeDiagonals;

        private readonly Dictionary<Vector2Int, Transform> _cellCubes = new Dictionary<Vector2Int, Transform>();
        private Vector2Int _activeCell = new Vector2Int(1, 1);

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = string.Empty;

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupScene();
            UpdateSelection("Listo: celda (1, 1). Pulsa [M] para mover o [D] para diagonales.");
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
                if (keyboard.mKey.wasPressedThisFrame)
                {
                    MoveToNextCell();
                }

                if (keyboard.dKey.wasPressedThisFrame)
                {
                    ToggleDiagonals();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "ToGridCoordinates / GetNeighbors", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mover [M]", buttonStyle, GUILayout.Height(42)))
            {
                MoveToNextCell();
            }

            if (GUILayout.Button("Diagonales [D]", buttonStyle, GUILayout.Height(42)))
            {
                ToggleDiagonals();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(42)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Grilla 3x3", titleStyle);
            string diagLabel = includeDiagonals ? "Sí (8 dir)" : "No (4 dir)";
            GUILayout.Label($"• Celda actual: ({_activeCell.x}, {_activeCell.y}) | Diagonales: {diagLabel}", infoStyle);
            GUILayout.Label("• Amarillo: Celda activa | Verde: Vecinas | Cian: Resto", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Al pasar de una posición a una celda hay que vigilar los bordes; un índice mal calculado puede salir de la grilla.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Una extensión convierte la posición y la otra devuelve solo las celdas vecinas que existen, con o sin diagonales.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada operador?", titleStyle);
            GUILayout.Label(
                "• ToGridCoordinates obtiene la celda de una posición.\n" +
                "• GetNeighbors devuelve sus vecinas dentro de los límites.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var celda = posicion.ToGridCoordinates(origen, tamCelda, cols, rows);\n" +
                "var vecinas = celda.GetNeighbors(cols, rows, incluirDiagonales);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            ClearCubes();
            _activeCell = new Vector2Int(1, 1);

            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridColumns; c++)
                {
                    Vector2Int coord = new Vector2Int(c, r);
                    GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = $"Cell_{c}_{r}";
                    cube.transform.SetParent(transform, worldPositionStays: true);
                    cube.transform.position = CellToWorldPosition(coord);
                    _cellCubes[coord] = cube.transform;
                }
            }
        }

        private void MoveToNextCell()
        {
            int currentIndex = _activeCell.y * GridColumns + _activeCell.x;
            int nextIndex = (currentIndex + 1) % (GridColumns * GridRows);
            _activeCell = new Vector2Int(nextIndex % GridColumns, nextIndex / GridColumns);
            UpdateSelection($"Celda movida a ({_activeCell.x}, {_activeCell.y}).");
        }

        private void ToggleDiagonals()
        {
            includeDiagonals = !includeDiagonals;
            string mode = includeDiagonals ? "8 direcciones (con diagonales)" : "4 direcciones (sin diagonales)";
            UpdateSelection($"Modo cambiado a {mode}.");
        }

        private void ResetDemo()
        {
            includeDiagonals = false;
            SetupScene();
            UpdateSelection("Grilla reiniciada en la celda central (1, 1).");
        }

        private void UpdateSelection(string prefixMessage)
        {
            if (_cellCubes.TryGetValue(_activeCell, out Transform activeCube) && activeCube != null)
            {
                Vector2Int resolved = activeCube.position.ToGridCoordinates(
                    gridCenter,
                    cellSpacing,
                    GridColumns,
                    GridRows);

                if (_cellCubes.ContainsKey(resolved))
                {
                    _activeCell = resolved;
                }
            }

            HashSet<Vector2Int> neighborCells = _activeCell
                .GetNeighbors(GridColumns, GridRows, includeDiagonals)
                .ToHashSet();

            foreach (KeyValuePair<Vector2Int, Transform> pair in _cellCubes)
            {
                if (pair.Value == null) continue;

                if (pair.Key == _activeCell)
                {
                    SetRendererColor(pair.Value, Color.yellow);
                }
                else if (neighborCells.Contains(pair.Key))
                {
                    SetRendererColor(pair.Value, Color.green);
                }
                else
                {
                    SetRendererColor(pair.Value, Color.cyan);
                }
            }

            _lastActionLog = $"{prefixMessage} Vecinas válidas: {neighborCells.Count}.";
        }

        private Vector3 CellToWorldPosition(Vector2Int cell)
        {
            float offsetX = (cell.x - 1) * cellSpacing;
            float offsetZ = (1 - cell.y) * cellSpacing;
            return gridCenter + new Vector3(offsetX, 0f, offsetZ);
        }

        private void ClearCubes()
        {
            foreach (Transform cube in _cellCubes.Values)
            {
                if (cube != null) Destroy(cube.gameObject);
            }

            _cellCubes.Clear();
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