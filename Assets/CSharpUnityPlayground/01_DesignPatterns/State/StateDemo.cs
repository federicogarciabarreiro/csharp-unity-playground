// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class StateDemo : MonoBehaviour
    {
        [Header("Posición base del cubo")]
        [SerializeField] private Vector3 cubeOrigin = new Vector3(0f, 0.5f, 0f);

        private Transform _cube;
        private CubeStateContext _context;

        private IPlaygroundState _idleState;
        private IPlaygroundState _patrolState;
        private IPlaygroundState _alertState;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: estado Idle activo. Pulsa [1] Idle, [2] Patrol o [3] Alert.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();

            _idleState = new IdleCubeState();
            _patrolState = new PatrolCubeState();
            _alertState = new AlertCubeState();

            ResetDemo();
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
                    ChangeState(_idleState);
                }

                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    ChangeState(_patrolState);
                }

                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                {
                    ChangeState(_alertState);
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
                }
            }

            _context?.Tick(Time.deltaTime);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "State", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Idle [1]", buttonStyle, GUILayout.Height(40)))
            {
                ChangeState(_idleState);
            }

            if (GUILayout.Button("Patrol [2]", buttonStyle, GUILayout.Height(40)))
            {
                ChangeState(_patrolState);
            }

            if (GUILayout.Button("Alert [3]", buttonStyle, GUILayout.Height(40)))
            {
                ChangeState(_alertState);
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(40)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Máquina de estados", titleStyle);
            string stateLabel = _context?.CurrentState != null ? _context.CurrentState.StateName : "Idle";
            float elapsed = _context != null ? _context.StateTime : 0f;
            GUILayout.Label($"• Estado actual: {stateLabel} | Tiempo en estado: {elapsed:F1}s", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Cuando cada modo tiene sus propios condicionales, es fácil mezclar lo que debería hacer un estado con otro.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Cada estado se ocupa de entrar, actualizarse y salir; el contexto gestiona los cambios.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• Idle / Patrol / Alert: definen cómo entra, actúa y sale el cubo en cada estado.\n" +
                "• CubeStateContext: ejecuta la transición limpia entre el estado anterior y el nuevo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "context.SetState(new PatrolCubeState());\n" +
                "context.Tick(Time.deltaTime);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void ChangeState(IPlaygroundState nextState)
        {
            if (_context == null || nextState == null) return;
            string previousName = _context.CurrentState != null ? _context.CurrentState.StateName : "Ninguno";
            _context.SetState(nextState);
            _lastActionLog = $"Transición {previousName} -> {nextState.StateName}.";
        }

        private void ResetDemo()
        {
            if (_cube != null)
            {
                Destroy(_cube.gameObject);
                _cube = null;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "StateCube";
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = Vector3.one;
            go.transform.position = cubeOrigin;
            _cube = go.transform;

            _context = new CubeStateContext(_cube, cubeOrigin, floorY: 0.5f, _propBlock);
            _context.SetState(_idleState);
            _lastActionLog = "Escena reiniciada en estado Idle.";
        }
    }
}