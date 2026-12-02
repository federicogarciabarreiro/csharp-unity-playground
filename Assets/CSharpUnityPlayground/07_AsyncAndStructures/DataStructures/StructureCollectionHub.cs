// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;

namespace CSharpUnityPlayground.AsyncAndStructures
{
    public sealed class StructureCollectionHub
    {
        private readonly Queue<string> _fifoQueue = new Queue<string>();
        private readonly Stack<string> _lifoStack = new Stack<string>();
        private readonly Dictionary<string, int> _tagCounts = new Dictionary<string, int>();

        public int QueueCount => _fifoQueue.Count;
        public int StackCount => _lifoStack.Count;
        public int DistinctTagsCount => _tagCounts.Count;

        public void Clear()
        {
            _fifoQueue.Clear();
            _lifoStack.Clear();
            _tagCounts.Clear();
        }

        public void EnqueueTicket(string ticket)
        {
            _fifoQueue.Enqueue(ticket);
            IncrementTag("FIFO");
        }

        public bool TryDequeueTicket(out string ticket)
        {
            if (_fifoQueue.Count > 0)
            {
                ticket = _fifoQueue.Dequeue();
                return true;
            }

            ticket = null;
            return false;
        }

        public void PushAction(string action)
        {
            _lifoStack.Push(action);
            IncrementTag("LIFO");
        }

        public bool TryPopAction(out string action)
        {
            if (_lifoStack.Count > 0)
            {
                action = _lifoStack.Pop();
                return true;
            }

            action = null;
            return false;
        }

        public bool TryPeekAction(out string action)
        {
            if (_lifoStack.Count > 0)
            {
                action = _lifoStack.Peek();
                return true;
            }

            action = null;
            return false;
        }

        public int GetTagTotal(string tag)
        {
            return _tagCounts.TryGetValue(tag, out int count) ? count : 0;
        }

        private void IncrementTag(string tag)
        {
            if (_tagCounts.TryGetValue(tag, out int current))
            {
                _tagCounts[tag] = current + 1;
            }
            else
            {
                _tagCounts[tag] = 1;
            }
        }
    }
}