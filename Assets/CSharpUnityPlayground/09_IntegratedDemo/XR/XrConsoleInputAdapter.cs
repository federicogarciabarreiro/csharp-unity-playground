// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.IntegratedDemo.XR
{
    public sealed class XrConsoleInputAdapter : MonoBehaviour
    {
        [Header("Acciones de la consola")]
        [SerializeField] private UnityEvent onStartOrPause;
        [SerializeField] private UnityEvent onToggleGate1;
        [SerializeField] private UnityEvent onToggleGate2;
        [SerializeField] private UnityEvent onToggleGate3;
        [SerializeField] private UnityEvent onInjectBatteryIncident;
        [SerializeField] private UnityEvent onUndo;
        [SerializeField] private UnityEvent onRewind;
        [SerializeField] private UnityEvent onReset;

        public UnityEvent OnStartOrPause => onStartOrPause;
        public UnityEvent OnToggleGate1 => onToggleGate1;
        public UnityEvent OnToggleGate2 => onToggleGate2;
        public UnityEvent OnToggleGate3 => onToggleGate3;
        public UnityEvent OnInjectBatteryIncident => onInjectBatteryIncident;
        public UnityEvent OnUndo => onUndo;
        public UnityEvent OnRewind => onRewind;
        public UnityEvent OnReset => onReset;

        public void StartOrPause()
        {
            onStartOrPause?.Invoke();
        }

        public void ToggleGate1()
        {
            onToggleGate1?.Invoke();
        }

        public void ToggleGate2()
        {
            onToggleGate2?.Invoke();
        }

        public void ToggleGate3()
        {
            onToggleGate3?.Invoke();
        }

        public void InjectBatteryIncident()
        {
            onInjectBatteryIncident?.Invoke();
        }

        public void Undo()
        {
            onUndo?.Invoke();
        }

        public void Rewind()
        {
            onRewind?.Invoke();
        }

        public void ResetShift()
        {
            onReset?.Invoke();
        }
    }
}
