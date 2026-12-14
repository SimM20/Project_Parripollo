# 03 — Modelo económico

## Fórmulas (implementadas)

- **Cobro por pedido** (`CookingDeliveryEvaluator`): precio de la variante (plato o sándwich del `MeatCutSO`). Si el peor error (punto o extras) es ≥ 2, cobra el 50% (`ReducedPriceMultiplier`, constante). Crudo o quemado: no cobra, strike.
- **Propina** (`TipRulesSO`): `precio × (base_tipo × calidad × velocidad + 2% × toppings + 2% × racha≤4) × (1 + 0,25 × nivel Frasco)`. Sin propina si el pedido cambió por faltante, si hubo mala cocción o si se fue enojado. Mínimo $1 cuando corresponde.
- **Resultado operativo** (lo que mide este análisis) = ventas + propinas − costo de la carne usada (incluye desperdicio) − costo del carbón puesto (precio de bolsa / 10 por unidad).
- **Flujo de caja** = dinero inicial + cobros − compras de stock − mejoras − paradas. El stock comprado y no usado queda como inventario; no se cuenta como costo dos veces (el simulador lo separa: `costo_carne_usada` vs. compras de tienda).

Precios de venta duplicados o muertos: `ProductVariantSO` existe pero el cobro usa `MeatCutSO.sellPricePlate/sellPriceSandwich` (`ShopTicketDebug` y `CookingDeliveryEvaluator`). No encontré otro campo de precio usado en el cálculo real. Confirmar que las variantes no guardan precio propio (pendiente menor).

## Márgenes por corte

| Corte | Compra | Venta | Margen bruto | Carbón típico por unidad vendida* | Margen neto aprox. |
|---|---:|---:|---:|---:|---:|
| Chorizo (plato / choripán) | $65 | $140 / $150 | $75 / $85 | ~1,0 u = $14 | ~$61-71 |
| Tira de asado | $118 | $230 | $112 | ~2 u = $28 | ~$84 |
| Vacío (plato / sándwich) | $145 | $270 | $125 | ~2 u = $28 | ~$97 |
| Costillita | $135 | $280 | $145 | ~2-4 u = $28-56 | ~$89-117 |
| Paty (no se pide) | $60 | — / $135 | $75 | 1 u, 58 s | ~$61 |
| Chinchulín (no se pide) | $90 | $190 | $100 | ~2 u | ~$72 |
| Pata de pollo (no se pide) | $75 | $160 | $85 | 1 u, 88 s | ~$71 |
| Matambre (no se pide) | $125 | $250 | $125 | ~2 u | ~$97 |

\* Carbón: brasas bajo el corte. En la práctica el promedio gasta 1,6 u por pedido atendido ($22) y el principiante 3,3 u ($46), porque deja brasas prendidas sin carne (38% y 25% del tiempo de brasa "ocioso").

## Economía medida por noche (control, simulada)

| Perfil | Ventas + propinas | Propina / ventas | Carne usada | Carbón usado | **Resultado operativo** | **Por minuto real** | Plata al cierre N10 (p10-p90) |
|---|---:|---:|---:|---:|---:|---:|---|
| Principiante | $1049 | 6,9% | $822 | $285 | **−$59** | −$9 | $557 ($66-1040) |
| Aprende | $1747 | 8,5% | $1060 | $270 | $417 | $68 | $1767 ($574-2795) |
| Promedio | $2042 | 9,0% | $1189 | $249 | **$604** | $100 | $1394 ($166-2886) |
| Eficiente | $2852 | 13,4% | $1384 | $213 | $1255 | $209 | — |
| Experto | $3076 | 16,2% | $1414 | $197 | **$1465** | $241 | $2618 ($1220-4003) |
| Explotador (compra solo el mínimo) | $2600 | 11,7% | $1270 | $196 | $1134 | $185 | $2668 ($765-4862) |

## Hallazgo clave: la economía rinde por minuto, no por noche

Al acortar el reloj, el resultado operativo **por minuto** queda prácticamente igual en todos los escenarios (promedio: $97-109/min; experto: $218-252/min). Los costos bajan en la misma proporción que los ingresos porque el carbón y la carne se consumen por pedido. Consecuencias:

1. **No hace falta subir propinas ni precios** para que el jugador "sobreviva": la plata por minuto jugado no cambia.
2. **Lo que cambia es la progresión medida en noches**: con noches 20% más cortas, cada parada cuesta 20% más de noches. Por eso las variantes mixtas escalan los precios de las paradas por el mismo factor (ver 07).
3. La propina sigue siendo recompensa al buen juego: 7% del cobro del principiante contra 16% del experto. No hace falta tocarla.

## Riesgos económicos actuales

- **El principiante que no mejora pierde plata cada noche** (−$9/min): carbón desperdiciado (cama de brasas) + mala cocción. Es la espiral que termina la run por racha de strikes o por no poder pagar mínimos. Es coherente con el diseño de noviembre ("el principiante que nunca mejora debe perder"), pero hay que confirmarlo (pregunta P4).
- **Compra de cortes que nadie pide** (Paty, Chinchulín, Pata, Matambre): plata inmovilizada que además cuenta para el mínimo de carne. Ver 10, R1.
- **Expertos**: $2600 a la N10 con todas las paradas compradas en el 97% de las runs. Sin sumidero de plata después de Cachi (P4 solo trae niveles de mejoras). No es un problema dentro de 10 noches, pero sí para runs largas.
