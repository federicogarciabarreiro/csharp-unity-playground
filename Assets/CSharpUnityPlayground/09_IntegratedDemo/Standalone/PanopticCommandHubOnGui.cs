using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Management;

namespace CSharpUnityPlayground.IntegratedDemo.Navigation
{
    public sealed class PanopticCommandHubOnGui : MonoBehaviour
    {
        [Header("12 Cámaras de mesas en anillo (Izquierda <-> Derecha)")]
        [SerializeField] private List<CinemachineCamera> ringCameras = new();

        [Header("Botón inferior (NO lleva al tablero)")]
        [SerializeField] private CinemachineCamera bottomButtonCamera;
        [SerializeField] private string bottomButtonLabel = "Vista Panorámica";

        [Header("XR Opcional")]
        [SerializeField] private GameObject xrOriginRoot;
        [SerializeField] private GameObject pcFallbackRoot;
        [SerializeField] private bool disablePcFallbackWhenXrStarts = true;

        [Header("Ajustes del HUD OnGUI")]
        [SerializeField] private bool showHud = true;
        [SerializeField] private Key toggleHudKey = Key.F1;
        [SerializeField] private int activePriority = 20;
        [SerializeField] private int inactivePriority = 10;

        private int _currentRingIndex;
        private string _activeViewLabel = "Mesa 1";
        private string _xrStatus = "Modo PC (XR Inactivo)";
        private bool _isXrStarting;

        private void Awake()
        {
            if (xrOriginRoot != null)
            {
                xrOriginRoot.SetActive(false);
            }

            if (ringCameras.Count > 0 && ringCameras[0] != null)
            {
                FocusRingCamera(0);
            }
            else if (bottomButtonCamera != null)
            {
                FocusBottomCamera();
            }
        }

        private void Start()
        {
            RefreshXrStatusLabel();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || toggleHudKey == Key.None)
            {
                return;
            }

            var keyControl = keyboard[toggleHudKey];
            if (keyControl != null && keyControl.wasPressedThisFrame)
            {
                showHud = !showHud;
            }
        }

        public void RotateLeft()
        {
            int count = GetRingCount();
            if (count == 0) return;

            int next = (_currentRingIndex - 1 + count) % count;
            FocusRingCamera(next);
        }

        public void RotateRight()
        {
            int count = GetRingCount();
            if (count == 0) return;

            int next = (_currentRingIndex + 1) % count;
            FocusRingCamera(next);
        }

        public void FocusRingCamera(int index)
        {
            int count = GetRingCount();
            if (index < 0 || index >= count) return;

            CinemachineCamera cam = ringCameras[index];
            if (cam == null) return;

            _currentRingIndex = index;
            FocusCamera(cam, $"Mesa {index + 1} / {count}");
        }

        public void FocusBottomCamera()
        {
            if (bottomButtonCamera == null) return;
            FocusCamera(bottomButtonCamera, bottomButtonLabel);
        }

        public void ActivateXrMode()
        {
            if (_isXrStarting) return;
            StartCoroutine(ActivateXrRoutine());
        }

        private System.Collections.IEnumerator ActivateXrRoutine()
        {
            _isXrStarting = true;
            _xrStatus = "Iniciando XR...";

            XRGeneralSettings generalSettings = XRGeneralSettings.Instance;
            XRManagerSettings manager = generalSettings != null ? generalSettings.Manager : null;

            if (manager == null)
            {
                _xrStatus = "Sin XRGeneralSettings";
                _isXrStarting = false;
                yield break;
            }

            if (manager.activeLoader == null)
            {
                yield return manager.InitializeLoader();
            }

            if (manager.activeLoader != null)
            {
                manager.StartSubsystems();

                if (disablePcFallbackWhenXrStarts && pcFallbackRoot != null)
                {
                    pcFallbackRoot.SetActive(false);
                }

                if (xrOriginRoot != null)
                {
                    xrOriginRoot.SetActive(true);
                }

                _xrStatus = $"XR Activo ({manager.activeLoader.name})";
            }
            else
            {
                _xrStatus = "No se pudo cargar XR";
            }

            _isXrStarting = false;
        }

        private int GetRingCount()
        {
            return Mathf.Min(12, ringCameras.Count);
        }

        private void FocusCamera(CinemachineCamera target, string label)
        {
            int count = GetRingCount();
            for (int i = 0; i < count; i++)
            {
                if (ringCameras[i] != null)
                {
                    ringCameras[i].Priority = inactivePriority;
                }
            }

            if (bottomButtonCamera != null)
            {
                bottomButtonCamera.Priority = inactivePriority;
            }

            target.Priority = activePriority;
            _activeViewLabel = label;
        }

        private void RefreshXrStatusLabel()
        {
            XRManagerSettings manager = XRGeneralSettings.Instance?.Manager;
            _xrStatus = (manager != null && manager.activeLoader != null)
                ? $"XR Activo ({manager.activeLoader.name})"
                : "Modo PC (XR Inactivo)";
        }

        private void OnGUI()
        {
            if (!showHud)
            {
                if (GUI.Button(new Rect(12, 12, 140, 28), $"Mostrar HUB ({toggleHudKey})"))
                {
                    showHud = true;
                }
                return;
            }

            const float panelWidth = 280f;
            const float panelHeight = 250f;
            GUILayout.BeginArea(new Rect(12f, 12f, panelWidth, panelHeight), GUI.skin.box);

            GUILayout.Label("<b>MESAS COMMAND HUB</b>");
            GUILayout.Label($"Vista: {_activeViewLabel}");
            GUILayout.Label($"XR: {_xrStatus}");

            GUI.enabled = !_isXrStarting;
            if (GUILayout.Button("Activar Modo XR", GUILayout.Height(28)))
            {
                ActivateXrMode();
            }
            GUI.enabled = true;

            GUILayout.Space(8);
            GUILayout.Label("<b>Girar Mesas (12 Cámaras)</b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<- Izquierda", GUILayout.Height(32)))
            {
                RotateLeft();
            }
            if (GUILayout.Button("Derecha ->", GUILayout.Height(32)))
            {
                RotateRight();
            }
            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();

            GUI.enabled = bottomButtonCamera != null;
            if (GUILayout.Button(bottomButtonLabel, GUILayout.Height(30)))
            {
                FocusBottomCamera();
            }
            GUI.enabled = true;

            GUILayout.Space(4);
            if (GUILayout.Button($"Ocultar HUB ({toggleHudKey})", GUILayout.Height(22)))
            {
                showHud = false;
            }

            GUILayout.EndArea();
        }
    }
}