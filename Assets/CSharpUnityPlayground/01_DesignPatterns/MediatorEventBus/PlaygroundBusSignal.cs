// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using UnityEngine;

namespace CSharpUnityPlayground.DesignPatterns
{
    public enum BusSignalType
    {
        Alert,
        Pulse
    }

    public readonly struct PlaygroundBusSignal
    {
        public BusSignalType SignalType { get; }
        public string SourceName { get; }
        public Color HighlightColor { get; }
        public float LiftHeight { get; }
        public float ScaleMultiplier { get; }

        public PlaygroundBusSignal(
            BusSignalType signalType,
            string sourceName,
            Color highlightColor,
            float liftHeight,
            float scaleMultiplier)
        {
            SignalType = signalType;
            SourceName = sourceName;
            HighlightColor = highlightColor;
            LiftHeight = liftHeight;
            ScaleMultiplier = scaleMultiplier;
        }
    }
}