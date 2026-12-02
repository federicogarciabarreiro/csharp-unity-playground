// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class CommandDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;
        private const int MaxGridSlots = GridColumns * GridRows;

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;
        [SerializeField] private float scaleStep = 0.3f;

        private readonly List<Transform> _gridCubes = new List<Transform>();
        private readonly CommandInvoker _invoker = new CommandInvoker();

        private Transform _actorCube;
        private Vector2Int _currentCell = new Vector2Int(1, 1);

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: grilla 3x3. Pulsa [M] mover, [E] escalar o [U] deshacer.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            ResetScene();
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
                    RunMoveCommand();
                }

                if (keyboard.eKey.wasPressedThisFrame)
                {
                    RunScaleCommand();
                }

                if (keyboard.uKey.wasPressedThisFrame)
                {
                    RunUndoCommand();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetScene();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Command", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mover [M]", buttonStyle, GUILayout.Height(40)))
            {
                RunMoveCommand();
            }

            if (GUILayout.Button("Escalar [E]", buttonStyle, GUILayout.Height(40)))
            {
                RunScaleCommand();
            }

            GUI.enabled = _invoker.HistoryCount > 0;
            if (GUILayout.Button("Deshacer [U]", buttonStyle, GUILayout.Height(40)))
            {
                RunUndoCommand();
            }
            GUI.enabled = true;

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(40)))
            {
                ResetScene();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Historial de comandos", titleStyle);
            float scale = _actorCube != null ? _actorCube.localScale.x : 1f;
            GUILayout.Label($"• Celda: ({_currentCell.x}, {_currentCell.y}) | Escala: {scale:F2} | Pila: {_invoker.HistoryCount}", infoStyle);
            GUILayout.Label($"• Último comando: {_invoker.LastCommandName}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si un botón ejecuta la lógica directamente, luego cuesta repetir una acción o deshacerla.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Cada comando guarda una acción y cómo deshacerla; el invoker conserva el historial.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• MoveCubeCommand / ScaleCubeCommand: mueven en grilla 3x3 o escalan el cubo.\n" +
                "• CommandInvoker: ejecuta comandos, guarda el historial y deshace el último.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "invoker.ExecuteCommand(new MoveCubeCommand(cubo, actual, sig, pos));\n" +
                "invoker.TryUndo(out var deshecho);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void RunMoveCommand()
        {
            if (_actorCube == null) return;

            int currentIndex = _currentCell.y * GridColumns + _currentCell.x;
            int nextIndex = (currentIndex + 1) % MaxGridSlots;
            Vector2Int nextCell = new Vector2Int(
                Mathf.Clamp(nextIndex % GridColumns, 0, GridColumns - 1),
                Mathf.Clamp(nextIndex / GridColumns, 0, GridRows - 1)
            );

            float halfHeight = _actorCube.localScale.y * 0.5f;
            Vector3 targetPos = CellToWorldPosition(nextCell) + new Vector3(0f, halfHeight, 0f);

            MoveCubeCommand cmd = new MoveCubeCommand(
                _actorCube,
                _currentCell,
                nextCell,
                targetPos,
                cell =>
                {
                    _currentCell = cell;
                    HighlightActiveCell();
                }
            );

            _invoker.ExecuteCommand(cmd);
            ApplyActorColor(Color.green);
            _lastActionLog = $"Ejecutado {cmd.Description} -> pila: {_invoker.HistoryCount}.";
        }

        private void RunScaleCommand()
        {
            if (_actorCube == null) return;

            float step = _actorCube.localScale.x >= 1.65f ? -scaleStep : scaleStep;
            ScaleCubeCommand cmd = new ScaleCubeCommand(_actorCube, step, floorY: 0f);
            _invoker.ExecuteCommand(cmd);
            ApplyActorColor(Color.yellow);
            _lastActionLog = $"Ejecutado {cmd.Description} -> pila: {_invoker.HistoryCount}.";
        }

        private void RunUndoCommand()
        {
            if (!_invoker.TryUndo(out IPlaygroundCommand undone))
            {
                _lastActionLog = "No hay comandos en la pila para deshacer.";
                return;
            }

            ApplyActorColor(Color.cyan);
            _lastActionLog = $"Deshecho '{undone.Description}' -> quedan {_invoker.HistoryCount}.";
        }

        private void ResetScene()
        {
            ClearEntities();
            _invoker.Clear();
            _currentCell = new Vector2Int(1, 1);

            for (int i = 0; i < MaxGridSlots; i++)
            {
                GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = $"GridTile_{i}";
                tile.transform.SetParent(transform, worldPositionStays: true);
                tile.transform.localScale = new Vector3(1.15f, 0.14f, 1.15f);
                tile.transform.position = CellToWorldPosition(new Vector2Int(i % GridColumns, i / GridColumns)) - new Vector3(0f, 0.43f, 0f);
                _gridCubes.Add(tile.transform);
            }

            GameObject actor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            actor.name = "CommandActorCube";
            actor.transform.SetParent(transform, worldPositionStays: true);
            actor.transform.localScale = Vector3.one;
            actor.transform.position = CellToWorldPosition(_currentCell) + new Vector3(0f, 0.5f, 0f);
            _actorCube = actor.transform;

            HighlightActiveCell();
            ApplyActorColor(Color.cyan);
            _lastActionLog = "Escena reiniciada en celda (1, 1).";
        }

        private void HighlightActiveCell()
        {
            int activeSlot = _currentCell.y * GridColumns + _currentCell.x;
            for (int i = 0; i < _gridCubes.Count; i++)
            {
                Transform tile = _gridCubes[i];
                if (tile == null) continue;
                SetRendererColor(tile, i == activeSlot ? new Color(0.25f, 0.75f, 1.0f) : new Color(0.25f, 0.28f, 0.34f));
            }
        }

        private Vector3 CellToWorldPosition(Vector2Int cell)
        {
            int clampedCol = Mathf.Clamp(cell.x, 0, GridColumns - 1);
            int clampedRow = Mathf.Clamp(cell.y, 0, GridRows - 1);

            float offsetX = (clampedCol - 1) * cellSpacing;
            float offsetZ = (1 - clampedRow) * cellSpacing;
            return gridCenter + new Vector3(offsetX, 0f, offsetZ);
        }

        private void ClearEntities()
        {
            if (_actorCube != null)
            {
                Destroy(_actorCube.gameObject);
                _actorCube = null;
            }

            foreach (Transform tile in _gridCubes)
            {
                if (tile != null) Destroy(tile.gameObject);
            }
            _gridCubes.Clear();
        }

        private void ApplyActorColor(Color color)
        {
            SetRendererColor(_actorCube, color);
        }

        private void SetRendererColor(Transform target, Color color)
        {
            if (target == null) return;
            Renderer rend = target.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}