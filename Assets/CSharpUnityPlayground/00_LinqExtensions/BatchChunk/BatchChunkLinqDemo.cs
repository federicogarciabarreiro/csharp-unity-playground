// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using System.Collections.Generic;
using CSharpUnityPlayground.LinqExtensions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CSharpUnityPlayground.LinqExtensions.Demos
{
    public class BatchChunkLinqDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;
        private const int MaxGridSlots = GridColumns * GridRows;

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;

        [Header("Lotes y frames")]
        [SerializeField] private int batchSize = 3;
        [SerializeField] private float stepDelaySeconds = 0.45f;

        private readonly List<Transform> _cubes = new List<Transform>();
        private readonly HashSet<Transform> _processedCubes = new HashSet<Transform>();
        private Coroutine _frameRoutine;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: 9 cubos en grilla 3x3. Pulsa [B] para lotes o [C] por frames.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupScene();
            RefreshColors();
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
                if (keyboard.bKey.wasPressedThisFrame)
                {
                    RunInstantBatches();
                }

                if (keyboard.cKey.wasPressedThisFrame)
                {
                    RunChunkByFrame();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
                }
            }

            RefreshColors();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Batch / ChunkByFrame (LINQ)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lotes [B]", buttonStyle, GUILayout.Height(42)))
            {
                RunInstantBatches();
            }

            if (GUILayout.Button("Por frames [C]", buttonStyle, GUILayout.Height(42)))
            {
                RunChunkByFrame();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(42)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Grilla 3x3", titleStyle);
            GUILayout.Label($"• Tamaño de lote: {batchSize} | Procesados: {_processedCubes.Count}/{_cubes.Count} (verde)", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Cuando una escena tiene muchos objetos, procesarlos todos de golpe puede alargar un frame y causar tirones.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Batch agrupa el trabajo; ChunkByFrame reparte esos grupos entre varios frames para que cada uno haga menos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada operador?", titleStyle);
            GUILayout.Label(
                "• Batch agrupa la secuencia en bloques de N elementos.\n" +
                "• ChunkByFrame procesa un bloque por frame.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "foreach (var lote in cubos.Batch(3)) { ... }\n" +
                "cubos.ChunkByFrame(3, (lote, idx) => Procesar(lote, idx));",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            StopRoutineIfRunning();
            ClearCubes();
            _processedCubes.Clear();

            for (int i = 0; i < MaxGridSlots; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"Cube_{i + 1}";
                cube.transform.SetParent(transform, worldPositionStays: true);
                cube.transform.position = GetSlotWorldPosition(i);
                _cubes.Add(cube.transform);
            }
        }

        private void RunInstantBatches()
        {
            StopRoutineIfRunning();
            _processedCubes.Clear();

            int batchCount = 0;
            foreach (List<Transform> batch in _cubes.Batch(batchSize))
            {
                foreach (Transform cube in batch)
                {
                    if (cube != null) _processedCubes.Add(cube);
                }
                batchCount++;
            }

            RefreshColors();
            _lastActionLog = $"Batch({batchSize}) completado en {batchCount} lotes ({_processedCubes.Count} cubos en verde).";
        }

        private void RunChunkByFrame()
        {
            StopRoutineIfRunning();
            _processedCubes.Clear();
            RefreshColors();
            _frameRoutine = StartCoroutine(ProcessChunksRoutine());
        }

        private IEnumerator ProcessChunksRoutine()
        {
            using (IEnumerator<int> enumerator = _cubes.ChunkByFrame(batchSize, (batch, batchIndex) =>
            {
                foreach (Transform cube in batch)
                {
                    if (cube != null) _processedCubes.Add(cube);
                }
                _lastActionLog = $"ChunkByFrame -> lote {batchIndex + 1} procesado ({_processedCubes.Count}/{_cubes.Count}).";
                RefreshColors();
            }).GetEnumerator())
            {
                while (enumerator.MoveNext())
                {
                    if (stepDelaySeconds > 0f)
                        yield return new WaitForSeconds(stepDelaySeconds);
                    else
                        yield return null;
                }
            }

            _lastActionLog = $"ChunkByFrame terminado: todos los lotes ({_processedCubes.Count} cubos) completados.";
            _frameRoutine = null;
        }

        private void ResetDemo()
        {
            SetupScene();
            RefreshColors();
            _lastActionLog = "Grilla reiniciada. Pulsa [B] o [C] para probar lotes.";
        }

        private void StopRoutineIfRunning()
        {
            if (_frameRoutine != null)
            {
                StopCoroutine(_frameRoutine);
                _frameRoutine = null;
            }
        }

        private void RefreshColors()
        {
            foreach (Transform cube in _cubes)
            {
                if (cube == null) continue;
                bool done = _processedCubes.Contains(cube);
                SetRendererColor(cube, done ? Color.green : Color.cyan);
            }
        }

        private Vector3 GetSlotWorldPosition(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 0, MaxGridSlots - 1);
            int row = clamped / GridColumns;
            int col = clamped % GridColumns;

            float offsetX = (col - 1) * cellSpacing;
            float offsetZ = (1 - row) * cellSpacing;

            return gridCenter + new Vector3(offsetX, 0f, offsetZ);
        }

        private void ClearCubes()
        {
            foreach (Transform cube in _cubes)
            {
                if (cube != null) Destroy(cube.gameObject);
            }
            _cubes.Clear();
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