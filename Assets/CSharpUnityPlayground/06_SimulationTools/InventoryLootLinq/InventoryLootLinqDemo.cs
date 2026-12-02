// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.SimulationTools;
using CSharpUnityPlayground.Steering;

namespace CSharpUnityPlayground.SimulationTools.Demos
{
    public class InventoryLootLinqDemo : MonoBehaviour
    {
        private sealed class WorldPickup
        {
            public GameObject Obj;
            public Vector3 Pos;
            public LootTableEntry Entry;
        }

        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float moveSpeed = 3.4f;
        [SerializeField] private float maxForce = 9.5f;

        private readonly Vector3 _inventoryTrayPos = new Vector3(1.55f, 0.12f, 1.55f);
        private readonly List<InventoryItem> _inventory = new List<InventoryItem>();
        private readonly List<LootTableEntry> _lootTable = new List<LootTableEntry>();
        private readonly List<WorldPickup> _worldPickups = new List<WorldPickup>();
        private readonly List<GameObject> _gridSlotObjs = new List<GameObject>();

        private GameObject _playerObj;
        private GameObject _trayObj;
        private MaterialPropertyBlock _propBlock;

        private Vector3 _playerPos;
        private Vector3 _playerVel;
        private int _spawnCounter;
        private string _sortModeLabel = "Orden recogida";
        private string _lastActionLog = "Pulsa [L] para soltar ítems; el player los recoge y llenan la grilla 3x3.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateArena();
            BuildLootTable();
            ResetSimulation();
        }

        private void OnDestroy()
        {
            if (_panelBgTex != null) Destroy(_panelBgTex);
            if (_cardBgTex != null) Destroy(_cardBgTex);
        }

        private void CreateTextures()
        {
            _panelBgTex = MakeColorTexture(new Color(0.10f, 0.11f, 0.14f, 0.96f));
            _cardBgTex = MakeColorTexture(new Color(0.16f, 0.18f, 0.22f, 0.98f));
        }

        private static Texture2D MakeColorTexture(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private void CreateArena()
        {
            _trayObj = CreateBox("Inventory_Tray_3x3", new Vector3(1.52f, 0.22f, 1.52f), new Color(0.95f, 0.68f, 0.18f));
            _trayObj.transform.position = _inventoryTrayPos;

            _playerObj = CreateBox("Inventory_Player", Vector3.one * 0.46f, Color.cyan);
        }

        private void BuildLootTable()
        {
            _lootTable.Clear();
            _lootTable.Add(new LootTableEntry("suministro", "Ración", ItemCategory.Supply, ItemRarity.Common, 3.5f, 0.5f, 20));
            _lootTable.Add(new LootTableEntry("modulo", "Batería", ItemCategory.Module, ItemRarity.Rare, 2.5f, 0.8f, 75));
            _lootTable.Add(new LootTableEntry("nucleo", "Núcleo", ItemCategory.KeyItem, ItemRarity.Epic, 1.8f, 1.1f, 150));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.lKey.wasPressedThisFrame)
                {
                    DropItemInWorld();
                }
                else if (keyboard.oKey.wasPressedThisFrame)
                {
                    SortByTypeAscending();
                }
                else if (keyboard.dKey.wasPressedThisFrame)
                {
                    SortByValueDescending();
                }
                else if (keyboard.vKey.wasPressedThisFrame)
                {
                    EmptyInventory();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                StepPlayerPickup(dt);
                SyncVisuals();
            }
        }

        private void DropItemInWorld()
        {
            int totalInWorldAndInventory = _worldPickups.Count + GetTotalUnits();
            if (totalInWorldAndInventory >= 9)
            {
                _lastActionLog = "Límite de 9 alcanzado (entre suelo y grilla 3x3). Vacía [V] o reinicia [Space].";
                return;
            }

            LootTableEntry entry = InventoryLootLinqSolver.RollLoot(_lootTable);
            if (entry == null) return;

            _spawnCounter++;

            float angle = _spawnCounter * 1.45f;
            float radius = 1.0f + (_spawnCounter % 3) * 0.55f;
            float x = Mathf.Clamp(Mathf.Cos(angle) * radius, -arenaHalfExtent * 0.72f, 0.45f);
            float z = Mathf.Clamp(Mathf.Sin(angle) * radius, -arenaHalfExtent * 0.72f, 0.45f);

            Vector3 pos = new Vector3(x, 0.16f, z);
            GameObject obj = CreateBox($"Pickup_{_spawnCounter}_{entry.Name}", Vector3.one * 0.30f, GetCategoryColor(entry.Category));
            obj.transform.position = pos;

            _worldPickups.Add(new WorldPickup
            {
                Obj = obj,
                Pos = pos,
                Entry = entry
            });

            _lastActionLog = $"Soltado ({_worldPickups.Count + GetTotalUnits()}/9): {entry.Name} (Tipo {(int)entry.Category}: {entry.Category}).";
        }

