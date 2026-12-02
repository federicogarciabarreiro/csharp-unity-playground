// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class TriggerEventRelay : MonoBehaviour
    {
        [SerializeField] private string requiredTag = "";
        [SerializeField] private LayerMask allowedLayers = ~0;
        [SerializeField] private UnityEvent<Collider> onTriggerEnterEvent;
        [SerializeField] private UnityEvent<Collider> onTriggerStayEvent;
        [SerializeField] private UnityEvent<Collider> onTriggerExitEvent;

        public UnityEvent<Collider> OnTriggerEnterEvent => onTriggerEnterEvent;
        public UnityEvent<Collider> OnTriggerStayEvent => onTriggerStayEvent;
        public UnityEvent<Collider> OnTriggerExitEvent => onTriggerExitEvent;

        private void OnTriggerEnter(Collider other)
        {
            if (IsValidCollider(other))
            {
                onTriggerEnterEvent?.Invoke(other);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (IsValidCollider(other))
            {
                onTriggerStayEvent?.Invoke(other);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsValidCollider(other))
            {
                onTriggerExitEvent?.Invoke(other);
            }
        }

        private bool IsValidCollider(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            int objLayerMask = 1 << other.gameObject.layer;
            if ((allowedLayers.value & objLayerMask) == 0)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
            {
                return false;
            }

            return true;
        }
    }
}