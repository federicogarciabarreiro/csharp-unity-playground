# Guía de demos

Aquí resumo cada ejercicio con el mismo enfoque que en los paneles del proyecto: qué situación práctica muestra y qué aporta la solución. Los enlaces llevan al código que implementa cada idea.

## Extensiones LINQ

### Add / Remove Immutable

- **Qué pasa:** Si una lista cambia mientras otro sistema la está recorriendo o consultando, puede dar errores o cambiarle los datos que esperaba encontrar.
- **Qué aporta:** Añadir o quitar devuelve otra secuencia y deja intactos los cubos base de la lista original.
- **Código:** [ImmutableLinqExtensions.cs](Assets/CSharpUnityPlayground/00_LinqExtensions/AddRemoveImmutable/ImmutableLinqExtensions.cs)

### Batch / ChunkByFrame

- **Qué pasa:** Cuando una escena tiene muchos objetos, procesarlos todos de golpe puede alargar un frame y causar tirones.
- **Qué aporta:** Batch agrupa el trabajo; ChunkByFrame reparte esos grupos entre varios frames para que cada uno haga menos.
- **Código:** [BatchChunkLinqExtensions.cs](Assets/CSharpUnityPlayground/00_LinqExtensions/BatchChunk/BatchChunkLinqExtensions.cs)

### GetClosestTo / GetFarthestFrom

- **Qué pasa:** Si varios sistemas necesitan el objetivo más cercano o más lejano, acabarás repitiendo la misma búsqueda.
- **Qué aporta:** Las extensiones permiten reutilizar esa búsqueda y comparar distancias sin calcular la distancia exacta.
- **Código:** [ClosestFarthestLinqExtensions.cs](Assets/CSharpUnityPlayground/00_LinqExtensions/ClosestFarthest/ClosestFarthestLinqExtensions.cs)

### FilterInRadius / FilterInCone

- **Qué pasa:** Para saber qué objetivos están cerca o delante del personaje, cada sistema puede acabar repitiendo las mismas comprobaciones.
- **Qué aporta:** Un filtro comprueba quién está dentro del radio y otro quién queda dentro del cono de visión.
- **Código:** [RadiusConeLinqExtensions.cs](Assets/CSharpUnityPlayground/00_LinqExtensions/RadiusCone/RadiusConeLinqExtensions.cs)

### Shuffle / PickRandom

- **Qué pasa:** Sortear apariciones o recompensas y calcular probabilidades a mano repite código cada vez que necesitas una elección aleatoria.
- **Qué aporta:** Shuffle mezcla una secuencia; PickRandom elige un elemento con la misma probabilidad para todos o dando más opciones a algunos.
- **Código:** [ShufflePickRandomLinqExtensions.cs](Assets/CSharpUnityPlayground/00_LinqExtensions/ShufflePickRandom/ShufflePickRandomLinqExtensions.cs)

### ToGridCoordinates / GetNeighbors

- **Qué pasa:** Al pasar de una posición a una celda hay que vigilar los bordes; un índice mal calculado puede salir de la grilla.
- **Qué aporta:** Una extensión convierte la posición y la otra devuelve solo las celdas vecinas que existen, con o sin diagonales.
- **Código:** [GridNeighborsLinqExtensions.cs](Assets/CSharpUnityPlayground/00_LinqExtensions/GridNeighbors/GridNeighborsLinqExtensions.cs)

## Patrones de diseño

### Builder

- **Qué pasa:** Cuando un objeto tiene muchos datos de configuración, pasarlos todos juntos al constructor cuesta leer y mantener.
- **Qué aporta:** El builder deja nombrar cada decisión y crear la configuración al final con `Build()`.
- **Código:** [CubeSpecBuilder.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Builder/CubeSpecBuilder.cs)

### Command

- **Qué pasa:** Si un botón ejecuta la lógica directamente, luego cuesta repetir una acción o deshacerla.
- **Qué aporta:** Cada comando guarda una acción y cómo deshacerla; el invoker conserva el historial.
- **Código:** [IPlaygroundCommand.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Command/IPlaygroundCommand.cs), [CommandInvoker.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Command/CommandInvoker.cs)

### Decorator