        private void StepPlayerPickup(float dt)
        {
            if (_worldPickups.Count == 0)
            {
                _playerVel = Vector3.Lerp(_playerVel, Vector3.zero, dt * 10f);
                return;
            }

            WorldPickup targetPickup = _worldPickups[0];
            Vector3 flatPos = new Vector3(_playerPos.x, 0f, _playerPos.z);
            Vector3 flatGoal = new Vector3(targetPickup.Pos.x, 0f, targetPickup.Pos.z);
            float dist = Vector3.Distance(flatPos, flatGoal);

            if (dist <= 0.34f)
            {
                CollectPickup(targetPickup);
                _worldPickups.RemoveAt(0);
                return;
            }

            bool slowing;
            Vector3 force = SteeringBehaviors.ComputeArrival(
                _playerPos,
                _playerVel,
                targetPickup.Pos,
                moveSpeed,
                maxForce,
                0.75f,
                out slowing
            );

            _playerVel += force * dt;
            _playerVel.y = 0f;
            _playerVel = Vector3.ClampMagnitude(_playerVel, moveSpeed);
            _playerPos += _playerVel * dt;
            _playerPos.y = 0.24f;
            _playerPos.x = Mathf.Clamp(_playerPos.x, -arenaHalfExtent, arenaHalfExtent);
            _playerPos.z = Mathf.Clamp(_playerPos.z, -arenaHalfExtent, arenaHalfExtent);
        }

        private void CollectPickup(WorldPickup pickup)
        {
            if (pickup == null || pickup.Entry == null) return;

            if (pickup.Obj != null)
            {
                Destroy(pickup.Obj);
            }

            if (GetTotalUnits() >= 9)
            {
                _lastActionLog = "Grilla 3x3 llena: no caben más elementos.";
                return;
            }

            LootTableEntry entry = pickup.Entry;
            InventoryItem existing = _inventory.FirstOrDefault(i => i.Id == entry.Id);
            if (existing != null)
            {
                existing.Quantity += 1;
            }
            else
            {
                _inventory.Add(new InventoryItem(
                    entry.Id,
                    entry.Name,
                    entry.Category,
                    entry.Rarity,
                    1,
                    entry.UnitWeight,
                    entry.UnitValue
                ));
            }

            _sortModeLabel = "Orden recogida";
            RebuildGridVisuals();
            _lastActionLog = $"Recogido {entry.Name} y colocado en la grilla 3x3.";
        }

        private void SortByTypeAscending()
        {
            List<InventoryItem> sorted = _inventory
                .Where(i => i != null && i.Quantity > 0)
                .OrderBy(i => i.Category)
                .ThenBy(i => i.UnitValue)
                .ThenBy(i => i.Name)
                .ToList();

            _inventory.Clear();
            _inventory.AddRange(sorted);
            _sortModeLabel = "Tipo ↑";
            RebuildGridVisuals();
            _lastActionLog = "Ordenado por tipo de menor a mayor con LINQ.";
        }

        private void SortByValueDescending()
        {
            List<InventoryItem> sorted = _inventory
                .Where(i => i != null && i.Quantity > 0)
                .OrderByDescending(i => i.UnitValue)
                .ThenBy(i => i.Category)
                .ThenBy(i => i.Name)
                .ToList();

            _inventory.Clear();
            _inventory.AddRange(sorted);
            _sortModeLabel = "Valor ↓";
            RebuildGridVisuals();
            _lastActionLog = "Ordenado por valor de mayor a menor con LINQ.";
        }

        private void EmptyInventory()
        {
            _inventory.Clear();
            _sortModeLabel = "Vacío";
            RebuildGridVisuals();
            _lastActionLog = "Inventario vaciado.";
        }

        private void ResetSimulation()
        {
            for (int i = 0; i < _worldPickups.Count; i++)
            {
                if (_worldPickups[i].Obj != null)
                {
                    Destroy(_worldPickups[i].Obj);
                }
            }
            _worldPickups.Clear();
            _inventory.Clear();

            _playerPos = new Vector3(-1.4f, 0.24f, -1.2f);
            _playerVel = Vector3.zero;
            _spawnCounter = 0;
            _sortModeLabel = "Orden recogida";
            RebuildGridVisuals();
            _lastActionLog = "Simulación reiniciada. Pulsa [L] para soltar ítems.";
        }

        private int GetTotalUnits()
        {
            return _inventory.Where(i => i != null && i.Quantity > 0).Sum(i => i.Quantity);
        }

