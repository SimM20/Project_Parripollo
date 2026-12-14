# 06 — Clientela, frecuencia, propinas y penalizaciones

## Clientela (implementado)

- **Cantidad**: 21 + 4 por noche (tope 63) **no es cuántos clientes atiende el jugador**, es la tasa de llegada (`reloj / cantidad`). Con 3 lugares, entran ~11-13 por noche en cualquier noche; el resto se pierde sin feedback (8,6 en N1 → 40 en N10 para el promedio).
- **Tipos**: Apurado (paciencia ×1,0, propina 12%), Normal (×1,4, 10%), Turista (×1,5, 18%), Camionero (×1,9, 8%). Pesos de aparición en 0 → sorteo uniforme por fallback de código.
- **Escalada real de dificultad** entre noches: (a) bonus de paciencia que se apaga en N3, (b) −1,5% de paciencia por noche desde N4 con piso 0,85, (c) cortes nuevos al comprar paradas, (d) más lugares con Mesa extra (más demanda atendible, más presión).
- **Penalizaciones**: enojo (paciencia 0) o carne cruda/quemada → no paga, strike, sin propina, 4 s en el lugar. Error ≥ 2 en punto o extras → cobra 50%. Cambio por faltante → sin propina.
- **Lugar ocupado durante el feedback**: 4 s (incluidas las retiradas con strike). Bajarlo a 2-2,5 s sube 4-5% los atendidos por minuto y no cambia la economía por minuto. Es la mejora "de densidad" más barata (un valor de asset), pero puede reducir la legibilidad del mensaje de propina: **validar en playtest**.

## Por qué no recomiendo "más clientes" ni "menos clientes" como palanca principal

| Estrategia | Efecto medido |
|---|---|
| 1 — Menos clientes (misma tasa de llegada, reloj más corto) | Mismos atendidos por minuto; menos strikes por noche porque hay menos minutos expuestos. |
| 2 — Mayor densidad (misma cantidad, reloj más corto, feedback 2 s) | Más llegadas perdidas, +4-5% atendidos/min. La presión por noche casi no cambia porque los lugares ya estaban saturados. |
| Más clientes por noche (el diseño actual) | Solo suma llegadas perdidas invisibles. |

**Pregunta de diseño P2**: ¿queremos que la cantidad de clientes sea una progresión real? Hoy no lo es. Para que lo sea, el número tendría que quedar por debajo de la capacidad de servicio (~1,8-2,3 pedidos/min con 3 lugares) o mostrarse al jugador como "clientes que se fueron sin entrar". Cualquiera de las dos es un cambio de diseño (no lo implemento sin aprobación).

## Propinas (verificado contra el antecedente)

| Antecedente | Implementado | Estado |
|---|---|---|
| Estándar alta 10% | Normal 10% (× calidad × velocidad) | Vigente |
| Intermedia 3-7% | Camionero 8%; además, la propina real baja por calidad (×0,4 con error de 1) y velocidad (×0,35-1,2) | Cambió |
| Turista 20% | 18% | Cambió (−2 pp) |
| Sin propina en ciertos casos | Cambio por faltante, mala cocción, enojo | Vigente |
| Mejora de proveedor que suma puntos | No existe "proveedor". Existe Frasco de propinas: +25% multiplicativo por nivel, 3 niveles, $400 | Cambió |

Propina medida sobre ventas: principiante 6,9%, promedio 9,0%, experto 16,2%. **Recompensa la habilidad** (×2,3 entre punta y punta) sin ser imprescindible para sobrevivir: el promedio sin propinas igual tendría ~$430 de resultado operativo por noche ($604 − ~$170 de propinas).

## Propuesta

| Parámetro | Actual | Propuesto | Motivo |
|---|---|---|---|
| Propinas (`TipRules`) | — | **Sin cambios** | La economía por minuto no cae al acortar (ver 03). Subirlas sería un subsidio. |
| Feedback de entrega | 4 s | **2,5 s** | Menos tiempo de lugar muerto, cola un poco más corta. Validar legibilidad. |
| Clientes por noche | 21 + 4 | Escalar con el reloj: **17 + 3** (240 s) | Mantiene la misma tasa de llegada y presión. |
| Curva de afluencia | Pico de cena en t=0,93 | **"Última llamada"**: pico en t=0,8, baja a 1,0 en 0,9, 0,2 en 0,95 y 0,1 al cierre | Llegan menos clientes en los últimos ~25 s: cola −7 s promedio, −46 s en la N1 del principiante. |
| Pérdida de paciencia por noche | 1,5%, piso 0,85 | **2,5%, piso 0,80** | Recupera la presión que se pierde al acortar (ver 09). |
| Pesos de tipos de cliente | 0 / 0 / 0 / 0 (uniforme por fallback) | Sin cambios de comportamiento; poner 1/1/1/1 explícito si es intencional | Evita depender de un fallback. Pregunta P6. |
