// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeReactionObserver : IPlaygroundObserver
    {
        private readonly MonoBehaviour _runner;
        private readonly Transform _target;
        private readonly Vector3 _basePosition;
        private readonly MaterialPropertyBlock _propBlock;

        private static readonly Color OrangeColor = new Color(0.95f, 0.52f, 0.12f);
        private static readonly Color SubscribedColor = Color.cyan;
        private static readonly Color UnsubscribedColor = new Color(0.32f, 0.35f, 0.40f);

        private bool _isSubscribed = true;
        private Coroutine _reactionRoutine;

        public string ObserverName { get; }
        public Transform Target => _target;
        public bool IsSubscribed => _isSubscribed;
        public int ReceivedCount { get; private set; }

        public CubeReactionObserver(
            string observerName,
            MonoBehaviour runner,
            Transform target,
            Vector3 basePosition,
            MaterialPropertyBlock propBlock)
        {
            ObserverName = observerName;
            _runner = runner;
            _target = target;
            _basePosition = basePosition;
            _propBlock = propBlock;
        }

        public void OnSignalEmitted(int signalCount)
        {
            if (!_isSubscribed || _target == null || _runner == null) return;

            ReceivedCount++;

            if (_reactionRoutine != null)
            {
                _runner.StopCoroutine(_reactionRoutine);
            }

            _reactionRoutine = _runner.StartCoroutine(SignalReactionRoutine(duration: 1.0f, jumpHeight: 0.75f));
        }

        private IEnumerator SignalReactionRoutine(float duration, float jumpHeight)
        {
            float elapsed = 0f;
            ApplyColor(OrangeColor);

            while (elapsed < duration && _target != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Arco parabólico limpio de 1 segundo
                float parabola = 4f * t * (1f - t);
                _target.position = _basePosition + Vector3.up * (parabola * jumpHeight);

                yield return null;
            }

            if (_target != null)
            {
                _target.position = _basePosition;
                ApplyColor(_isSubscribed ? SubscribedColor : UnsubscribedColor);
            }

            _reactionRoutine = null;
        }

        public void SetSubscribed(bool subscribed)
        {
            _isSubscribed = subscribed;

            if (_reactionRoutine == null && _target != null)
            {
                _target.position = _basePosition;
                ApplyColor(_isSubscribed ? SubscribedColor : UnsubscribedColor);
            }
        }

        public void ResetState()
        {
            if (_reactionRoutine != null && _runner != null)
            {
                _runner.StopCoroutine(_reactionRoutine);
                _reactionRoutine = null;
            }

            ReceivedCount = 0;
            _isSubscribed = true;

            if (_target != null)
            {
                _target.position = _basePosition;
                _target.rotation = Quaternion.identity;
                ApplyColor(SubscribedColor);
            }
        }

        private void ApplyColor(Color color)
        {
            if (_target == null || _propBlock == null) return;
            Renderer rend = _target.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}