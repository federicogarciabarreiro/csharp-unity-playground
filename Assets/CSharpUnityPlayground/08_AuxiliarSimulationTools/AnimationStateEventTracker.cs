// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class AnimationStateEventTracker : MonoBehaviour
    {
        [SerializeField] private Animator targetAnimator;
        [SerializeField] private int layerIndex = 0;
        [SerializeField] private string watchedStateName = "";
        [SerializeField] private bool retriggerOnLoop = false;
        [SerializeField] private UnityEvent onAnimationStarted;
        [SerializeField] private UnityEvent onAnimationCompleted;

        private int _watchedHash;
        private bool _isTrackingState;
        private int _lastLoopCount;

        public UnityEvent OnAnimationStarted => onAnimationStarted;
        public UnityEvent OnAnimationCompleted => onAnimationCompleted;

        private void Awake()
        {
            if (targetAnimator == null)
            {
                targetAnimator = GetComponent<Animator>();
            }

            if (!string.IsNullOrEmpty(watchedStateName))
            {
                _watchedHash = Animator.StringToHash(watchedStateName);
            }
        }

        private void OnEnable()
        {
            _isTrackingState = false;
            _lastLoopCount = 0;
        }

        private void OnDisable()
        {
            if (_isTrackingState)
            {
                _isTrackingState = false;
                onAnimationCompleted?.Invoke();
            }
        }

        private void Update()
        {
            if (targetAnimator == null || layerIndex < 0 || layerIndex >= targetAnimator.layerCount)
            {
                return;
            }

            if (targetAnimator.IsInTransition(layerIndex))
            {
                if (_isTrackingState)
                {
                    _isTrackingState = false;
                    onAnimationCompleted?.Invoke();
                }
                return;
            }

            AnimatorStateInfo stateInfo = targetAnimator.GetCurrentAnimatorStateInfo(layerIndex);
            bool matchesTarget = string.IsNullOrEmpty(watchedStateName) || stateInfo.shortNameHash == _watchedHash;

            if (matchesTarget)
            {
                int currentLoop = Mathf.FloorToInt(stateInfo.normalizedTime);

                if (!_isTrackingState)
                {
                    _isTrackingState = true;
                    _lastLoopCount = currentLoop;
                    onAnimationStarted?.Invoke();
                }
                else if (retriggerOnLoop && currentLoop > _lastLoopCount)
                {
                    _lastLoopCount = currentLoop;
                    onAnimationCompleted?.Invoke();
                    onAnimationStarted?.Invoke();
                }
                else if (!stateInfo.loop && stateInfo.normalizedTime >= 1f)
                {
                    _isTrackingState = false;
                    onAnimationCompleted?.Invoke();
                }
            }
            else if (_isTrackingState)
            {
                _isTrackingState = false;
                onAnimationCompleted?.Invoke();
            }
        }
    }
}