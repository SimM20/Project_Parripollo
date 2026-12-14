# 11 — Plan de implementación

## Estado (2026-12-12)

**Propuesta intermedia aplicada** en la rama `balance/jornada-240s` (pasos 1-6 de abajo). Verificación:

- `PacingReport` leyendo la escena modificada, sin overrides (variante "Aplicada en escena (intermedia)" en los CSV): **idéntico** a la simulación S3-80p en los 6 perfiles (por ejemplo, promedio: 300/301/300 s, 0,77 strikes, 5,5% de cierres, Parada 2 en N3 · 14 min).
- Play Mode: `DayClock` 240 s, paciencia ×1,25 en la N1; `SelfCheckEarlyNights` OK (N1 1,25 · N2 1,125 · N3 1 · N4 0,975 · N6 0,925 · N10 0,825 · N15 0,8 · N20 0,8, juego = simulador). Consola sin errores.
- R9 verificado antes de cambiar el feedback: `CustomerSystem` pasa el asset de la escena (`CustomerFeedbackSO`) a la vista y la burbuja; `CustomerFeedbackConfigSO.Instance` solo se usa como respaldo.
- **No aplicado**: `estimatedCoalConsumption`, mínimo de carbón (P3), paso 8 (docs viejos). Falta el playtest humano.

### v2 (2026-12-13) — respuestas P1-P6

| Dónde | Antes → Después |
|---|---|
| GameScene / CustomerSystem `customersFirstNight` / `customersAddedPerNight` / `maximumCustomersPerNight` | 17 / 3 / 63 → **9 / 2 / 25** |
| GameScene / CustomerSystem `availableOrderCuts` | + **Chinchulín 2, Pata de pollo 2, Matambre 2** (Paty no) |
| `Assets/Data/Cuts/Pata de pollo.asset` `heatScale` | 0 (= 180 derivado) → **100** |
| Mínimo de carbón (`RunDefeatConfig`) | sin cambios (P3 decidido: 10 + 1/día) |

Simulador: el desbloqueo ahora va una noche después de la compra, como `UnlockedLocationIndex` (antes lo adelantaba). Overrides nuevos: `orderWeights`, `maximumCustomersPerNight`.

Verificación (`PacingReport` sin overrides sobre la escena, variante "Aplicada v2" en los CSV, 1000 runs × 10 noches × 6 perfiles; la fila v1 se calculó con el desbloqueo adelantado):

| Perfil | Vivas N10 v1 → v2 | Strikes/noche | Sentados N1 → N10 | Sin lugar N1 / N10 | Parada 3 a la N10 |
|---|---|---|---|---|---|
| Principiante | 46% → **60%** | 2,23 → 2,04 | 8 → 8 | 9/32 → 2/16 | — |
| Promedio | 100% → 100% | 0,77 → 0,63 | 9 → 9 | 8/32 → 1/15 | 69% → 59% |
| Eficiente | 100% → 100% | 0,65 → 0,52 | 11-13 → 8-12 | 6/29 → 1/12 | 100% (Parada 4: 64% → 20%) |

Costo: más tiempo sin clientes (6% → 10-11%, sobre todo N1-N2), resultado por minuto del promedio $94 → $87 y ruta algo más lenta (Cachi llega más tarde). Play Mode: valores tomados, `SelfCheckEarlyNights` OK, consola sin errores.

### v3 (2026-12-13) — rato muerto

El rato sin clientes era casi todo la espera del primer cliente: `SpawnLoop` espera un intervalo entero y a la apertura la curva está baja (~50 s en la N1, ~41 s en la N2, ~18 s en la N10). Después del primero casi no hay huecos (`ResourceBalanceSimulator.IdleReport`, por tramo del reloj).

Cambio de código (aprobado): `CustomerSystem.firstCustomerDelayFromNight2` = **10 s** (Inspector). Desde la noche 2 el primer cliente llega a lo sumo a los 10 s; la noche 1 no cambia (tutorial). Solo con `DayClock`.

| Promedio | v2 | v3 |
|---|---:|---:|
| Sin clientes N2-N10 | 21-44 s (7-14%) | **13 s (~4%)** |
| Sin clientes N1 | 52 s | 52 s |
| Strikes/noche | 0,63 | 0,66 |
| Resultado/min | $87 | $91 |
| Principiante vivo a la N10 | 60% | 60% |

Play Mode: noche 2 forzada, primer cliente antes de los 15 s (sin el cambio, ~41 s). Consola sin errores.

### v4 (2026-12-14) — primer cliente también en la noche 1

