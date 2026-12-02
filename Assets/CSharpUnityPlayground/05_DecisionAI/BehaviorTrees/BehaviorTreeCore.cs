// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;

namespace CSharpUnityPlayground.DecisionAI
{
    public enum BtStatus
    {
        Success,
        Failure,
        Running
    }

    public abstract class BtNode
    {
        public string Name { get; }

        protected BtNode(string name)
        {
            Name = name;
        }

        public abstract BtStatus Tick(float dt);
    }

    public sealed class BtConditionNode : BtNode
    {
        private readonly Func<bool> _predicate;

        public BtConditionNode(string name, Func<bool> predicate) : base(name)
        {
            _predicate = predicate;
        }

        public override BtStatus Tick(float dt)
        {
            if (_predicate != null && _predicate())
            {
                return BtStatus.Success;
            }
            return BtStatus.Failure;
        }
    }

    public sealed class BtActionNode : BtNode
    {
        private readonly Func<float, BtStatus> _action;

        public BtActionNode(string name, Func<float, BtStatus> action) : base(name)
        {
            _action = action;
        }

        public override BtStatus Tick(float dt)
        {
            if (_action == null)
            {
                return BtStatus.Failure;
            }
            return _action(dt);
        }
    }

    public sealed class BtSelectorNode : BtNode
    {
        private readonly List<BtNode> _children = new List<BtNode>();

        public BtSelectorNode(string name, params BtNode[] children) : base(name)
        {
            if (children != null)
            {
                _children.AddRange(children);
            }
        }

        public override BtStatus Tick(float dt)
        {
            for (int i = 0; i < _children.Count; i++)
            {
                BtStatus status = _children[i].Tick(dt);
                if (status == BtStatus.Success || status == BtStatus.Running)
                {
                    return status;
                }
            }
            return BtStatus.Failure;
        }
    }

    public sealed class BtSequenceNode : BtNode
    {
        private readonly List<BtNode> _children = new List<BtNode>();

        public BtSequenceNode(string name, params BtNode[] children) : base(name)
        {
            if (children != null)
            {
                _children.AddRange(children);
            }
        }

        public override BtStatus Tick(float dt)
        {
            for (int i = 0; i < _children.Count; i++)
            {
                BtStatus status = _children[i].Tick(dt);
                if (status == BtStatus.Running || status == BtStatus.Failure)
                {
                    return status;
                }
            }
            return BtStatus.Success;
        }
    }
}