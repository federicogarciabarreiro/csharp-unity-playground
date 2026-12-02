// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using CSharpUnityPlayground.DesignPatterns;

namespace CSharpUnityPlayground.DesignPatterns.Demos
{
    public class MementoDemo : MonoBehaviour
    {
        [Header("Simulación de caída y rebote irregular")]
        [SerializeField] private float dropHeight = 4.2f;
        [SerializeField] private float gravity = -18f;
        [SerializeField] private float bounceRestitution = 0.65f;
        [SerializeField] private float snapshotInterval = 0.06f;
        [SerializeField] private Vector3 initialRotationEuler = new Vector3(28f, 19f, -34f);

        [Header("Rewind secuencial")]
        [SerializeField] private float rewindStepDelay = 0.08f;

        private readonly CubeCaretaker _caretaker = new CubeCaretaker(100);

        private Transform _cube;
        private float _verticalVelocity;
        private Vector3 _angularVelocity;
        private int _bounceCount;
        private float _snapshotTimer;
        private bool _isSettled;
        private bool _isRewinding;
        private bool _isScrubbing;
        private int _scrubIndex;
        private Coroutine _rewindRoutine;

        private MaterialPropertyBlock _propBlock;
        private string _lastActionLog = "Listo: el cubo cae rotado y rebota. Usa el slider o [R] para rebobinar.";

        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;

        private float CubeHalfExtentY
        {
            get
            {
                if (_cube == null) return 0.5f;
                Bounds b = _cube.GetComponent<Renderer>().bounds;
                return Mathf.Max(0.25f, b.extents.y);
            }
        }

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            CreateTextures();
            SetupCube();
            ResetSimulation();
        }

