// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class FacadeDemo : MonoBehaviour
    {
        [Header("Posiciones base de los cubos")]
        [SerializeField] private Vector3 centerBasePosition = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private Vector3 leftBasePosition = new Vector3(-2.1f, 0.4f, 0f);
        [SerializeField] private Vector3 rightBasePosition = new Vector3(2.1f, 0.4f, 0f);

        private readonly List<Transform> _spawnedCubes = new List<Transform>();
        private SceneEnvironmentFacade _facade;
        private MaterialPropertyBlock _propBlock;

        private string _lastActionLog = "Listo: pulsa [1] Modo Enfoque, [2] Modo Dispersión o [Space] para reiniciar.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            BuildSceneAndFacade();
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
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                {
                    TriggerFocusMode();
                }

                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    TriggerSpreadMode();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    TriggerReset();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Facade", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Enfoque [1]", buttonStyle, GUILayout.Height(40)))
            {
                TriggerFocusMode();
            }

            if (GUILayout.Button("Dispersión [2]", buttonStyle, GUILayout.Height(40)))
            {
                TriggerSpreadMode();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(40)))
            {
                TriggerReset();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Orquestación vía Facade", titleStyle);
            string preset = _facade != null ? _facade.ActivePresetName : "Inicial";
            GUILayout.Label($"• Preset activo: {preset} | Subsistemas: 3 (Motion, Scale, Lighting)", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Un botón que coordina movimiento, escala e iluminación acaba conociendo demasiados detalles.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "La fachada recibe una orden y llama a los sistemas que hacen falta.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• Motion / Scale / Lighting: subsistemas independientes de posición, tamaño y color/luz.\n" +
                "• SceneEnvironmentFacade: agrupa las operaciones en presets simples para el cliente.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "facade.ActivateFocusMode();\n" +
                "facade.ResetAll();",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void BuildSceneAndFacade()
        {
            foreach (Transform t in _spawnedCubes)
            {
                if (t != null) Destroy(t.gameObject);
            }
            _spawnedCubes.Clear();

            Transform center = CreateCube("FacadeCenterCube", centerBasePosition, Vector3.one);
            Transform left = CreateCube("FacadeLeftCube", leftBasePosition, Vector3.one * 0.8f);
            Transform right = CreateCube("FacadeRightCube", rightBasePosition, Vector3.one * 0.8f);

            _spawnedCubes.Add(center);
            _spawnedCubes.Add(left);
            _spawnedCubes.Add(right);

            Light dirLight = FindFirstObjectByType<Light>();

            var motion = new CubeMotionSubsystem(
                center, left, right,
                centerBasePosition, leftBasePosition, rightBasePosition
            );
            var scale = new CubeScaleSubsystem(center, left, right);
            var lighting = new CubeLightingSubsystem(
                center.GetComponent<Renderer>(),
                left.GetComponent<Renderer>(),
                right.GetComponent<Renderer>(),
                dirLight,
                _propBlock
            );

            _facade = new SceneEnvironmentFacade(motion, lighting, scale);
            _facade.ResetAll();
        }

        private Transform CreateCube(string cubeName, Vector3 pos, Vector3 localScale)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = cubeName;
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.position = pos;
            go.transform.localScale = localScale;
            return go.transform;
        }

        private void TriggerFocusMode()
        {
            _facade?.ActivateFocusMode();
            _lastActionLog = "Facade.ActivateFocusMode() ejecutado sobre Motion, Scale y Lighting.";
        }

        private void TriggerSpreadMode()
        {
            _facade?.ActivateSpreadMode();
            _lastActionLog = "Facade.ActivateSpreadMode() ejecutado sobre Motion, Scale y Lighting.";
        }

        private void TriggerReset()
        {
            _facade?.ResetAll();
            _lastActionLog = "Facade.ResetAll() restauró todos los subsistemas.";
        }
    }
}