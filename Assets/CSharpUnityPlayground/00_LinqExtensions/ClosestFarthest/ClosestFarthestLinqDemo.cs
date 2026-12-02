// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.LinqExtensions;

namespace CSharpUnityPlayground.LinqExtensions.Demos
{
    public class ClosestFarthestLinqDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;
        private const int MaxGridSlots = GridColumns * GridRows;

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;

        private readonly List<Transform> _candidateCubes = new List<Transform>();
        private Transform _originCapsule;
        private int _originSlotIndex = 4; // Centro de la grilla 3x3

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: cápsula en el centro (slot 4). Pulsa [M] para moverla.";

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
                if (keyboard.mKey.wasPressedThisFrame)
                {
                    MoveOriginToNextSlot();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "GetClosestTo / GetFarthestFrom", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mover origen [M]", buttonStyle, GUILayout.Height(42)))
            {
                MoveOriginToNextSlot();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(42)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Grilla 3x3", titleStyle);
            GUILayout.Label($"• Cápsula origen en celda: {_originSlotIndex} | Candidatos: {_candidateCubes.Count}", infoStyle);
            GUILayout.Label("• Leyenda: Amarillo = Origen | Verde = Más cerca | Rojo = Más lejos", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si varios sistemas necesitan el objetivo más cercano o más lejano, acabarás repitiendo la misma búsqueda.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Las extensiones permiten reutilizar esa búsqueda y comparar distancias sin calcular la distancia exacta.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada operador?", titleStyle);
            GUILayout.Label(
                "• GetClosestTo devuelve el candidato más cercano al origen.\n" +
                "• GetFarthestFrom devuelve el más lejano.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var masCerca = objetivos.GetClosestTo(origen, t => t.position);\n" +
                "var masLejos = objetivos.GetFarthestFrom(origen, t => t.position);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            ClearEntities();

            _originSlotIndex = 4;

            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "OriginCapsule";
            capsule.transform.SetParent(transform, worldPositionStays: true);
            capsule.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            capsule.transform.position = GetSlotWorldPosition(_originSlotIndex) + Vector3.up * 0.25f;
            _originCapsule = capsule.transform;

            int candidateNumber = 1;
            for (int slot = 0; slot < MaxGridSlots; slot++)
            {
                if (slot == _originSlotIndex) continue;

                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"TargetCube_{candidateNumber++}";
                cube.transform.SetParent(transform, worldPositionStays: true);
                cube.transform.position = GetSlotWorldPosition(slot);
                _candidateCubes.Add(cube.transform);
            }
        }

        private void MoveOriginToNextSlot()
        {
            _originSlotIndex = (_originSlotIndex + 1) % MaxGridSlots;
            if (_originCapsule != null)
            {
                _originCapsule.position = GetSlotWorldPosition(_originSlotIndex) + Vector3.up * 0.25f;
            }

            // Reubica cubos si alguno coincide con el nuevo slot de la cápsula
            int nextFreeSlot = 0;
            HashSet<int> usedSlots = new HashSet<int> { _originSlotIndex };

            foreach (Transform cube in _candidateCubes)
            {
                if (cube == null) continue;
                int currentSlot = FindClosestSlot(cube.position);
                if (usedSlots.Contains(currentSlot))
                {
                    while (usedSlots.Contains(nextFreeSlot)) nextFreeSlot++;
                    cube.position = GetSlotWorldPosition(nextFreeSlot);
                    usedSlots.Add(nextFreeSlot);
                }
                else
                {
                    usedSlots.Add(currentSlot);
                }
            }

            EvaluateAndColor();
            _lastActionLog = $"Origen movido a celda {_originSlotIndex}.";
        }

        private void ResetDemo()
        {
            SetupScene();
            EvaluateAndColor();
            _lastActionLog = "Escena reiniciada con la cápsula en el centro (celda 4).";
        }

        private void EvaluateAndColor()
        {
            if (_originCapsule == null) return;

            Vector3 originPos = _originCapsule.position;

            Transform closest = _candidateCubes.GetClosestTo(originPos, t => t.position);
            Transform farthest = _candidateCubes.GetFarthestFrom(originPos, t => t.position);

            SetRendererColor(_originCapsule, Color.yellow);

            foreach (Transform cube in _candidateCubes)
            {
                if (cube == null) continue;

                if (cube == closest)
                {
                    SetRendererColor(cube, Color.green);
                }
                else if (cube == farthest)
                {
                    SetRendererColor(cube, new Color(0.95f, 0.25f, 0.20f));
                }
                else
                {
                    SetRendererColor(cube, Color.cyan);
                }
            }

            if (closest != null && farthest != null)
            {
                float dClosest = Vector3.Distance(originPos, closest.position);
                float dFarthest = Vector3.Distance(originPos, farthest.position);
                _lastActionLog = $"Cerca: {closest.name} ({dClosest:F1}m) | Lejos: {farthest.name} ({dFarthest:F1}m).";
            }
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
            if (_originCapsule != null)
            {
                Destroy(_originCapsule.gameObject);
                _originCapsule = null;
            }

            foreach (Transform cube in _candidateCubes)
            {
                if (cube != null) Destroy(cube.gameObject);
            }

            _candidateCubes.Clear();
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