- **Qué pasa:** Si cada combinación de escudo y boost necesita una subclase, pronto hay demasiadas variantes que mantener.
- **Qué aporta:** Los decoradores añaden mejoras al objeto en tiempo de ejecución sin crear una clase para cada combinación.
- **Código:** [CubeStatDecorator.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Decorator/CubeStatDecorator.cs)

### Facade

- **Qué pasa:** Un botón que coordina movimiento, escala e iluminación acaba conociendo demasiados detalles.
- **Qué aporta:** La fachada recibe una orden y llama a los sistemas que hacen falta.
- **Código:** [SceneEnvironmentFacade.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Facade/SceneEnvironmentFacade.cs)

### Factory Method

- **Qué pasa:** Si cada parte del juego crea las variantes por su cuenta, las reglas de tamaño y color se repiten.
- **Qué aporta:** La fábrica concentra la creación y entrega variantes mediante la misma interfaz.
- **Código:** [ICubeFactory.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/FactoryMethod/ICubeFactory.cs), [CubeFactoryVariants.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/FactoryMethod/CubeFactoryVariants.cs)

### Flyweight

- **Qué pasa:** Muchos objetos iguales no necesitan guardar cada uno una copia de su tamaño y color.
- **Qué aporta:** Flyweight comparte la configuración común; cada cubo conserva lo que sí cambia, como su posición.
- **Código:** [CubeFlyweightFactory.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Flyweight/CubeFlyweightFactory.cs)

### Mediator / Event Bus

- **Qué pasa:** Si cada emisor conoce a todos sus receptores, cambiar uno obliga a revisar los demás.
- **Qué aporta:** El bus reparte cada señal a sus suscriptores sin enlazarlos directamente.
- **Código:** [PlaygroundEventBus.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/MediatorEventBus/PlaygroundEventBus.cs)

### Memento

- **Qué pasa:** Para volver atrás no basta con guardar la posición: también hay que recuperar velocidad, rotación y rebotes.
- **Qué aporta:** Cada snapshot guarda el estado completo del cubo para recorrer el historial o rebobinarlo.
- **Código:** [CubeStateMemento.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Memento/CubeStateMemento.cs), [CubeCaretaker.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Memento/CubeCaretaker.cs)

### Object Pool

- **Qué pasa:** Crear y destruir cubos durante la partida cuesta; un pool pequeño también puede quedarse sin unidades.
- **Qué aporta:** Echo Pool reutiliza cubos y añade un bloque cuando se queda sin libres, hasta llegar al límite.
- **Código:** [CubeObjectPool.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/ObjectPool/CubeObjectPool.cs)

### Observer

- **Qué pasa:** Si quien emite una señal llama a cada receptor por separado, añadir o quitar uno obliga a tocar ese código.
- **Qué aporta:** Los observadores se suscriben a los cambios y pueden dejar de escucharlos cuando ya no los necesitan.
- **Código:** [SignalSubject.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Observer/SignalSubject.cs)

### Prototype

- **Qué pasa:** Preparar desde cero cada objeto que comparte una configuración repite el mismo trabajo.
- **Qué aporta:** Se clona un prototipo ya configurado y luego se cambian solo los datos propios de cada copia.
- **Código:** [IPlaygroundPrototype.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Prototype/IPlaygroundPrototype.cs), [CubePrototypeSpec.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Prototype/CubePrototypeSpec.cs)

### Singleton Wrapper

- **Qué pasa:** Cada gestor acaba repitiendo la comprobación para evitar que haya dos instancias activas.
- **Qué aporta:** La clase base concentra el acceso a la instancia y descarta duplicados.
- **Código:** [SingletonWrapper.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/SingletonWrapper/SingletonWrapper.cs)

### State Machine

- **Qué pasa:** Cuando cada modo tiene sus propios condicionales, es fácil mezclar lo que debería hacer un estado con otro.
- **Qué aporta:** Cada estado se ocupa de entrar, actualizarse y salir; el contexto gestiona los cambios.
- **Código:** [CubeStateContext.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/State/CubeStateContext.cs)

### Strategy

- **Qué pasa:** Elegir el movimiento con una cadena de condiciones mezcla la decisión con cada algoritmo.
- **Qué aporta:** Cada estrategia implementa la misma interfaz y se puede cambiar sin reescribir el objeto que la usa.
- **Código:** [IMovementStrategy.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/Strategy/IMovementStrategy.cs)

### Wrapper / Adapter

