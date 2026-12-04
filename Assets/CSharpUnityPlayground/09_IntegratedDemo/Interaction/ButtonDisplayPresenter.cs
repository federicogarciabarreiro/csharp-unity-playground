// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CSharpUnityPlayground.IntegratedDemo.Interaction
{
    public sealed class ButtonDisplayPresenter : MonoBehaviour
    {
        [Header("Texto del Botón (TMP o UI Text)")]
        [SerializeField] private TMP_Text tmpText;
        [SerializeField] private Text legacyText;

        [Header("Valor Inicial al Iniciar")]
        [SerializeField] private bool keepExistingTextOnAwake = true;
        [SerializeField] private bool overrideInitialTextOnAwake = false;
        [SerializeField] private string initialText = "";

        [Header("Formato al Actualizar")]
        [SerializeField] private string prefix = "";
        [SerializeField] private string suffix = "";

        public string CurrentRawText
        {
            get
            {
                if (tmpText != null) return tmpText.text;
                if (legacyText != null) return legacyText.text;
                return string.Empty;
            }
        }

        private void Awake()
        {
            ResolveTextComponent();

            if (overrideInitialTextOnAwake)
            {
                WriteText(initialText);
            }
            else if (!keepExistingTextOnAwake)
            {
                WriteText(initialText);
            }
        }

        public void ResolveTextComponent()
        {
            if (tmpText == null)
            {
                tmpText = GetComponentInChildren<TMP_Text>(true);
            }
            if (legacyText == null && tmpText == null)
            {
                legacyText = GetComponentInChildren<Text>(true);
            }
        }

        public void SetDisplayText(string value)
        {
            ResolveTextComponent();
            WriteText($"{prefix}{value ?? string.Empty}{suffix}");
        }

        public void SetDisplayFloat(float value, string format = "0.0")
        {
            SetDisplayText(value.ToString(format));
        }

        public void SetDisplayInt(int value)
        {
            SetDisplayText(value.ToString());
        }

        private void WriteText(string finalText)
        {
            if (tmpText != null)
            {
                tmpText.text = finalText;
            }
            if (legacyText != null)
            {
                legacyText.text = finalText;
            }
        }
    }
}