        private void OnDestroy()
        {
            StopRewindCoroutine();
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
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    ToggleOrStartRewind();
                }

                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ResetSimulation();
                    return;
                }
            }

            if (!_isRewinding && !_isScrubbing && !_isSettled)
            {
                SimulateFallAndBounce(Time.deltaTime);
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

            GUI.Box(new Rect(margin, margin, panelWidth, panelHeight), "Memento (Rewind)", outerStyle);

            Rect innerRect = new Rect(margin + 16f, margin + 44f, panelWidth - 32f, panelHeight - 56f);
            GUILayout.BeginArea(innerRect);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.BeginHorizontal();
            string rewindLabel = _isRewinding ? "Cortar Rewind [R]" : "Rewind [R]";
            if (GUILayout.Button(rewindLabel, buttonStyle, GUILayout.Height(40)))
            {
                ToggleOrStartRewind();
            }

            if (GUILayout.Button("Reiniciar [Space]", buttonStyle, GUILayout.Height(40)))
            {
                ResetSimulation();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Caída, rebote y Rewind", titleStyle);
            string estado = _isScrubbing
                ? "Explorando slider"
                : (_isRewinding ? "Rebobinando" : (_isSettled ? "Detenido" : "Simulando"));

            GUILayout.Label($"• Estado: {estado} | Rebotes: {_bounceCount} | Vel Y: {_verticalVelocity:F1}", infoStyle);
            GUILayout.Label($"• Snapshots en historial: {_caretaker.SavedCount}/{_caretaker.MaxSnapshots}", infoStyle);

            GUILayout.Space(6);
            DrawSnapshotSlider(infoStyle);

            GUILayout.Space(10);


            GUILayout.Space(8);
            GUILayout.Label(_lastActionLog, infoStyle);
            GUILayout.EndVertical();

            GUILayout.Space(10);

            GUILayout.BeginVertical(sectionBoxStyle);
            GUILayout.Label("Qué pasa", titleStyle);
            GUILayout.Label(
                "Para volver atrás no basta con guardar la posición: también hay que recuperar velocidad, rotación y rebotes.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Qué aporta", titleStyle);
            GUILayout.Label(
                "Cada snapshot guarda el estado completo del cubo para recorrer el historial o rebobinarlo.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("¿Qué hace cada pieza?", titleStyle);
            GUILayout.Label(
                "• CubeStateMemento: guarda la fotografía del cubo en un instante.\n" +
                "• CubeCaretaker: conserva hasta 100 estados y permite consultarlos o retroceder.",
                infoStyle
            );

            GUILayout.Space(8);
            GUILayout.Label("Ejemplo de llamada", titleStyle);
            GUILayout.Label(
                "caretaker.Save(new CubeStateMemento(pos, rot, velY, angVel, rebotes, col));\n" +
                "var snap = caretaker[indiceSnapshot];",
                infoStyle
            );
            GUILayout.EndVertical();

            GUILayout.EndArea();
        }

        private void DrawSnapshotSlider(GUIStyle infoStyle)
        {
            int count = _caretaker.SavedCount;
            if (count <= 1)
            {
                GUILayout.Label("• Slider de snapshots: sin historial suficiente todavía", infoStyle);
                return;
            }

            int currentDisplayIndex = _isScrubbing
                ? Mathf.Clamp(_scrubIndex, 0, count - 1)
                : count - 1;

            GUILayout.Label($"• Snapshot: {currentDisplayIndex + 1} / {count}", infoStyle);

            float rawValue = GUILayout.HorizontalSlider(
                currentDisplayIndex,
                0f,
                count - 1,
                GUILayout.Height(24)
            );

            int newIndex = Mathf.RoundToInt(rawValue);
            if (newIndex != currentDisplayIndex)
            {
                StopRewindCoroutine();
                _isRewinding = false;
                _isScrubbing = true;
                _isSettled = false;
                _scrubIndex = newIndex;

                CubeStateMemento snap = _caretaker[_scrubIndex];
                if (snap != null)
                {
                    ApplyMemento(snap);
                    _lastActionLog = $"Slider en snapshot {_scrubIndex + 1}/{count} (rebote #{_bounceCount}).";
                }
            }
            else if (_isScrubbing && Event.current != null && Event.current.type == EventType.MouseUp)
            {
                FinishScrubbingAtCurrentIndex();
            }
        }

        private void FinishScrubbingAtCurrentIndex()
        {
            _isScrubbing = false;
            int keepCount = Mathf.Clamp(_scrubIndex + 1, 1, _caretaker.SavedCount);
            _caretaker.TruncateTo(keepCount);
            _snapshotTimer = 0f;
            _lastActionLog = $"Posición fijada en snapshot {keepCount}/{_caretaker.MaxSnapshots}; reanudando simulación.";
        }

        private void SetupCube()
        {
            if (_cube != null)
            {
                Destroy(_cube.gameObject);
                _cube = null;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "FallingCube";
            go.transform.SetParent(transform, worldPositionStays: true);
            go.transform.localScale = Vector3.one;
            _cube = go.transform;
        }

        private void SimulateFallAndBounce(float dt)
        {
            if (_cube == null) return;

            _verticalVelocity += gravity * dt;
            Vector3 pos = _cube.position;
            pos.y += _verticalVelocity * dt;

            _cube.Rotate(_angularVelocity * dt, Space.World);

            float floorY = CubeHalfExtentY;
            if (pos.y <= floorY)
            {
                pos.y = floorY;

                if (Mathf.Abs(_verticalVelocity) > 1.3f)
                {
                    _verticalVelocity = -_verticalVelocity * bounceRestitution;
                    _bounceCount++;

                    float sign = (_bounceCount % 2 == 0) ? 1f : -1f;
                    _angularVelocity = new Vector3(
                        sign * Random.Range(65f, 155f),
                        Random.Range(40f, 120f),
                        -sign * Random.Range(70f, 160f)
                    );

                    Color bounceCol = GetColorForState(0f, _verticalVelocity);
                    _cube.position = pos;
                    ApplyCubeColor(bounceCol);
                    _caretaker.Save(new CubeStateMemento(pos, _cube.rotation, _verticalVelocity, _angularVelocity, _bounceCount, bounceCol));
                    _lastActionLog = $"Rebote irregular #{_bounceCount} (snapshots: {_caretaker.SavedCount}/{_caretaker.MaxSnapshots}).";
                }
                else
                {
                    _verticalVelocity = 0f;
                    _angularVelocity = Vector3.zero;
                    _isSettled = true;
                    _cube.position = pos;
                    ApplyCubeColor(Color.green);
                    _lastActionLog = "Cubo detenido: se deja de guardar snapshots. Usa el slider o [R] para rebobinar.";
                    return;
                }
            }

            _cube.position = pos;
            Color currentColor = GetColorForState(pos.y - floorY, _verticalVelocity);
            ApplyCubeColor(currentColor);

            _snapshotTimer += dt;
            if (_snapshotTimer >= snapshotInterval)
            {
                _snapshotTimer = 0f;
                _caretaker.Save(new CubeStateMemento(pos, _cube.rotation, _verticalVelocity, _angularVelocity, _bounceCount, currentColor));
            }
        }

        private void ToggleOrStartRewind()
        {
            if (_isScrubbing)
            {
                FinishScrubbingAtCurrentIndex();
            }

            if (_isRewinding)
            {
                StopRewindCoroutine();
                _isRewinding = false;
                _snapshotTimer = 0f;
                _lastActionLog = "Rewind cortado: reanudando simulación desde el punto actual.";
                return;
            }

            if (_caretaker.SavedCount == 0)
            {
                _lastActionLog = "No hay snapshots en el historial para hacer Rewind.";
                return;
            }

            _isSettled = false;
            _isRewinding = true;
            _rewindRoutine = StartCoroutine(RewindRoutine());
        }

        private IEnumerator RewindRoutine()
        {
            WaitForSeconds wait = new WaitForSeconds(Mathf.Max(0.01f, rewindStepDelay));

            while (_isRewinding && _cube != null && _caretaker.TryPopLast(out CubeStateMemento snap))
            {
                ApplyMemento(snap);
                _lastActionLog = $"Rewind secuencial -> snapshots restantes: {_caretaker.SavedCount}/{_caretaker.MaxSnapshots}.";
                yield return wait;
            }

            _rewindRoutine = null;
            _isRewinding = false;
            _isSettled = false;
            _snapshotTimer = 0f;
            _lastActionLog = "Rewind completado hasta el inicio: vuelve a simular y a guardar snapshots.";
        }

        private void ApplyMemento(CubeStateMemento snap)
        {
            if (_cube == null || snap == null) return;

            _cube.position = snap.Position;
            _cube.rotation = snap.Rotation;
            _verticalVelocity = snap.VerticalVelocity;
            _angularVelocity = snap.AngularVelocity;
            _bounceCount = snap.BounceCount;
            ApplyCubeColor(snap.TintColor);
        }

        private void StopRewindCoroutine()
        {
            if (_rewindRoutine != null)
            {
                StopCoroutine(_rewindRoutine);
                _rewindRoutine = null;
            }
        }

        private void ResetSimulation()
        {
            StopRewindCoroutine();
            _caretaker.Clear();
            _verticalVelocity = 0f;
            _angularVelocity = new Vector3(85f, 55f, -95f);
            _bounceCount = 0;
            _snapshotTimer = 0f;
            _isSettled = false;
            _isRewinding = false;
            _isScrubbing = false;
            _scrubIndex = 0;

            if (_cube != null)
            {
                _cube.rotation = Quaternion.Euler(initialRotationEuler);
                float startY = Mathf.Max(1.0f, dropHeight) + CubeHalfExtentY;
                _cube.position = new Vector3(0f, startY, 0f);
                ApplyCubeColor(Color.cyan);
                _caretaker.Save(new CubeStateMemento(_cube.position, _cube.rotation, _verticalVelocity, _angularVelocity, _bounceCount, Color.cyan));
            }

            _lastActionLog = "Simulación iniciada con rotación inicial. Usa el slider o [R] para rebobinar.";
        }

        private static Color GetColorForState(float heightAboveFloor, float velY)
        {
            if (heightAboveFloor <= 0.05f)
                return Color.green;
            if (velY > 0.2f)
                return Color.yellow;
            return Color.cyan;
        }

        private void ApplyCubeColor(Color color)
        {
            if (_cube == null) return;
            Renderer rend = _cube.GetComponent<Renderer>();
            if (rend == null) return;

            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetColor("_BaseColor", color);
            _propBlock.SetColor("_Color", color);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}