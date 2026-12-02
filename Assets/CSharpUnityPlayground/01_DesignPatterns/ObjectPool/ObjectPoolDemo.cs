// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class ObjectPoolDemo : MonoBehaviour
    {
        [Header("Echo Pool — Autocrecimiento")]
        [SerializeField] private int initialPoolSize = 4;
        [SerializeField] private int growthStep = 2;
        [SerializeField] private int maxPoolCapacity = 20;

        [Header("Lanzamiento de cubos")]
        [SerializeField] private Vector3 spawnOrigin = new Vector3(-2.4f, 0.45f, 0f);
        [SerializeField] private Vector3 travelDirection = new Vector3(1f, 0f, 0f);
        [SerializeField] private float projectileSpeed = 4.2f;
        [SerializeField] private float maxTravelDistance = 5.4f;

        private readonly List<PooledProjectileCube> _allSpawnedCubes = new List<PooledProjectileCube>();
        private CubeObjectPool<PooledProjectileCube> _pool;
        private Transform _emitterCube;
        private int _totalActivations;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: Echo Pool con 4 cubos iniciales (+2 al crecer). Pulsa [F] para lanzar.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupEmitter();
            InitializeEchoPool();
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
                if (keyboard.fKey.wasPressedThisFrame)
                {
                    SpawnFromEchoPool();
                }

                if (keyboard.cKey.wasPressedThisFrame)
                {
                    RecycleAllActiveCubes();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetEchoPoolDemo();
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Object Pool (Echo Pool)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lanzar [F]", buttonStyle, GUILayout.Height(38)))
            {
                SpawnFromEchoPool();
            }

            if (GUILayout.Button("Recoger [C]", buttonStyle, GUILayout.Height(38)))
            {
                RecycleAllActiveCubes();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetEchoPoolDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado del Echo Pool", titleStyle);
            int active = _pool != null ? _pool.ActiveCount : 0;
            int available = _pool != null ? _pool.AvailableCount : 0;
            int total = _pool != null ? _pool.TotalCount : 0;
            int maxCap = _pool != null ? _pool.MaxCapacity : maxPoolCapacity;
            int growths = _pool != null ? _pool.GrowthCount : 0;

            GUILayout.Label($"• Activos: {active} | Libres: {available} | Capacidad: {total}/{maxCap}", infoStyle);
            GUILayout.Label($"• Crecimientos: {growths} (+{_pool?.GrowthStep ?? growthStep} al agotar) | Lanzamientos: {_totalActivations}", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Crear y destruir cubos durante la partida cuesta; un pool pequeño también puede quedarse sin unidades.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Echo Pool reutiliza cubos y añade un bloque cuando se queda sin libres, hasta llegar al límite.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• CubeObjectPool<T>: presta cubos y amplia el pool automáticamente (+growthStep) si no quedan libres.\n" +
                "• PooledProjectileCube: avanza el cubo y lo devuelve al pool al completar su recorrido.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "var cubo = pool.Get(out bool grew, out int added);\n" +
                "pool.Release(cubo);",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void SetupEmitter()
        {
            if (_emitterCube != null) return;

            GameObject emitter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            emitter.name = "EchoPoolEmitterCube";
            emitter.transform.SetParent(transform, worldPositionStays: true);
            emitter.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            emitter.transform.position = spawnOrigin - travelDirection.normalized * 0.85f;
            _emitterCube = emitter.transform;
            SetRendererColor(_emitterCube, new Color(0.95f, 0.52f, 0.12f));
        }

        private void InitializeEchoPool()
        {
            DestroyAllSpawnedCubes();
            _totalActivations = 0;

            int safeInitial = Mathf.Max(1, initialPoolSize);
            int safeStep = Mathf.Max(1, growthStep);
            int safeMax = Mathf.Max(safeInitial, maxPoolCapacity);

            _pool = new CubeObjectPool<PooledProjectileCube>(
                createFunc: CreatePooledCube,
                onGet: item =>
                {
                    SetRendererColor(item.transform, Color.green);
                },
                onRelease: item =>
                {
                    item.Deactivate();
                    SetRendererColor(item.transform, Color.cyan);
                },
                initialWarmup: safeInitial,
                growthStep: safeStep,
                maxCapacity: safeMax
            );

            _lastActionLog = $"Echo Pool listo: {safeInitial} cubos iniciales, +{safeStep} por crecimiento (máx. {safeMax}).";
        }

        private PooledProjectileCube CreatePooledCube()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "EchoPooledCube";
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
            SetRendererColor(go.transform, Color.cyan);

            PooledProjectileCube proj = go.AddComponent<PooledProjectileCube>();
            go.SetActive(false);
            _allSpawnedCubes.Add(proj);
            return proj;
        }

        private void SpawnFromEchoPool()
        {
            if (_pool == null) return;

            PooledProjectileCube cube = _pool.Get(out bool grewPool, out int addedByGrowth);
            if (cube == null)
            {
                _lastActionLog = $"Límite máximo ({_pool.MaxCapacity}) alcanzado: no hay cubos libres ni margen de crecimiento.";
                return;
            }

            _totalActivations++;
            float laneZ = spawnOrigin.z + ((_totalActivations % 3) - 1) * 0.55f;
            Vector3 origin = new Vector3(spawnOrigin.x, spawnOrigin.y, laneZ);

            cube.Launch(
                origin,
                travelDirection,
                projectileSpeed,
                maxTravelDistance,
                expired =>
                {
                    _pool.Release(expired);
                    _lastActionLog = $"Cubo reciclado al Echo Pool (libres: {_pool.AvailableCount}/{_pool.TotalCount}).";
                }
            );

            if (grewPool)
            {
                _lastActionLog = $"Echo Pool creció +{addedByGrowth} cubos (capacidad {_pool.TotalCount}/{_pool.MaxCapacity}) y lanzó #{_totalActivations}.";
            }
            else
            {
                _lastActionLog = $"Lanzado #{_totalActivations} desde Echo Pool (activos: {_pool.ActiveCount}, libres: {_pool.AvailableCount}).";
            }
        }

        private void RecycleAllActiveCubes()
        {
            if (_pool == null) return;
            int recycled = _pool.ReleaseAllActive();
            _lastActionLog = recycled > 0
                ? $"Recogidos {recycled} cubos activos al pool (libres: {_pool.AvailableCount}/{_pool.TotalCount})."
                : "No había cubos activos para recoger.";
        }

        private void ResetEchoPoolDemo()
        {
            InitializeEchoPool();
            _lastActionLog = $"Echo Pool reiniciado ({_pool?.AvailableCount ?? 0} cubos libres).";
        }

        private void DestroyAllSpawnedCubes()
        {
            for (int i = 0; i < _allSpawnedCubes.Count; i++)
            {
                if (_allSpawnedCubes[i] != null && _allSpawnedCubes[i].gameObject != null)
                {
                    Destroy(_allSpawnedCubes[i].gameObject);
                }
            }
            _allSpawnedCubes.Clear();
        }

        private void SetRendererColor(Transform target, Color color)
        {
            if (target == null) return;
            Renderer rend = target.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}