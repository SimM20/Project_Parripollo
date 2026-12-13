# 01 — Auditoría del balance actual

Fecha: 2026-12-12. Rama `development` @ `4c2fd69`. Valores leídos con Unity abierto (GameScene) por SerializedObject, no del código por defecto.

## Fuentes disponibles y faltantes

| Documento pedido | Estado |
|---|---|
| GDD, Game Treatment, sistemas de Progresión / Clientela / Compra y Stock / Calor / Propagación / Cortes / Mejoras / Rediseño temporal / Penalización / Finalización / Feedback de entrega | **No están en el repo.** Solo existe `ARQUITECTURA_PROYECTO.md` (arquitectura, no diseño) y `Docs/Balance/*.md` (balanceos del 17/11). Toda referencia a "lo documentado" sale de esos archivos o de comentarios del código. |
| Antecedente "máximo 7 min por noche" | Sin documento. Medido: la noche real dura ~6 min (promedio) y 6,7-7,4 min (principiante). Ver 02. |
| Antecedente "13 → 25 clientes en 7 días" | Sin documento. Implementado: 21 + 4 por noche (escena). Incompatible, y además el número casi no importa (ver 02, hallazgo H2). |
| Antecedente "base 5 cortes + 10 carbón, +2 cortes y +1 carbón por día" | Vigente con cambio: `RunDefeatConfig` = 5 + **1**/día de carne (se bajó de 2 a 1 el 17/11) y 10 + 1/día de carbón. |

Limitación: sin GDD no puedo distinguir "diseño vigente" de "deriva de implementación" más allá de lo que dicen los balanceos de noviembre.

## Línea base: parámetros efectivos

Columnas: valor documentado (doc de noviembre o comentario de código) · valor efectivo (escena/asset) · dónde vive.

