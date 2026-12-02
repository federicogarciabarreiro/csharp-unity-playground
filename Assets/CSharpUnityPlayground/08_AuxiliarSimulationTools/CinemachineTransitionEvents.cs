// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Reflection;
using UnityEngine;
using UnityEngine.Events;

namespace CSharpUnityPlayground.Core
{
    public class CinemachineTransitionEvents : MonoBehaviour
    {
        [SerializeField] private Component cinemachineBrain;
        [SerializeField] private UnityEvent onTransitionStarted;
        [SerializeField] private UnityEvent onTransitionCompleted;

        private object _lastActiveCamera;
        private bool _wasBlending;

        public UnityEvent OnTransitionStarted => onTransitionStarted;
        public UnityEvent OnTransitionCompleted => onTransitionCompleted;

        public void NotifyTransitionStarted()
        {
            _wasBlending = true;
            onTransitionStarted?.Invoke();
        }

        public void NotifyTransitionCompleted()
        {
            _wasBlending = false;
            onTransitionCompleted?.Invoke();
        }

        private void Update()
        {
            if (cinemachineBrain == null)
            {
                return;
            }

            bool isBlending = ReadIsBlending(cinemachineBrain);
            object activeCam = ReadActiveVirtualCamera(cinemachineBrain);

            if ((isBlending && !_wasBlending) || (activeCam != null && activeCam != _lastActiveCamera && _lastActiveCamera != null))
            {
                _wasBlending = true;
                onTransitionStarted?.Invoke();
            }
            else if (!isBlending && _wasBlending)
            {
                _wasBlending = false;
                onTransitionCompleted?.Invoke();
            }

            _lastActiveCamera = activeCam;
        }

        private static bool ReadIsBlending(Component brain)
        {
            PropertyInfo prop = brain.GetType().GetProperty("IsBlending", BindingFlags.Instance | BindingFlags.Public);
            if (prop != null && prop.PropertyType == typeof(bool))
            {
                return (bool)prop.GetValue(brain);
            }

            PropertyInfo activeBlendProp = brain.GetType().GetProperty("ActiveBlend", BindingFlags.Instance | BindingFlags.Public);
            if (activeBlendProp != null)
            {
                return activeBlendProp.GetValue(brain) != null;
            }

            return false;
        }

        private static object ReadActiveVirtualCamera(Component brain)
        {
            PropertyInfo prop = brain.GetType().GetProperty("ActiveVirtualCamera", BindingFlags.Instance | BindingFlags.Public);
            if (prop != null)
            {
                return prop.GetValue(brain);
            }

            PropertyInfo liveCamProp = brain.GetType().GetProperty("LiveCamera", BindingFlags.Instance | BindingFlags.Public);
            if (liveCamProp != null)
            {
                return liveCamProp.GetValue(brain);
            }

            return null;
        }
    }
}