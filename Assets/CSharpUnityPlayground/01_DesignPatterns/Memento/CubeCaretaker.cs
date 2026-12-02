// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    /// <summary>
    /// Historial de instantáneas (Memento) acotado a un máximo de 100 snapshots.
    /// </summary>
    public sealed class CubeCaretaker
    {
        public const int DefaultMaxSnapshots = 100;

        private readonly int _maxSnapshots;
        private readonly List<CubeStateMemento> _history = new List<CubeStateMemento>(DefaultMaxSnapshots);

        public int MaxSnapshots => _maxSnapshots;
        public int SavedCount => _history.Count;

        public CubeStateMemento this[int index]
        {
            get
            {
                if (index < 0 || index >= _history.Count)
                    return null;

                return _history[index];
            }
        }

        public CubeCaretaker(int maxSnapshots = DefaultMaxSnapshots)
        {
            _maxSnapshots = Mathf.Max(1, maxSnapshots);
        }

        public void Save(CubeStateMemento memento)
        {
            if (memento == null) return;

            if (_history.Count >= _maxSnapshots)
            {
                _history.RemoveAt(0);
            }

            _history.Add(memento);
        }

        public bool TryPopLast(out CubeStateMemento memento)
        {
            if (_history.Count == 0)
            {
                memento = null;
                return false;
            }

            int lastIndex = _history.Count - 1;
            memento = _history[lastIndex];
            _history.RemoveAt(lastIndex);
            return true;
        }

        public void TruncateTo(int newCount)
        {
            int clamped = Mathf.Clamp(newCount, 0, _history.Count);
            if (clamped < _history.Count)
            {
                _history.RemoveRange(clamped, _history.Count - clamped);
            }
        }

        public void Clear()
        {
            _history.Clear();
        }
    }
}