En la noche 1 el primer cliente seguía tardando un intervalo entero (~50 s, a las 9:30 del reloj) y parecía que el juego había fallado. Ahora `CustomerSystem.firstCustomerDelayNight1` = **15 s** (rato para ubicarse en la pantalla) y `firstCustomerDelayFromNight2` baja de 10 a **5 s**. Solo con `DayClock`. El simulador lee los dos campos.

Play Mode: noche 1, primer cliente a los 15,0 s (~7:25); noche 2 forzada, a los ~5,4 s. Consola sin errores.

**Revertir**: volver a `development`, o reponer los valores de la columna "Revertir" (también en `balance-actual.csv`).

## Propuesta intermedia (recomendada) — solo configuración

Rama sugerida: `balance/jornada-240s` desde `development`.

| Paso | Cambio | Archivo | Revertir |
|---|---|---|---|
| 0 | Guardar el balance original: copiar los valores actuales a este documento (ya están en `balance-actual.csv`) y etiquetar el commit base. | — | — |
| 1 | `DayClock.dayDurationSeconds` 300 → 240 | `Assets/Scenes/GameScene.unity` (objeto DayClock) | Volver a 300 |
| 2 | `customersFirstNight` 21 → 17, `customersAddedPerNight` 4 → 3 | GameScene › CustomerSystem | 21 / 4 |
| 3 | `affluenceCurve` → "última llamada" (claves en 08) | GameScene › CustomerSystem | Valores actuales en `balance-actual.csv` |
| 4 | `patienceLossPerNight` 0,015 → 0,025; `minPatienceFactor` 0,85 → 0,80 | GameScene › CustomerSystem | 0,015 / 0,85 |
| 5 | `feedbackDuration` 4 → 2,5 | `Assets/Data/Customers/CustomerFeedbackSO.asset` (verificar antes R9) | 4 |
| 6 | Precios de paradas: Bariloche 1800 → 1440, Mendoza 3000 → 2400, Cachi 5000 → 4000 | `Assets/Data/Locations/Parada 2/3/4*.asset` | 1800 / 3000 / 5000 |
| 7 | Volver a correr `PacingReport` con la escena modificada (sin overrides) y comparar con la fila S3-80p. | — | — |
| 8 | Actualizar `Docs/Balance` (nombres de paradas, Radio) y `ARQUITECTURA_PROYECTO.md`. | Docs | — |

Dependencias: ninguna entre pasos 1-6 (son valores independientes), pero **se aprueban y se prueban juntos**: por separado cambian la dificultad (ver 09). El 5 depende de verificar R9.

### Comparar configuraciones en playtest sin tocar código

Hoy los valores están repartidos entre la escena y 4 tipos de assets. Para alternar entre "original" y "propuesta" sin editar a mano, la opción más barata es un **preset de Unity** (`.preset`) por componente/asset (CustomerSystem, DayClock, CustomerFeedbackSO, LocationSO), aplicable desde el Inspector. No requiere código. Un `BalanceProfileSO` central que todos lean sería más cómodo pero es un cambio de arquitectura: **no lo propongo** salvo que se pida.

## Propuesta conservadora

Pasos 1 (300 → 270) y 2 (21 → 19, +4 sin cambio). Nada más.

## Propuesta profunda (requiere código y decisiones)

| Pieza | Cambio | Archivos | Decisión previa |
|---|---|---|---|
| Duración por noche | `DayClock` toma la duración de una curva/array por noche (210 → 270, +15/noche) | `Core/DayClock.cs` (leer `CoalConsumptionTracker.CurrentNight`), escena | Aprobar F |
| Contenido | Agregar Paty, Chinchulín, Pata, Matambre a `availableOrderCuts` con pesos; ajustar escalas (Paty ~90, Pata ~100) y diferenciar Matambre | GameScene, `Assets/Data/Cuts/*.asset` | P1 + simulación |
| Cambio por faltante | Solo si el corte pedido no tiene stock | `Core/GameManager.cs` (`TryChangeOrderForMissingCut`) | P5 |
| Llegadas perdidas | Mostrarlas o bajar la tasa bajo la capacidad | `Customers/CustomerSystem.cs`, HUD | P2 |
| Complejidad por noche | Probabilidad de toppings/guarniciones creciente | `Customers/CustomerSystem.cs` | Aprobar |
| Mínimo de carbón | Fórmula nueva | `RunDefeatConfigSO`, `RunEconomyEvaluator` | P3 |

Cada pieza en su propio commit, con su simulación antes y después.

## Simulador

Los cambios de esta revisión en `Assets/Scripts/Editor/ResourceBalanceSimulator.cs` quedan listos para commitear (no afectan builds: carpeta Editor). Ver 08.
