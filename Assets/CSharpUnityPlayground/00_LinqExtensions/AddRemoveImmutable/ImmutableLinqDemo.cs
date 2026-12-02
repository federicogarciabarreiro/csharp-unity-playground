// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.LinqExtensions;

namespace CSharpUnityPlayground.LinqExtensions.Demos
{
    public class ImmutableLinqDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;
        private const int MaxGridSlots = GridColumns * GridRows;
        private const int InitialBaseCount = 3;

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;

        private readonly List<Transform> _baseCubes = new List<Transform>();
        private readonly List<Transform> _addedCubes = new List<Transform>();
        private readonly Dictionary<Transform, int> _cubeToSlot = new Dictionary<Transform, int>();

        private IEnumerable<Transform> _currentSequence;

        private int _totalAddedCount;
        private int _totalRemovedCount;
        private int _spawnCounter;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: 3 cubos base activos. Prueba añadir [A] o quitar [R].";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupSceneGrid();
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
                if (keyboard.aKey.wasPressedThisFrame)
                {
                    TryAddImmutableCube();
                }

                if (keyboard.rKey.wasPressedThisFrame)
                {
                    TryRemoveImmutableCube();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
                }
            }

            RefreshVisuals();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Add / Remove Immutable (LINQ)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            int activeAddedCount = GetActiveAddedCount();
            int totalActiveInGrid = _baseCubes.Count + activeAddedCount;
            bool canAdd = totalActiveInGrid < MaxGridSlots;
            bool canRemove = activeAddedCount > 0;

            GUILayout.BeginHorizontal();
            GUI.enabled = canAdd;
            if (GUILayout.Button("Añadir [A]", buttonStyle, GUILayout.Height(42)))
            {
                TryAddImmutableCube();
            }

            GUI.enabled = canRemove;
            if (GUILayout.Button("Quitar [R]", buttonStyle, GUILayout.Height(42)))
            {
                TryRemoveImmutableCube();
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Grilla 3x3", titleStyle);

            GUILayout.Label($"• Base protegida (cian): {_baseCubes.Count} | Extra activos (verde): {activeAddedCount}", infoStyle);
            GUILayout.Label($"• Añadidos: {_totalAddedCount} | Quitados: {_totalRemovedCount} | Total: {totalActiveInGrid}/{MaxGridSlots}", infoStyle);

            GUILayout.Space(10);

            GUILayout.Space(8);

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetDemo();
            }

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si una lista cambia mientras otro sistema la está recorriendo o consultando, puede dar errores o cambiarle los datos que esperaba encontrar.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Añadir o quitar devuelve otra secuencia y deja intactos los cubos base de la lista original.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada operador?", titleStyle);
            GUILayout.Label(
                "• AddImmutable añade un elemento a la secuencia nueva.\n" +
                "• RemoveImmutable crea una secuencia sin el elemento indicado.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var conExtra = lista.AddImmutable(nuevoCubo);\n" +
                "var sinExtra = lista.RemoveImmutable(cubo);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupSceneGrid()
        {
            ClearExistingDemoCubes();

            _baseCubes.Clear();
            _addedCubes.Clear();
            _cubeToSlot.Clear();
            _totalAddedCount = 0;
            _totalRemovedCount = 0;
            _spawnCounter = 0;

            for (int i = 0; i < InitialBaseCount; i++)
            {
                Transform cube = CreateGridCube($"BaseCube_{i + 1}", i);
                _baseCubes.Add(cube);
            }

            _currentSequence = _baseCubes.ToList();
            _lastActionLog = "3 cubos base listos. Añade o quita cubos extra.";
        }

        private void TryAddImmutableCube()
        {
            int totalActiveInGrid = _baseCubes.Count + GetActiveAddedCount();
            if (totalActiveInGrid >= MaxGridSlots)
            {
                _lastActionLog = "Grilla llena (9/9). Quita un cubo con [R] o reinicia con [Space].";
                return;
            }

            int freeSlot = FindFirstFreeSlot();
            if (freeSlot < 0)
            {
                _lastActionLog = "No hay huecos libres en la grilla 3x3.";
                return;
            }

            _spawnCounter++;
            Transform newCube = CreateGridCube($"AddedCube_{_spawnCounter}", freeSlot);
            _addedCubes.Add(newCube);
            _totalAddedCount++;

            _currentSequence = _currentSequence.AddImmutable(newCube).ToList();

            _lastActionLog = $"Añadido '{newCube.name}' en hueco {freeSlot}. Base intacta ({_baseCubes.Count}).";
            Debug.Log($"[ImmutableLinqDemo] {_lastActionLog}");
        }

        private void TryRemoveImmutableCube()
        {
            Transform lastActiveAdded = _addedCubes
                .LastOrDefault(t => t != null && t.gameObject.activeInHierarchy);

            if (lastActiveAdded == null)
            {
                _lastActionLog = "No hay cubos extra para quitar; los 3 base permanecen intactos.";
                return;
            }

            _currentSequence = _currentSequence.RemoveImmutable(lastActiveAdded).ToList();
            lastActiveAdded.gameObject.SetActive(false);
            _totalRemovedCount++;

            _lastActionLog = $"Quitado '{lastActiveAdded.name}'. Base intacta ({_baseCubes.Count}).";
            Debug.Log($"[ImmutableLinqDemo] {_lastActionLog}");
        }

        private void ResetDemo()
        {
            SetupSceneGrid();
            RefreshVisuals();
            _lastActionLog = "Grilla reiniciada con los 3 cubos base.";
        }

        private int GetActiveAddedCount()
        {
            return _addedCubes.Count(t => t != null && t.gameObject.activeInHierarchy);
        }

        private int FindFirstFreeSlot()
        {
            HashSet<int> occupied = new HashSet<int>();

            foreach (Transform baseCube in _baseCubes)
            {
                if (baseCube != null && baseCube.gameObject.activeInHierarchy && _cubeToSlot.TryGetValue(baseCube, out int slot))
                {
                    occupied.Add(slot);
                }
            }

            foreach (Transform addedCube in _addedCubes)
            {
                if (addedCube != null && addedCube.gameObject.activeInHierarchy && _cubeToSlot.TryGetValue(addedCube, out int slot))
                {
                    occupied.Add(slot);
                }
            }

            for (int slot = 0; slot < MaxGridSlots; slot++)
            {
                if (!occupied.Contains(slot))
                {
                    return slot;
                }
            }

            return -1;
        }

        private Transform CreateGridCube(string cubeName, int slotIndex)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = cubeName;
            cube.transform.SetParent(transform, worldPositionStays: true);
            cube.transform.position = GetSlotWorldPosition(slotIndex);
            _cubeToSlot[cube.transform] = slotIndex;
            return cube.transform;
        }

        private Vector3 GetSlotWorldPosition(int slotIndex)
        {
            int clampedIndex = Mathf.Clamp(slotIndex, 0, MaxGridSlots - 1);
            int row = clampedIndex / GridColumns;
            int col = clampedIndex % GridColumns;

            float offsetX = (col - 1) * cellSpacing;
            float offsetZ = (1 - row) * cellSpacing;

            return gridCenter + new Vector3(offsetX, 0f, offsetZ);
        }

        private void ClearExistingDemoCubes()
        {
            foreach (Transform t in _baseCubes)
            {
                if (t != null) Destroy(t.gameObject);
            }

            foreach (Transform t in _addedCubes)
            {
                if (t != null) Destroy(t.gameObject);
            }

            _cubeToSlot.Clear();
        }

        private void RefreshVisuals()
        {
            if (_currentSequence == null) return;

            HashSet<Transform> activeSet = _currentSequence
                .Where(t => t != null && t.gameObject.activeInHierarchy)
                .ToHashSet();

            foreach (Transform baseCube in _baseCubes)
            {
                if (baseCube == null || !baseCube.gameObject.activeInHierarchy) continue;
                SetCubeColor(baseCube, activeSet.Contains(baseCube) ? Color.cyan : Color.gray);
            }

            foreach (Transform addedCube in _addedCubes)
            {
                if (addedCube == null || !addedCube.gameObject.activeInHierarchy) continue;
                SetCubeColor(addedCube, activeSet.Contains(addedCube) ? Color.green : Color.gray);
            }
        }

        private void SetCubeColor(Transform target, Color color)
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