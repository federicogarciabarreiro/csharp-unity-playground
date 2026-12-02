// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class DecoratorDemo : MonoBehaviour
    {
        [Header("Posición base del cubo")]
        [SerializeField] private Vector3 cubeOrigin = new Vector3(0f, 0.5f, 0f);

        private Transform _cubeTransform;
        private IStatNode _currentNode;

        private int _shieldsCount;
        private int _boostsCount;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: Cubo Base. Pulsa [E] para Escudo o [B] para Boost.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupScene();
            ApplyDecoratorVisuals();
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
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    AddShield();
                }

                if (keyboard.bKey.wasPressedThisFrame)
                {
                    AddBoost();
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
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Decorator", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Escudo [E]", buttonStyle, GUILayout.Height(42)))
            {
                AddShield();
            }

            if (GUILayout.Button("Boost [B]", buttonStyle, GUILayout.Height(42)))
            {
                AddBoost();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(42)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado actual", titleStyle);
            string desc = _currentNode != null ? _currentNode.Describe() : "Cubo Base";
            float power = _currentNode != null ? _currentNode.GetPower() : 10f;
            float scale = _currentNode != null ? _currentNode.GetScaleMultiplier() : 1f;

            GUILayout.Label($"• Cadena: {desc}", infoStyle);
            GUILayout.Label($"• Poder: {power:F1} | Escala: {scale:F2}x (Escudos: {_shieldsCount}, Boosts: {_boostsCount})", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si cada combinación de escudo y boost necesita una subclase, pronto hay demasiadas variantes que mantener.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Los decoradores añaden mejoras al objeto en tiempo de ejecución sin crear una clase para cada combinación.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• BaseCubeNode: define el cubo base sin modificadores.\n" +
                "• ShieldDecorator / BoostDecorator: añaden poder y escala envolviendo al nodo anterior.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "IStatNode nodo = new BaseCubeNode(10f);\n" +
                "nodo = new ShieldDecorator(nodo);\n" +
                "nodo = new BoostDecorator(nodo);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupScene()
        {
            if (_cubeTransform != null)
            {
                Destroy(_cubeTransform.gameObject);
                _cubeTransform = null;
            }

            _shieldsCount = 0;
            _boostsCount = 0;
            _currentNode = new BaseCubeNode(10f);

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "DecoratedCube";
            cube.transform.SetParent(transform, worldPositionStays: true);
            cube.transform.position = cubeOrigin;
            _cubeTransform = cube.transform;
        }

        private void AddShield()
        {
            if (_currentNode == null) _currentNode = new BaseCubeNode(10f);
            _currentNode = new ShieldDecorator(_currentNode);
            _shieldsCount++;
            ApplyDecoratorVisuals();
            _lastActionLog = $"Aplicado Escudo -> {_currentNode.Describe()} (Poder: {_currentNode.GetPower():F1}).";
        }

        private void AddBoost()
        {
            if (_currentNode == null) _currentNode = new BaseCubeNode(10f);
            _currentNode = new BoostDecorator(_currentNode);
            _boostsCount++;
            ApplyDecoratorVisuals();
            _lastActionLog = $"Aplicado Boost -> {_currentNode.Describe()} (Poder: {_currentNode.GetPower():F1}).";
        }

        private void ResetDemo()
        {
            SetupScene();
            ApplyDecoratorVisuals();
            _lastActionLog = "Reiniciado a Cubo Base (Poder: 10.0, Escala: 1.00x).";
        }

        private void ApplyDecoratorVisuals()
        {
            if (_cubeTransform == null || _currentNode == null) return;

            float scale = _currentNode.GetScaleMultiplier();
            _cubeTransform.localScale = Vector3.one * scale;
            _cubeTransform.position = new Vector3(cubeOrigin.x, scale * 0.5f, cubeOrigin.z);

            Color color = Color.cyan;
            if (_shieldsCount > 0 && _boostsCount > 0)
                color = Color.green;
            else if (_shieldsCount > 0)
                color = new Color(0.25f, 0.75f, 1.0f);
            else if (_boostsCount > 0)
                color = Color.yellow;

            Renderer rend = _cubeTransform.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", color);
                _propBlock.SetColor("_Color", color);
                rend.SetPropertyBlock(_propBlock);
            }
        }
    }
}