        private void RebuildGridVisuals()
        {
            for (int i = 0; i < _gridSlotObjs.Count; i++)
            {
                if (_gridSlotObjs[i] != null)
                {
                    Destroy(_gridSlotObjs[i]);
                }
            }
            _gridSlotObjs.Clear();

            int slotIndex = 0;
            float trayTopY = _inventoryTrayPos.y + 0.11f;
            const float cellSize = 0.30f;
            const float cellSpacing = 0.44f;

            foreach (InventoryItem item in _inventory.Where(i => i != null && i.Quantity > 0))
            {
                for (int q = 0; q < item.Quantity; q++)
                {
                    if (slotIndex >= 9) break;

                    int col = slotIndex % 3;
                    int row = slotIndex / 3;

                    float offsetX = (col - 1) * cellSpacing;
                    float offsetZ = (row - 1) * cellSpacing;

                    GameObject cell = CreateBox(
                        $"GridCell_{row}_{col}_{item.Name}",
                        new Vector3(cellSize, 0.22f, cellSize),
                        GetCategoryColor(item.Category)
                    );
                    cell.transform.position = new Vector3(
                        _inventoryTrayPos.x + offsetX,
                        trayTopY + 0.11f,
                        _inventoryTrayPos.z + offsetZ
                    );
                    _gridSlotObjs.Add(cell);
                    slotIndex++;
                }
            }
        }

        private static Color GetCategoryColor(ItemCategory category)
        {
            return category switch
            {
                ItemCategory.KeyItem => new Color(0.75f, 0.35f, 0.95f),
                ItemCategory.Module => new Color(0.20f, 0.85f, 0.42f),
                _ => new Color(0.95f, 0.82f, 0.25f)
            };
        }

        private void SyncVisuals()
        {
            if (_playerObj != null)
            {
                _playerObj.transform.position = _playerPos;
                if (_playerVel.sqrMagnitude > 0.01f)
                {
                    _playerObj.transform.rotation = Quaternion.LookRotation(_playerVel.normalized, Vector3.up);
                }
            }
        }

        private void OnGUI()
        {
            const float margin = 18f;
            float panelWidth = Mathf.Min(560f, Screen.width * 0.45f);
            float panelHeight = Mathf.Max(420f, Screen.height - margin * 2f);

            GUIStyle outerStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelBgTex, textColor = Color.white },
                fontSize = 19,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter,
                padding = new RectOffset(14, 14, 12, 12)
            };

            GUIStyle sectionBoxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _cardBgTex, textColor = Color.white },
                padding = new RectOffset(12, 12, 10, 10)
            };

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 18,
                normal = { textColor = Color.white }
            };

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                fontSize = 16,
                normal = { textColor = new Color(0.86f, 0.88f, 0.92f) }
            };

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            int units = GetTotalUnits();
            float totalWeight = InventoryLootLinqSolver.GetTotalWeight(_inventory);
            int totalValue = InventoryLootLinqSolver.GetTotalValue(_inventory);
            string invSummary = _inventory.Count == 0
                ? "Vacío"
                : string.Join(", ", _inventory.Select(i => $"{i.Name}(T{(int)i.Category},{i.UnitValue}cr) x{i.Quantity}"));

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Inventario Grilla 3x3 y LINQ", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Soltar [L]", buttonStyle, GUILayout.Height(38)))
            {
                DropItemInWorld();
            }

            if (GUILayout.Button("Tipo ↑ [O]", buttonStyle, GUILayout.Height(38)))
            {
                SortByTypeAscending();
            }

            if (GUILayout.Button("Valor ↓ [D]", buttonStyle, GUILayout.Height(38)))
            {
                SortByValueDescending();
            }

            if (GUILayout.Button("Vaciar [V]", buttonStyle, GUILayout.Height(38)))
            {
                EmptyInventory();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(34)))
            {
                ResetSimulation();
            }

            GUILayout.Space(8);
            GUILayout.Label("Inventario (3x3)", titleStyle);
            GUILayout.Label(
                $"• Celdas: {units}/9 | Peso: {totalWeight:0.1} kg | Valor: {totalValue} cr | {_sortModeLabel}",
                infoStyle
            );
            GUILayout.Label($"• {invSummary}", infoStyle);

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Al recoger objetos, conviene poder ver qué hay, ordenarlo y vaciar el inventario sin rehacer la grilla a mano.",
                infoStyle
            );

            GUILayout.Space(6);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "El personaje se acerca a los objetos y LINQ permite ordenarlos por tipo o valor, o vaciar la colección; la grilla muestra el resultado.",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private GameObject CreateBox(string objectName, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = scale;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && _propBlock != null)
            {
                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetColor("_BaseColor", color);
                _propBlock.SetColor("_Color", color);
                rend.SetPropertyBlock(_propBlock);
            }

            return go;
        }
    }
}