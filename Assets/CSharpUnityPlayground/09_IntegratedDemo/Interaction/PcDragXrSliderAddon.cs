// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace CSharpUnityPlayground.IntegratedDemo.Interaction
{
    public sealed class PcDragXrSliderAddon : MonoBehaviour
    {
        [Header("Referencia de Cámara y Raycast")]
        [SerializeField] private Camera pcCamera;
        [SerializeField] private float maxRayDistance = 200f;
        [SerializeField] private float dragSensitivity = 0.005f;

        [Header("Recorrido Físico de la Palanca (Local)")]
        [SerializeField] private Transform handleTransform;
        [SerializeField] private Vector3 minLocalPosition = new Vector3(0f, 0f, -0.15f);
        [SerializeField] private Vector3 maxLocalPosition = new Vector3(0f, 0f, 0.15f);
        [Range(0f, 1f)][SerializeField] private float normalizedValue = 0.5f;

        [Header("Eventos")]
        [SerializeField] private UnityEvent<float> onValueChangedNormalized;

        public float NormalizedValue => normalizedValue;

        private bool _isDragging;

        private void Awake()
        {
            if (pcCamera == null)
            {
                pcCamera = Camera.main;
            }
            ApplyHandleVisual(normalizedValue);
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                Camera cam = pcCamera != null ? pcCamera : Camera.main;
                if (cam == null) return;

                Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out RaycastHit hit, maxRayDistance) && IsHitSelfOrChild(hit.collider))
                {
                    _isDragging = true;
                }
            }

            if (_isDragging && mouse.leftButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                float movement = (delta.x + delta.y) * dragSensitivity;
                SetNormalizedValue(normalizedValue + movement);
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                _isDragging = false;
            }
        }

        public void SetNormalizedValue(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(clamped, normalizedValue))
            {
                ApplyHandleVisual(clamped);
                return;
            }

            normalizedValue = clamped;
            ApplyHandleVisual(normalizedValue);
            onValueChangedNormalized?.Invoke(normalizedValue);
        }

        private void ApplyHandleVisual(float t)
        {
            if (handleTransform != null)
            {
                handleTransform.localPosition = Vector3.Lerp(minLocalPosition, maxLocalPosition, t);
            }
        }

        private bool IsHitSelfOrChild(Collider col)
        {
            return col != null && (col.transform == transform || col.transform.IsChildOf(transform));
        }
    }
}