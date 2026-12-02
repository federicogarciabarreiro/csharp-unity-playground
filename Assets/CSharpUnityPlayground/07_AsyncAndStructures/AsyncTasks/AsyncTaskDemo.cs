// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.AsyncAndStructures;

namespace CSharpUnityPlayground.AsyncAndStructures.Demos
{
    public class AsyncTaskDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private int batchSteps = 4;
        [SerializeField] private float stepDuration = 0.45f;

        private readonly Vector3 _startPos = new Vector3(-2.0f, 0.24f, -1.6f);
        private readonly Vector3 _endPos = new Vector3(2.0f, 0.24f, 1.6f);
        private readonly AsyncOperationRunner _runner = new AsyncOperationRunner();

        private GameObject _workerObj;
        private GameObject _progressBarObj;
        private Renderer _workerRenderer;
        private MaterialPropertyBlock _propBlock;

        private Vector3 _workerPos;
        private float _progress01;
        private int _currentStep;
        private int _completedBatches;
        private int _runGeneration;
        private string _statusLabel = "Listo";
        private string _lastActionLog = "Pulsa [A] para ejecutar un lote con async/await o [X] para cancelar.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateArena();
            ResetSimulation();
        }

        private void OnDestroy()
        {
            _runGeneration++;
            _runner.Cancel();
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

        private void CreateArena()
        {
            GameObject originNode = CreateBox("Async_Origin", new Vector3(0.65f, 0.14f, 0.65f), new Color(0.20f, 0.85f, 0.42f));
            originNode.transform.position = new Vector3(_startPos.x, 0.07f, _startPos.z);

            GameObject destNode = CreateBox("Async_Destination", new Vector3(0.65f, 0.14f, 0.65f), new Color(0.95f, 0.68f, 0.18f));
            destNode.transform.position = new Vector3(_endPos.x, 0.07f, _endPos.z);

            _progressBarObj = CreateBox("Async_Progress", new Vector3(2.4f, 0.10f, 0.24f), new Color(0.35f, 0.40f, 0.48f));
            _progressBarObj.transform.position = new Vector3(0.0f, 0.05f, -2.4f);

            _workerObj = CreateBox("Async_Worker", Vector3.one * 0.46f, Color.cyan);
            _workerRenderer = _workerObj.GetComponent<Renderer>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.aKey.wasPressedThisFrame)
                {
                    StartAsyncBatch();
                }
                else if (keyboard.xKey.wasPressedThisFrame)
                {
                    CancelAsyncBatch();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            SyncVisuals();
        }

        private void StartAsyncBatch()
        {
            _ = ExecuteBatchRoutineAsync();
        }

        private async Task ExecuteBatchRoutineAsync()
        {
            int runGeneration = ++_runGeneration;
            _statusLabel = "Ejecutando";
            _currentStep = 0;
            _progress01 = 0f;
            _lastActionLog = "Iniciando tarea asíncrona sin bloquear el hilo principal...";

            await _runner.RunBatchAsync(
                batchSteps,
                stepDuration,
                (step, total, prog) =>
                {
                    if (runGeneration != _runGeneration) return;

                    _currentStep = step;
                    _progress01 = prog;
                    _workerPos = Vector3.Lerp(_startPos, _endPos, prog);
                    _workerPos.x = Mathf.Clamp(_workerPos.x, -arenaHalfExtent, arenaHalfExtent);
                    _workerPos.z = Mathf.Clamp(_workerPos.z, -arenaHalfExtent, arenaHalfExtent);
                    _lastActionLog = $"Etapa {step}/{total} completada ({Mathf.RoundToInt(prog * 100f)}%).";
                },
                message =>
                {
                    if (runGeneration != _runGeneration) return;

                    if (message.Contains("completado"))
                    {
                        _completedBatches++;
                        _statusLabel = "Completado";
                    }
                    else
                    {
                        _statusLabel = "Cancelado";
                    }
                    _lastActionLog = message;
                }
            );
        }

        private void CancelAsyncBatch()
        {
            if (!_runner.IsRunning)
            {
                _lastActionLog = "No hay ninguna tarea en curso para cancelar.";
                return;
            }

            _runner.Cancel();
            _statusLabel = "Cancelando";
            _lastActionLog = "Cancelación solicitada mediante CancellationToken.";
        }

        private void ResetSimulation()
        {
            _runGeneration++;
            _runner.Cancel();
            _workerPos = _startPos;
            _progress01 = 0f;
            _currentStep = 0;
            _completedBatches = 0;
            _statusLabel = "Listo";
            _lastActionLog = "Simulación reiniciada. Pulsa [A] para lanzar una tarea asíncrona.";
            SyncVisuals();
        }

        private void SyncVisuals()
        {
            if (_workerObj != null)
            {
                _workerObj.transform.position = _workerPos;
                if (_workerRenderer != null && _propBlock != null)
                {
                    Color col = _runner.IsRunning
                        ? new Color(0.95f, 0.68f, 0.18f)
                        : (_statusLabel == "Completado" ? new Color(0.20f, 0.85f, 0.42f) : Color.cyan);
                    _workerRenderer.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", col);
                    _propBlock.SetColor("_Color", col);
                    _workerRenderer.SetPropertyBlock(_propBlock);
                }
            }

            if (_progressBarObj != null)
            {
                float fillWidth = Mathf.Lerp(0.20f, 3.2f, _progress01);
                _progressBarObj.transform.localScale = new Vector3(fillWidth, 0.10f, 0.24f);
                _progressBarObj.transform.position = new Vector3(-1.6f + fillWidth * 0.5f, 0.05f, -2.4f);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Async / Await y Cancelación", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lanzar [A]", buttonStyle, GUILayout.Height(38)))
            {
                StartAsyncBatch();
            }

            if (GUILayout.Button("Cancelar [X]", buttonStyle, GUILayout.Height(38)))
            {
                CancelAsyncBatch();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Estado asíncrono", titleStyle);
            GUILayout.Label(
                $"• Estado: {_statusLabel} | Paso: {_currentStep}/{batchSteps} | Lotes OK: {_completedBatches}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Una espera o un proceso de varios pasos no debería congelar la escena ni seguir después de cancelarlo.",
                infoStyle
            );

            GUILayout.Space(6);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "async/await deja continuar el juego mientras corre el proceso; el token permite cancelarlo y mostrar su avance.",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private GameObject CreateBox(string objectName, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = scale;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && _propBlock != null)
            {
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", color);
                _propBlock.SetColor("_Color", color);
                rend.SetPropertyBlock(_propBlock);
            }

            return go;
        }
    }
}