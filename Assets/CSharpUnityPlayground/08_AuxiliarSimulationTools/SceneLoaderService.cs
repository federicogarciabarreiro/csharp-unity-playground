// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CSharpUnityPlayground.Core
{
    public sealed class SceneLoaderService
    {
        public void LoadSceneSync(string sceneName, bool additive = false)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            LoadSceneMode mode = additive ? LoadSceneMode.Additive : LoadSceneMode.Single;
            SceneManager.LoadScene(sceneName, mode);
        }

        public IEnumerator LoadSceneCoroutine(string sceneName, bool additive = false, Action<float> onProgress = null, Action onCompleted = null)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                yield break;
            }

            LoadSceneMode mode = additive ? LoadSceneMode.Additive : LoadSceneMode.Single;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, mode);
            if (operation == null)
            {
                yield break;
            }

            while (!operation.isDone)
            {
                onProgress?.Invoke(Mathf.Clamp01(operation.progress / 0.9f));
                yield return null;
            }

            onProgress?.Invoke(1f);
            onCompleted?.Invoke();
        }

        public async Task LoadSceneAsync(string sceneName, bool additive = false, IProgress<float> progress = null)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            LoadSceneMode mode = additive ? LoadSceneMode.Additive : LoadSceneMode.Single;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, mode);
            if (operation == null)
            {
                return;
            }

            while (!operation.isDone)
            {
                progress?.Report(Mathf.Clamp01(operation.progress / 0.9f));
                await Task.Yield();
            }

            progress?.Report(1f);
        }

        public IEnumerator UnloadSceneCoroutine(string sceneName, Action onCompleted = null)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                yield break;
            }

            Scene target = SceneManager.GetSceneByName(sceneName);
            if (!target.IsValid() || !target.isLoaded)
            {
                yield break;
            }

            AsyncOperation operation = SceneManager.UnloadSceneAsync(target);
            if (operation == null)
            {
                yield break;
            }

            while (!operation.isDone)
            {
                yield return null;
            }

            onCompleted?.Invoke();
        }
    }
}