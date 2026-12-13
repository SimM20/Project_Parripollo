# 09 — Escenarios y propuestas

Todo simulado (1000 runs × 10 noches por perfil). "Largo" = duración real media de la noche, incluida la cola.

## Comparación de escenarios (promedio de las 10 noches)

| Variante | Largo prom. | Largo principiante | Strikes prom. (N6+) | Cierres por strikes prom. | Principiante vivo N10 | Aprende vivo N10 | Promedio: Parada 3 a N10 | Res. operativo/min (prom.) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| **A-100 control** | 364 s | 412 s | 0,80 (1,22) | 6,8% | 1% | 94% | 76% | $100 |
| B-90 S1 | 336 s | 378 s | 0,71 (1,08) | 5,0% | 15% | 97% | 64% | $100 |
| B-90 S2 | 333 s | 377 s | 0,73 | 5,2% | 11% | 97% | 71% | $104 |
| C-80 S1 | 306 s | 343 s | 0,62 (0,96) | 3,5% | 55% | 99% | 38% | $99 |
| C-80 S2 | 304 s | 342 s | 0,65 (1,01) | 3,8% | 47% | 97% | 50% | $105 |
| D-70 S1 | 276 s | 304 s | 0,52 | 2,0% | 84% | 100% | 19% | $100 |
| E-60 S1 | 246 s | 271 s | 0,41 (0,66) | 0,9% | 85% | 100% | 3% | $97 |
| T-100 última llamada | 357 s | 398 s | 0,79 (1,21) | 6,5% | 3% | 95% | 75% | $100 |
| S3-80 mixto | 299 s | 330 s | 0,67 (0,96) | 3,9% | 58% | 99% | 78% | $99 |
| **S3-80p mixto + presión** | **298 s** | **326 s** | **0,77 (1,15)** | **5,5%** | 46% | 99% | 69% | $94 |
| S3-70 mixto | 268 s | 293 s | 0,59 (0,82) | 2,6% | 81% | 99% | 81% | $99 |
| F dinámico 210→270 | 311 s (256 s en N1, ~330 s en N5+) | 343 s | 0,85 (1,30) | 7,7% | 15% | 96% | 71% | $98 |

### Qué se aprende

1. **Acortar el reloj sin compensar baja la dificultad** de forma marcada (menos minutos expuestos a strikes; con 3 strikes se cierra la noche). Al 60% casi nadie pierde, ni el principiante que nunca mejora.
2. **La estrategia 1 (menos clientes) y la 2 (densidad) dan casi lo mismo**: con los lugares saturados la cantidad de clientes no es la palanca. La 2 gana ~4-5% de atendidos por minuto por el feedback más corto.
3. **La cola tras el cierre no se acorta con el reloj** (~60-67 s en todas). Solo la "última llamada" la reduce, y poco (−7 s promedio, −46 s en la N1 del principiante).
4. **La economía por minuto es invariante** ($94-109/min). Hay que compensar la progresión por noche bajando el precio de las paradas, no subiendo propinas.
5. **La presión se recupera con la pérdida de paciencia por noche** (S3-80 → S3-80p): vuelve a 0,77 strikes y 5,5% de cierres, cerca del control.

## Propuesta conservadora — "un poco más corta"

| | |
|---|---|
| Cambios | `DayClock.dayDurationSeconds` 300 → **270**; clientes 21+4 → **19+4** (misma tasa de llegada). Nada más. |
| Duración objetivo | ~5,6 min (promedio), ~6,3 min (principiante). |
| Carbón / cortes / propinas / economía | Sin cambios. |
| Progresión | La ruta se atrasa: Parada 3 a la N10 en 64% de las runs del promedio (hoy 76%). |
| Ventajas | 2 valores de escena, reversible en segundos, riesgo mínimo. |
| Desventajas | −8% de tiempo; no ataca la repetición ni la cola; frena la ruta. |
| Complejidad | Muy baja. |

## Propuesta intermedia — "5 minutos reales" (**recomendada**)

