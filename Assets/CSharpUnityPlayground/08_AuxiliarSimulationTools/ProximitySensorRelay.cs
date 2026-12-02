// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class ProximitySensorRelay : MonoBehaviour
    {
        [SerializeField] private float radius = 4f;
        [SerializeField] private float checkInterval = 0.1f;
        [SerializeField] private string requiredTag = "";
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField] private UnityEvent<Transform> onTargetEntered;
        [SerializeField] private UnityEvent<Transform> onTargetExited;

        private readonly Collider[] _overlapBuffer = new Collider[32];
        private readonly HashSet<Transform> _currentTargets = new HashSet<Transform>();
        private readonly HashSet<Transform> _detectedTargets = new HashSet<Transform>();
        private readonly List<Transform> _tempExitList = new List<Transform>();

        private float _timer;

        public IReadOnlyCollection<Transform> CurrentTargets => _currentTargets;
        public UnityEvent<Transform> OnTargetEntered => onTargetEntered;
        public UnityEvent<Transform> OnTargetExited => onTargetExited;

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < Mathf.Max(0.02f, checkInterval))
            {
                return;
            }

            _timer = 0f;
            ScanRadius();
        }

        public Transform GetClosestTarget()
        {
            Transform best = null;
            float bestSqr = float.MaxValue;
            Vector3 origin = transform.position;

            foreach (Transform t in _currentTargets)
            {
                if (t == null)
                {
                    continue;
                }

                float sqr = (t.position - origin).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = t;
                }
            }

            return best;
        }

        private void ScanRadius()
        {
            _detectedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, Mathf.Max(0.05f, radius), _overlapBuffer, targetLayers);

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null)
                {
                    continue;
                }

                Transform candidate = col.transform;
                if (candidate == transform || candidate.IsChildOf(transform))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(requiredTag) && !candidate.CompareTag(requiredTag))
                {
                    continue;
                }

                _detectedTargets.Add(candidate);
                if (_currentTargets.Add(candidate))
                {
                    onTargetEntered?.Invoke(candidate);
                }
            }

            _tempExitList.Clear();
            foreach (Transform existing in _currentTargets)
            {
                if (existing == null || !_detectedTargets.Contains(existing))
                {
                    _tempExitList.Add(existing);
                }
            }

            for (int i = 0; i < _tempExitList.Count; i++)
            {
                Transform exited = _tempExitList[i];
                _currentTargets.Remove(exited);
                if (exited != null)
                {
                    onTargetExited?.Invoke(exited);
                }
            }
        }
    }
}