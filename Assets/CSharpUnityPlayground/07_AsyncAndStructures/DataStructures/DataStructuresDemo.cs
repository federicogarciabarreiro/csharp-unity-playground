// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.AsyncAndStructures;

namespace CSharpUnityPlayground.AsyncAndStructures.Demos
{
    public class DataStructuresDemo : MonoBehaviour
    {
        private sealed class SlotEntry
        {
            public GameObject Node;
            public int SlotIndex;
            public string Id;
        }

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;

        private const float QueueZ = -1.1f;
        private const float StackZ = 1.1f;
        private const float StartX = -1.7f;
        private const float StepX = 0.42f;
        private const int MaxSlots = 5;

        private readonly StructureCollectionHub _hub = new StructureCollectionHub();
        private readonly List<SlotEntry> _queueEntries = new List<SlotEntry>();
        private readonly List<SlotEntry> _stackEntries = new List<SlotEntry>();

        private MaterialPropertyBlock _propBlock;
        private int _ticketSeq;
        private int _stackSeq;
        private string _lastRemovedQueue = "-";
        private string _lastRemovedStack = "-";
        private string _lastActionLog = "FIFO saca el de la izquierda sin reacomodar; LIFO saca el último sin reacomodar.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateZoneMarkers();
            ResetSimulation();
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

        private void CreateZoneMarkers()
        {
            float laneWidth = (MaxSlots - 1) * StepX + 0.48f;
            float laneCenterX = StartX + ((MaxSlots - 1) * StepX) * 0.5f;

            GameObject qLane = CreateBox("Queue_Horizontal_Lane", new Vector3(laneWidth, 0.10f, 0.50f), new Color(0.20f, 0.85f, 0.42f));
            qLane.transform.position = new Vector3(laneCenterX, 0.05f, QueueZ);

            GameObject qOutGate = CreateBox("Queue_Left_Exit", new Vector3(0.14f, 0.16f, 0.54f), new Color(0.92f, 0.28f, 0.28f));
            qOutGate.transform.position = new Vector3(StartX - 0.28f, 0.08f, QueueZ);

            GameObject sLane = CreateBox("Stack_Horizontal_Lane", new Vector3(laneWidth, 0.10f, 0.50f), new Color(0.95f, 0.68f, 0.18f));
            sLane.transform.position = new Vector3(laneCenterX, 0.05f, StackZ);

            GameObject sOutGate = CreateBox("Stack_Right_Exit", new Vector3(0.14f, 0.16f, 0.54f), new Color(0.92f, 0.28f, 0.28f));
            sOutGate.transform.position = new Vector3(StartX + (MaxSlots - 1) * StepX + 0.28f, 0.08f, StackZ);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.qKey.wasPressedThisFrame)
                {
                    EnqueueItem();
                }
                else if (keyboard.eKey.wasPressedThisFrame)
                {
                    DequeueItem();
                }
                else if (keyboard.sKey.wasPressedThisFrame)
                {
                    PushItem();
                }
                else if (keyboard.uKey.wasPressedThisFrame)
                {
                    PopItem();
                }
                else if (keyboard.kKey.wasPressedThisFrame)
                {
                    PeekItem();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }
        }

        private void EnqueueItem()
        {
            int freeSlot = FindFirstFreeSlot(_queueEntries);
            if (freeSlot < 0)
            {
                _lastActionLog = $"Queue sin huecos libres (máx. {MaxSlots}). Haz Dequeue [E].";
                return;
            }

            _ticketSeq++;
            string id = $"Q-{_ticketSeq}";
            _hub.EnqueueTicket(id);

            GameObject node = CreateBox($"QNode_{id}", Vector3.one * 0.30f, Color.cyan);
            node.transform.position = GetSlotPosition(freeSlot, QueueZ);

            _queueEntries.Add(new SlotEntry
            {
                Node = node,
                SlotIndex = freeSlot,
                Id = id
            });

            _lastActionLog = $"Enqueue({id}) ocupa hueco {freeSlot + 1}/{MaxSlots}.";
        }

        private void DequeueItem()
        {
            if (!_hub.TryDequeueTicket(out string removed))
            {
                _lastActionLog = "Queue vacía.";
                return;
            }

            if (_queueEntries.Count > 0)
            {
                int leftmostIndex = 0;
                for (int i = 1; i < _queueEntries.Count; i++)
                {
                    if (_queueEntries[i].SlotIndex < _queueEntries[leftmostIndex].SlotIndex)
                    {
                        leftmostIndex = i;
                    }
                }

                SlotEntry oldestLeft = _queueEntries[leftmostIndex];
                _queueEntries.RemoveAt(leftmostIndex);
                if (oldestLeft.Node != null)
                {
                    Destroy(oldestLeft.Node);
                }

                _lastRemovedQueue = oldestLeft.Id ?? removed;
                _lastActionLog = $"Dequeue() sacó {_lastRemovedQueue} de la izquierda (hueco {oldestLeft.SlotIndex + 1} libre, sin reacomodar).";
            }
        }

