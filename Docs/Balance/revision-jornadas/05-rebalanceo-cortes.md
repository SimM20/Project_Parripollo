# 05 — Cortes y cocción

La cocción **no es un temporizador**: cada cara acumula calor (`Meat`), el estado sale de `calor / (escala/6)`, la cara de abajo cocina con +7% por estado alcanzado y la de arriba al 30% (menos a medida que avanza). Los tiempos de abajo salen de `CookTimeTable(null, true)`, que reproduce esas reglas con la grilla real de la GameScene.

## Escenarios térmicos

- **Alto**: una brasa nueva en cada celda de carbón bajo el corte (4 para 2×2, 2 para 1×2/2×1, 1 para 1×1).
- **Medio**: 2 brasas nuevas.
- **Bajo**: 1 brasa nueva.
- Los cortes 1×1 solo tienen una celda de carbón debajo: su "alto" es 1 brasa (o apilar, que rinde 31%, o vecinas al 35%).

## Tabla comparativa

Tiempo efectivo = Hecho sacando en el punto (ambas caras), sin contar manipulación. Tiempo humano estimado: +8-14 s por pedido (poner, dar vuelta, sacar, armar; perfiles del simulador).

| Corte | Compra | Venta | Escala | Alto | Medio | Bajo | Margen antes de quemar (medio) | Carbón estimado | Ganancia | Ganancia por minuto de parrilla (medio) | ¿Se pide? | Propuesta |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| Chorizo | $65 | $140 / $150 | 240 | 18 s (2) | 18 s | 41 s | 13 s | $14-28 | $75-85 | ~$250 | Sí | Sin cambios: el rápido y barato. |
| Paty | $60 | — / $135 | 150 | 58 s (1) | — | 58 s | 61 s | $14 | $75 | ~$78 | **No** | Si entra al pool: escala 150 → **~90** (≈ 32-35 s con 1 brasa) para que sea el "rápido de sándwich". **Requiere simular.** |
| Tira de asado | $118 | $230 | 600 | 12 s | 27 s | 72 s | 20 s | $28-56 | $112 | ~$250 | Sí | Sin cambios. |
| Vacío | $145 | $270 | 390 | 32 s (2) | 32 s | ∞ | 25 s | $28 | $125 | ~$234 | Sí | Sin cambios (rebalanceado el 17/11). |
| Chinchulín | $90 | $190 | 510 | 10 s | 22 s | 53 s | 16 s | $28-56 | $100 | ~$270 | **No** | Más rápido que la Tira y más barato: compite con ella. Si entra, que sea el "rápido y delicado" (margen de quemado chico: 7-16 s). Sin cambios de valores hasta simularlo en el pool. |
| Costillita | $135 | $280 | 750 | 16 s | 35 s | ∞ | 28 s | $28-56 | $145 | ~$250 | Sí | Sin cambios: el lento y rentable. |
| Pata de pollo | $75 | $160 | 180 | **88 s (1)** | — | 88 s | — (Pasado imposible) | $14 | $85 | ~$58 | **No** | **Trampa** (como el Vacío de noviembre): 1×1 con una brasa que dura 100 s. Opciones: escala 180 → ~100, o footprint 1×2. **Requiere decisión y simulación.** |
| Matambre | $125 | $250 | 660 | 14 s | 30 s | ∞ | 23 s | $28-56 | $125 | ~$250 | **No** | Muy parecido a la Costillita (escala 660 vs 750, mismo footprint, $30 menos de venta). Riesgo de "copia". Diferenciarlo cuando entre al pool. |

"Ganancia por minuto de parrilla" = margen bruto / tiempo en escenario medio (incluye vuelta). Orientativo.

## Lectura

1. **Los 4 cortes pedibles tienen identidades claras** y ninguno domina: chorizo rápido/barato, tira versátil, vacío en 2 celdas, costillita lenta y rentable. Su tiempo es corto frente a la paciencia (10-35 s vs. 95-180 s): **acortar la noche no los vuelve desproporcionadamente lentos**. No hace falta un multiplicador global ni tocar umbrales.
2. **No hay estrategia dominante de compra**: los pedidos se sortean por peso (5/4/2/2) y un faltante se resuelve con cambio por faltante (sin propina). Comprar solo el corte más rentable produce faltantes. El perfil Explotador no rinde más que el Eficiente por minuto ($185 vs $209).
3. **Los 4 cortes nuevos están sin balancear y sin pedirse.** Antes de agregarlos a `availableOrderCuts` hay que decidir su rol (pregunta P1) y simular, porque cambian la mezcla de pedidos de todas las noches desde la parada 2.
4. ¿Se puede resolver sólo con umbrales de calor? **Sí** para Paty y Pata (escala), sin tocar la estructura de estados. Para Matambre la diferenciación necesita precio o footprint.
