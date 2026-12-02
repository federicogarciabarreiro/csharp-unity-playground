// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class CooldownTimer : MonoBehaviour
    {
        [SerializeField] private float duration = 1.5f;
        [SerializeField] private bool useUnscaledTime = false;
        [SerializeField] private bool autoStart = false;
        [SerializeField] private UnityEvent onTimerCompleted;

        private float _remaining;
        private bool _isRunning;

        public float Duration => Mathf.Max(0.01f, duration);
        public float Remaining => Mathf.Max(0f, _remaining);
        public bool IsRunning => _isRunning;
        public bool IsReady => !_isRunning && _remaining <= 0f;
        public float NormalizedProgress => 1f - Mathf.Clamp01(_remaining / Duration);

        public UnityEvent OnTimerCompleted => onTimerCompleted;

        private void Start()
        {
            if (autoStart)
            {
                StartTimer();
            }
        }

        private void Update()
        {
            if (!_isRunning)
            {
                return;
            }

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _remaining -= dt;

            if (_remaining <= 0f)
            {
                _remaining = 0f;
                _isRunning = false;
                onTimerCompleted?.Invoke();
            }
        }

        public void StartTimer(float customDuration = -1f)
        {
            if (customDuration > 0f)
            {
                duration = customDuration;
            }

            _remaining = Duration;
            _isRunning = true;
        }

        public void PauseTimer()
        {
            _isRunning = false;
        }

        public void ResumeTimer()
        {
            if (_remaining > 0f)
            {
                _isRunning = true;
            }
        }

        public void ResetReady()
        {
            _remaining = 0f;
            _isRunning = false;
        }
    }
}