# 02 — Ritmo y duración de las noches

Todas las cifras de este documento son **simuladas** (`ResourceBalanceSimulator`, 1000 runs × 10 noches por perfil, semilla 40). No hubo playtesting humano en esta revisión. Ver supuestos en [08-simulaciones.md](08-simulaciones.md).

## Cómo termina una noche (implementado)

1. `CustomerSystem.StartNight` arranca `DayClock` y el spawn juntos.
2. El reloj corre 300 s reales (06:30 → 21:00). Llega un cliente cada `300 / clientesDeLaNoche` s, modulado por la curva de afluencia. **Si los 3 lugares están ocupados, esa llegada se pierde sin aviso.**
3. A los 300 s (o al tercer strike) cierra: no entra nadie más. El HUD muestra "Cerrado".
4. La noche termina cuando se va el último cliente, **después de sus 4 s de feedback**. Recién ahí `GameManager.EndNight` carga `EndScene` (resumen + tienda).
5. Lo que queda en la parrilla (carne y brasas) se pierde al cambiar de escena.

No hay pausas del reloj fuera de `timeScale = 0`. Reloj, paciencia y spawn usan tiempo escalado: no hay dependencia de framerate más allá del tope de `maximumDeltaTime` (todo se frena junto).

## Duración real vs. reloj (control)

| Noche | Promedio: largo real (p10-p90) | Cola tras "Cerrado" | Sin clientes | Lugares llenos | Sentados (media) | Llegan y entran | Llegadas perdidas sin lugar | Atendidos OK | Atendidos/min | Strikes | Cierra por strikes |
|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 362 s (334-392) | 62 s | 10% | 49% | 2,04 | 11,4 | 8,6 | 11,4 | 1,89 | 0,05 | 0% |
| 3 | 356 s (326-390) | 56 s | 7% | 57% | 2,17 | 12,2 | 14,8 | 11,9 | 2,02 | 0,29 | 1% |
| 5 | 366 s (332-406) | 67 s | 6% | 64% | 2,28 | 11,9 | 23,0 | 11,0 | 1,81 | 0,91 | 6% |
| 7 | 374 s (336-416) | 75 s | 5% | 67% | 2,34 | 12,1 | 30,6 | 11,0 | 1,77 | 1,17 | 11% |
| 10 | 365 s (329-407) | 67 s | 4% | 71% | 2,40 | 12,3 | 40,4 | 11,0 | 1,82 | 1,29 | 13% |

| Noche | Principiante: largo real | Cola | Atendidos OK | Strikes | Cierra por strikes |
|---:|---|---:|---:|---:|---:|
| 1 | **443 s (372-516)** | **143 s** | 7,5 | 1,63 | 17% |
| 2 | 432 s | 132 s | 6,4 | 2,92 | 69% |
| 5 | 408 s | 112 s | 6,4 | 3,58 | 89% |
| 10 | 402 s | 105 s | 6,3 | 4,32 | 96% |

Experto: 360-373 s, cola 60-73 s; sube a 15-16 atendidos desde que compra la Mesa extra (N7+).

**Respuesta corta:** la noche dura ~6 min para el jugador promedio y ~7-7,5 min para el que recién empieza. El reloj (5 min) es solo una parte: **entre el 16% y el 32% de la noche ocurre después del cartel de "Cerrado".**

## Duración real vs. duración percibida — diagnóstico

| # | Causa candidata | ¿Explica la sensación? | Evidencia |
|---|---|---|---|
| H2 | **La noche es igual a sí misma de principio a fin, y todas las noches son iguales.** Los lugares están saturados: entran ~11-12 clientes por noche **en todas las noches**; los "+4 clientes por noche" solo agrandan las llegadas perdidas (8,6 → 40,4). La curva de afluencia (picos de almuerzo y cena) casi no se percibe porque los lugares están llenos más de la mitad del tiempo. | **Sí, la principal.** Repetición sin picos. | Atendidos por noche planos (11,4 → 11,0); lugares llenos 49% → 71%. |
| H3 | **Cola después del cierre** de 56-75 s (promedio) y 105-143 s (principiante). El HUD dice "Cerrado" pero queda un minuto o dos de servicio con presión decreciente. | **Sí.** Es tiempo "de más" percibido justo antes del resumen. | Columna "Cola". |
| H1 | **Poca variedad de pedidos**: solo 4 cortes pedibles; 2 de ellos recién en las paradas 2-3. Paty, Chinchulín, Pata y Matambre se compran pero nadie los pide. | **Sí**, agrava la repetición. | `availableOrderCuts`; 01. |
| — | Tiempo muerto sin clientes | No. 4-10% de la noche, casi todo en la apertura (1.er cliente a ~30 s, medido en Play Mode el 17/11). | "Sin clientes". |
| — | Feedback de 4 s que retiene el lugar | Poco. ~46-66 s-lugar por noche (≈ 5% de la capacidad). Bajarlo a 2 s sube 4-5% los atendidos por minuto. | S2 en 08. |
| — | Cocción lenta | No en los cortes pedibles (10-35 s con brasas razonables vs. paciencia media de 138 s). Sí en Pata de pollo (88 s) y Paty (58 s), que hoy no se piden. | 05. |
| — | Paciencia | Generosa: 95 s × 1,0-1,9 por tipo. La presión viene de la saturación, no de esperas imposibles. | 01. |
| — | Transiciones/animaciones | No medibles con el simulador. El cambio a `EndScene` es inmediato al irse el último. | `GameManager.EndNight`. |
| — | Errores de implementación que alarguen | No encontré ninguno que alargue la noche. Sí encontré contenido desconectado (H1). | 10. |

## Segmentos de la noche (analíticos)

El simulador no registra series por segmento; esto combina la curva, las métricas agregadas y la medición en Play Mode del 17/11.

| Segmento | Reloj | Qué pasa hoy |
|---|---|---|
| Apertura | 0-30 s | Sin clientes; prender carbón. Bien dimensionado. |
| Entrada en ritmo | 30-70 s | Llegan los 3 primeros (~30 / 52 / 69 s en N1). |
| Aumento de presión → pico | 70-280 s | Lugares llenos la mayor parte del tiempo; la curva tiene picos a t=0,4 y t=0,93, pero con la saturación se sienten como una meseta. |
| Tramo final | 280-300 s | Pico de cena (×2,1): asegura que al cerrar estén los 3 lugares llenos. |
| Cierre | 300 s → +60-140 s | Se atiende a los últimos 3 sin llegadas nuevas. Presión baja, tiempo percibido alto. |

## Dónde empieza la repetición

No hay telemetría de abandono. Con lo medido: a partir del 6.º-8.º pedido de la noche (≈ minuto 3) el jugador ya vio todo lo que la noche le va a pedir; lo que sigue son 4-6 pedidos más del mismo pool y la cola. Eso coincide con la propuesta de llevar la noche a ~5 min reales. **Validar en playtest**: momento en que el jugador mira el reloj del HUD.

## Conclusión

Acortar el reloj ayuda, pero **la causa de fondo no es la duración sino la falta de variación**: misma cantidad de pedidos, mismo pool de 4 cortes, saturación constante, y un minuto de cola. Si solo se acorta el reloj:

- la cola pesa más (al 60% del reloj, 27% de la noche es cola),
- la dificultad cae (menos tiempo expuesto a strikes, ver 09),
- y la ruta se frena medida en noches (la economía rinde por minuto, ver 03).
