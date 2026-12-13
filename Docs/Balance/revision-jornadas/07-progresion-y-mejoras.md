# 07 — Progresión y mejoras

## Progresión implementada

- **Duración**: fija (300 s) en todas las noches. No escala.
- **Clientes**: 21 + 4/noche (solo tasa de llegada, ver 06).
- **Complejidad de pedidos**: fija (40% toppings, 40% guarnición) salvo los 2 pedidos simples de la N1.
- **Contenido**: lo trae la ruta (Río Gallegos → Bariloche $1800 → Mendoza $3000 → Cachi $5000), comprada en la tienda cuando alcanza la plata. El contenido de una parada se pide desde la jornada siguiente a la compra.
- **Presión**: paciencia −1,5%/noche desde N4.

Los antecedentes "13 → 25 clientes en 7 días" y "rediseño de progresión temporal" no están en el repo; con lo implementado, el número de clientes no es una curva de progresión real.

## Tiempo real hasta cada desbloqueo (simulado, control)

Minutos de servicio acumulados (sin contar tienda ni resumen) y noche, mediana entre las runs que llegan.

| Perfil | Parada 2 (Vacío) | Parada 3 (Costillita) | Parada 4 (sin cortes pedibles nuevos) | Mejoras compradas en 10 noches |
|---|---|---|---|---:|
| Aprende | N7 · 44 min (94%) | N10 · 64 min (7%) | — | $1184 (Frasco ×3) |
| Promedio | N4 · 23 min (100%) | N9 · 54 min (76%) | — | $1232 |
| Experto | N1 · 6 min | N5 · 30 min | N9 (97%) | $3147 |

## Mejoras

| Mejora | Precio | Efecto | Parada | Recupero estimado | Quién la compra (sim, 10 noches) | Efecto de noches más cortas |
|---|---:|---|---|---|---|---|
| Frasco de propinas | $400/nivel ×3 | +25% propina por nivel | 1 | Promedio: ~$45/noche por nivel → ~9 noches | Todos los que no pierden (es la más barata) | Neutro por minuto, más noches para recuperar en noches cortas |
| Radio | $1500 ×2 | +10% paciencia por nivel (nivel 2 desde Cachi) | 2 | Beneficio operativo (menos strikes), no económico directo | Casi nadie fuera del experto | Menos relevante: con noches cortas hay menos strikes |
| Mesa extra | $2500 ×3 | +1 lugar (niveles 2-3 desde Cachi) | 2 | Experto: +3-4 atendidos/noche (+$500-600) → ~5 noches | Experto (N7) | **Más rentable relativamente**: es la única que sube el techo de atendidos por minuto |
| Carbón de quebracho | $1200 | Brasa 100 → 200 s | 3 | ~10-15 noches (ver 04) | Experto | Pierde valor con noches cortas |
| Ampliación de parrilla / hielera / TV | — | **No implementadas** | — | — | — | — |

El simulador compra mejoras con una regla simple (la más barata que deje reserva). Las cifras de "quién la compra" son de esa regla, no de jugadores reales.

## Impacto de acortar la noche sobre la progresión

Medido en noches, la ruta se frena en proporción al acorte, porque el resultado operativo por minuto es constante:

| Variante | Promedio: Parada 3 alcanzada a la N10 | Experto: Parada 4 a la N10 |
|---|---:|---:|
| Control (300 s) | 76% | 97% |
| B-90 S1 (270 s) | 64% | 88% |
| C-80 S1 (240 s) | 38% | 57% |
| D-70 S1 (210 s) | 19% | 14% |
| E-60 S1 (180 s) | 3% | 0% |
| **S3-80 (240 s + paradas ×0,8)** | **78%** | **99%** |
| S3-80p (+ presión) | 69% | 99% |
| F dinámico (210 → 270 s + paradas ×0,85) | 71% | 98% |

**Conclusión:** si se acorta la noche, hay que bajar el precio de las paradas en el mismo factor para conservar el ritmo de desbloqueos por noche (que es lo que el jugador percibe como progreso). Con eso, el tiempo real hasta cada parada **baja** (promedio: Parada 2 en 14 min en vez de 23) y cada noche trae más sensación de avance.

Mejoras: no propongo cambiar precios todavía. Con paradas más baratas, el promedio llega antes a Bariloche y ve la Mesa extra antes; si la compra antes, sube su presión. Medirlo en playtest antes de tocar precios.

## Dificultad que no dependa del largo

Palancas de configuración disponibles hoy: pérdida de paciencia por noche, cortes nuevos (ruta), toppings/guarniciones (globales, no por noche). Palancas que requieren código: complejidad de pedido por noche, picos de demanda visibles, clientes con prioridades, duración por noche (escenario F). No las implemento sin aprobación (ver 09 y 11).
