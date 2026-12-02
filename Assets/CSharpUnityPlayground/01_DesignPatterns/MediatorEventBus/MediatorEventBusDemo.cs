// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class MediatorEventBusDemo : MonoBehaviour
    {
        private const int ReceiverCount = 3;

        [Header("Posiciones en la base")]
        [SerializeField] private Vector3 emitterPosition = new Vector3(-2.4f, 0.5f, 0f);
        [SerializeField] private float receiversStartX = -0.6f;
        [SerializeField] private float receiversSpacingX = 1.55f;

        private readonly PlaygroundEventBus _bus = new PlaygroundEventBus();
        private readonly List<Transform> _receiverCubes = new List<Transform>();
        private readonly List<Action<PlaygroundBusSignal>> _receiverHandlers = new List<Action<PlaygroundBusSignal>>();

        private Transform _emitterCube;
        private bool _thirdReceiverSubscribed = true;
        private string _lastSignalName = "Ninguna";

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: pulsa [E] Emitir Alerta, [P] Emitir Pulso o [T] alternar Receptor #3.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            BuildBusScene();
        }

        private void OnDestroy()
        {
            _bus.Clear();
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

            if (keyboard.eKey.wasPressedThisFrame)
            {
                PublishAlertSignal();
            }

            if (keyboard.pKey.wasPressedThisFrame)
            {
                PublishPulseSignal();
            }

            if (keyboard.tKey.wasPressedThisFrame)
            {
                ToggleThirdReceiver();
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                ResetBusDemo();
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
                fontSize = 15,
                normal = { textColor = new Color(0.86f, 0.88f, 0.92f) }
            };

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Mediator / Event Bus", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Alerta [E]", buttonStyle, GUILayout.Height(38)))
            {
                PublishAlertSignal();
            }

            if (GUILayout.Button("Pulso [P]", buttonStyle, GUILayout.Height(38)))
            {
                PublishPulseSignal();
            }

            if (GUILayout.Button("Receptor #3 [T]", buttonStyle, GUILayout.Height(38)))
            {
                ToggleThirdReceiver();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetBusDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado del Event Bus", titleStyle);
            string thirdState = _thirdReceiverSubscribed ? "Suscrito" : "Desuscrito";
            GUILayout.Label($"• Suscriptores: {_bus.SubscriberCount}/{ReceiverCount} | Emitidas: {_bus.PublishedCount} | Última: {_lastSignalName}", infoStyle);
            GUILayout.Label($"• Receptor #3: {thirdState}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si cada emisor conoce a todos sus receptores, cambiar uno obliga a revisar los demás.",
                infoStyle
            );

            GUILayout.Space(6);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El bus reparte cada señal a sus suscriptores sin enlazarlos directamente.",
                infoStyle
            );

            GUILayout.Space(6);
            GUILayout.Label("¿En qué se diferencia de Observer?", titleStyle);
            GUILayout.Label(
                "• Observer: te suscribes directamente a un objeto emisor concreto.\n" +
                "• Event Bus / Mediator: emisor y oyentes hablan a través de un canal central sin conocerse entre sí.",
                infoStyle
            );

            GUILayout.Space(6);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "bus.Subscribe(OnSignalReceived);\n" +
                "bus.Publish(new PlaygroundBusSignal(...));",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void BuildBusScene()
        {
            _bus.Clear();

            if (_emitterCube != null)
            {
                Destroy(_emitterCube.gameObject);
                _emitterCube = null;
            }

            for (int i = 0; i < _receiverCubes.Count; i++)
            {
                if (_receiverCubes[i] != null)
                {
                    Destroy(_receiverCubes[i].gameObject);
                }
            }
            _receiverCubes.Clear();
            _receiverHandlers.Clear();

            GameObject emitterGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            emitterGo.name = "BusEmitterCube";
            emitterGo.transform.SetParent(transform, worldPositionStays: true);
            emitterGo.transform.localScale = Vector3.one * 1.05f;
            emitterGo.transform.position = emitterPosition;
            _emitterCube = emitterGo.transform;
            SetCubeColor(_emitterCube, new Color(0.95f, 0.52f, 0.12f));

            for (int i = 0; i < ReceiverCount; i++)
            {
                int index = i;
                Vector3 pos = GetReceiverBasePosition(index);

                GameObject recGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                recGo.name = $"BusReceiverCube_{index + 1}";
                recGo.transform.SetParent(transform, worldPositionStays: true);
                recGo.transform.localScale = Vector3.one;
                recGo.transform.position = pos;
                Transform recTransform = recGo.transform;
                _receiverCubes.Add(recTransform);

                Action<PlaygroundBusSignal> handler = signal => ApplySignalToReceiver(index, recTransform, signal);
                _receiverHandlers.Add(handler);
                _bus.Subscribe(handler);
            }

            _thirdReceiverSubscribed = true;
            _lastSignalName = "Ninguna";
            ResetReceiversVisuals();
        }

        private Vector3 GetReceiverBasePosition(int index)
        {
            return new Vector3(receiversStartX + index * receiversSpacingX, 0.5f, 0f);
        }

        private void PublishAlertSignal()
        {
            _lastSignalName = "Alerta";
            SetCubeColor(_emitterCube, new Color(0.95f, 0.25f, 0.20f));

            PlaygroundBusSignal signal = new PlaygroundBusSignal(
                BusSignalType.Alert,
                "Emisor",
                new Color(0.95f, 0.35f, 0.20f),
                liftHeight: 0.45f,
                scaleMultiplier: 1.0f
            );

            _bus.Publish(signal);
            _lastActionLog = $"Señal 'Alerta' publicada en el bus a {_bus.SubscriberCount} suscriptor(es).";
        }

        private void PublishPulseSignal()
        {
            _lastSignalName = "Pulso";
            SetCubeColor(_emitterCube, Color.green);

            PlaygroundBusSignal signal = new PlaygroundBusSignal(
                BusSignalType.Pulse,
                "Emisor",
                Color.green,
                liftHeight: 0.15f,
                scaleMultiplier: 1.25f
            );

            _bus.Publish(signal);
            _lastActionLog = $"Señal 'Pulso' publicada en el bus a {_bus.SubscriberCount} suscriptor(es).";
        }

        private void ApplySignalToReceiver(int index, Transform receiver, PlaygroundBusSignal signal)
        {
            if (receiver == null) return;

            Vector3 basePos = GetReceiverBasePosition(index);
            float scaledSize = signal.ScaleMultiplier;
            receiver.localScale = Vector3.one * scaledSize;
            receiver.position = new Vector3(basePos.x, scaledSize * 0.5f + signal.LiftHeight, basePos.z);
            SetCubeColor(receiver, signal.HighlightColor);
        }

        private void ToggleThirdReceiver()
        {
            if (_receiverHandlers.Count < ReceiverCount) return;

            Action<PlaygroundBusSignal> thirdHandler = _receiverHandlers[ReceiverCount - 1];
            if (_thirdReceiverSubscribed)
            {
                _bus.Unsubscribe(thirdHandler);
                _thirdReceiverSubscribed = false;
                if (_receiverCubes.Count >= ReceiverCount && _receiverCubes[ReceiverCount - 1] != null)
                {
                    Vector3 basePos = GetReceiverBasePosition(ReceiverCount - 1);
                    _receiverCubes[ReceiverCount - 1].localScale = Vector3.one * 0.85f;
                    _receiverCubes[ReceiverCount - 1].position = new Vector3(basePos.x, 0.425f, basePos.z);
                    SetCubeColor(_receiverCubes[ReceiverCount - 1], new Color(0.35f, 0.38f, 0.44f));
                }
                _lastActionLog = $"Receptor #3 desuscrito del bus (activos: {_bus.SubscriberCount}/{ReceiverCount}).";
            }
            else
            {
                _bus.Subscribe(thirdHandler);
                _thirdReceiverSubscribed = true;
                if (_receiverCubes.Count >= ReceiverCount && _receiverCubes[ReceiverCount - 1] != null)
                {
                    Vector3 basePos = GetReceiverBasePosition(ReceiverCount - 1);
                    _receiverCubes[ReceiverCount - 1].localScale = Vector3.one;
                    _receiverCubes[ReceiverCount - 1].position = basePos;
                    SetCubeColor(_receiverCubes[ReceiverCount - 1], Color.cyan);
                }
                _lastActionLog = $"Receptor #3 suscrito de nuevo al bus (activos: {_bus.SubscriberCount}/{ReceiverCount}).";
            }
        }

        private void ResetReceiversVisuals()
        {
            for (int i = 0; i < _receiverCubes.Count; i++)
            {
                if (_receiverCubes[i] == null) continue;
                Vector3 basePos = GetReceiverBasePosition(i);
                _receiverCubes[i].localScale = Vector3.one;
                _receiverCubes[i].position = basePos;
                SetCubeColor(_receiverCubes[i], Color.cyan);
            }
        }

        private void ResetBusDemo()
        {
            BuildBusScene();
            _lastActionLog = "Event Bus reiniciado con los 3 receptores suscritos.";
        }

        private void SetCubeColor(Transform target, Color color)
        {
            if (target == null || _propBlock == null) return;
            Renderer rend = target.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}