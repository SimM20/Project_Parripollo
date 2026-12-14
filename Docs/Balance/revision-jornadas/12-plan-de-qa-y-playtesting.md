# 12 — Plan de QA y playtesting

El proyecto no tiene tests automáticos (0 en el Test Runner, igual que en noviembre). Lo automatizable hoy es el simulador; el resto, Play Mode manual o con MCP.

## Automático (Editor)

| Prueba | Cómo | Criterio |
|---|---|---|
| Regresión de balance | `PacingReport` con la escena aprobada vs. `S3-80p` de este informe | Diferencias < 3% en largo, strikes y paradas |
| Autochequeo de ritmo | Incluido en `PacingReport` (lanza excepción) | Ninguna noche sin cierre por strikes más corta que su reloj; cola ≥ 0 |
| Paciencia y pedidos simples | `ResourceBalanceSimulator.SelfCheckEarlyNights()` en Play Mode | Coincide juego/simulador en N1, 2, 3, 4, 6, 10, 15, 20 |
| Tiempos de cocción | `CookTimeTable(null, true)` | Ningún corte pedible con Hecho > 60 s en su escenario medio |

Candidatos a EditMode tests si se agrega el paquete de Test Framework (no lo agrego sin aprobación): `CookingDeliveryEvaluator.EvaluateCut/EvaluateDeliveryFeedback`, `RunEconomyEvaluator.Evaluate`, `DayClock.FormatHour`.

## Casos límite (Play Mode)

| Caso | Pasos | Esperado |
|---|---|---|
| Noche normal | Jugar hasta el cierre | Cierra al reloj, termina al irse el último tras su feedback |
| Último cliente activo al cerrar | Dejar un pedido lento al final | El día no termina hasta que se va; el HUD dice "Cerrado" |
| Retiradas simultáneas | Dejar que 2-3 clientes lleguen a paciencia 0 a la vez | Un strike por cliente, sin doble conteo; `TryEndNight` una sola vez |
| Abandono durante la entrega | Arrastrar el plato y soltarlo cuando el cliente se va | Sin cobro, sin excepción |
| Cambio de pedido | Click derecho con y **sin** faltante real | Hoy cambia en ambos casos (R3) |
| Carbón: sin stock con brasas activas | Gastar todo el stock | La noche sigue; la carne termina con el calor que queda |
| Sin brasas con carne cocida | Dejar apagar todo con carne en Hecho | Se puede entregar |
| Sin carne cruda, con carne para entregar | Vaciar el cooler | Se puede entregar lo cocido; faltante habilitado |
| Tercer strike | Provocar 3 strikes | Cierre anticipado; los que están se atienden; cuenta como noche fallida |
| 3 noches fallidas seguidas | Repetir | Derrota de la run |
| Compra mínima insuficiente | Terminar con menos plata que los mínimos | Derrota económica |
| Stock acumulado | 3 noches comprando de más | Persiste entre noches |
| Mejoras | Comprar Mesa / Radio / Quebracho | Efecto desde la noche siguiente |
| Noche fallida → siguiente | Cerrar por strikes y seguir | Racha +1; paciencia de la noche siguiente correcta |
| Nueva jornada / reinicio de run | "Reintentar = Nueva partida" | Todo vuelve a valores iniciales (dinero, stock, paradas, niveles de mejora en SO) |
| Guardado y carga | No aplica hoy: solo se guardan opciones (`GameSettings`, PlayerPrefs). La run vive en memoria (tracker, `PlayerWallet`, nivel de mejoras en los SO). Cerrar el juego pierde la run. | Confirmar que es lo deseado |
| Framerate bajo/alto | `Application.targetFrameRate` 20 / 144 | Misma duración real del reloj (±1 s) y misma paciencia |
| Pausa | Pausar 30 s en mitad de la noche | Reloj, paciencia y spawn congelados |
| Cambio de vista (parrilla carne/carbón) | Alternar durante el servicio | Sin efecto en tiempos |
| Fin simultáneo | Tercer strike en el mismo frame que el cierre de reloj | Un solo `OnNightEnded` |
| Doble cobro | Entregar dos veces al mismo cliente | Un solo cobro (guarda `IsInFeedback`) |

## Playtest humano (propuesta intermedia vs. control)

- 6-10 jugadores, mitad nuevos. Cada uno juega 3 noches con una configuración y 3 con la otra (orden alternado).
- Medir por noche: duración real, cola tras el cierre, strikes y causa, cortes quemados, carbón al cierre, noche de compra de cada parada.
- Preguntar al cerrar cada noche: "¿querés jugar la siguiente?" (sí/no) y "¿la noche fue corta / justa / larga?".
- Observar: en qué minuto miran el reloj del HUD; si leen el feedback de 2,5 s; si usan el click derecho de faltante sin faltante.
- Umbrales a aprobar: ver el final de 09.
