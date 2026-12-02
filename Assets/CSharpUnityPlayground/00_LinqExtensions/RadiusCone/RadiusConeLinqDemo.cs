// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.LinqExtensions;

namespace CSharpUnityPlayground.LinqExtensions.Demos
{
    public class RadiusConeLinqDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;
        private const int MaxGridSlots = GridColumns * GridRows;

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;

        [Header("Parámetros de radio y cono")]
        [SerializeField] private float radius = 2.6f;
        [SerializeField] private float coneAngleDegrees = 95f;

        private readonly List<Transform> _cubes = new List<Transform>();
        private Transform _sensorCapsule;
        private Transform _forwardPointer;
        private int _sensorSlotIndex = 4;
        private float _yawAngle;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: cápsula en centro (celda 4). Pulsa [R] para girar o [M] para mover.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupScene();
            EvaluateAndColor();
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
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    RotateSensor(45f);
                }

                if (keyboard.mKey.wasPressedThisFrame)
                {
                    MoveSensorToNextSlot();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
                }
            }

            EvaluateAndColor();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "FilterInRadius / FilterInCone", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Girar [R]", buttonStyle, GUILayout.Height(42)))
            {
                RotateSensor(45f);
            }

            if (GUILayout.Button("Mover [M]", buttonStyle, GUILayout.Height(42)))
            {
                MoveSensorToNextSlot();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(42)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Grilla 3x3", titleStyle);
            GUILayout.Label($"• Radio: {radius:F1}m | Ángulo cono: {coneAngleDegrees:F0}° | Yaw: {_yawAngle:F0}°", infoStyle);
            GUILayout.Label("• Verde: en radio y cono | Naranja: solo en radio | Cian: fuera", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Para saber qué objetivos están cerca o delante del personaje, cada sistema puede acabar repitiendo las mismas comprobaciones.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Un filtro comprueba quién está dentro del radio y otro quién queda dentro del cono de visión.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada operador?", titleStyle);
            GUILayout.Label(
                "• FilterInRadius conserva los objetivos cercanos.\n" +
                "• FilterInCone conserva los que están delante del sensor.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var enRadio = objetivos.FilterInRadius(origen, radio, t => t.position);\n" +
                "var enCono = objetivos.FilterInCone(origen, frente, angulo, t => t.position, radio);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            ClearEntities();

            _sensorSlotIndex = 4;
            _yawAngle = 0f;

            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "SensorCapsule";
            capsule.transform.SetParent(transform, worldPositionStays: true);
            capsule.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            capsule.transform.position = GetSlotWorldPosition(_sensorSlotIndex) + Vector3.up * 0.25f;
            capsule.transform.rotation = Quaternion.Euler(0f, _yawAngle, 0f);
            _sensorCapsule = capsule.transform;

            // Indicador frontal pequeño para ver hacia dónde apunta el cono
            GameObject pointer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pointer.name = "ForwardIndicator";
            pointer.transform.SetParent(_sensorCapsule, worldPositionStays: false);
            pointer.transform.localScale = new Vector3(0.35f, 0.35f, 0.9f);
            pointer.transform.localPosition = new Vector3(0f, 0.2f, 0.65f);
            _forwardPointer = pointer.transform;

            int num = 1;
            for (int slot = 0; slot < MaxGridSlots; slot++)
            {
                if (slot == _sensorSlotIndex) continue;

                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"Cube_{num++}";
                cube.transform.SetParent(transform, worldPositionStays: true);
                cube.transform.position = GetSlotWorldPosition(slot);
                _cubes.Add(cube.transform);
            }
        }

        private void RotateSensor(float deltaYaw)
        {
            _yawAngle = (_yawAngle + deltaYaw) % 360f;
            if (_sensorCapsule != null)
            {
                _sensorCapsule.rotation = Quaternion.Euler(0f, _yawAngle, 0f);
            }

            EvaluateAndColor();
            _lastActionLog = $"Orientación actualizada a {_yawAngle:F0}°.";
        }

        private void MoveSensorToNextSlot()
        {
            _sensorSlotIndex = (_sensorSlotIndex + 1) % MaxGridSlots;
            if (_sensorCapsule != null)
            {
                _sensorCapsule.position = GetSlotWorldPosition(_sensorSlotIndex) + Vector3.up * 0.25f;
            }

            int nextFreeSlot = 0;
            HashSet<int> usedSlots = new HashSet<int> { _sensorSlotIndex };

            foreach (Transform cube in _cubes)
            {
                if (cube == null) continue;
                int slot = FindClosestSlot(cube.position);
                if (usedSlots.Contains(slot))
                {
                    while (usedSlots.Contains(nextFreeSlot)) nextFreeSlot++;
                    cube.position = GetSlotWorldPosition(nextFreeSlot);
                    usedSlots.Add(nextFreeSlot);
                }
                else
                {
                    usedSlots.Add(slot);
                }
            }

            EvaluateAndColor();
            _lastActionLog = $"Cápsula movida a celda {_sensorSlotIndex}.";
        }

        private void ResetDemo()
        {
            SetupScene();
            EvaluateAndColor();
            _lastActionLog = "Escena reiniciada con la cápsula en el centro (celda 4).";
        }

        private void EvaluateAndColor()
        {
            if (_sensorCapsule == null) return;

            Vector3 origin = _sensorCapsule.position;
            Vector3 forward = _sensorCapsule.forward;

            HashSet<Transform> inRadius = _cubes
                .FilterInRadius(origin, radius, t => t.position)
                .ToHashSet();

            HashSet<Transform> inCone = _cubes
                .FilterInCone(origin, forward, coneAngleDegrees, t => t.position, radius)
                .ToHashSet();

            SetRendererColor(_sensorCapsule, Color.yellow);
            if (_forwardPointer != null)
            {
                SetRendererColor(_forwardPointer, Color.white);
            }

            foreach (Transform cube in _cubes)
            {
                if (cube == null) continue;

                if (inCone.Contains(cube))
                {
                    SetRendererColor(cube, Color.green);
                }
                else if (inRadius.Contains(cube))
                {
                    SetRendererColor(cube, new Color(0.95f, 0.55f, 0.15f));
                }
                else
                {
                    SetRendererColor(cube, Color.cyan);
                }
            }

            _lastActionLog = $"En cono: {inCone.Count} (verde) | Solo en radio: {inRadius.Count - inCone.Count} (naranja).";
        }

        private int FindClosestSlot(Vector3 worldPos)
        {
            int bestSlot = 0;
            float bestDistSqr = float.MaxValue;

            for (int i = 0; i < MaxGridSlots; i++)
            {
                float distSqr = (GetSlotWorldPosition(i) - worldPos).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestSlot = i;
                }
            }

            return bestSlot;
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

        private void ClearEntities()
        {
            if (_sensorCapsule != null)
            {
                Destroy(_sensorCapsule.gameObject);
                _sensorCapsule = null;
            }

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