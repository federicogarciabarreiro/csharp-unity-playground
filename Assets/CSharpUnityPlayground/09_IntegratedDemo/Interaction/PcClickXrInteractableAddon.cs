// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace CSharpUnityPlayground.IntegratedDemo.Interaction
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class PcClickXrInteractableAddon : MonoBehaviour
    {
        [Header("Cámara y Raycast")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float maxRayDistance = 200f;
        [SerializeField] private bool triggerActivateAsWell = true;

        [Header("Punto de Mira Centrado (Gaze / Retícula XR)")]
        [SerializeField] private bool useCenterReticleWhenCursorLocked = true;
        [SerializeField] private InputActionProperty reticleConfirmAction;

        private XRSimpleInteractable _interactable;

        private void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            if (reticleConfirmAction.action != null)
            {
                reticleConfirmAction.action.Enable();
            }
        }

        private void Update()
        {
            bool mouseTriggered = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool actionTriggered = reticleConfirmAction.action != null && reticleConfirmAction.action.WasPressedThisFrame();

            if (!mouseTriggered && !actionTriggered)
            {
                return;
            }

            Camera cam = targetCamera != null && targetCamera.isActiveAndEnabled ? targetCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            bool useCenter = actionTriggered || (useCenterReticleWhenCursorLocked && Cursor.lockState == CursorLockMode.Locked);
            Vector2 screenPoint = useCenter
                ? new Vector2(cam.pixelWidth * 0.5f, cam.pixelHeight * 0.5f)
                : (Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(cam.pixelWidth * 0.5f, cam.pixelHeight * 0.5f));

            Ray ray = cam.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance))
            {
                return;
            }

            if (IsHitOnThisInteractable(hit.collider))
            {
                SimulateXrPress();
            }
        }

        private bool IsHitOnThisInteractable(Collider hitCollider)
        {
            if (hitCollider == null)
            {
                return false;
            }

            if (_interactable.colliders != null && _interactable.colliders.Contains(hitCollider))
            {
                return true;
            }

            XRPokeFilter pokeFilter = GetComponent<XRPokeFilter>();
            if (pokeFilter != null && pokeFilter.pokeCollider == hitCollider)
            {
                return true;
            }

            return hitCollider.transform == transform || hitCollider.transform.IsChildOf(transform);
        }

        private void SimulateXrPress()
        {
            var selectArgs = new SelectEnterEventArgs
            {
                interactableObject = _interactable
            };
            _interactable.selectEntered?.Invoke(selectArgs);

            if (triggerActivateAsWell)
            {
                var activateArgs = new ActivateEventArgs
                {
                    interactableObject = _interactable
                };
                _interactable.activated?.Invoke(activateArgs);
            }

            var exitArgs = new SelectExitEventArgs
            {
                interactableObject = _interactable,
                isCanceled = false
            };
            _interactable.selectExited?.Invoke(exitArgs);
        }
    }
}