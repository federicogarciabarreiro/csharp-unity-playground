// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CSharpUnityPlayground.AsyncAndStructures
{
    public sealed class AsyncOperationRunner
    {
        private CancellationTokenSource _cts;
        private bool _isRunning;
        private int _runId;

        public bool IsRunning => _isRunning;

        public void Cancel()
        {
            if (_cts != null && !_cts.IsCancellationRequested)
            {
                _cts.Cancel();
            }
        }

        private void CancelCurrentRun()
        {
            CancellationTokenSource previousCts = _cts;
            if (previousCts == null)
            {
                return;
            }

            _runId++;
            _cts = null;
            _isRunning = false;
            previousCts.Cancel();
        }

        private bool IsCurrentRun(int runId, CancellationTokenSource cts)
        {
            return runId == _runId && ReferenceEquals(_cts, cts);
        }

        public async Task RunBatchAsync(
            int steps,
            float stepSeconds,
            Action<int, int, float> onProgress,
            Action<string> onCompleted)
        {
            CancelCurrentRun();

            int runId = ++_runId;
            CancellationTokenSource runCts = new CancellationTokenSource();
            _cts = runCts;
            CancellationToken token = runCts.Token;
            _isRunning = true;

            try
            {
                int safeSteps = Mathf.Max(1, steps);
                float safeStepDelay = Mathf.Max(0.05f, stepSeconds);

                for (int i = 1; i <= safeSteps; i++)
                {
                    token.ThrowIfCancellationRequested();
                    if (!IsCurrentRun(runId, runCts))
                    {
                        return;
                    }

                    float progress = (float)i / safeSteps;
                    onProgress?.Invoke(i, safeSteps, progress);

                    if (!IsCurrentRun(runId, runCts))
                    {
                        return;
                    }

                    int delayMs = Mathf.RoundToInt(safeStepDelay * 1000f);
                    await Task.Delay(delayMs, token);
                }

                token.ThrowIfCancellationRequested();
                if (IsCurrentRun(runId, runCts))
                {
                    onCompleted?.Invoke($"Lote asíncrono completado ({safeSteps} etapas).");
                }
            }
            catch (OperationCanceledException)
            {
                if (IsCurrentRun(runId, runCts))
                {
                    onCompleted?.Invoke("Operación asíncrona cancelada limpiamente.");
                }
            }
            finally
            {
                if (IsCurrentRun(runId, runCts))
                {
                    _isRunning = false;
                    _cts = null;
                }

                runCts.Dispose();
            }
        }
    }
}