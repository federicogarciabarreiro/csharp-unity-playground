// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class InteractableKeyLock : MonoBehaviour
    {
        [SerializeField] private string requiredKeyId = "key_alpha";
        [SerializeField] private bool unlockOnce = true;
        [SerializeField] private UnityEvent onInteractedUnlocked;
        [SerializeField] private UnityEvent onInteractedLocked;

        private bool _isUnlocked;

        public bool IsUnlocked => _isUnlocked;
        public string RequiredKeyId => requiredKeyId;
        public UnityEvent OnInteractedUnlocked => onInteractedUnlocked;
        public UnityEvent OnInteractedLocked => onInteractedLocked;

        public bool TryInteract(HashSet<string> heldKeys)
        {
            if (_isUnlocked && unlockOnce)
            {
                onInteractedUnlocked?.Invoke();
                return true;
            }

            bool hasKey = string.IsNullOrEmpty(requiredKeyId) || (heldKeys != null && heldKeys.Contains(requiredKeyId));
            if (hasKey)
            {
                _isUnlocked = true;
                onInteractedUnlocked?.Invoke();
                return true;
            }

            onInteractedLocked?.Invoke();
            return false;
        }
    }
}