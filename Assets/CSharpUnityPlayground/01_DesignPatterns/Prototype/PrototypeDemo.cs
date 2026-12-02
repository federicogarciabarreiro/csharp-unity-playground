// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class PrototypeDemo : MonoBehaviour
    {
        private const int MaxCubesInBase = 9;

        [Header("Distribución compacta en la base (máx. 9)")]
        [SerializeField] private float spacingX = 1.45f;
        [SerializeField] private float spacingZ = 1.45f;
        [SerializeField] private int columns = 3;

        private static readonly Color[] PrototypePalette =
        {
            new Color(0.95f, 0.52f, 0.12f),
            new Color(0.25f, 0.75f, 1.0f),
            Color.green,
            Color.yellow
        };

        private readonly List<GameObject> _spawnedCubes = new List<GameObject>();
        private CubePrototypeSpec _prototypeSpec;
        private GameObject _prototypeVisual;
        private int _paletteIndex;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: pulsa [C] para clonar el prototipo o [M] para mutar el prototipo base.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            ResetPrototypeScene();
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

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.cKey.wasPressedThisFrame)
                {
                    ClonePrototype();
                }

                if (keyboard.mKey.wasPressedThisFrame)
                {
                    MutatePrototype();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetPrototypeScene();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Prototype", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            GUI.enabled = _spawnedCubes.Count < MaxCubesInBase;
            if (GUILayout.Button("Clonar [C]", buttonStyle, GUILayout.Height(40)))
            {
                ClonePrototype();
            }
            GUI.enabled = true;

            if (GUILayout.Button("Mutar [M]", buttonStyle, GUILayout.Height(40)))
            {
                MutatePrototype();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(40)))
            {
                ResetPrototypeScene();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Prototipo y clones", titleStyle);
            float protoScale = _prototypeSpec != null ? _prototypeSpec.Scale.x : 1f;
            GUILayout.Label($"• Cubos en base: {_spawnedCubes.Count}/{MaxCubesInBase} | Escala prototipo: {protoScale:F2}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Preparar desde cero cada objeto que comparte una configuración repite el mismo trabajo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Se clona un prototipo ya configurado y luego se cambian solo los datos propios de cada copia.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• IPlaygroundPrototype<T> / CubePrototypeSpec: define Clone() copiando escala, rotación y color.\n" +
                "• PrototypeDemo: clona el prototipo en la base o muta el prototipo para futuros clones.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "CubePrototypeSpec copia = prototipo.Clone();\n" +
                "SpawnCubeFromSpec(copia, slotPos);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void ClonePrototype()
        {
            if (_prototypeSpec == null) return;

            if (_spawnedCubes.Count >= MaxCubesInBase)
            {
                _lastActionLog = $"Máximo de {MaxCubesInBase} cubos en la base alcanzado. Pulsa Reiniciar [Space].";
                return;
            }

            CubePrototypeSpec clonedSpec = _prototypeSpec.Clone();
            Vector3 slotPos = GetNextSlotPosition(_spawnedCubes.Count);
            GameObject cloneGo = CreateCubeFromSpec($"PrototypeClone_{_spawnedCubes.Count + 1}", clonedSpec, slotPos);
            _spawnedCubes.Add(cloneGo);

            _lastActionLog = $"Clonado '{clonedSpec.Label}' ({_spawnedCubes.Count}/{MaxCubesInBase}).";
        }

        private void MutatePrototype()
        {
            if (_prototypeSpec == null) return;

            _paletteIndex = (_paletteIndex + 1) % PrototypePalette.Length;
            float nextSize = _prototypeSpec.Scale.x >= 1.25f ? 0.85f : _prototypeSpec.Scale.x + 0.2f;

            _prototypeSpec.TintColor = PrototypePalette[_paletteIndex];
            _prototypeSpec.Scale = Vector3.one * nextSize;
            _prototypeSpec.Rotation = Quaternion.Euler(0f, (_paletteIndex * 22f) % 90f, 0f);

            RefreshPrototypeVisual();
            _lastActionLog = $"Prototipo mutado (escala {nextSize:F2}). Los próximos clones [C] usarán este nuevo estado.";
        }

        private void RefreshPrototypeVisual()
        {
            if (_prototypeVisual == null || _prototypeSpec == null) return;

            Vector3 slotPos = GetNextSlotPosition(0);
            _prototypeVisual.transform.localScale = _prototypeSpec.Scale;
            _prototypeVisual.transform.rotation = _prototypeSpec.Rotation;
            _prototypeVisual.transform.position = new Vector3(slotPos.x, _prototypeSpec.Scale.y * 0.5f, slotPos.z);
            ApplyColor(_prototypeVisual, _prototypeSpec.TintColor);
        }

        private GameObject CreateCubeFromSpec(string objectName, CubePrototypeSpec spec, Vector3 groundPos)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = spec.Scale;
            go.transform.rotation = spec.Rotation;
            go.transform.position = new Vector3(groundPos.x, spec.Scale.y * 0.5f, groundPos.z);
            ApplyColor(go, spec.TintColor);
            return go;
        }

        private Vector3 GetNextSlotPosition(int index)
        {
            int cols = Mathf.Clamp(columns, 1, 3);
            int maxRows = Mathf.CeilToInt(MaxCubesInBase / (float)cols);

            int col = index % cols;
            int row = index / cols;

            float offsetX = (col - (cols - 1) * 0.5f) * spacingX;
            float offsetZ = ((maxRows - 1) * 0.5f - row) * spacingZ;
            return new Vector3(offsetX, 0f, offsetZ);
        }

        private void ResetPrototypeScene()
        {
            for (int i = 0; i < _spawnedCubes.Count; i++)
            {
                if (_spawnedCubes[i] != null)
                {
                    Destroy(_spawnedCubes[i]);
                }
            }
            _spawnedCubes.Clear();

            if (_prototypeVisual != null)
            {
                Destroy(_prototypeVisual);
                _prototypeVisual = null;
            }

            _paletteIndex = 0;
            _prototypeSpec = new CubePrototypeSpec(
                "CubePrototype",
                Vector3.one,
                Quaternion.identity,
                PrototypePalette[_paletteIndex],
                generation: 0
            );

            Vector3 firstSlot = GetNextSlotPosition(0);
            _prototypeVisual = CreateCubeFromSpec("CubePrototype_Master", _prototypeSpec, firstSlot);
            _spawnedCubes.Add(_prototypeVisual);

            _lastActionLog = "Prototipo inicial listo en el primer hueco. Pulsa [C] para clonar o [M] para mutar.";
        }

        private void ApplyColor(GameObject go, Color color)
        {
            if (go == null || _propBlock == null) return;
            Renderer rend = go.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}