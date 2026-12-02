// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CommandInvoker
    {
        private readonly Stack<IPlaygroundCommand> _history = new Stack<IPlaygroundCommand>();

        public int HistoryCount => _history.Count;
        public string LastCommandName => _history.Count > 0 ? _history.Peek().Description : "Ninguno";

        public void ExecuteCommand(IPlaygroundCommand command)
        {
            if (command == null) return;
            command.Execute();
            _history.Push(command);
        }

        public bool TryUndo(out IPlaygroundCommand undoneCommand)
        {
            if (_history.Count == 0)
            {
                undoneCommand = null;
                return false;
            }

            undoneCommand = _history.Pop();
            undoneCommand.Undo();
            return true;
        }

        public void Clear()
        {
            _history.Clear();
        }
    }
}