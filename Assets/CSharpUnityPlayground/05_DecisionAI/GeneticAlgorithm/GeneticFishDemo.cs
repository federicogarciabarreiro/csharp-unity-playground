// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DecisionAI;

namespace CSharpUnityPlayground.DecisionAI.Demos
{
    public class GeneticFishDemo : MonoBehaviour
    {
        [Header("Ajuste sobre la base (8x8)")]
        [SerializeField] private float arenaHalfExtent = 3.2f;
        [SerializeField] private int populationSize = 12;
        [SerializeField] private float baseSpeed = 4.2f;
        [SerializeField] private float roundDuration = 1.6f;
        [SerializeField] private float mutationRate = 0.55f;
        [SerializeField] private float angleMutationDeg = 18f;

        private readonly Vector3 _spawnPoint = new Vector3(-2.3f, 0.20f, -2.2f);
        private Vector3 _desiredPoint = new Vector3(2.1f, 0.20f, 1.9f);

        private readonly List<FishGenome> _genomes = new List<FishGenome>();
        private readonly List<Vector3> _directions = new List<Vector3>();
        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<GameObject> _fishObjs = new List<GameObject>();
        private readonly List<Renderer> _fishRenderers = new List<Renderer>();

        private GameObject _spawnObj;
        private GameObject _targetObj;
        private MaterialPropertyBlock _propBlock;

        private int _generation = 1;
        private float _roundTimer;
        private float _bestFitness;
        private float _closestHitDist = 99f;
        private string _lastActionLog = "Genético activo: los peces salen en línea recta desde el origen buscando el punto deseado.";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            CreateActors();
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

        private void CreateActors()
        {
            _spawnObj = CreateBox("SpawnPoint", new Vector3(0.34f, 0.16f, 0.34f), new Color(0.35f, 0.65f, 0.95f));
            _spawnObj.transform.position = _spawnPoint;

            _targetObj = CreateBox("DesiredPoint", Vector3.one * 0.38f, Color.yellow);
            _targetObj.transform.position = _desiredPoint;

            int count = Mathf.Clamp(populationSize, 6, 20);
            for (int i = 0; i < count; i++)
            {
                GameObject fish = CreateBox($"Fish_{i}", new Vector3(0.28f, 0.24f, 0.44f), Color.cyan);
                _fishObjs.Add(fish);
                _fishRenderers.Add(fish.GetComponent<Renderer>());
                _genomes.Add(default);
                _directions.Add(Vector3.forward);
                _positions.Add(_spawnPoint);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enabled)
            {
                if (keyboard.gKey.wasPressedThisFrame)
                {
                    AdvanceGeneration();
                }
                else if (keyboard.tKey.wasPressedThisFrame)
                {
                    MoveDesiredPoint();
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
            _roundTimer += dt;

            for (int i = 0; i < _genomes.Count; i++)
            {
                FishGenome g = _genomes[i];
                Vector3 pos = _positions[i];
                pos += _directions[i] * (baseSpeed * g.SpeedScale * dt);
                pos.y = 0.20f;
                pos.x = Mathf.Clamp(pos.x, -arenaHalfExtent, arenaHalfExtent);
                pos.z = Mathf.Clamp(pos.z, -arenaHalfExtent, arenaHalfExtent);
                _positions[i] = pos;

                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(_desiredPoint.x, _desiredPoint.z));
                if (d < _closestHitDist)
                {
                    _closestHitDist = d;
                }
            }

            if (_roundTimer >= Mathf.Max(0.5f, roundDuration))
            {
                AdvanceGeneration();
            }
        }

        private void AdvanceGeneration()
        {
            float span = arenaHalfExtent * 2f;
            List<float> scores = new List<float>(_genomes.Count);
            float roundBest = 0f;

            for (int i = 0; i < _genomes.Count; i++)
            {
                float fit = FishGeneticSolver.EvaluateStraightShotFitness(
                    _genomes[i],
                    _spawnPoint,
                    _positions[i],
                    _desiredPoint,
                    span
                );
                scores.Add(fit);
                if (fit > roundBest)
                {
                    roundBest = fit;
                }
            }

            _bestFitness = Mathf.Max(_bestFitness, roundBest);

            float adaptiveMutDeg = Mathf.Lerp(angleMutationDeg, 3.5f, _bestFitness);
            List<FishGenome> next = FishGeneticSolver.EvolveGeneration(
                _genomes,
                scores,
                mutationRate,
                adaptiveMutDeg
            );

            for (int i = 0; i < _genomes.Count && i < next.Count; i++)
            {
                _genomes[i] = next[i];
            }

            _generation++;
            _roundTimer = 0f;
            LaunchFromOrigin();
            _lastActionLog = $"Gen {_generation} | Fitness ronda: {roundBest:0.00} | Mejor: {_bestFitness:0.00} | Dist. mínima: {_closestHitDist:0.00}.";
        }

        private void LaunchFromOrigin()
        {
            for (int i = 0; i < _genomes.Count; i++)
            {
                float rad = _genomes[i].LaunchAngleDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)).normalized;
                _directions[i] = dir;
                _positions[i] = _spawnPoint;
            }
        }