- **Qué pasa:** El sensor legado devuelve centímetros, pero el resto de la demo espera trabajar en metros.
- **Qué aporta:** El adaptador convierte la medida en un solo sitio y deja que el resto use una interfaz común.
- **Código:** [CentimeterToMeterAdapter.cs](Assets/CSharpUnityPlayground/01_DesignPatterns/WrapperAdapter/CentimeterToMeterAdapter.cs)

## Grafos y laberintos

### A* (A-Star)

- **Qué pasa:** Dijkstra puede visitar muchas celdas antes de acercarse a la meta, aunque ya sepamos dónde está.
- **Qué aporta:** A* suma el coste recorrido y una estimación hasta la meta para decidir qué celda explorar después.
- **Código:** [AStarPathfinder.cs](Assets/CSharpUnityPlayground/03_GraphsAndMazes/AStar/AStarPathfinder.cs)

### BFS

- **Qué pasa:** En una grilla sin costes distintos, interesa saber qué ruta llega con menos pasos.
- **Qué aporta:** BFS revisa primero las celdas cercanas y guarda de dónde llegó para reconstruir el camino.
- **Código:** [BfsPathfinder.cs](Assets/CSharpUnityPlayground/03_GraphsAndMazes/BFS/BfsPathfinder.cs)

### DFS

- **Qué pasa:** A veces solo hace falta recorrer una ruta hasta el fondo y volver cuando ya no quedan salidas.
- **Qué aporta:** DFS usa una pila para seguir una rama y retroceder cuando se queda sin vecinos.
- **Código:** [DfsPathfinder.cs](Assets/CSharpUnityPlayground/03_GraphsAndMazes/DFS/DfsPathfinder.cs)

### Dijkstra

- **Qué pasa:** La ruta con menos celdas no siempre tiene el menor coste si los tramos tienen pesos distintos.
- **Qué aporta:** Dijkstra elige la celda con menor coste acumulado y actualiza el coste de sus vecinas.
- **Código:** [DijkstraPathfinder.cs](Assets/CSharpUnityPlayground/03_GraphsAndMazes/Dijkstra/DijkstraPathfinder.cs)

### Flood Fill

- **Qué pasa:** Para saber qué parte de la grilla está conectada, hay que evitar muros y no visitar la misma celda una y otra vez.
- **Qué aporta:** Flood Fill avanza por las celdas libres y marca cada una al visitarla.
- **Código:** [FloodFillSolver.cs](Assets/CSharpUnityPlayground/03_GraphsAndMazes/FloodFill/FloodFillSolver.cs)

### Generación de laberintos

- **Qué pasa:** Si se colocan muros sin revisar la conexión entre celdas, el inicio puede quedar aislado de la meta.
- **Qué aporta:** El generador abre pasillos conectados y usa una semilla para repetir el mismo laberinto.
- **Código:** [MazeGridGenerator.cs](Assets/CSharpUnityPlayground/03_GraphsAndMazes/MazeGeneration/MazeGridGenerator.cs)

### Merge y Spatial Partition

- **Qué pasa:** Buscar entre todos los objetos cada vez o dejar cada tramo de muro como una pieza separada añade trabajo.
- **Qué aporta:** La partición limita la búsqueda a sectores próximos; Merge junta los tramos de muro contiguos.
- **Código:** [MergeSpatialSolver.cs](Assets/CSharpUnityPlayground/03_GraphsAndMazes/MergeSpatial/MergeSpatialSolver.cs)

## Steering y multitudes

### Flocking (Boids)

- **Qué pasa:** Si cada agente solo va hacia su objetivo, el grupo puede amontonarse o dispersarse.
- **Qué aporta:** Separación, alineación y cohesión ayudan a que los agentes se muevan como grupo.
- **Código:** [FlockingSteering.cs](Assets/CSharpUnityPlayground/04_Steering/Flocking/FlockingSteering.cs)

### Flow Fields

- **Qué pasa:** Si muchas unidades van al mismo destino, calcularles la ruta una por una repite trabajo y puede formar atascos.
- **Qué aporta:** Un mapa de direcciones compartido guía a cada unidad desde la celda en la que está.
- **Código:** [FlowFieldGrid.cs](Assets/CSharpUnityPlayground/04_Steering/FlowFields/FlowFieldGrid.cs)

### Obstacle Avoidance

