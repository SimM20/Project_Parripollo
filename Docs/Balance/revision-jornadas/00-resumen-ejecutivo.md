# Revisión de jornadas — Resumen ejecutivo

Fecha: 2026-12-12 · Rama `development` @ `4c2fd69` · Unity 2022.3.62f3 conectado por MCP (GameScene).
Las cifras son **simuladas** (96.000 runs), no de playtesting.

**Actualización:** la propuesta intermedia fue aprobada y está aplicada en la rama `balance/jornada-240s` (escena + 4 assets). La re-simulación sobre la escena modificada coincide exactamente con la prevista. Estado y forma de revertir en [11](11-plan-de-implementacion.md).

**Actualización 2 (2026-12-13):** con las respuestas P1-P6 se aplicó una v2: Chinchulín, Pata de pollo y Matambre entran a los pedidos (Paty no, queda afuera del juego), Pata de pollo con escala 100, clientes 9 + 2 por noche con tope 25. El mínimo de carbón no cambia. v3: desde la noche 2 el primer cliente llega a los 10 s (cambio de código aprobado), el rato sin clientes baja de 7-14% a ~4%. Detalle en [11](11-plan-de-implementacion.md).

## 1. Qué está pasando hoy

- El reloj de la jornada dura 300 s, pero **la noche real dura ~6 min para el jugador promedio y ~7-7,5 min para el principiante**: después del cartel "Cerrado" quedan 1-2 min atendiendo a los últimos 3 clientes (16-32% de la noche).
- **Todas las noches son iguales**: con 3 lugares, entran ~11-13 clientes por noche en cualquier noche. Los "+4 clientes por noche" solo agrandan las llegadas que se pierden sin aviso (8 → 40). La única escalada real es −1,5% de paciencia por noche y los cortes nuevos de la ruta.
- **Solo se piden 4 cortes**. Paty, Chinchulín, Pata de pollo y Matambre (agregados a las paradas el 4/12) se venden en la tienda pero ningún cliente los pide. La parada 4 (Cachi) no trae nada pedible.
- La economía está sana para el jugador promedio (~$100 de resultado operativo por minuto); el principiante que nunca mejora pierde plata (−$9/min) y la run, como se diseñó en noviembre.

## 2. Por qué las noches se sienten largas

En orden de peso, según la evidencia: (1) **repetición** — mismo volumen y mismo pool de pedidos toda la noche y todas las noches; (2) **cola tras el cierre**; (3) duración del reloj. El tiempo muerto real es bajo (4-10%, casi todo en la apertura) y la cocción de los cortes pedibles es corta (10-35 s).

## 3. Qué se ve afectado si se acorta

- **Dificultad**: baja mucho (menos minutos expuestos a 3 strikes). Al 60% casi nadie pierde.
- **Progresión**: la economía rinde por minuto, así que la ruta se frena en noches en la misma proporción (Parada 3 a la N10: 76% → 3% al 60%).
- **Propinas, carbón y cortes**: no necesitan cambios. Costos e ingresos escalan juntos; el carbón sigue exigiendo 3-5 recargas por celda. El único desajuste es el mínimo de carbón para abrir (10 + 1/día), que queda alto.

## 4-5. Escenarios analizados y resultados

15 variantes × 6 perfiles × 1000 runs × 10 noches: control, 90/80/70/60% con "menos clientes" y "más densidad", "última llamada", tres mixtas y una dinámica. Detalle en [09](09-propuestas-de-balance.md).

| | Control | Conservadora (270 s) | **Intermedia (240 s + compensaciones)** | Profunda (210→270 s, parte simulable) |
|---|---:|---:|---:|---:|
| Noche real, promedio | 364 s | 336 s | **298 s** | 311 s (256 s en N1) |
| Noche real, principiante | 412 s | 378 s | **326 s** | 343 s |
| Strikes por noche (promedio) | 0,80 | 0,71 | **0,77** | 0,85 |
| Cierres por strikes (promedio) | 6,8% | 5,0% | **5,5%** | 7,7% |
| "Aprende" con la run viva a la N10 | 94% | 97% | **99%** | 96% |
| Promedio: Parada 2 | N4 · 23 min | N4 · 22 min | **N3 · 14 min** | N3 · 14 min |
| Promedio: Parada 3 a la N10 | 76% | 64% | **69%** | 71% |
| Resultado operativo por minuto | $100 | $100 | **$94** | $98 |

