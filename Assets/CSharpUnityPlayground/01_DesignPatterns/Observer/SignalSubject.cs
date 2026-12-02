// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class SignalSubject
    {
        private readonly List<IPlaygroundObserver> _observers = new List<IPlaygroundObserver>();

        public int SignalCount { get; private set; }
        public int ObserverCount => _observers.Count;

        public IReadOnlyList<IPlaygroundObserver> Observers => _observers;

        public void Subscribe(IPlaygroundObserver observer)
        {
            if (observer == null || _observers.Contains(observer))
                return;

            _observers.Add(observer);
        }

        public bool Unsubscribe(IPlaygroundObserver observer)
        {
            if (observer == null)
                return false;

            return _observers.Remove(observer);
        }

        public bool TryRemoveLast(out IPlaygroundObserver removed)
        {
            if (_observers.Count == 0)
            {
                removed = null;
                return false;
            }

            int lastIndex = _observers.Count - 1;
            removed = _observers[lastIndex];
            _observers.RemoveAt(lastIndex);
            return true;
        }

        public void EmitSignal()
        {
            SignalCount++;
            List<IPlaygroundObserver> snapshot = new List<IPlaygroundObserver>(_observers);

            for (int i = 0; i < snapshot.Count; i++)
            {
                snapshot[i]?.OnSignalEmitted(SignalCount);
            }
        }

        public void Reset()
        {
            SignalCount = 0;
            _observers.Clear();
        }
    }
}