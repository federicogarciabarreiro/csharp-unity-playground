// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    /// <summary>
    /// Wrapper genérico para componentes MonoBehaviour que requieren una única instancia activa.
    /// Evita duplicados y centraliza el acceso a Instance.
    /// </summary>
    public abstract class SingletonWrapper<T> : MonoBehaviour where T : SingletonWrapper<T>
    {
        private static T _instance;
        private static bool _applicationQuitting;

        public static T Instance
        {
            get
            {
                if (_applicationQuitting)
                    return null;

                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<T>();
                }

                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        protected virtual bool PersistAcrossScenes => false;

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                OnDuplicateDetected();
                Destroy(gameObject);
                return;
            }

            _instance = (T)this;

            if (PersistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            OnSingletonReady();
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        protected virtual void OnApplicationQuit()
        {
            _applicationQuitting = true;
        }

        protected virtual void OnSingletonReady() { }

        protected virtual void OnDuplicateDetected() { }
    }
}