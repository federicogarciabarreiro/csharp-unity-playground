// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class UnityEventLifecycleRelay : MonoBehaviour
    {
        [SerializeField] private UnityEvent onAwake;
        [SerializeField] private UnityEvent onEnableEvent;
        [SerializeField] private UnityEvent onStart;
        [SerializeField] private UnityEvent onDisableEvent;
        [SerializeField] private UnityEvent onDestroyEvent;

        public UnityEvent OnAwakeEvent => onAwake;
        public UnityEvent OnEnableEvent => onEnableEvent;
        public UnityEvent OnStartEvent => onStart;
        public UnityEvent OnDisableEvent => onDisableEvent;
        public UnityEvent OnDestroyEvent => onDestroyEvent;

        private void Awake()
        {
            onAwake?.Invoke();
        }

        private void OnEnable()
        {
            onEnableEvent?.Invoke();
        }

        private void Start()
        {
            onStart?.Invoke();
        }

        private void OnDisable()
        {
            onDisableEvent?.Invoke();
        }

        private void OnDestroy()
        {
            onDestroyEvent?.Invoke();
        }
    }
}