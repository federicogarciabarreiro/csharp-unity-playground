// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeFlyweightType
    {
        public string TypeKey { get; }
        public Vector3 SharedScale { get; }
        public Color SharedColor { get; }

        public CubeFlyweightType(string typeKey, Vector3 sharedScale, Color sharedColor)
        {
            TypeKey = typeKey;
            SharedScale = sharedScale;
            SharedColor = sharedColor;
        }

        public void ApplyExtrinsicState(Transform target, Vector3 groundPosition, MaterialPropertyBlock propBlock)
        {
            if (target == null) return;

            target.localScale = SharedScale;
            target.rotation = Quaternion.identity;
            target.position = new Vector3(groundPosition.x, SharedScale.y * 0.5f, groundPosition.z);

            Renderer rend = target.GetComponent<Renderer>();
            if (rend != null && propBlock != null)
            {
                rend.GetPropertyBlock(propBlock);
                propBlock.SetColor("_BaseColor", SharedColor);
                propBlock.SetColor("_Color", SharedColor);
                rend.SetPropertyBlock(propBlock);
            }
        }
    }
}