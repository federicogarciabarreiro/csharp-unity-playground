// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class SingletonWrapperDemo : MonoBehaviour
    {
        private const int GridColumns = 3;
        private const int GridRows = 3;
        private const int MaxGridSlots = GridColumns * GridRows;

        [Header("Configuración de la grilla 3x3")]
        [SerializeField] private Vector3 gridCenter = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float cellSpacing = 1.6f;

        private readonly List<Transform> _cubes = new List<Transform>();
        private ScoreServiceSingleton _service;
        private Transform _serviceCapsule;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: servicio único activo. Pulsa [S] para sumar o [D] para probar duplicado.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupScene();
            RefreshVisuals();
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
                if (keyboard.sKey.wasPressedThisFrame)
                {
                    AddScoreStep();
                }

                if (keyboard.dKey.wasPressedThisFrame)
                {
                    TestDuplicateInstance();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Singleton Wrapper", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sumar [S]", buttonStyle, GUILayout.Height(42)))
            {
                AddScoreStep();
            }

            if (GUILayout.Button("Duplicado [D]", buttonStyle, GUILayout.Height(42)))
            {
                TestDuplicateInstance();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(42)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado del servicio", titleStyle);
            int score = ScoreServiceSingleton.Instance != null ? ScoreServiceSingleton.Instance.Score : 0;
            int blocked = _service != null ? _service.BlockedDuplicatesCount : 0;
            GUILayout.Label($"• Puntos: {score} | Duplicados bloqueados: {blocked}", infoStyle);
            GUILayout.Label("• Cápsula amarilla: Servicio único | Cubos verdes: Puntos activos", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Cada gestor acaba repitiendo la comprobación para evitar que haya dos instancias activas.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "La clase base concentra el acceso a la instancia y descarta duplicados.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace el wrapper?", titleStyle);
            GUILayout.Label(
                "• Instance: expone la única instancia activa de forma centralizada.\n" +
                "• Awake / OnDestroy: bloquea duplicados y limpia la referencia al destruirse.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "public class ScoreService : SingletonWrapper<ScoreService> { }\n" +
                "int total = ScoreService.Instance.AddPoints(1);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            ClearSceneEntities();

            GameObject serviceGo = new GameObject("ScoreService_Singleton");
            serviceGo.transform.SetParent(transform, worldPositionStays: true);
            serviceGo.transform.position = gridCenter + new Vector3(0f, 1.35f, 0f);
            _service = serviceGo.AddComponent<ScoreServiceSingleton>();

            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "SingletonCapsule";
            capsule.transform.SetParent(serviceGo.transform, worldPositionStays: false);
            capsule.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
            _serviceCapsule = capsule.transform;

            for (int i = 0; i < MaxGridSlots; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"SlotCube_{i + 1}";
                cube.transform.SetParent(transform, worldPositionStays: true);
                cube.transform.position = GetSlotWorldPosition(i);
                _cubes.Add(cube.transform);
            }
        }

        private void AddScoreStep()
        {
            if (ScoreServiceSingleton.Instance == null) return;

            int newScore = ScoreServiceSingleton.Instance.AddPoints(1);
            int activeCubes = Mathf.Min(newScore, _cubes.Count);
            _lastActionLog = $"Puntos: {newScore} ({activeCubes}/{_cubes.Count} cubos activos en grilla).";
        }

        private void TestDuplicateInstance()
        {
            if (_service == null) return;

            GameObject duplicateGo = new GameObject("Duplicate_ScoreService_Test");
            duplicateGo.transform.SetParent(transform, worldPositionStays: true);
            duplicateGo.AddComponent<ScoreServiceSingleton>();

            _lastActionLog = $"Intento de duplicado bloqueado por SingletonWrapper (total: {_service.BlockedDuplicatesCount}).";
        }

        private void ResetDemo()
        {
            if (ScoreServiceSingleton.Instance != null)
            {
                ScoreServiceSingleton.Instance.ResetScore();
            }

            _lastActionLog = "Contador reiniciado a 0. La instancia única sigue intacta.";
        }

        private void RefreshVisuals()
        {
            if (_serviceCapsule != null)
            {
                SetRendererColor(_serviceCapsule, Color.yellow);
            }

            int score = ScoreServiceSingleton.Instance != null ? ScoreServiceSingleton.Instance.Score : 0;
            int litCount = score > 0 ? ((score - 1) % _cubes.Count) + 1 : 0;

            for (int i = 0; i < _cubes.Count; i++)
            {
                Transform cube = _cubes[i];
                if (cube == null) continue;
                SetRendererColor(cube, i < litCount ? Color.green : Color.cyan);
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

        private void ClearSceneEntities()
        {
            if (_service != null)
            {
                Destroy(_service.gameObject);
                _service = null;
                _serviceCapsule = null;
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