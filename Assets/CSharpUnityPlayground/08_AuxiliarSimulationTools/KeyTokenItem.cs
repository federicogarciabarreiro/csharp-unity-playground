// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class KeyTokenItem : MonoBehaviour
    {
        [SerializeField] private string keyId = "key_alpha";
        [SerializeField] private bool consumeOnCollect = true;
        [SerializeField] private UnityEvent<string> onKeyCollected;

        public string KeyId => keyId;
        public UnityEvent<string> OnKeyCollected => onKeyCollected;

        public bool CollectInto(HashSet<string> inventoryKeys)
        {
            if (inventoryKeys == null || string.IsNullOrWhiteSpace(keyId))
            {
                return false;
            }

            inventoryKeys.Add(keyId);
            onKeyCollected?.Invoke(keyId);

            if (consumeOnCollect)
            {
                gameObject.SetActive(false);
            }

            return true;
        }
    }
}