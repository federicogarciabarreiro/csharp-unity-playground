# C# Unity Playground

Espacio de pruebas con ejemplos pequeños de C# y Unity centrados en el código: LINQ, patrones de diseño, grafos y laberintos, steering, IA de decisiones, simulación y estructuras de datos.

Está montado en Unity 6000.3.10f1. En la [guía de demos](DEMO_GUIDE.md) resumo qué problema busca resolver cada ejemplo y enlazo al código.

- [Despliegue en WebGL](https://csharp-unity-playground.fedegarbar.workers.dev)

## Módulos

- [Extensiones LINQ](DEMO_GUIDE.md#extensiones-linq): filtros, búsquedas, lotes y consultas de grilla.
- [Patrones de diseño](DEMO_GUIDE.md#patrones-de-diseño): ejemplos pequeños para separar responsabilidades y combinar objetos.
- [Grafos y laberintos](DEMO_GUIDE.md#grafos-y-laberintos): rutas, generación de laberintos y consultas espaciales.
- [Steering y multitudes](DEMO_GUIDE.md#steering-y-multitudes): seguimiento de rutas, esquiva de obstáculos y movimiento en grupo.
- [IA de decisiones](DEMO_GUIDE.md#ia-de-decisiones): árboles de comportamiento, GOAP, Utility AI y algoritmo genético.
- [Simulación y herramientas](DEMO_GUIDE.md#simulación-y-herramientas): ticks fijos, historial con replay e inventario con LINQ.
- [Async y estructuras de datos](DEMO_GUIDE.md#async-y-estructuras-de-datos): tareas cancelables y ejemplos de `Queue` y `Stack`.

Las [herramientas auxiliares](DEMO_GUIDE.md#herramientas-auxiliares) van aparte de las demos y se detallan en la guía.

### Demo integrada

- [Centro de control y logística autónoma](DEMO_GUIDE.md#demo-integrada-y-xr): simulación operativa (`09_IntegratedDemo`) donde una flota de drones recoge y entrega cajas sobre un tablero dinámico mientras resuelve laberintos, calcula rutas (Dijkstra/A*), replanifica ante bloqueos con GOAP, gestiona su batería y evita drones rivales. Todo se controla desde 12 mesas desacopladas que comparten los mismos botones y palancas entre PC (HUD + Cinemachine) y OpenXR activado bajo demanda.

## Autoría y licencia

Federico Garcia Barreiro — Licencia MIT.

- [Portfolio](https://portfolio.fedegarbar.workers.dev)
- [Repositorio en GitHub](https://github.com/federicogarciabarreiro/csharp-unity-playground)