## 6. Recomendación

**Propuesta intermedia**, solo configuración y reversible: reloj 240 s, clientes 17 + 3, curva de "última llamada", feedback 2,5 s, pérdida de paciencia 2,5%/noche con piso 0,80, paradas 20% más baratas. Deja la noche en ~5 min reales sin bajar la dificultad ni frenar la ruta, y adelanta el primer desbloqueo 9 minutos. Pasos y archivos en [11](11-plan-de-implementacion.md); todos los parámetros en [balance-propuesto.csv](balance-propuesto.csv).

**Opinión crítica**: acortar es necesario pero no suficiente. Si después del playtest las noches siguen sintiéndose largas, el problema es la variedad (R1, R2), y recortar más segundos empeora la dificultad sin arreglarlo. No recomiendo bajar a 210 s ni menos.

## 7. Decisiones que necesito

| # | Pregunta | Por qué importa |
|---|---|---|
| P1 | Los cortes que nadie pide. **Respuesta:** que se pidan, una noche después de comprar la parada (el juego ya lo hacía; faltaba sumarlos a `availableOrderCuts`). Paty no va a estar. **Aplicado:** Chinchulín, Pata y Matambre con peso 2; Pata con escala 180 → 100 (33 s en vez de 88 s). | — |
| P2 | Progresión visible de clientes. **Respuesta:** sí. **Aplicado:** 9 + 2 por noche, tope 25. Con 3 lugares la capacidad es ~8-9 sentados por noche, así que la demanda arranca cerca de ella (se pierde ~1 llegada en la N1 en vez de 8) y la clientela crece con los lugares de la mesa (eficiente: 8 → 12 sentados). | — |
| P3 | Mínimo de carbón. **Respuesta:** "testeá y decidí". **Decisión: sin cambios (10 + 1/día).** 8 + 1 baja la supervivencia del principiante de 59% a 41% (usa el mínimo como guía de compra); 12 fijo da lo mismo que 10 + 1. Lo que se acumula cuesta ~$14/noche. | — |
| P4 | Principiante. **Respuesta:** que sobreviva más del 50%. **Resultado v2:** 59,6% (antes 46%). | — |
| P5 | Cambio por faltante con stock. **Respuesta:** sí, intencional. Sin cambios. | — |
| P6 | Pesos de tipo de cliente en 0. **Respuesta:** se dejan así. | — |
| ~~P7~~ | ~~¿Aprobás la intermedia?~~ Aprobada y aplicada. Falta el playtest A/B contra el control (ver 12). | — |

## Archivos

[01 auditoría](01-auditoria-balance-actual.md) · [02 ritmo](02-auditoria-ritmo-y-duracion.md) · [03 economía](03-modelo-economico.md) · [04 carbón](04-rebalanceo-carbones.md) · [05 cortes](05-rebalanceo-cortes.md) · [06 clientes y propinas](06-rebalanceo-clientes-y-propinas.md) · [07 progresión](07-progresion-y-mejoras.md) · [08 simulaciones](08-simulaciones.md) · [09 propuestas](09-propuestas-de-balance.md) · [10 riesgos](10-riesgos-y-exploits.md) · [11 implementación](11-plan-de-implementacion.md) · [12 QA](12-plan-de-qa-y-playtesting.md) · [balance-actual.csv](balance-actual.csv) · [balance-propuesto.csv](balance-propuesto.csv) · [resultados-simulaciones.csv](resultados-simulaciones.csv) · [resultados-runs.csv](resultados-runs.csv) · [resumen-simulaciones.md](resumen-simulaciones.md)

Documentos de diseño pedidos (GDD, sistemas de progresión, clientela, etc.) **no están en el repo**: la auditoría se apoya en código, assets y los balanceos de noviembre.
