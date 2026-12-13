# 08 — Simulaciones

## Herramienta

Se reutilizó `Assets/Scripts/Editor/ResourceBalanceSimulator.cs` (Editor-only, de noviembre) en vez de escribir un simulador nuevo en Python: **lee la GameScene y los assets reales** y copia las reglas del código (calor por celda, propagación, apilado, cocción por caras, cobro con `CookingDeliveryEvaluator` y `TipRulesSO`, tienda, mínimos con `RunEconomyEvaluator`, racha de strikes). Python se usó solo para leer los CSV.

### Cambios hechos al simulador en esta revisión (no tocan el juego)

| Cambio | Por qué |
|---|---|
| `Overrides.dayDuration`, `dayDurationByNight`, `maxSimultaneous`, `feedbackSeconds` | Escenarios de duración, lugares y feedback. |
| Métricas por noche: largo real, cola tras el cierre, tiempo sin clientes, lugares llenos, lugar ocupado por feedback | Medir ritmo, no solo economía. |
| **Corrección**: la noche termina después del feedback del último cliente | Igual que `CustomerSystem.RemoveCustomer → TryEndNight`. |
| **Corrección**: el cliente que se va enojado también ocupa el lugar 4 s | Igual que `TriggerLeaveWithStrike`. Antes lo liberaba al instante. |
| **Corrección**: el feedback se lee del asset asignado a la escena (`CustomerFeedbackSO`) | `CustomerFeedbackConfigSO.Instance` cae a un default en memoria. Mismo valor hoy (4 s). |
| Perfiles nuevos: **Experto** y **Explotador** (juega como el eficiente pero compra solo el mínimo marcado por la tienda) | Pedidos por el brief. |
| `PacingReport(...)` → `resultados-simulaciones.csv`, `resultados-runs.csv`, `resumen-simulaciones.md` | Salida reproducible; autochequeo: ninguna noche sin cierre por strikes dura menos que su reloj y ninguna cola es negativa (se verificaron todas las noches simuladas, ~800.000). |
| `CookTimeTable(null, allCatalogCuts: true)` | Tiempos de los cortes que hoy no se piden. |

Las dos correcciones cambian levemente los números de los informes de noviembre (las noches del control duran unos segundos más y hay un poco menos de capacidad). Afectan por igual a todas las variantes.

## Metodología

- 1000 runs × 10 noches × 6 perfiles por variante, **semilla 40 + índice de perfil, igual en todas las variantes** (números aleatorios comunes: las diferencias entre variantes no son ruido de semilla).
- 15 variantes → 90.000 runs, ~900.000 noches simuladas. Paso de tiempo 0,5 s.
- Medias, p10/p50/p90 por noche y nivel run (paradas, plata, supervivencia).
- Incertidumbre estadística: con 1000 runs el error estándar de un % es ≤ 1,6 pp; de los tiempos medios, < 1 s. **La incertidumbre del modelo es mucho mayor** (abajo).

## Perfiles (supuestos, no telemetría)

| Perfil | Reacción | Cortes a la vez | Error al apuntar | Demora al dar vuelta | Olvidos | Armado | Error en extras | Carbón | Compra |
|---|---:|---:|---:|---:|---:|---:|---:|---|---|
| Principiante | 12 s | 2 | 0,22 | 8 s | 10% | 12 s | 25% | Cama de 4 brasas siempre prendida | El mínimo de la tienda |
| Aprende | Principiante → Promedio en 5 noches | | | | | | | | |
| Promedio | 10 s | 3 | 0,16 | 7 s | 6% | 12 s | 12% | 1-2 por corte | Consumo ×1,2 |
| Eficiente | 4 s | 4 | 0,09 | 3,5 s | 2% | 6 s | 5% | 1-2 por corte, limpia ceniza | Consumo ×1,1 |
| Experto | 3 s | 5 | 0,06 | 2,5 s | 1% | 5 s | 3% | Igual | Consumo ×1,05 |
| Explotador | como Eficiente | | | | | | | | Solo el mínimo |

Compra de paradas: cuando la plata alcanza para la parada + reponer + una bolsa. Mejoras: la más barata que deje reserva.

## Qué no reproduce