- **Qué pasa:** Ir directo al objetivo puede acabar en un choque o en cambios de rumbo constantes al esquivar.
- **Qué aporta:** El agente detecta lo que tiene delante y se desvía para rodearlo.
- **Código:** [ObstacleAvoidanceSteering.cs](Assets/CSharpUnityPlayground/04_Steering/ObstacleAvoidance/ObstacleAvoidanceSteering.cs)

### Path Following

- **Qué pasa:** Seguir cada waypoint por separado puede hacer que el agente frene o gire de golpe en cada esquina.
- **Qué aporta:** El agente apunta a un punto más adelante y sigue la ruta con giros más suaves.
- **Código:** [PathFollowingSteering.cs](Assets/CSharpUnityPlayground/04_Steering/PathFollowing/PathFollowingSteering.cs)

### Pursuit y Evade

- **Qué pasa:** Si el objetivo se mueve, perseguir su posición actual deja al agente siempre detrás.
- **Qué aporta:** • Pursuit (verde): predice dónde estará el objetivo (amarillo) para interceptarlo. • Evade (rojo/azul): anticipa la trayectoria futura de la amenaza para esquivarla antes.
- **Código:** [PursuitEvadeSteering.cs](Assets/CSharpUnityPlayground/04_Steering/PursuitEvade/PursuitEvadeSteering.cs)

### Seek, Flee y Arrival

- **Qué pasa:** A velocidad fija, el agente puede pasarse del destino o temblar al intentar quedarse en él.
- **Qué aporta:** • Seek (verde): persigue con inercia y giros suaves. • Flee (rojo/azul): huye al detectar amenaza cerca; frena si está lejos. • Arrival (cian → amarillo): frena al entrar en el radio y se detiene en el destino.
- **Código:** [SteeringBehaviors.cs](Assets/CSharpUnityPlayground/04_Steering/SeekFleeArrival/SteeringBehaviors.cs)

### Wander

- **Qué pasa:** Elegir un punto aleatorio nuevo en cada frame hace que el agente cambie de rumbo bruscamente.
- **Qué aporta:** El objetivo se mueve poco a poco por un círculo delante del agente, así los giros tienen continuidad.
- **Código:** [WanderSteering.cs](Assets/CSharpUnityPlayground/04_Steering/Wander/WanderSteering.cs)

## IA de decisiones

### Behavior Trees

- **Qué pasa:** Cuando un agente tiene que vigilar varias prioridades a la vez, una cadena de condicionales acaba siendo difícil de leer y modificar.
- **Qué aporta:** El árbol revisa las ramas por orden y ejecuta la primera que encaja con la situación.
- **Código:** [BehaviorTreeCore.cs](Assets/CSharpUnityPlayground/05_DecisionAI/BehaviorTrees/BehaviorTreeCore.cs)

### Genetic Algorithm

- **Qué pasa:** Ajustar a mano el ángulo de cada pez para que llegue al objetivo lleva tiempo y cuesta comparar intentos.
- **Qué aporta:** Cada generación conserva los ángulos que llegan más cerca y prueba variaciones para mejorar el resultado.
- **Código:** [FishGeneticSolver.cs](Assets/CSharpUnityPlayground/05_DecisionAI/GeneticAlgorithm/FishGeneticSolver.cs)

### GOAP

- **Qué pasa:** Cuando una meta requiere varios pasos, elegir acciones a mano puede dejar fuera algo necesario, como la llave.
- **Qué aporta:** GOAP combina acciones disponibles para cumplir sus requisitos y llegar a la meta.
- **Código:** [GoapPlanner.cs](Assets/CSharpUnityPlayground/05_DecisionAI/GOAP/GoapPlanner.cs)

### Utility AI

- **Qué pasa:** Decidir con reglas rígidas no se adapta bien cuando cambian varios factores a la vez, como energía y carga.
- **Qué aporta:** Puntúa cada opción con la batería y la carga actuales, y elige la que más conviene en ese momento.
- **Código:** [UtilityEvaluator.cs](Assets/CSharpUnityPlayground/05_DecisionAI/UtilityAI/UtilityEvaluator.cs)

## Simulación y herramientas

### Inventory y Loot (LINQ)