        private void PushItem()
        {
            int freeSlot = FindFirstFreeSlot(_stackEntries);
            if (freeSlot < 0)
            {
                _lastActionLog = $"Stack sin huecos libres (máx. {MaxSlots}). Haz Pop [U].";
                return;
            }

            _stackSeq++;
            string id = $"S-{_stackSeq}";
            _hub.PushAction(id);

            GameObject node = CreateBox($"SNode_{id}", Vector3.one * 0.30f, new Color(0.75f, 0.35f, 0.95f));
            node.transform.position = GetSlotPosition(freeSlot, StackZ);

            _stackEntries.Add(new SlotEntry
            {
                Node = node,
                SlotIndex = freeSlot,
                Id = id
            });

            _lastActionLog = $"Push({id}) ocupa hueco {freeSlot + 1}/{MaxSlots}.";
        }

        private void PopItem()
        {
            if (!_hub.TryPopAction(out string popped))
            {
                _lastActionLog = "Stack vacía.";
                return;
            }

            if (_stackEntries.Count > 0)
            {
                int topEntryIndex = _stackEntries.Count - 1;
                SlotEntry topEntry = _stackEntries[topEntryIndex];
                _stackEntries.RemoveAt(topEntryIndex);
                if (topEntry.Node != null)
                {
                    Destroy(topEntry.Node);
                }

                _lastRemovedStack = topEntry.Id ?? popped;
                _lastActionLog = $"Pop() sacó {_lastRemovedStack} (hueco {topEntry.SlotIndex + 1} libre, sin reacomodar).";
            }
        }

        private void PeekItem()
        {
            if (!_hub.TryPeekAction(out string topItem))
            {
                _lastActionLog = "Peek(): Stack vacía.";
                return;
            }

            _lastActionLog = $"Peek(): el tope actual es {topItem} (permanece en el Stack sin quitarse).";
        }

        private static int FindFirstFreeSlot(List<SlotEntry> entries)
        {
            for (int slot = 0; slot < MaxSlots; slot++)
            {
                bool occupied = false;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].SlotIndex == slot)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (!occupied)
                {
                    return slot;
                }
            }
            return -1;
        }

        private Vector3 GetSlotPosition(int slotIndex, float zPos)
        {
            float x = Mathf.Clamp(StartX + slotIndex * StepX, -arenaHalfExtent, arenaHalfExtent);
            return new Vector3(x, 0.24f, zPos);
        }

        private void ResetSimulation()
        {
            for (int i = 0; i < _queueEntries.Count; i++)
            {
                if (_queueEntries[i].Node != null) Destroy(_queueEntries[i].Node);
            }
            _queueEntries.Clear();

            for (int i = 0; i < _stackEntries.Count; i++)
            {
                if (_stackEntries[i].Node != null) Destroy(_stackEntries[i].Node);
            }
            _stackEntries.Clear();

            _hub.Clear();
            _ticketSeq = 0;
            _stackSeq = 0;
            _lastRemovedQueue = "-";
            _lastRemovedStack = "-";
            _lastActionLog = "Reiniciado. Prueba Enqueue [Q], Dequeue [E], Push [S], Pop [U] y Peek [K].";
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

            string peekPreview = _hub.TryPeekAction(out string top) ? top : "Vacío";

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Queue y Stack en Horizontal", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Enqueue [Q]", buttonStyle, GUILayout.Height(36)))
            {
                EnqueueItem();
            }

            if (GUILayout.Button("Dequeue [E]", buttonStyle, GUILayout.Height(36)))
            {
                DequeueItem();
            }

            if (GUILayout.Button("Push [S]", buttonStyle, GUILayout.Height(36)))
            {
                PushItem();
            }

            if (GUILayout.Button("Pop [U]", buttonStyle, GUILayout.Height(36)))
            {
                PopItem();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Peek [K]", buttonStyle, GUILayout.Height(34)))
            {
                PeekItem();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(34)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Estado", titleStyle);
            GUILayout.Label(
                $"• Queue: {_hub.QueueCount}/{MaxSlots} (sale izq: {_lastRemovedQueue}) | Stack: {_hub.StackCount}/{MaxSlots} (sale: {_lastRemovedStack}) | Peek: {peekPreview}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Una cola saca primero lo que llegó antes; una pila devuelve antes lo último que guardaste. Si eliges mal, cambia el orden.",
                infoStyle
            );

            GUILayout.Space(6);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Queue atiende por orden de llegada; Stack devuelve primero lo último añadido. Peek permite consultar el siguiente elemento sin quitarlo.",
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