- El retraso real de contenido: en el juego una parada comprada se pide desde la noche **siguiente** a la siguiente; el simulador la habilita al día siguiente. Adelanta en una noche la llegada del Vacío/Costillita en todas las variantes.
- Desplazamientos del cursor, arrastres, lectura de pedidos, menús, tutorial y transiciones.
- Decisiones humanas de priorización (atiende en orden de llegada).
- Cortes que nadie pide (no están en el pool).
- Guardado/carga, framerate, pausas.
- Sensación de ritmo: el simulador mide tiempo, no aburrimiento.

## Variantes

| Código | Reloj | Clientes | Feedback | Curva | Paradas | Paciencia/noche |
|---|---|---|---|---|---|---|
| A-100 control | 300 s | 21 + 4 | 4 s | actual | 0/1800/3000/5000 | 1,5%, piso 0,85 |
| B-90 / C-80 / D-70 / E-60 **S1** (menos clientes) | 270 / 240 / 210 / 180 | 19+4 / 17+3 / 15+3 / 13+2 | 4 s | actual | igual | igual |
| B/C/D/E **S2** (densidad) | 270 / 240 / 210 / 180 | 21 + 4 | **2 s** | actual | igual | igual |
| T-100 última llamada | 300 | 21 + 4 | 4 s | **última llamada** | igual | igual |
| S3-80 mixto | 240 | 17 + 3 | 2,5 s | última llamada | **×0,8** | igual |
| **S3-80p mixto + presión** | 240 | 17 + 3 | 2,5 s | última llamada | ×0,8 | **2,5%, piso 0,80** |
| S3-70 mixto | 210 | 15 + 3 | 2,5 s | última llamada | ×0,7 | igual |
| F dinámico | **210/225/240/255/270** (N1-N5, luego 270) | 21 + 4 | 2,5 s | última llamada | ×0,85 | 2,5%, piso 0,80 |

Curva "última llamada": 0:0,8 · 0,1:1,1 · 0,23:1,61 · 0,4:2 · 0,5:1,8 · 0,53:1,74 · 0,7:1,54 · **0,8:2,1 · 0,9:1,0 · 0,95:0,2 · 1:0,1** (tangentes suaves).

## Resultados

Resumen completo: [resumen-simulaciones.md](resumen-simulaciones.md). Datos: [resultados-simulaciones.csv](resultados-simulaciones.csv) (por noche) y [resultados-runs.csv](resultados-runs.csv) (por run). Comparación y elección: [09-propuestas-de-balance.md](09-propuestas-de-balance.md).

## Cómo reproducir

Con Unity abierto en `Assets/Scenes/GameScene.unity`, ejecutar en el Editor (por ejemplo con la ventana de ejecución de código de MCP for Unity o un menú propio). Borrar antes los tres archivos de resultados: el informe **agrega** filas.

```csharp
AnimationCurve Taper() { var c = new AnimationCurve(new Keyframe(0f,0.8f), new Keyframe(0.1f,1.1f), new Keyframe(0.23f,1.61f), new Keyframe(0.4f,2f), new Keyframe(0.5f,1.8f), new Keyframe(0.53f,1.74f), new Keyframe(0.7f,1.54f), new Keyframe(0.8f,2.1f), new Keyframe(0.9f,1.0f), new Keyframe(0.95f,0.2f), new Keyframe(1f,0.1f)); for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f); return c; }
var v = new List<(string, ResourceBalanceSimulator.Overrides)> {
    ("A-100 control", null),
    ("S3-80p mixto + presion", new ResourceBalanceSimulator.Overrides { dayDuration = 240f, customersFirstNight = 17, customersAddedPerNight = 3,
        feedbackSeconds = 2.5f, affluence = Taper(), stopPrices = new[] { 0f, 1440f, 2400f, 4000f }, patienceLossPerNight = 0.025f, patienceFloor = 0.8f }),
};
ResourceBalanceSimulator.PacingReport("Docs/Balance/revision-jornadas", v, 1000, 10, 40);
ResourceBalanceSimulator.CookTimeTable(null, true);
```

~80 s por variante en esta máquina. Correr de a 2-3 variantes por llamada si el puente MCP tiene timeout.
