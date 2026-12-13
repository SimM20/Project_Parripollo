# 04 — Carbón

## Cómo funciona (implementado)

- Cada unidad dura 100 s (`CoalData._maxBurnTime`) y su calor baja en línea recta desde el pico (6,5) hasta 0. Fases visuales a 1/3 y 2/3. Queda ceniza que hay que limpiar.
- Hasta 3 por celda con rendimiento decreciente (1 / 0,307 / 0,153): apilar rinde poco.
- Propagación: 35% a los vecinos ortogonales, 20% a los diagonales y calor que sube (0,4/dy, hasta 3 filas). Doble grilla carbón/carne.
- No se apaga al terminar la noche: se pierde al cambiar de escena (no hay carbón activo entre noches). El stock del cooler sí persiste.
- Sugerencia en la tienda: consumo promedio real por día menos el stock; fallback `estimatedCoalConsumption = 8` (muy por debajo del consumo real; solo aplica antes de la primera noche).
- Mínimo para abrir: 10 + 1 por día.

## Consumo medido (simulado)

| Variante | Perfil | Carbón por noche | Por minuto real | Por pedido atendido | Tiempo de brasa sin carne encima | Stock al cierre (tras tienda) |
|---|---|---:|---:|---:|---:|---:|
| Control (300 s) | Principiante | 20,4 | 2,97 | 3,31 | 25% | 20,0 |
| Control | Promedio | 17,8 | 2,93 | 1,62 | 39% | 27,4 |
| Control | Experto | 14,1 | 2,30 | 1,09 | 22% | 22,4 |
| C-80 (240 s, menos clientes) | Promedio | 14,6 | 2,85 | 1,60 | 39% | 23,6 |
| E-60 (180 s, menos clientes) | Promedio | 11,3 | 2,74 | 1,57 | 39% | 21,0 |
| S3-80p (recomendada) | Promedio | 14,4 | 2,89 | 1,64 | 38% | 23,4 |
| S3-80p | Principiante | 19,9 | 3,65 | 3,45 | 28% | 19,9 |

## Lectura

1. **El carbón sigue siendo una decisión activa en todas las duraciones probadas.** El consumo por pedido es constante (~1,6 u) y una unidad dura 100 s: con noches de 240-300 s hay que reponer 3-5 veces por celda en uso. No aparece el caso "una carga inicial resuelve la noche".
2. **No hace falta tocar duración, precio ni bolsa** por acortar la noche: el costo por minuto no cambia ($41/min el promedio, ~12% de lo que vende, igual que hoy).
3. **El que sí se desacopla es el mínimo para abrir** (10 + 1/día). En noches de 240 s el promedio gasta ~14 por noche y el mínimo de la noche 10 ya es 19: obliga a guardar más carbón del que se usa. No es grave (el promedio cierra con ~23) pero acumula. Alternativa a evaluar: 10 + 1 cada 2 días (requiere código: hoy el incremento es entero por día) o base 8 + 1/día. **No simulado todavía** → decisión P3.
4. **El principiante desperdicia** por mantener una cama de brasas (supuesto del perfil): 3,3-3,6 u por pedido. Es la palanca de aprendizaje correcta, no un problema de balance.
5. **Quebracho (200 s)** duplica la vida útil por $1200. En noches más cortas vale menos (estimación, no simulada aislada: si reduce a la mitad las recargas, ahorra ~7-9 u por noche ≈ $100-125, se paga en ~10-12 noches con 300 s y ~12-15 con 240 s). Sigue sin eliminar la gestión (hay que repartir calor igual). Mantener.
6. **Apilar no es dominante**: la segunda brasa en la misma celda aporta 31%; usar la celda vecina aporta 35% y no pierde calor por ceniza. Sin cambios.

## Propuesta

| Parámetro | Actual | Propuesto | Requiere |
|---|---|---|---|
| Duración por unidad | 100 s | **Sin cambios** | — |
| Bolsa | $140 × 10 | **Sin cambios** | — |
| Carbón inicial | 24 | Sin cambios (24 alcanza: el promedio usa 14-18 la N1) | — |
| Mínimo para abrir | 10 + 1/día | **TBD** — simular base 8 + 1/día y 10 + 1 cada 2 días con la duración elegida | Decisión P3 |
| `estimatedCoalConsumption` | 8 | 16 (consumo real de la N1 del promedio en 240 s ≈ 15-16) | Cambio de asset; solo afecta el texto antes de la primera noche |
