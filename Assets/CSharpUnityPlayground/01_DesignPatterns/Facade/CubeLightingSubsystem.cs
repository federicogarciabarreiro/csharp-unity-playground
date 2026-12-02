// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

namespace CSharpUnityPlayground.DesignPatterns
{
    public sealed class SceneEnvironmentFacade
    {
        private readonly CubeMotionSubsystem _motion;
        private readonly CubeLightingSubsystem _lighting;
        private readonly CubeScaleSubsystem _scale;

        public string ActivePresetName { get; private set; } = "Inicial";

        public SceneEnvironmentFacade(
            CubeMotionSubsystem motion,
            CubeLightingSubsystem lighting,
            CubeScaleSubsystem scale)
        {
            _motion = motion;
            _lighting = lighting;
            _scale = scale;
        }

        public void ActivateFocusMode()
        {
            _motion?.ArrangeFocusFormation();
            _scale?.ApplyFocusScales();
            _lighting?.ApplyFocusPalette();
            ActivePresetName = "Modo Enfoque";
        }

        public void ActivateSpreadMode()
        {
            _motion?.ArrangeSpreadFormation();
            _scale?.ApplySpreadScales();
            _lighting?.ApplySpreadPalette();
            ActivePresetName = "Modo Dispersión";
        }

        public void ResetAll()
        {
            _motion?.ResetFormation();
            _scale?.ResetScales();
            _lighting?.ResetPalette();
            ActivePresetName = "Inicial";
        }
    }
}