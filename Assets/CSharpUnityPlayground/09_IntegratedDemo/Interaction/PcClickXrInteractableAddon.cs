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
        [SerializeField] private Camera pcCamera;
        [SerializeField] private float maxRayDistance = 200f;
        [SerializeField] private bool triggerActivateAsWell = true;

        private XRSimpleInteractable _interactable;

        private void Awake()
        {
            _interactable = GetComponent<XRSimpleInteractable>();
            if (pcCamera == null)
            {
                pcCamera = Camera.main;
            }
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            Camera cam = pcCamera != null ? pcCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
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