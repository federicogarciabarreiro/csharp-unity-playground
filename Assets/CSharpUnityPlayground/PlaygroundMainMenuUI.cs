// Copyright (c) 2026 Federico Garcia Barreiro
// Licensed under the MIT License. See LICENSE file in the project root.

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CSharpUnityPlayground.Core
{
    public class PlaygroundMainMenuUI : MonoBehaviour
    {
        [System.Serializable]
        public struct CategoryInfo
        {
            public string id;
            public string title;
            public string description;
        }

        [System.Serializable]
        public struct ModuleItem
        {
            public string categoryId;
            public string title;
            public string detailedExplanation;
            public string sceneName;
        }

        [Header("Navegador")]
        [SerializeField] private PlaygroundNavigator navigator;

        [Header("Categorías")]
        [SerializeField]
        private List<CategoryInfo> categories = new List<CategoryInfo>
        {
            new CategoryInfo
            {
                id = "01",
                title = "01. Extensiones LINQ",
                description = "Colecciones inmutables, consultas de distancia, filtros espaciales, lotes por frame y grillas."
            },
            new CategoryInfo
            {
                id = "02",
                title = "02. Patrones de Diseño",
                description = "Desacoplamiento, estados, memoria y eventos con ejemplos prácticos en cubos y cápsulas."
            },
            new CategoryInfo
            {
                id = "03",
                title = "03. Grafos y Laberintos",
                description = "Generación procedural, flood fill, BFS, DFS, Dijkstra, A* y partición espacial."
            },
            new CategoryInfo
            {
                id = "04",
                title = "04. Steering y Multitudes",
                description = "Seek, flee, arrival, persecución predictiva, esquiva, boids y flow fields."
            },
            new CategoryInfo
            {
                id = "05",
                title = "05. IA de Decisiones",
                description = "Planificación con GOAP, algoritmo genético, utilidad (Utility AI) y behavior trees."
            },
            new CategoryInfo
            {
                id = "06",
                title = "06. Simulación y Tools",
                description = "Inventario en grilla 3x3 con LINQ, simulación por ticks y time/replay."
            },
            new CategoryInfo
            {
                id = "07",
                title = "07. Async y Estructuras",
                description = "Tareas asíncronas con async/await y cancelación, más Queue (FIFO) y Stack (LIFO)."
            }
        };

        [Header("Contenido por categoría")]
        [SerializeField]
        private List<ModuleItem> items = new List<ModuleItem>
        {
            new ModuleItem { categoryId = "01", title = "Add / Remove Immutable", detailedExplanation = "Devuelve una nueva secuencia con Concat o Where sin modificar la colección original.", sceneName = "Scene_01_AddRemoveImmutable" },
            new ModuleItem { categoryId = "01", title = "Batch / ChunkByFrame", detailedExplanation = "Divide colecciones grandes en lotes para repartir trabajo entre varios frames.", sceneName = "Scene_02_BatchChunk" },
            new ModuleItem { categoryId = "01", title = "GetClosestTo / GetFarthestFrom", detailedExplanation = "Obtiene el objetivo más cercano o más lejano comparando distancia al cuadrado.", sceneName = "Scene_03_ClosestFarthest" },
            new ModuleItem { categoryId = "01", title = "FilterInRadius / FilterInCone", detailedExplanation = "Filtra elementos por radio y ángulo de visión usando producto escalar.", sceneName = "Scene_04_RadiusCone" },
            new ModuleItem { categoryId = "01", title = "Shuffle / PickRandom", detailedExplanation = "Mezcla secuencias o selecciona elementos aleatorios o ponderados.", sceneName = "Scene_05_ShufflePickRandom" },
            new ModuleItem { categoryId = "01", title = "ToGridCoordinates / GetNeighbors", detailedExplanation = "Convierte posiciones a coordenadas de grilla y consulta celdas vecinas.", sceneName = "Scene_06_GridNeighbors" },

            new ModuleItem { categoryId = "02", title = "Builder", detailedExplanation = "Ensambla configuraciones o entidades complejas paso a paso.", sceneName = "Scene_11_Builder" },
            new ModuleItem { categoryId = "02", title = "Command", detailedExplanation = "Encapsula acciones en grilla 3x3 para ejecutar y deshacer con historial.", sceneName = "Scene_12_Command" },
            new ModuleItem { categoryId = "02", title = "Decorator", detailedExplanation = "Añade mejoras o modificadores dinámicos sin alterar la clase base.", sceneName = "Scene_13_Decorator" },
            new ModuleItem { categoryId = "02", title = "Facade", detailedExplanation = "Coordina subsistemas desde una fachada simple.", sceneName = "Scene_14_Facade" },
            new ModuleItem { categoryId = "02", title = "Factory Method", detailedExplanation = "Crea variantes de cubos en la base.", sceneName = "Scene_15_FactoryMethod" },
            new ModuleItem { categoryId = "02", title = "Flyweight", detailedExplanation = "Comparte datos pesados entre muchas instancias para ahorrar memoria.", sceneName = "Scene_16_Flyweight" },
            new ModuleItem { categoryId = "02", title = "Mediator / Event Bus", detailedExplanation = "Conecta sistemas mediante un canal central sin referencias directas.", sceneName = "Scene_17_MediatorEventBus" },
            new ModuleItem { categoryId = "02", title = "Memento", detailedExplanation = "Guarda y restaura estados en el tiempo para rebobinar posiciones o valores.", sceneName = "Scene_18_Memento" },
            new ModuleItem { categoryId = "02", title = "Object Pooling", detailedExplanation = "Reutiliza instancias para evitar instanciar y destruir en caliente.", sceneName = "Scene_19_ObjectPool" },
            new ModuleItem { categoryId = "02", title = "Observer", detailedExplanation = "Suscribe observadores y notifica cambios de estado.", sceneName = "Scene_20_Observer" },
            new ModuleItem { categoryId = "02", title = "Prototype", detailedExplanation = "Clona y muta un prototipo base para generar copias rápidas.", sceneName = "Scene_21_Prototype" },
            new ModuleItem { categoryId = "02", title = "Singleton Wrapper", detailedExplanation = "Encapsula el acceso global controlado evitando duplicados.", sceneName = "Scene_22_SingletonWrapper" },
            new ModuleItem { categoryId = "02", title = "State Machine (FSM)", detailedExplanation = "Controla estados y transiciones claras.", sceneName = "Scene_23_State" },
            new ModuleItem { categoryId = "02", title = "Strategy", detailedExplanation = "Intercambia comportamientos de movimiento en caliente.", sceneName = "Scene_24_Strategy" },
            new ModuleItem { categoryId = "02", title = "Wrapper / Adapter", detailedExplanation = "Adapta sistemas o APIs a una interfaz uniforme.", sceneName = "Scene_25_WrapperAdapter" },

            new ModuleItem { categoryId = "03", title = "A* (A-Star)", detailedExplanation = "Combina costo recorrido y heurística para buscar rutas óptimas.", sceneName = "Scene_31_AStar" },
            new ModuleItem { categoryId = "03", title = "BFS", detailedExplanation = "Explora por niveles para hallar el camino más corto sin peso.", sceneName = "Scene_32_BFS" },
            new ModuleItem { categoryId = "03", title = "DFS", detailedExplanation = "Recorre rutas en profundidad para explorar o validar caminos.", sceneName = "Scene_33_DFS" },
            new ModuleItem { categoryId = "03", title = "Dijkstra", detailedExplanation = "Calcula rutas de menor costo considerando pesos en cada celda.", sceneName = "Scene_34_Dijkstra" },
            new ModuleItem { categoryId = "03", title = "Flood Fill", detailedExplanation = "Expande una búsqueda desde un origen para hallar zonas conectadas.", sceneName = "Scene_35_FloodFill" },
            new ModuleItem { categoryId = "03", title = "Generación de Laberintos", detailedExplanation = "Construye laberintos conectados con cubos.", sceneName = "Scene_36_MazeGeneration" },
            new ModuleItem { categoryId = "03", title = "Merge y Spatial Partition", detailedExplanation = "Agrupa bloques o divide el espacio para acelerar búsquedas.", sceneName = "Scene_37_MergeSpatial" },

            new ModuleItem { categoryId = "04", title = "Flocking (Boids)", detailedExplanation = "Coordina grupos con separación, alineación y cohesión entre vecinos.", sceneName = "Scene_41_Flocking" },
            new ModuleItem { categoryId = "04", title = "Flow Fields", detailedExplanation = "Usa un mapa de vectores sobre el suelo para guiar múltiples unidades.", sceneName = "Scene_42_FlowFields" },
            new ModuleItem { categoryId = "04", title = "Obstacle Avoidance", detailedExplanation = "Detecta obstáculos por delante y ajusta la dirección para rodearlos.", sceneName = "Scene_43_ObstacleAvoidance" },
            new ModuleItem { categoryId = "04", title = "Path Following", detailedExplanation = "Sigue una secuencia de puntos o trayectorias en el entorno.", sceneName = "Scene_44_PathFollowing" },
            new ModuleItem { categoryId = "04", title = "Pursuit y Evade", detailedExplanation = "Anticipa la posición futura de un objetivo en movimiento para interceptar o esquivar.", sceneName = "Scene_45_PursuitEvade" },
            new ModuleItem { categoryId = "04", title = "Seek, Flee y Arrival", detailedExplanation = "Fuerzas de persecución, huida y frenado suave al llegar al destino.", sceneName = "Scene_46_SeekFleeArrival" },
            new ModuleItem { categoryId = "04", title = "Wander", detailedExplanation = "Genera movimiento errático y natural para desplazamientos libres o patrullas.", sceneName = "Scene_47_Wander" },

            new ModuleItem { categoryId = "05", title = "Behavior Trees", detailedExplanation = "Estructura decisiones en secuencias y selectores modulares.", sceneName = "Scene_51_BehaviorTrees" },
            new ModuleItem { categoryId = "05", title = "Genetic Algorithm", detailedExplanation = "Evoluciona parámetros o comportamientos mediante selección y mutación.", sceneName = "Scene_52_GeneticAlgorithm" },
            new ModuleItem { categoryId = "05", title = "GOAP", detailedExplanation = "Encadena acciones según precondiciones y efectos para cumplir una meta.", sceneName = "Scene_53_GOAP" },
            new ModuleItem { categoryId = "05", title = "Utility AI", detailedExplanation = "Puntúa acciones según necesidades actuales y elige la de mayor valor.", sceneName = "Scene_54_UtilityAI" },

            new ModuleItem { categoryId = "06", title = "Inventory y Loot (LINQ)", detailedExplanation = "Recoge ítems en grilla 3x3 (máx. 9) y ordena o vacía con LINQ.", sceneName = "Scene_61_InventoryLootLinq" },
            new ModuleItem { categoryId = "06", title = "Simulación por Ticks", detailedExplanation = "Ejecuta la lógica de simulación a pasos fijos independiente de los FPS.", sceneName = "Scene_62_TickSimulation" },
            new ModuleItem { categoryId = "06", title = "Time y Replay System", detailedExplanation = "Guarda las últimas 15 snapshots con marcas verdes y reproduce con fantasma.", sceneName = "Scene_63_TimeReplay" },

            new ModuleItem { categoryId = "07", title = "Async y Cancelación", detailedExplanation = "Ejecuta lotes asíncronos con async/await y CancellationTokenSource.", sceneName = "Scene_71_AsyncTasks" },
            new ModuleItem { categoryId = "07", title = "Queue (FIFO) y Stack (LIFO)", detailedExplanation = "Compara cola FIFO (izquierda sin reacomodar) y pila LIFO con Peek.", sceneName = "Scene_72_DataStructures" }
        };

        private string _selectedCategoryId;
        private string _statusMessage = "Elige una categoría";
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;
        private Texture2D _footerBgTex;

        private void Awake()
        {
            if (navigator == null)
            {
                navigator = GetComponent<PlaygroundNavigator>();
                if (navigator == null)
                {
                    navigator = gameObject.AddComponent<PlaygroundNavigator>();
                }
            }

            CreateTextures();
        }

        private void OnDestroy()
        {
            if (_panelBgTex != null) Destroy(_panelBgTex);
            if (_cardBgTex != null) Destroy(_cardBgTex);
            if (_footerBgTex != null) Destroy(_footerBgTex);
        }

        private void CreateTextures()
        {
            _panelBgTex = MakeColorTexture(new Color(0.10f, 0.11f, 0.14f, 0.96f));
            _cardBgTex = MakeColorTexture(new Color(0.16f, 0.18f, 0.22f, 0.98f));
            _footerBgTex = MakeColorTexture(new Color(0.08f, 0.09f, 0.12f, 0.98f));
        }

        private static Texture2D MakeColorTexture(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            const float margin = 18f;
            float screenW = Mathf.Max(480f, Screen.width);
            float screenH = Mathf.Max(360f, Screen.height);

            float outerW = screenW - margin * 2f;
            float outerH = screenH - margin * 2f;

            GUIStyle outerStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelBgTex, textColor = Color.white },
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter,
                padding = new RectOffset(16, 16, 12, 12)
            };

            GUI.Box(new Rect(margin, margin, outerW, outerH), "CSharpUnityPlayground", outerStyle);

            float innerX = margin + 20f;
            float innerY = margin + 46f;
            float innerW = outerW - 40f;
            const float footerH = 42f;
            float bodyH = outerH - 46f - footerH - 16f;

            GUIStyle sectionTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white },
                alignment = TextAnchor.MiddleLeft
            };

          GUIStyle introStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                wordWrap = true,
                normal = { textColor = new Color(0.86f, 0.89f, 0.94f) },
                alignment = TextAnchor.MiddleCenter
            };

            GUIStyle statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                normal = { textColor = new Color(0.78f, 0.81f, 0.86f) },
                alignment = TextAnchor.MiddleRight
            };

            GUIStyle cardBoxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _cardBgTex, textColor = Color.white },
                padding = new RectOffset(14, 14, 12, 12)
            };

            GUIStyle cardTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = Color.white },
                alignment = TextAnchor.UpperLeft
            };

            GUIStyle cardDescStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true,
                normal = { textColor = new Color(0.86f, 0.88f, 0.92f) },
                alignment = TextAnchor.UpperLeft
            };

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUIStyle footerBoxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _footerBgTex, textColor = Color.white },
                padding = new RectOffset(14, 14, 6, 6)
            };

            GUIStyle footerLeftStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.85f, 0.88f, 0.93f) },
                alignment = TextAnchor.MiddleLeft
            };

            GUIStyle footerRightStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.85f, 0.88f, 0.93f) },
                alignment = TextAnchor.MiddleRight
            };

            if (string.IsNullOrEmpty(_selectedCategoryId))
            {
                DrawCategoriesCentered(
                    innerX, innerY, innerW, bodyH,
                    sectionTitleStyle, introStyle, statusStyle,
                    cardBoxStyle, cardTitleStyle, cardDescStyle, buttonStyle
                );
            }
            else
            {
                DrawCategoryItemsCentered(
                    innerX, innerY, innerW, bodyH,
                    sectionTitleStyle, statusStyle,
                    cardBoxStyle, cardTitleStyle, cardDescStyle, buttonStyle
                );
            }

            float footerY = margin + outerH - footerH - 12f;
            GUI.Box(new Rect(innerX, footerY, innerW, footerH), GUIContent.none, footerBoxStyle);
            GUI.Label(new Rect(innerX + 14f, footerY, innerW * 0.65f, footerH), "Federico Garcia Barreiro  •  Licencia MIT", footerLeftStyle);
            GUI.Label(new Rect(innerX + innerW * 0.65f, footerY, innerW * 0.35f - 14f, footerH), "portfolio.fedegarbar.workers.dev", footerRightStyle);
        }

        private void DrawCategoriesCentered(
            float x,
            float y,
            float w,
            float h,
            GUIStyle headerStyle,
            GUIStyle introStyle,
            GUIStyle statusStyle,
            GUIStyle cardBoxStyle,
            GUIStyle cardTitleStyle,
            GUIStyle cardDescStyle,
            GUIStyle buttonStyle)
        {
            const float headerH = 34f;
            const float introH = 48f;

            GUI.Label(new Rect(x, y, w * 0.55f, headerH), "Categorías", headerStyle);
            GUI.Label(new Rect(x + w * 0.55f, y, w * 0.45f, headerH), _statusMessage, statusStyle);

            float introW = Mathf.Min(w, 1100f);
            float introX = x + (w - introW) * 0.5f;
            float introY = y + headerH + 6f;

            GUI.Label(
                new Rect(introX, introY, introW, introH),
                "Espacio de pruebas de C# y Unity (Unity 6000.3.10f1) centrado en el código: LINQ, patrones, grafos, steering, IA, simulación y estructuras de datos. Elige una categoría para abrir cada escena.",
                introStyle
            );

            float gridTop = introY + introH + 14f;
            float gridH = Mathf.Max(160f, h - (gridTop - y) - 4f);

            const int cols = 4;
            const int rows = 2;
            const float gapX = 16f;
            const float gapY = 16f;

            float cardW = (w - gapX * (cols - 1)) / cols;
            float cardH = Mathf.Clamp((gridH - gapY * (rows - 1)) / rows, 135f, 225f);

            float totalRowsH = rows * cardH + (rows - 1) * gapY;
            float startY = gridTop + Mathf.Max(0f, (gridH - totalRowsH) * 0.5f);

            for (int i = 0; i < categories.Count; i++)
            {
                int r = i / cols;
                int c = i % cols;

                float rowOffsetX = 0f;
                if (r == 1)
                {
                    int itemsInRow = categories.Count - cols;
                    float rowWidth = itemsInRow * cardW + (itemsInRow - 1) * gapX;
                    rowOffsetX = (w - rowWidth) * 0.5f;
                }

                float cx = x + rowOffsetX + c * (cardW + gapX);
                float cy = startY + r * (cardH + gapY);

                CategoryInfo cat = categories[i];
                int count = items.Count(m => m.categoryId == cat.id);

                GUI.Box(new Rect(cx, cy, cardW, cardH), GUIContent.none, cardBoxStyle);

                const float pad = 14f;
                const float btnH = 34f;
                GUI.Label(new Rect(cx + pad, cy + pad, cardW - pad * 2f, 26f), $"{cat.title} ({count})", cardTitleStyle);

                float descY = cy + pad + 30f;
                float descH = Mathf.Max(40f, cardH - (descY - cy) - btnH - pad - 8f);
                GUI.Label(new Rect(cx + pad, descY, cardW - pad * 2f, descH), cat.description, cardDescStyle);

                float btnY = cy + cardH - pad - btnH;
                if (GUI.Button(new Rect(cx + pad, btnY, cardW - pad * 2f, btnH), "Ver contenido", buttonStyle))
                {
                    _selectedCategoryId = cat.id;
                    _statusMessage = cat.title;
                }
            }
        }

        private void DrawCategoryItemsCentered(
            float x,
            float y,
            float w,
            float h,
            GUIStyle headerStyle,
            GUIStyle statusStyle,
            GUIStyle cardBoxStyle,
            GUIStyle cardTitleStyle,
            GUIStyle cardDescStyle,
            GUIStyle buttonStyle)
        {
            CategoryInfo currentCat = categories.FirstOrDefault(c => c.id == _selectedCategoryId);
            List<ModuleItem> catItems = items.Where(m => m.categoryId == _selectedCategoryId).ToList();

            const float headerH = 36f;
            const float backBtnW = 165f;

            if (GUI.Button(new Rect(x, y, backBtnW, headerH), "← Volver atrás", buttonStyle))
            {
                _selectedCategoryId = null;
                _statusMessage = "Elige una categoría";
                return;
            }

            GUI.Label(new Rect(x + backBtnW + 14f, y, w * 0.45f, headerH), currentCat.title, headerStyle);
            GUI.Label(new Rect(x + w * 0.62f, y, w * 0.38f, headerH), _statusMessage, statusStyle);

            float gridTop = y + headerH + 12f;
            float gridH = Mathf.Max(180f, h - headerH - 16f);

            int count = Mathf.Max(1, catItems.Count);
            int cols = count <= 3 ? count : (count <= 8 ? 4 : 5);
            int rows = Mathf.CeilToInt(count / (float)cols);

            const float gapX = 14f;
            const float gapY = 14f;

            float cardW = (w - gapX * (cols - 1)) / cols;
            float cardH = Mathf.Clamp((gridH - gapY * (rows - 1)) / rows, 145f, 220f);

            float totalRowsH = rows * cardH + (rows - 1) * gapY;
            float startY = gridTop + Mathf.Max(0f, (gridH - totalRowsH) * 0.5f);

            for (int i = 0; i < catItems.Count; i++)
            {
                int r = i / cols;
                int c = i % cols;

                int itemsInThisRow = Mathf.Min(cols, catItems.Count - r * cols);
                float rowWidth = itemsInThisRow * cardW + (itemsInThisRow - 1) * gapX;
                float rowOffsetX = (w - rowWidth) * 0.5f;

                float cx = x + rowOffsetX + c * (cardW + gapX);
                float cy = startY + r * (cardH + gapY);

                ModuleItem item = catItems[i];
                bool available = Application.CanStreamedLevelBeLoaded(item.sceneName);

                GUI.Box(new Rect(cx, cy, cardW, cardH), GUIContent.none, cardBoxStyle);

                const float pad = 12f;
                const float btnH = 32f;
                GUI.Label(new Rect(cx + pad, cy + pad, cardW - pad * 2f, 26f), item.title, cardTitleStyle);

                float descY = cy + pad + 28f;
                float descH = Mathf.Max(40f, cardH - (descY - cy) - btnH - pad - 6f);
                GUI.Label(new Rect(cx + pad, descY, cardW - pad * 2f, descH), item.detailedExplanation, cardDescStyle);

                float btnY = cy + cardH - pad - btnH;
                GUI.enabled = available;
                string label = available ? "Abrir escena" : "Pendiente en Build";
                if (GUI.Button(new Rect(cx + pad, btnY, cardW - pad * 2f, btnH), label, buttonStyle))
                {
                    _statusMessage = $"Cargando {item.sceneName}...";
                    navigator.LoadSceneSafe(item.sceneName);
                }
                GUI.enabled = true;
            }
        }
    }
}