| | |
|---|---|
| Duración objetivo | **~5 min reales** (298 s promedio, p90 ~330 s); principiante ~5,4 min. Reloj 300 → **240 s**. |
| Clientes y frecuencia | **17 + 3** por noche (misma tasa de llegada). Curva de **"última llamada"** (pico de cena en t=0,8, se apaga al cierre). |
| Feedback de entrega | 4 → **2,5 s**. |
| Presión | Pérdida de paciencia por noche 1,5% → **2,5%**, piso 0,85 → **0,80**. |
| Ruta | Paradas **×0,8**: Bariloche $1440, Mendoza $2400, Cachi $4000. |
| Carbón | Sin cambios (mínimo para abrir: decisión P3). |
| Cortes / propinas / mejoras | Sin cambios. |
| Resultados | Strikes 0,77 (control 0,80); cierres 5,5% (6,8%); Aprende vivo 99% (94%); Parada 2 en la N3 y 14 min (hoy N4 y 23 min); Parada 3 a la N10 en 69% (76%); economía por minuto igual. |
| Ventajas | Solo configuración (escena + 4 assets), sin código. Conserva dificultad, economía y ritmo de desbloqueos por noche. Cada noche dura ~1 min menos y el primer desbloqueo llega 9 min antes. |
| Desventajas | No cambia la causa de fondo de la repetición (ver H1/H2). El principiante que nunca mejora sobrevive más (46% vs 1%): menos castigo para quien no aprende. |
| Riesgos | Feedback de 2,5 s puede leerse mal; el pico de cena anticipado puede sentirse distinto; el mínimo de carbón queda alto para noches de 240 s. |
| Complejidad | Baja. |
| Validar en playtest | Sensación de largo (¿"se terminó justo"?), legibilidad del feedback, strikes por noche, noche de compra de cada parada, carbón al cierre. |

## Propuesta profunda — "curva temporal + contenido"

| | |
|---|---|
| Duración | **Dinámica**: 210 s (N1) → +15 s por noche → 270 s desde N5. Noches iniciales de ~4,3 min, avanzadas de ~5,5 min. |
| Clientes | 21 + 4 (con el reloj corto al principio la tasa sube sola). Opcional (decisión P2): mostrar los clientes que se van sin entrar, o bajar la tasa por debajo de la capacidad para que la cantidad sea una progresión real. |
| Contenido | Sumar al pool de pedidos los 4 cortes nuevos después de balancearlos (Paty y Pata más rápidos, Matambre diferenciado de la Costillita). Ver 05. |
| Presión | Pérdida de paciencia 2,5%, piso 0,80; complejidad de pedido creciente por noche (requiere código). |
| Ruta | Paradas ×0,85 (simulado); reevaluar cuando haya 8 cortes en el pool. |
| Resultados (solo la parte simulable) | Strikes 0,85 (N6+ 1,30), cierres 7,7%: igual o algo más exigente que hoy, con noches 15% más cortas. Parada 3 a la N10: 71%. |
| Ventajas | Mejor onboarding (noches cortas cuando se aprende), escalada real, más variedad. Ataca la repetición. |
| Desventajas | Requiere código (`DayClock` por noche, complejidad por noche, pool de cortes por parada) y nuevo balance de 4 cortes que no está simulado. |
| Riesgos | Cambiar la mezcla de pedidos mueve toda la economía; hay que volver a simular todo con los 8 cortes. |
| Complejidad | Media-alta. |

## Recomendación

**Intermedia (S3-80p), y en paralelo resolver el contenido desconectado (H1).**

- Es la única que acorta ~1 minuto por noche **sin** bajar la dificultad ni frenar la ruta, con cambios de configuración reversibles.
- No elijo la más corta (S3-70 o E-60): a 210-180 s la dificultad se desploma (2,6% y 0,9% de cierres) y la cola pasa a ser un cuarto de la noche.
- No elijo la profunda todavía: su parte simulable rinde parecido a la intermedia; lo que la haría mejor (contenido, escalada real) necesita decisiones de diseño (P1, P2) y simulación de los cortes nuevos.
- **Crítica a la premisa**: acortar la noche solo resuelve una parte. Mi lectura es que la sensación de "noche larga" viene sobre todo de que **todas las noches son iguales** (11-12 pedidos de 4 cortes, lugares siempre llenos) y del minuto de cola. Si el playtest de la intermedia sigue mostrando fatiga, la palanca es la variedad, no seguir recortando segundos.

Umbrales propuestos para dar el rebalanceo por bueno (a aprobar): duración real media 280-320 s; cola media < 60 s; strikes del promedio 0,6-0,9 por noche y 4-8% de cierres; Aprende vivo a la N10 ≥ 95%; Parada 2 del promedio entre N3 y N4; respuesta "sí" a "¿querés jugar la siguiente?" en ≥ 70% de las noches del playtest.
