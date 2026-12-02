// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using System.Linq;
using CSharpUnityPlayground.IntegratedDemo.Agents;
using CSharpUnityPlayground.IntegratedDemo.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CSharpUnityPlayground.IntegratedDemo.Simulation
{
    public sealed class LogisticsHudController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private LogisticsSimulationController controller;
        [SerializeField] private List<LogisticsDroneAgent> drones = new();

        [Header("Textos UI (opcionales)")]
        [SerializeField] private Text timerText;
        [SerializeField] private Text deliveriesText;
        [SerializeField] private Text logText;
        [SerializeField] private Text summaryText;

        [SerializeField] private float tickDurationSeconds = 0.1f;
        [SerializeField] private int totalTicks = 1200;

        private void OnEnable()
        {
            if (controller == null)
            {
                return;
            }

            HandleTickChanged(controller.CurrentTick, totalTicks);
            HandleDeliveriesChanged(controller.CompletedDeliveries);
        }

        public void HandleTickChanged(int currentTick, int shiftTotalTicks)
        {
            int maxTicks = shiftTotalTicks > 0 ? shiftTotalTicks : totalTicks;
            int remainingTicks = Mathf.Max(0, maxTicks - currentTick);
            float remainingSeconds = remainingTicks * tickDurationSeconds;
            int minutes = Mathf.FloorToInt(remainingSeconds / 60f);
            int seconds = Mathf.FloorToInt(remainingSeconds % 60f);

            if (timerText != null)
            {
                timerText.text = $"Tiempo: {minutes:00}:{seconds:00} (Tick {currentTick}/{maxTicks})";
            }

            if (currentTick >= maxTicks)
            {
                BuildEndShiftSummary();
            }
            else if (summaryText != null)
            {
                summaryText.text = string.Empty;
            }
        }

        public void HandleDeliveriesChanged(int deliveries)
        {
            if (deliveriesText != null)
            {
                deliveriesText.text = $"Entregas: {deliveries}";
            }
        }

        public void HandleShiftLog(string message)
        {
            if (logText != null)
            {
                logText.text = message;
            }
        }

        private void BuildEndShiftSummary()
        {
            if (summaryText == null)
            {
                return;
            }

            List<LogisticsDroneAgent> validDrones = drones.Where(d => d != null).ToList();
            if (validDrones.Count == 0)
            {
                summaryText.text = $"Turno terminado. Entregas totales: {controller?.CompletedDeliveries ?? 0}.";
                return;
            }

            float avgBattery = validDrones.Average(d => d.Battery);
            var stateBreakdown = validDrones
                .GroupBy(d => d.State)
                .OrderByDescending(g => g.Count())
                .Select(g => $"{g.Key}: {g.Count()}");

            summaryText.text =
                $"Fin del turno | Entregas: {controller.CompletedDeliveries} | " +
                $"Bat. media: {avgBattery:0}% | Estados: {string.Join(", ", stateBreakdown)}";
        }
    }
}