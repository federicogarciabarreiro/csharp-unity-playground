// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace CSharpUnityPlayground.Core
{
    public class PlaygroundNavigator : MonoBehaviour
    {
        [Header("Escena principal")]
        [SerializeField] private string mainMenuSceneName = "Scene_00_MainMenu";

        [Header("Botón de retorno en escenas secundarias")]
        [SerializeField] private bool showBackToMenuButton = true;
        [SerializeField] private string backButtonLabel = "Menú Principal";

        private readonly SceneLoaderService _sceneLoader = new SceneLoaderService();
        private string _statusMessage = string.Empty;
        private Texture2D _panelBgTex;

        private void Awake()
        {
            _panelBgTex = new Texture2D(1, 1);
            _panelBgTex.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.14f, 0.96f));
            _panelBgTex.Apply();
        }

        private void OnDestroy()
        {
            if (_panelBgTex != null)
            {
                Destroy(_panelBgTex);
            }
        }

        private void OnGUI()
        {
            if (!showBackToMenuButton) return;
            if (SceneManager.GetActiveScene().name == mainMenuSceneName) return;

            GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelBgTex, textColor = Color.white }
            };

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            const float width = 186f;
            const float height = 42f;
            float x = Screen.width - width - 18f;
            const float y = 18f;

            GUI.Box(new Rect(x - 4f, y - 4f, width + 8f, height + 8f), GUIContent.none, boxStyle);

            if (GUI.Button(new Rect(x, y, width, height), backButtonLabel, buttonStyle))
            {
                LoadMainMenu();
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                GUIStyle warnStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.86f, 0.88f, 0.92f) },
                    alignment = TextAnchor.MiddleRight
                };

                GUI.Box(new Rect(x - 274f, y - 4f, 266f, height + 8f), GUIContent.none, boxStyle);
                GUI.Label(new Rect(x - 266f, y, 250f, height), _statusMessage, warnStyle);
            }
        }

        public void LoadMainMenu()
        {
            LoadSceneSafe(mainMenuSceneName);
        }

        public void LoadSceneSafe(string sceneName, bool additive = false)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                _statusMessage = "Nombre de escena vacío.";
                return;
            }

            int buildIndex = SceneUtility.GetBuildIndexByScenePath(sceneName);
            if (buildIndex < 0 && !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                _statusMessage = $"Falta '{sceneName}' en Build.";
                Debug.LogWarning($"[PlaygroundNavigator] La escena '{sceneName}' no está disponible en Build Settings.");
                return;
            }

            _statusMessage = string.Empty;
            _sceneLoader.LoadSceneSync(sceneName, additive);
        }
    }
}