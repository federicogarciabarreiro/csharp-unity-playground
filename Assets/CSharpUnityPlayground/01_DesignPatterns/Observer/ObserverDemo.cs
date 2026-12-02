// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class ObserverDemo : MonoBehaviour
    {
        [Header("Posiciones de la cápsula y los 3 cubos")]
        [SerializeField] private Vector3 subjectPosition = new Vector3(0f, 0.85f, 0f);
        [SerializeField]
        private Vector3[] observerPositions =
        {
            new Vector3(-2.0f, 0.5f, -1.2f),
            new Vector3(0.0f, 0.5f, 1.8f),
            new Vector3(2.0f, 0.5f, -1.2f)
        };

        private readonly SignalSubject _subject = new SignalSubject();
        private readonly List<CubeReactionObserver> _observers = new List<CubeReactionObserver>();
        private readonly List<Transform> _spawnedObjects = new List<Transform>();

        private Transform _subjectCapsule;
        private Coroutine _subjectPulseRoutine;
        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: haz clic sobre cada objeto (cubo) para suscribirlo o quitarlo, o pulsa [E] para emitir.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            ResetDemo();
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
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    EmitSignalAction();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetDemo();
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.enabled && mouse.leftButton.wasPressedThisFrame)
            {
                TryToggleClickedCube(mouse.position.ReadValue());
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Observer", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Emitir señal [E]", buttonStyle, GUILayout.Height(40)))
            {
                EmitSignalAction();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(40)))
            {
                ResetDemo();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Suscriptores y señales", titleStyle);
            GUILayout.Label($"• Señales emitidas: {_subject.SignalCount} | Suscritos: {_subject.ObserverCount}/{_observers.Count}", infoStyle);
            GUILayout.Label("• Haz clic sobre cada objeto para suscribirlo / quitarlo | Naranja + salto 1s: Reacción", infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Si quien emite una señal llama a cada receptor por separado, añadir o quitar uno obliga a tocar ese código.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Los observadores se suscriben a los cambios y pueden dejar de escucharlos cuando ya no los necesitan.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• SignalSubject: gestiona suscripciones y emite señales a los objetos suscritos.\n" +
                "• CubeReactionObserver: haz clic sobre cada objeto para suscribirlo o quitarlo; al emitir, salta y se pone naranja 1s.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "subject.Subscribe(cuboObserver);\n" +
                "subject.EmitSignal();",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void TryToggleClickedCube(Vector2 screenPos)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            CubeReactionObserver hitObserver = null;
            float closestDist = float.MaxValue;

            foreach (CubeReactionObserver obs in _observers)
            {
                if (obs == null || obs.Target == null) continue;
                Renderer rend = obs.Target.GetComponent<Renderer>();
                if (rend == null) continue;

                if (rend.bounds.IntersectRay(ray, out float dist) && dist < closestDist)
                {
                    closestDist = dist;
                    hitObserver = obs;
                }
            }

            if (hitObserver == null) return;

            if (hitObserver.IsSubscribed)
            {
                _subject.Unsubscribe(hitObserver);
                hitObserver.SetSubscribed(false);
                _lastActionLog = $"Clic sobre '{hitObserver.ObserverName}': desuscrito ({_subject.ObserverCount}/{_observers.Count} activos).";
            }
            else
            {
                _subject.Subscribe(hitObserver);
                hitObserver.SetSubscribed(true);
                _lastActionLog = $"Clic sobre '{hitObserver.ObserverName}': suscrito ({_subject.ObserverCount}/{_observers.Count} activos).";
            }
        }

        private void EmitSignalAction()
        {
            _subject.EmitSignal();

            if (_subjectCapsule != null)
            {
                if (_subjectPulseRoutine != null)
                {
                    StopCoroutine(_subjectPulseRoutine);
                }
                _subjectPulseRoutine = StartCoroutine(SubjectEmitPulseRoutine());
            }

            _lastActionLog = $"Señal #{_subject.SignalCount} emitida a {_subject.ObserverCount} objeto(s) suscrito(s).";
        }

        private IEnumerator SubjectEmitPulseRoutine()
        {
            SetRendererColor(_subjectCapsule, new Color(0.95f, 0.52f, 0.12f));
            yield return new WaitForSeconds(1.0f);
            if (_subjectCapsule != null)
            {
                SetRendererColor(_subjectCapsule, Color.yellow);
            }
            _subjectPulseRoutine = null;
        }

        private void ResetDemo()
        {
            if (_subjectPulseRoutine != null)
            {
                StopCoroutine(_subjectPulseRoutine);
                _subjectPulseRoutine = null;
            }

            ClearScene();
            _subject.Reset();

            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "SignalSubjectCapsule";
            capsule.transform.SetParent(transform, worldPositionStays: true);
            capsule.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            capsule.transform.position = subjectPosition;
            _subjectCapsule = capsule.transform;
            _spawnedObjects.Add(_subjectCapsule);
            SetRendererColor(_subjectCapsule, Color.yellow);

            int count = Mathf.Min(3, observerPositions.Length);
            for (int i = 0; i < count; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"ObserverCube_{i + 1}";
                cube.transform.SetParent(transform, worldPositionStays: true);
                cube.transform.position = observerPositions[i];
                _spawnedObjects.Add(cube.transform);

                CubeReactionObserver obs = new CubeReactionObserver(
                    $"Objeto {i + 1}",
                    this,
                    cube.transform,
                    observerPositions[i],
                    _propBlock
                );
                obs.ResetState();
                _observers.Add(obs);
                _subject.Subscribe(obs);
            }

            _lastActionLog = "Escena reiniciada: haz clic sobre cada objeto para suscribirlo o quitarlo, o pulsa [E].";
        }

        private void ClearScene()
        {
            foreach (CubeReactionObserver obs in _observers)
            {
                obs?.ResetState();
            }

            foreach (Transform obj in _spawnedObjects)
            {
                if (obj != null) Destroy(obj.gameObject);
            }
            _spawnedObjects.Clear();
            _observers.Clear();
            _subjectCapsule = null;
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