| Sistema | Variable | Documentado | Efectivo | Ubicación | Observaciones |
|---|---|---|---|---|---|
| Tiempo | Duración de reloj | 300 s ("5 minutos") | **300 s** | `GameScene › DayClock.dayDurationSeconds` | Mapea 06:30 → 21:00. Corre con `Time.deltaTime` (la pausa por timeScale lo congela). |
| Tiempo | Fin de la noche | "Cuando se va el último cliente" | Igual | `CustomerSystem.TryEndNight` | La noche **no** termina con el reloj: al cerrar no entra nadie y se atiende a los que quedan (cola). |
| Tiempo | Cierre anticipado | 3 strikes cierra el local | Igual | `StrikeSystem.maxStrikes = 3` → `DayClock.CloseEarly` | |
| Clientes | Lugares simultáneos | 3 | **3** (+1 por nivel de Mesa extra) | `CustomerSystem.maxSimultaneousCustomers` | Default de código: 4. |
| Clientes | Clientes por noche | 21 (+4/noche) | **21 + 4/noche, tope 63** | `customersFirstNight / customersAddedPerNight / maximumCustomersPerNight` | Default de código: 20 / 5 / 70. **Solo fija el intervalo de llegada** (= reloj / clientes). |
| Clientes | Intervalo de llegada | — | 300/21 = 14,3 s (N1) → 300/57 = 5,3 s (N10), modulado por la curva | `BaseSpawnIntervalSeconds` | Si no hay lugar libre, la llegada se descarta (invisible para el jugador). |
| Clientes | Curva de afluencia | Mañana tranquila, pico de cena | 0:0,8 · 0,1:1,1 · 0,23:1,61 · 0,4:2 · 0,5:1,8 · 0,7:1,54 · 0,75:1,75 · 0,93:2,1 · 1:1,7 | `CustomerSystem.affluenceCurve` | Normalizada por su promedio. |
| Clientes | Tipos | Normal / Camionero / Apurado / Turista | Paciencia ×1,4 / ×1,9 / ×1,0 / ×1,5; **todos con `spawnWeight = 0`** | `customerPrefabs` | Con pesos 0 el código cae a sorteo uniforme. ¿Intencional? (pregunta P6) |
| Clientes | Paciencia base | 95 s | 95 s → promedio por tipo ≈ 138 s | `basePatienceSeconds` | Default de código: 30. |
| Clientes | Bonus primeras noches | +25% N1, +12,5% N2 | Igual | `firstNightPatienceBonus 0,25`, `patienceBonusNights 2` | |
| Clientes | Pérdida de paciencia por noche | 1,5%/noche desde N4, piso 0,85 | Igual | `patienceLossPerNight 0,015`, `minPatienceFactor 0,85` | Única escalada real de presión. |
| Clientes | Pedidos simples al abrir N1 | 2 | 2 | `simpleOpeningOrdersFirstNight` | |
| Clientes | Toppings / guarniciones | 40% / 40% | 40% (máx 2) / 40% (máx 1) | `toppingOrderChance`, `sideOrderChance` | |
| Clientes | Feedback de entrega | 4 s ocupando el lugar | **4 s** (también al irse enojado o con carne cruda/quemada) | `Assets/Data/Customers/CustomerFeedbackSO.asset` | `CustomerFeedbackConfigSO.Instance` busca `Resources/CustomerFeedbackConfig`, que no existe: cae a un default en memoria (también 4 s). Dos fuentes de verdad. |
| Pedidos | Cortes pedibles | — | **Chorizo 5, Tira 4, Vacío 2, Costillita 2** (pesos) | `CustomerSystem.availableOrderCuts` | **Paty, Chinchulín, Pata de pollo y Matambre no están**: nunca se piden (H1). |
| Economía | Dinero inicial | $1000 | $1000 | `PlayerWallet.startingMoney` | |
| Economía | Stock inicial | 10 chorizos + 8 tiras, carbón 24 | Igual | `CoolerSystem.initialStock` | |
| Economía | Precio reducido | 50% si error ≥ 2 | Igual | `CookingDeliveryEvaluator.ReducedPriceMultiplier` (const) | Hardcodeado. |
| Propinas | Base por tipo | "10% estándar, 20% turista, 3-7% intermedia" (antecedente del prompt) | Normal 10%, Camionero 8%, Apurado 12%, **Turista 18%** | `Assets/Resources/TipRules.asset` | Fórmula: precio × (base × calidad × velocidad + complejidad + racha) × mejoras. |
| Propinas | Calidad / velocidad | — | Error de 1 punto ×0,4; velocidad 0,35-1,2 (excelente si queda ≥ 50% de paciencia) | `TipRules` | |
| Propinas | Complejidad / racha | — | +2% por topping; +2% por paso de racha, máx 4 | `TipRules` | |
| Propinas | Sin propina | Cambio por faltante, mala cocción, enojo | Igual (`IsTipAnulada`, strike) | `CustomerSystem`, `CookingDeliveryEvaluator` | |
| Carbón | Duración por unidad | 100 s | 100 s; calor pico 6,5 decreciente lineal | `CoalData._maxBurnTime` | `_heatPower = 3` en el asset; el simulador usa 6,5 copiado de `Coal.GetCurrentHeatOutput` (verificado en noviembre). |
| Carbón | Apilado | 3 por celda, pesos 1 / 0,307 / 0,153 | Igual | `GridSlot` | Rendimiento decreciente. |
| Carbón | Bolsa | $140 × 10 | $140 × 10 | `CoalData.basePrice / unitsPerBag` | |
| Carbón | Sugerencia de compra | — | Promedio real por día (`CoalConsumptionTracker`), fallback `estimatedCoalConsumption = 8` | `ShopSystem.GetSuggestedCoalUnits` | `ShopGlobalBar2D` muestra el 8 fijo: confirmar si esa UI está en uso (pendiente). |
| Derrota | Mínimos para abrir | 5 + 1/día carne · 10 + 1/día carbón | Igual | `Config/RunDefeatConfig` | |
| Derrota | Racha de noches fallidas | 3 seguidas | 3 | `RunDefeatConfig.maxConsecutiveStrikeNights` | Terminar a mano desde la pausa cuenta como fallida. |
| Ruta | Paradas | La Quiaca $0 / Cafayate $1800 / Malargüe $3000 / Bariloche $5000 (doc 17/11) | **Río Gallegos $0 / Bariloche $1800 / Mendoza $3000 / Cachi $5000** | `Assets/Data/Locations/*`, ruta `RutaModoRapido` | Nombres cambiaron; precios iguales. Cachi tiene fondos `null`. |
| Ruta | Desbloqueos | P2 Vacío; P3 Costillita | P1 Chorizo+Tira+Frasco · **P2 Vacío+Paty**+Mesa+Radio · **P3 Costillita+Chinchulín**+Quebracho · **P4 Pata+Matambre**+niveles 2-3 de Mesa/Radio | `LocationSO.unlockedCuts/Upgrades` | Agregado el 4/12 (`6a385cd`), después del balance. |
| Ruta | Retraso de contenido | — | Lo que trae una parada se pide recién después de la jornada siguiente | `CoalConsumptionTracker.UnlockedLocationIndex` | El simulador lo habilita una noche antes (limitación conocida). |
| Mejoras | Frasco de propinas | $400, +25%, 3 niveles | Igual | `Upgrades/TipUpgrade` | |
| Mejoras | Radio | $1500, +20% | $1500, **+10% por nivel, 2 niveles** (nivel 2 requiere Cachi) | `Upgrades/RadioUpgrade` | |
| Mejoras | Mesa extra | $2500 | $2500, +1 lugar, 3 niveles (2+ requiere Cachi) | `Upgrades/CustomerCapacityUpgrade` | |
| Mejoras | Carbón de quebracho | $1200 | $1200, duración 100 → **200 s** | `Upgrades/CoalBurnTimeUpgrade` | Duplica la vida útil. |
| Mejoras | Ampliación de parrilla / hielera / TV | (pedido en el prompt) | **No existen** | — | No implementar para esta auditoría. |

