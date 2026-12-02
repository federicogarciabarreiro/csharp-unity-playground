// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeObjectPool<T> where T : Component
    {
        private readonly Func<T> _createFunc;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;
        private readonly int _growthStep;
        private readonly int _maxCapacity;

        private readonly Stack<T> _available = new Stack<T>();
        private readonly HashSet<T> _active = new HashSet<T>();

        public int AvailableCount => _available.Count;
        public int ActiveCount => _active.Count;
        public int TotalCount => _available.Count + _active.Count;
        public int GrowthStep => _growthStep;
        public int MaxCapacity => _maxCapacity;
        public int GrowthCount { get; private set; }

        public CubeObjectPool(
            Func<T> createFunc,
            Action<T> onGet = null,
            Action<T> onRelease = null,
            int initialWarmup = 4,
            int growthStep = 2,
            int maxCapacity = 24)
        {
            _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
            _onGet = onGet;
            _onRelease = onRelease;
            _growthStep = Mathf.Max(1, growthStep);
            _maxCapacity = Mathf.Max(1, maxCapacity);

            int warmup = Mathf.Clamp(initialWarmup, 0, _maxCapacity);
            for (int i = 0; i < warmup; i++)
            {
                CreateAndStoreAvailable();
            }
        }

        public bool Grow(out int createdCount, int count = -1)
        {
            createdCount = 0;
            int spaceLeft = _maxCapacity - TotalCount;
            if (spaceLeft <= 0)
                return false;

            int targetToCreate = count > 0
                ? Mathf.Min(count, spaceLeft)
                : Mathf.Min(_growthStep, spaceLeft);

            for (int i = 0; i < targetToCreate; i++)
            {
                if (CreateAndStoreAvailable())
                {
                    createdCount++;
                }
            }

            if (createdCount > 0)
            {
                GrowthCount++;
                return true;
            }

            return false;
        }

        public T Get(out bool grewPool, out int addedByGrowth)
        {
            grewPool = false;
            addedByGrowth = 0;

            T item = PopValidAvailable();

            if (item == null)
            {
                if (Grow(out addedByGrowth, _growthStep))
                {
                    grewPool = true;
                    item = PopValidAvailable();
                }
            }

            if (item == null)
                return null;

            _active.Add(item);
            _onGet?.Invoke(item);
            return item;
        }

        public bool Release(T item)
        {
            if (item == null || !_active.Remove(item))
                return false;

            _onRelease?.Invoke(item);

            if (_available.Count < _maxCapacity)
            {
                _available.Push(item);
            }
            else if (item.gameObject != null)
            {
                UnityEngine.Object.Destroy(item.gameObject);
            }

            return true;
        }

        public int ReleaseAllActive()
        {
            if (_active.Count == 0) return 0;

            List<T> snapshot = new List<T>(_active);
            int released = 0;

            for (int i = 0; i < snapshot.Count; i++)
            {
                if (Release(snapshot[i]))
                {
                    released++;
                }
            }

            return released;
        }

        private bool CreateAndStoreAvailable()
        {
            if (TotalCount >= _maxCapacity)
                return false;

            T item = _createFunc();
            if (item == null)
                return false;

            _onRelease?.Invoke(item);
            _available.Push(item);
            return true;
        }

        private T PopValidAvailable()
        {
            while (_available.Count > 0)
            {
                T candidate = _available.Pop();
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}