- **Qué pasa:** Al recoger objetos, conviene poder ver qué hay, ordenarlo y vaciar el inventario sin rehacer la grilla a mano.
- **Qué aporta:** El personaje se acerca a los objetos y LINQ permite ordenarlos por tipo o valor, o vaciar la colección; la grilla muestra el resultado.
- **Código:** [InventoryLootLinqSolver.cs](Assets/CSharpUnityPlayground/06_SimulationTools/InventoryLootLinq/InventoryLootLinqSolver.cs)

### Simulación por Ticks

- **Qué pasa:** Si cada paso depende del tiempo entre frames, la simulación puede avanzar a ritmos distintos según el rendimiento.
- **Qué aporta:** Los ticks usan intervalos fijos; así puedes pausar, avanzar de a uno y mantener un ritmo estable.
- **Código:** [FixedTickRunner.cs](Assets/CSharpUnityPlayground/06_SimulationTools/TickSimulation/FixedTickRunner.cs)

### Time y Replay

- **Qué pasa:** Guardar cada estado sin límite hace crecer el historial; crear y destruir objetos al reproducirlo también añade trabajo.
- **Qué aporta:** Guarda un historial limitado y reutiliza un fantasma para reproducirlo sin cambiar el objeto en vivo. A diferencia de Memento, aquí no se restaura el estado original.
- **Código:** [ReplayTimeline.cs](Assets/CSharpUnityPlayground/06_SimulationTools/TimeReplay/ReplayTimeline.cs)

## Async y estructuras de datos

### Async y Cancelación

- **Qué pasa:** Una espera o un proceso de varios pasos no debería congelar la escena ni seguir después de cancelarlo.
- **Qué aporta:** `async/await` deja continuar el juego mientras corre el proceso; el token permite cancelarlo y mostrar su avance.
- **Código:** [AsyncOperationRunner.cs](Assets/CSharpUnityPlayground/07_AsyncAndStructures/AsyncTasks/AsyncOperationRunner.cs)

### Queue (FIFO) y Stack (LIFO)

- **Qué pasa:** Una cola saca primero lo que llegó antes; una pila devuelve antes lo último que guardaste. Si eliges mal, cambia el orden.
- **Qué aporta:** Queue atiende por orden de llegada; Stack devuelve primero lo último añadido. Peek permite consultar el siguiente elemento sin quitarlo.
- **Código:** [StructureCollectionHub.cs](Assets/CSharpUnityPlayground/07_AsyncAndStructures/DataStructures/StructureCollectionHub.cs)

## Herramientas auxiliares

Piezas pequeñas pensadas para reutilizar en escenas o prototipos sin rehacer la misma base cada vez.

### Carga segura de escenas

- **Qué pasa:** Cargar una escena por nombre sin comprobar si existe o si ya se está cargando puede dejar botones sin respuesta o generar errores en consola.
- **Qué aporta:** Valida que la escena esté en Build Settings y centraliza la carga única o aditiva.
- **Código:** [SceneLoaderService.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/SceneLoaderService.cs)

### Temporizador de enfriamiento (Cooldown)

- **Qué pasa:** Si cada habilidad o disparo mantiene su propio contador con `Time.time`, se duplica lógica y es fácil que el enfriamiento se comporte distinto en cada caso.
- **Qué aporta:** Encapsula el tiempo restante, el progreso normalizado y si la acción ya vuelve a estar disponible.
- **Código:** [CooldownTimer.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/CooldownTimer.cs)

### Sensor de proximidad y Triggers

- **Qué pasa:** Detectar qué entra o sale de un área suele mezclar lógica de colisiones con la reacción del juego.
- **Qué aporta:** `ProximitySensorRelay` escanea objetivos cercanos sin pedir memoria en cada consulta y `TriggerEventRelay` reenvía eventos de trigger sin acoplar ambos lados.
- **Código:** [ProximitySensorRelay.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/ProximitySensorRelay.cs), [TriggerEventRelay.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/TriggerEventRelay.cs)

### Llaves e interruptores desacoplados

- **Qué pasa:** Si una puerta o cerradura depende directamente de un objeto concreto de la escena, cuesta reutilizar la mecánica en otros puntos.
- **Qué aporta:** Separa el identificador de llave (`KeyTokenItem`) de la validación en el punto de acceso (`InteractableKeyLock`).
- **Código:** [KeyTokenItem.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/KeyTokenItem.cs), [InteractableKeyLock.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/InteractableKeyLock.cs)