        private void MoveDesiredPoint()
        {
            float x = Random.Range(-arenaHalfExtent * 0.75f, arenaHalfExtent * 0.75f);
            float z = Random.Range(-arenaHalfExtent * 0.75f, arenaHalfExtent * 0.75f);
            _desiredPoint = new Vector3(x, 0.20f, z);
            _closestHitDist = 99f;
            _bestFitness = 0f;
            if (_targetObj != null)
            {
                _targetObj.transform.position = _desiredPoint;
            }
            LaunchFromOrigin();
            _lastActionLog = $"Punto deseado movido a ({x:0.1}, {z:0.1}): los peces aprenden el nuevo ángulo.";
        }

        private void ResetSimulation()
        {
            _generation = 1;
            _roundTimer = 0f;
            _bestFitness = 0f;
            _closestHitDist = 99f;
            _desiredPoint = new Vector3(2.1f, 0.20f, 1.9f);

            if (_targetObj != null)
            {
                _targetObj.transform.position = _desiredPoint;
            }

            for (int i = 0; i < _genomes.Count; i++)
            {
                float angle = Random.Range(0f, 360f);
                float speed = Random.Range(0.85f, 1.15f);
                _genomes[i] = new FishGenome(angle, speed);
            }

            LaunchFromOrigin();
            SyncVisuals();
            _lastActionLog = "Generación 1 lanzada en línea recta desde el punto de origen.";
        }

        private void SyncVisuals()
        {
            for (int i = 0; i < _positions.Count && i < _fishObjs.Count; i++)
            {
                GameObject fish = _fishObjs[i];
                if (fish == null) continue;

                fish.transform.position = _positions[i];
                if (_directions[i].sqrMagnitude > 0.001f)
                {
                    fish.transform.rotation = Quaternion.LookRotation(_directions[i].normalized, Vector3.up);
                }

                Renderer rend = i < _fishRenderers.Count ? _fishRenderers[i] : null;
                if (rend != null && _propBlock != null)
                {
                    Color col = i == 0 ? new Color(0.20f, 0.90f, 0.45f) : Color.cyan;
                    rend.GetPropertyBlock(_propBlock);
                    _propBlock.SetColor("_BaseColor", col);
                    _propBlock.SetColor("_Color", col);
                    rend.SetPropertyBlock(_propBlock);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Algoritmo Genético (Recta -> Punto Deseado)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sig. Gen [G]", buttonStyle, GUILayout.Height(38)))
            {
                AdvanceGeneration();
            }

            if (GUILayout.Button("Mover objetivo [T]", buttonStyle, GUILayout.Height(38)))
            {
                MoveDesiredPoint();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(38)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Estado Evolutivo", titleStyle);
            GUILayout.Label(
                $"• Gen: {_generation} | Mejor Fitness: {_bestFitness:0.00} | Mejor Ángulo: {_genomes[0].LaunchAngleDeg:0.0}°",
                infoStyle
            );

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Ajustar a mano el ángulo de cada pez para que llegue al objetivo lleva tiempo y cuesta comparar intentos.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Cada generación conserva los ángulos que llegan más cerca y prueba variaciones para mejorar el resultado.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Elementos en la base", titleStyle);
            GUILayout.Label(
                "• Origen (azul) | Punto deseado (amarillo) | Peces (cian; mejor en verde).",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "float fit = FishGeneticSolver.EvaluateStraightShotFitness(g, spawn, end, goal, span);\n" +
                "var next = FishGeneticSolver.EvolveGeneration(genomes, scores, mutRate, mutDeg);",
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