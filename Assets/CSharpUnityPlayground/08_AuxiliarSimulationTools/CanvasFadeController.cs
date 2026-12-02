// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    [RequireComponent(typeof(CanvasGroup))]
    public class CanvasFadeController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float defaultDuration = 0.35f;
        [SerializeField] private bool blockRaycastsWhenVisible = true;
        [SerializeField] private UnityEvent onFadeInComplete;
        [SerializeField] private UnityEvent onFadeOutComplete;

        private Coroutine _activeRoutine;

        private void Reset()
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        private void Awake()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }
        }

        public void FadeIn(float duration = -1f, Action onComplete = null)
        {
            StartFade(1f, duration > 0f ? duration : defaultDuration, () =>
            {
                onFadeInComplete?.Invoke();
                onComplete?.Invoke();
            });
        }

        public void FadeOut(float duration = -1f, Action onComplete = null)
        {
            StartFade(0f, duration > 0f ? duration : defaultDuration, () =>
            {
                onFadeOutComplete?.Invoke();
                onComplete?.Invoke();
            });
        }

        public void SetInstantAlpha(float alpha)
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            ApplyAlpha(Mathf.Clamp01(alpha));
        }

        private void StartFade(float targetAlpha, float duration, Action onComplete)
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }

            _activeRoutine = StartCoroutine(FadeRoutine(Mathf.Clamp01(targetAlpha), Mathf.Max(0.01f, duration), onComplete));
        }

        private IEnumerator FadeRoutine(float targetAlpha, float duration, Action onComplete)
        {
            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                ApplyAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
                yield return null;
            }

            ApplyAlpha(targetAlpha);
            _activeRoutine = null;
            onComplete?.Invoke();
        }

        private void ApplyAlpha(float alpha)
        {
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.alpha = alpha;
            bool visible = alpha > 0.001f;
            canvasGroup.interactable = visible && blockRaycastsWhenVisible;
            canvasGroup.blocksRaycasts = visible && blockRaycastsWhenVisible;
        }
    }
}