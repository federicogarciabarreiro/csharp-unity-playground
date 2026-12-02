// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class BuilderDemo : MonoBehaviour
    {
        [Header("Posición base en la escena")]
        [SerializeField] private Vector3 baseCenter = new Vector3(0f, 0f, 0f);

        private readonly CubeSpecBuilder _builder = new CubeSpecBuilder();
        private GameObject _builtCube;
        private CubeBuildSpec _currentSpec;
        private int _buildCount;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: pulsa [1], [2] o [3] para construir una configuración paso a paso.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            BuildCompactPreset();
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
                    BuildCompactPreset();
                }

                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    BuildTallPreset();
                }

                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                {
                    BuildWideRotatedPreset();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Builder", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Compacto [1]", buttonStyle, GUILayout.Height(38)))
            {
                BuildCompactPreset();
            }

            if (GUILayout.Button("Torre [2]", buttonStyle, GUILayout.Height(38)))
            {
                BuildTallPreset();
            }

            if (GUILayout.Button("Ancho + Giro [3]", buttonStyle, GUILayout.Height(38)))
            {
                BuildWideRotatedPreset();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Construcción actual", titleStyle);
            string presetName = _currentSpec != null ? _currentSpec.PresetName : "Compacto";
            GUILayout.Label($"• Preset: {presetName} | Construcciones: {_buildCount}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Cuando un objeto tiene muchos datos de configuración, pasarlos todos juntos al constructor cuesta leer y mantener.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El builder deja nombrar cada decisión y crear la configuración al final con Build().",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• CubeSpecBuilder: encadena escala, altura, giro y color paso a paso.\n" +
                "• BuilderDemo: aplica la especificación construida sobre el cubo en escena.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var spec = builder.WithName(\"Torre\")\n" +
                "    .WithScale(new Vector3(0.85f, 1.75f, 0.85f)).Build();",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void BuildCompactPreset()
        {
            CubeBuildSpec spec = _builder
                .Reset()
                .WithName("Compacto")
                .WithScale(Vector3.one)
                .WithElevation(0.5f)
                .WithYaw(0f)
                .WithColor(Color.cyan)
                .Build();

            ApplySpecToScene(spec);
        }

        private void BuildTallPreset()
        {
            CubeBuildSpec spec = _builder
                .Reset()
                .WithName("Torre")
                .WithScale(new Vector3(0.85f, 1.75f, 0.85f))
                .WithElevation(0.875f)
                .WithYaw(25f)
                .WithColor(Color.green)
                .Build();

            ApplySpecToScene(spec);
        }

        private void BuildWideRotatedPreset()
        {
            CubeBuildSpec spec = _builder
                .Reset()
                .WithName("Ancho + Giro")
                .WithScale(new Vector3(1.75f, 0.7f, 1.75f))
                .WithElevation(0.35f)
                .WithYaw(45f)
                .WithColor(new Color(0.95f, 0.52f, 0.12f))
                .Build();

            ApplySpecToScene(spec);
        }

        private void ApplySpecToScene(CubeBuildSpec spec)
        {
            if (spec == null) return;

            if (_builtCube != null)
            {
                Destroy(_builtCube);
                _builtCube = null;
            }

            _currentSpec = spec;
            _buildCount++;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"BuiltCube_{spec.PresetName}";
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = spec.Scale;
            go.transform.rotation = Quaternion.Euler(0f, spec.YawDegrees, 0f);
            go.transform.position = new Vector3(baseCenter.x, spec.ElevationY, baseCenter.z);

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && _propBlock != null)
            {
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", spec.TintColor);
                _propBlock.SetColor("_Color", spec.TintColor);
                rend.SetPropertyBlock(_propBlock);
            }

            _builtCube = go;
            _lastActionLog = $"Construido '{spec.PresetName}' (#{_buildCount}) paso a paso con CubeSpecBuilder.";
        }

        private void ResetDemo()
        {
            _buildCount = 0;
            BuildCompactPreset();
            _buildCount = 1;
            _lastActionLog = "Escena reiniciada en preset 'Compacto'.";
        }
    }
}