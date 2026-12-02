// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class CubeLightingSubsystem
    {
        private readonly Renderer _centerRenderer;
        private readonly Renderer _leftRenderer;
        private readonly Renderer _rightRenderer;
        private readonly Light _sceneLight;
        private readonly MaterialPropertyBlock _propBlock;

        public CubeLightingSubsystem(
            Renderer centerRenderer,
            Renderer leftRenderer,
            Renderer rightRenderer,
            Light sceneLight,
            MaterialPropertyBlock propBlock)
        {
            _centerRenderer = centerRenderer;
            _leftRenderer = leftRenderer;
            _rightRenderer = rightRenderer;
            _sceneLight = sceneLight;
            _propBlock = propBlock;
        }

        public void ApplyFocusPalette()
        {
            SetColor(_centerRenderer, new Color(0.95f, 0.52f, 0.12f));
            SetColor(_leftRenderer, new Color(0.25f, 0.75f, 1.0f));
            SetColor(_rightRenderer, new Color(0.25f, 0.75f, 1.0f));

            if (_sceneLight != null)
            {
                _sceneLight.intensity = 1.25f;
                _sceneLight.color = new Color(1.0f, 0.92f, 0.80f);
            }
        }

        public void ApplySpreadPalette()
        {
            SetColor(_centerRenderer, Color.green);
            SetColor(_leftRenderer, Color.yellow);
            SetColor(_rightRenderer, Color.yellow);

            if (_sceneLight != null)
            {
                _sceneLight.intensity = 0.95f;
                _sceneLight.color = new Color(0.82f, 0.92f, 1.0f);
            }
        }

        public void ResetPalette()
        {
            SetColor(_centerRenderer, Color.cyan);
            SetColor(_leftRenderer, new Color(0.45f, 0.50f, 0.58f));
            SetColor(_rightRenderer, new Color(0.45f, 0.50f, 0.58f));

            if (_sceneLight != null)
            {
                _sceneLight.intensity = 1.0f;
                _sceneLight.color = Color.white;
            }
        }

        private void SetColor(Renderer rend, Color color)
        {
            if (rend == null || _propBlock == null) return;
            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}