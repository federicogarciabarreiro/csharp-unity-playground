// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CSharpUnityPlayground.SimulationTools
{
    public enum ItemRarity
    {
        Common,
        Rare,
        Epic
    }

    public enum ItemCategory
    {
        Supply,
        Module,
        KeyItem
    }

    [Serializable]
    public sealed class InventoryItem
    {
        public string Id { get; }
        public string Name { get; }
        public ItemCategory Category { get; }
        public ItemRarity Rarity { get; }
        public int Quantity { get; set; }
        public float UnitWeight { get; }
        public int UnitValue { get; }

        public InventoryItem(
            string id,
            string name,
            ItemCategory category,
            ItemRarity rarity,
            int quantity,
            float unitWeight,
            int unitValue)
        {
            Id = id;
            Name = name;
            Category = category;
            Rarity = rarity;
            Quantity = Math.Max(0, quantity);
            UnitWeight = Math.Max(0f, unitWeight);
            UnitValue = Math.Max(0, unitValue);
        }

        public float TotalWeight => Quantity * UnitWeight;
        public int TotalValue => Quantity * UnitValue;
    }

    [Serializable]
    public sealed class LootTableEntry
    {
        public string Id { get; }
        public string Name { get; }
        public ItemCategory Category { get; }
        public ItemRarity Rarity { get; }
        public float Weight { get; }
        public float UnitWeight { get; }
        public int UnitValue { get; }

        public LootTableEntry(
            string id,
            string name,
            ItemCategory category,
            ItemRarity rarity,
            float weight,
            float unitWeight,
            int unitValue)
        {
            Id = id;
            Name = name;
            Category = category;
            Rarity = rarity;
            Weight = Math.Max(0.01f, weight);
            UnitWeight = Math.Max(0f, unitWeight);
            UnitValue = Math.Max(0, unitValue);
        }
    }

    public static class InventoryLootLinqSolver
    {
        public static float GetTotalWeight(IEnumerable<InventoryItem> items)
        {
            if (items == null) return 0f;
            return items.Where(i => i != null && i.Quantity > 0).Sum(i => i.TotalWeight);
        }

        public static int GetTotalValue(IEnumerable<InventoryItem> items)
        {
            if (items == null) return 0;
            return items.Where(i => i != null && i.Quantity > 0).Sum(i => i.TotalValue);
        }

        public static List<InventoryItem> QueryItems(
            IEnumerable<InventoryItem> items,
            bool onlyHighRarity = false)
        {
            if (items == null) return new List<InventoryItem>();

            IEnumerable<InventoryItem> query = items.Where(i => i != null && i.Quantity > 0);
            if (onlyHighRarity)
            {
                query = query.Where(i => i.Rarity >= ItemRarity.Rare);
            }

            return query
                .OrderByDescending(i => i.Rarity)
                .ThenByDescending(i => i.TotalValue)
                .ThenBy(i => i.Name)
                .ToList();
        }

        public static LootTableEntry RollLoot(IEnumerable<LootTableEntry> table, Func<float> random01 = null)
        {
            if (table == null) return null;

            List<LootTableEntry> valid = table
                .Where(e => e != null && e.Weight > 0f)
                .ToList();

            if (valid.Count == 0) return null;

            float totalWeight = valid.Sum(e => e.Weight);
            float roll = Mathf.Clamp01(random01 != null ? random01() : UnityEngine.Random.value) * totalWeight;

            float cumulative = 0f;
            foreach (LootTableEntry entry in valid)
            {
                cumulative += entry.Weight;
                if (roll <= cumulative)
                {
                    return entry;
                }
            }

            return valid[valid.Count - 1];
        }
    }
}