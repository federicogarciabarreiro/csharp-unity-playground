// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DecisionAI;

namespace CSharpUnityPlayground.DecisionAI.Demos
{
    public class UtilityAIDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private float moveSpeed = 3.4f;

        private readonly Vector3 _pickupPos = new Vector3(-2.2f, 0.16f, -2.0f);
        private readonly Vector3 _chargerPos = new Vector3(2.2f, 0.16f, -2.0f);
        private readonly Vector3 _deliveryPos = new Vector3(2.2f, 0.16f, 2.0f);


        private GameObject _agentObj;
        private GameObject _cargoObj;
        private Renderer _agentRenderer;
        private MaterialPropertyBlock _propBlock;

        private Vector3 _agentPos;
        private float _energy = 85f;
        private bool _hasCargo;
        private bool _isCharging;
        private int _deliveries;

        private float _scorePickup;
        private float _scoreDeliver;
        private float _scoreCharge;
        private string _currentChoice = "Recoger";
        private string _lastActionLog = "Utility AI: puntúa Recoger, Entregar y Recargar según estado.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateArena();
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
            GameObject pickup = CreateBox("Util_Pickup", new Vector3(0.72f, 0.14f, 0.72f), new Color(0.20f, 0.85f, 0.42f));
            pickup.transform.position = _pickupPos;

            GameObject charger = CreateBox("Util_Charger", new Vector3(0.72f, 0.14f, 0.72f), new Color(0.95f, 0.68f, 0.18f));
            charger.transform.position = _chargerPos;

            GameObject delivery = CreateBox("Util_Delivery", new Vector3(0.72f, 0.14f, 0.72f), Color.cyan);
            delivery.transform.position = _deliveryPos;

            _agentObj = CreateBox("Util_Agent", Vector3.one * 0.46f, Color.cyan);
            _agentRenderer = _agentObj.GetComponent<Renderer>();

            _cargoObj = CreateBox("Util_Cargo", Vector3.one * 0.24f, new Color(0.95f, 0.82f, 0.25f));
            _cargoObj.SetActive(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    DrainEnergy();
                }
                else if (keyboard.cKey.wasPressedThisFrame)
                {
                    ToggleCargo();
                }
                else if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                }
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                StepSimulation(dt);
                SyncVisuals();
            }
        }

        private void StepSimulation(float dt)
        {
            float e01 = Mathf.Clamp01(_energy / 100f);

            _scoreCharge = _isCharging
                ? 2.0f
                : (_energy < 30f ? Mathf.Clamp01((30f - _energy) / 30f) * 1.6f : (1f - e01) * 0.25f);

            _scorePickup = (!_isCharging && !_hasCargo)
                ? Mathf.Lerp(0.15f, 1.0f, e01)
                : 0.05f;

            _scoreDeliver = (!_isCharging && _hasCargo)
                ? Mathf.Lerp(0.20f, 1.15f, e01)
                : 0.05f;

            Vector3 target;
            if (_isCharging || _scoreCharge >= _scorePickup && _scoreCharge >= _scoreDeliver)
            {
                _currentChoice = "Recargar";
                target = _chargerPos;
            }
            else if (_scoreDeliver >= _scorePickup)
            {
                _currentChoice = "Entregar";
                target = _deliveryPos;
            }
            else
            {
                _currentChoice = "Recoger";
                target = _pickupPos;
            }

            Vector3 flatPos = new Vector3(_agentPos.x, 0f, _agentPos.z);
            Vector3 flatTarget = new Vector3(target.x, 0f, target.z);
            float dist = Vector3.Distance(flatPos, flatTarget);

            if (dist > 0.28f)
            {
                Vector3 dir = (flatTarget - flatPos).normalized;
                _agentPos += dir * (moveSpeed * dt);
                _agentPos.y = 0.24f;
                _agentPos.x = Mathf.Clamp(_agentPos.x, -arenaHalfExtent, arenaHalfExtent);
                _agentPos.z = Mathf.Clamp(_agentPos.z, -arenaHalfExtent, arenaHalfExtent);

                if (!_isCharging)
                {
                    _energy = Mathf.Max(0f, _energy - dt * 5.0f);
                }
            }
            else
            {
                if (_currentChoice == "Recargar")
                {
                    _isCharging = true;
                    _energy = Mathf.Min(100f, _energy + dt * 45f);
                    if (_energy >= 100f)
                    {
                        _isCharging = false;
                        _lastActionLog = "Batería al 100%: reanuda decisión por utilidad.";
                    }
                }
                else if (_currentChoice == "Recoger" && !_hasCargo)
                {
                    _hasCargo = true;
                    _lastActionLog = "Carga recogida (utilidad de Entregar sube).";
                }
                else if (_currentChoice == "Entregar" && _hasCargo)
                {
                    _hasCargo = false;
                    _deliveries++;
                    _lastActionLog = $"Entrega #{_deliveries} completada.";
                }
            }
        }

        private void DrainEnergy()
        {
            _energy = 15f;
            _isCharging = false;
            _lastActionLog = "Energía bajada a 15%: Recargar gana en utilidad.";
        }

        private void ToggleCargo()
        {
            if (_isCharging) return;
            _hasCargo = !_hasCargo;
            _lastActionLog = _hasCargo ? "Carga asignada manualmente." : "Carga retirada.";
        }

        private void ResetSimulation()
        {
            _agentPos = new Vector3(0.0f, 0.24f, 0.0f);
            _energy = 85f;
            _hasCargo = false;
            _isCharging = false;
            _deliveries = 0;
            _currentChoice = "Recoger";
            _lastActionLog = "Utility AI reiniciada.";
        }

        private void SyncVisuals()
        {
            if (_agentObj != null)
            {
                _agentObj.transform.position = _agentPos;
                if (_agentRenderer != null && _propBlock != null)
                {
                    Color col = _currentChoice == "Recargar"
                        ? new Color(0.95f, 0.68f, 0.18f)
                        : (_currentChoice == "Entregar" ? new Color(0.20f, 0.85f, 0.42f) : Color.cyan);
                    _agentRenderer.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", col);
                    _propBlock.SetColor("_Color", col);
                    _agentRenderer.SetPropertyBlock(_propBlock);
                }
            }

            if (_cargoObj != null)
            {
                _cargoObj.SetActive(_hasCargo);
                _cargoObj.transform.position = _agentPos + Vector3.up * 0.36f;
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Utility AI (Puntuación Dinámica)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Bajar Energía [E]", buttonStyle, GUILayout.Height(38)))
            {
                DrainEnergy();
            }

            if (GUILayout.Button("Cambiar carga [C]", buttonStyle, GUILayout.Height(38)))
            {
                ToggleCargo();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("Puntuaciones actuales", titleStyle);
            GUILayout.Label(
                $"• Recoger: {_scorePickup:0.00} | Entregar: {_scoreDeliver:0.00} | Recargar: {_scoreCharge:0.00}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Estado", titleStyle);
            GUILayout.Label(
                $"• Elige: {_currentChoice} | Energía: {_energy:0}% | Entregas: {_deliveries}",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Decidir con reglas rígidas no se adapta bien cuando cambian varios factores a la vez, como energía y carga.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Puntúa cada opción con la batería y la carga actuales, y elige la que más conviene en ese momento.",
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