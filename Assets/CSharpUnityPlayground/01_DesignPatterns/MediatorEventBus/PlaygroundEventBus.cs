// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class PlaygroundEventBus
    {
        private readonly List<Action<PlaygroundBusSignal>> _subscribers = new List<Action<PlaygroundBusSignal>>();

        public int SubscriberCount => _subscribers.Count;
        public int PublishedCount { get; private set; }

        public void Subscribe(Action<PlaygroundBusSignal> handler)
        {
            if (handler == null || _subscribers.Contains(handler)) return;
            _subscribers.Add(handler);
        }

        public void Unsubscribe(Action<PlaygroundBusSignal> handler)
        {
            if (handler == null) return;
            _subscribers.Remove(handler);
        }

        public void Publish(PlaygroundBusSignal signal)
        {
            PublishedCount++;
            List<Action<PlaygroundBusSignal>> snapshot = new List<Action<PlaygroundBusSignal>>(_subscribers);

            for (int i = 0; i < snapshot.Count; i++)
            {
                snapshot[i]?.Invoke(signal);
            }
        }

        public void Clear()
        {
            _subscribers.Clear();
            PublishedCount = 0;
        }
    }
}