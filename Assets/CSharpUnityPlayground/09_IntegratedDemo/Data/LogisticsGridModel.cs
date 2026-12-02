// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CSharpUnityPlayground.IntegratedDemo.Data
{
    public sealed class LogisticsGridModel
    {
        public const int DefaultSize = 8;

        private readonly LogisticsCellType[,] _cells;
        private readonly Dictionary<GateId, bool> _gateOpenStates = new()
        {
            { GateId.Gate1, true },
            { GateId.Gate2, true },
            { GateId.Gate3, true }
        };

        public int Width { get; }
        public int Height { get; }

        public LogisticsGridModel(int width = DefaultSize, int height = DefaultSize)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(width),
                    "El tamaño de la grilla debe ser mayor que cero.");
            }

            Width = width;
            Height = height;
            _cells = new LogisticsCellType[Width, Height];
            BuildDefaultYardLayout();
        }

        public bool IsInsideBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        public bool IsInsideBounds(Vector2Int coord)
        {
            return IsInsideBounds(coord.x, coord.y);
        }

        public LogisticsCellType GetCell(int x, int y)
        {
            return IsInsideBounds(x, y) ? _cells[x, y] : LogisticsCellType.Wall;
        }

        public LogisticsCellType GetCell(Vector2Int coord)
        {
            return GetCell(coord.x, coord.y);
        }

        public void SetCell(int x, int y, LogisticsCellType cellType)
        {
            if (!IsInsideBounds(x, y))
            {
                return;
            }

            _cells[x, y] = cellType;
        }

        public bool IsGateOpen(GateId gateId)
        {
            return _gateOpenStates.TryGetValue(gateId, out bool isOpen) && isOpen;
        }

        public void SetGateOpen(GateId gateId, bool isOpen)
        {
            _gateOpenStates[gateId] = isOpen;
        }

        public bool ToggleGate(GateId gateId)
        {
            bool nextState = !IsGateOpen(gateId);
            _gateOpenStates[gateId] = nextState;
            return nextState;
        }

        public bool IsWalkable(int x, int y)
        {
            if (!IsInsideBounds(x, y))
            {
                return false;
            }

            return _cells[x, y] switch
            {
                LogisticsCellType.Wall => false,
                LogisticsCellType.Gate1 => IsGateOpen(GateId.Gate1),
                LogisticsCellType.Gate2 => IsGateOpen(GateId.Gate2),
                LogisticsCellType.Gate3 => IsGateOpen(GateId.Gate3),
                _ => true
            };
        }

        public bool IsWalkable(Vector2Int coord)
        {
            return IsWalkable(coord.x, coord.y);
        }

        public List<Vector2Int> FindCellsOfType(LogisticsCellType targetType)
        {
            List<Vector2Int> matches = new();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_cells[x, y] == targetType)
                    {
                        matches.Add(new Vector2Int(x, y));
                    }
                }
            }

            return matches;
        }

        public Vector3 CellToWorldCenter(Vector2Int coord, float cellSize = 1f, float yOffset = 0f)
        {
            float half = cellSize * 0.5f;
            return new Vector3(
                (coord.x * cellSize) + half,
                yOffset,
                (coord.y * cellSize) + half);
        }

        public Vector2Int WorldToCell(Vector3 worldPos, float cellSize = 1f)
        {
            if (cellSize <= 0f)
            {
                cellSize = 1f;
            }

            int x = Mathf.FloorToInt(worldPos.x / cellSize);
            int y = Mathf.FloorToInt(worldPos.z / cellSize);
            return new Vector2Int(x, y);
        }

        private void BuildDefaultYardLayout()
        {
            if (Width != 8 || Height != 8)
            {
                return;
            }

            _cells[2, 1] = LogisticsCellType.Wall;
            _cells[2, 2] = LogisticsCellType.Wall;
            _cells[2, 4] = LogisticsCellType.Wall;
            _cells[2, 5] = LogisticsCellType.Wall;

            _cells[5, 2] = LogisticsCellType.Wall;
            _cells[5, 3] = LogisticsCellType.Wall;
            _cells[5, 5] = LogisticsCellType.Wall;
            _cells[5, 6] = LogisticsCellType.Wall;

            _cells[2, 3] = LogisticsCellType.Gate1;
            _cells[4, 2] = LogisticsCellType.Gate2;
            _cells[5, 4] = LogisticsCellType.Gate3;

            _cells[0, 1] = LogisticsCellType.Pickup;
            _cells[0, 6] = LogisticsCellType.Pickup;

            _cells[7, 1] = LogisticsCellType.Dropoff;
            _cells[7, 6] = LogisticsCellType.Dropoff;

            _cells[3, 0] = LogisticsCellType.Charger;
            _cells[4, 7] = LogisticsCellType.Charger;
        }
    }
}