### Ciclo de vida y seguimiento de animaciones

- **Qué pasa:** A veces hace falta disparar una reacción en `Start`, `OnEnable` o al terminar un estado del `Animator` sin crear un script nuevo para cada caso.
- **Qué aporta:** Expone eventos configurables para el ciclo de vida de Unity y detecta cambios de estado en el `Animator`.
- **Código:** [UnityEventLifecycleRelay.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/UnityEventLifecycleRelay.cs), [AnimationStateEventTracker.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/AnimationStateEventTracker.cs)

### Transiciones de UI, audio y cámara

- **Qué pasa:** Los fundidos de pantalla, cambios de pista de música o transiciones de cámara suelen repetirse entre escenas con pequeños cambios.
- **Qué aporta:** `CanvasFadeController` gestiona el alpha y el bloqueo de interacción de un `CanvasGroup`, `SimpleMusicPlayer` suaviza el cambio entre pistas y `CinemachineTransitionEvents` avisa cuando empieza o termina una mezcla si Cinemachine está presente.
- **Código:** [CanvasFadeController.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/CanvasFadeController.cs), [SimpleMusicPlayer.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/SimpleMusicPlayer.cs), [CinemachineTransitionEvents.cs](Assets/CSharpUnityPlayground/08_AuxiliarSimulationTools/CinemachineTransitionEvents.cs)

## Demo integrada y XR

### Centro de logística con drones (propuesta en desarrollo)

- **Qué pasa:** Los drones tienen que entregar paquetes, evitar choques y volver a cargar batería, aunque cambien los pasillos o el jugador provoque un problema.
- **Qué será:** Una demostración de dos minutos en un patio 8×8 con tres drones. Desde una consola se podrá iniciar el turno, cambiar pasillos, provocar una incidencia, deshacer o rebobinar una acción y reiniciar. Al final se mostrarán las entregas completadas.
- **Qué usaríamos y para qué:**
  - **Ticks:** [FixedTickRunner.cs](Assets/CSharpUnityPlayground/06_SimulationTools/TickSimulation/FixedTickRunner.cs) hace que el turno avance al mismo ritmo aunque cambien los FPS.
  - **Estados:** [State Machine](Assets/CSharpUnityPlayground/01_DesignPatterns/State/CubeStateContext.cs) ayuda a saber si cada dron está recogiendo, entregando, evitando algo o recargando, sin mezclar todas esas situaciones.
  - **Command y Memento:** [Command](Assets/CSharpUnityPlayground/01_DesignPatterns/Command/CommandInvoker.cs) guarda las acciones de la consola y [Memento](Assets/CSharpUnityPlayground/01_DesignPatterns/Memento/CubeStateMemento.cs) permite volver a un estado anterior para deshacer o rebobinar.
  - **Rutas y movimiento:** [A*](Assets/CSharpUnityPlayground/03_GraphsAndMazes/AStar/AStarPathfinder.cs) busca un camino por los pasillos abiertos; [Path Following](Assets/CSharpUnityPlayground/04_Steering/PathFollowing/PathFollowingSteering.cs) ayuda a seguirlo sin giros bruscos, y [Obstacle Avoidance](Assets/CSharpUnityPlayground/04_Steering/ObstacleAvoidance/ObstacleAvoidanceSteering.cs) a esquivar.
  - **Eventos:** [Event Bus](Assets/CSharpUnityPlayground/01_DesignPatterns/MediatorEventBus/PlaygroundEventBus.cs) avisa al HUD cuando hay una entrega o una alerta, sin que los drones tengan que conocer la interfaz.
  - **Pool y datos compartidos:** [Object Pool](Assets/CSharpUnityPlayground/01_DesignPatterns/ObjectPool/CubeObjectPool.cs) reutiliza señales; [Flyweight](Assets/CSharpUnityPlayground/01_DesignPatterns/Flyweight/CubeFlyweightFactory.cs) comparte datos iguales entre drones.
  - **LINQ:** serviría para preparar las listas y calcular el resumen al final, no para tomar decisiones en cada frame.
- **PC y XR:** En PC se podrá jugar con teclado, ratón y botones en pantalla. En XR se usarán los controles o el puntero del visor para pulsar esos mismos botones. La simulación y las reglas serán las mismas.