## Cortes (todos los del catálogo)

Escala de calor = 3 × `timeHeatA` (con `heatScale = 0`). Tiempos con brasas nuevas, sacando en el punto (`CookTimeTable`).

| Corte | Compra | Plato / Sándwich | Celdas | Escala | Hecho (brasas) | Pasado | Margen antes de quemar | Parada | ¿Se pide? |
|---|---:|---:|---|---:|---|---|---:|---|---|
| Chorizo | $65 | $140 / $150 | 1×2 | 240 | 18 s (2) · 41 s (1) | 35 s | 13 s | 1 | Sí (peso 5) |
| Tira de asado | $118 | $230 / — | 2×2 | 600 | 12 s (4) · 27 s (2) | 23 / 57 s | 8 / 20 s | 1 | Sí (4) |
| Vacío | $145 | $270 / $270 | 2×1 | 390 | 32 s (2) | 77 s | 25 s | 2 | Sí (2) |
| Paty | $60 | — / $135 | 1×1 | 150 | **58 s (1)** | nunca | 61 s | 2 | **No** |
| Costillita | $135 | $280 / — | 2×2 | 750 | 16 s (4) · 35 s (2) | 30 s / nunca | 11 / 28 s | 3 | Sí (2) |
| Chinchulín | $90 | $190 / — | 2×2 | 510 | 10 s (4) · 22 s (2) | 19 / 45 s | 7 / 16 s | 3 | **No** |
| Pata de pollo | $75 | $160 / — | 1×1 | 180 | **88 s (1)** | nunca | — | 4 | **No** |
| Matambre | $125 | $250 / — | 2×2 | 660 | 14 s (4) · 30 s (2) | 26 / 68 s | 9 / 23 s | 4 | **No** |

## Clases y assets involucrados (verificados)

`DayClock`, `CustomerSystem`, `Customer`, `OrderSystem`, `StrikeSystem`, `GameManager` (EndNight → EndScene), `CoalConsumptionTracker`, `ShopSystem`, `ShopConfigSO`, `RunDefeatConfigSO`/`RunEconomyEvaluator`, `CookingDeliveryEvaluator`, `TipRulesSO`, `CustomerFeedbackConfigSO`, `GrillSystem`/`GridSlot`/`Coal`/`Meat`, `MeatCutSO`, `CoalSO`, `UpgradeSO`, `LocationSO`/`LocationRouteSO`, `FoodCatalogSO`, `PlayerWallet`, `CoolerSystem`, `DishValidator`. Existen pero no se auditaron en detalle: `FoodAvailabilityService`, `ProductVariantSO`, `ShopGlobalBar2D` (uso a confirmar).

Valores completos en [balance-actual.csv](balance-actual.csv).
