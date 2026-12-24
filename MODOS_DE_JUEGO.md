# Documentación Técnica y de Diseño — Modos de Juego (`MODOS_DE_JUEGO.md`)

> **Proyecto**: Parrilla 40 (`Project_Parripollo`) · **Unity**: `2022.3.62f3` (URP 2D)  
> **Rama de trabajo**: `feature/game-modes` (creada desde `development`) · **Última actualización**: `2026-12-22`  
> **Propósito de este documento**: Guía integral de transferencia (*handoff*) para continuar iterando en otra PC o con otro modelo/agente sobre el **Modo Contrarreloj** y el **Modo Historia** sin perder contexto arquitectónico, reglas de negocio ni convenciones visuales. Sincronizado con `ARQUITECTURA_PROYECTO.md`.

---

## 1. Visión General de la Arquitectura de Modos

Ambos modos de juego (**Modo Historia** y **Modo Contrarreloj**) comparten exactamente las mismas escenas de gameplay y cierre (`MainMenuScene` → `GameScene` ↔ `EndScene`). **No existen escenas duplicadas**: el comportamiento diferencial se resuelve en tiempo de ejecución a través de un contexto estático (`GameSession`) respaldado por `ScriptableObject`s centralizados en `Assets/Resources/GameModeCatalog.asset`.

### Garantía de No Contaminación de Assets
En *Parrilla 40*, varios estados de runtime mutan campos sobre `ScriptableObject`s (`MeatCutSO.isUnlocked`, `ProductVariantSO.isUnlocked`, `UpgradeSO.isUnlocked`, `UpgradeSO.currentLevel`, `CoalSO._maxBurnTime`).
- Al iniciar cualquier partida, `GameSession.ApplyModeUnlocks(catalog)` y `RunStateReset` sincronizan de forma determinística todos los desbloqueos, niveles de mejoras y tiempos de combustión según el modo activo.
- Al volver al menú principal (`SceneManagementUtils.ReturnToMainMenu`) o al salir de *Play Mode* en el Editor (`UpgradeStateResetter.cs`), todos los assets vuelven a su estado base de parada inicial para no ensuciar Git ni contaminar al otro modo.

### Flujo Completo entre Escenas y Estados

```mermaid
flowchart TD
    MM["MainMenuScene · Botón JUGAR"] --> MS["ModeSelectPanelUI (Selector de Modo)"]

    MS -->|"Columna Historia · Sin save"| SN["Nueva Historia (Día 1 · Río Gallegos)"]
    MS -->|"Columna Historia · CONTINUAR"| SC{"¿hasPendingShop?"}
    MS -->|"Columna Historia · CARGAR DÍA"| STL["StoryTimelineModalUI (Día N .. Día 1)"]
    MS -->|"Columna Contrarreloj"| TAD["Fácil (3 cortes) / Medio (5 cortes) / Difícil (8 cortes)"]

    SC -->|"Sí (quedó en Tienda)"| ESHOP["EndScene · Tienda hidratada"]
    SC -->|"No (quedó en Mañana)"| GS["GameScene · Jornada Historia"]
    SN --> GS
    STL -->|"Rebobina y recorta días futuros"| GS

    TAD --> GTA["GameScene · Contrarreloj ($0 inicial · Stock infinito · Sin cambio de corte)"]
    GTA -->|"3er Strike = Corte en seco"| TAEF["EndScene · TimeAttackEndScreenUI (Clausurado · Sin récord)"]
    GTA -->|"Cierra 21:00 y despacha fila"| TAEW["EndScene · TimeAttackEndScreenUI + Nuevo Récord + MeatTicket"]

    GS -->|"Fin de jornada"| EEVAL{"EndScene · RunDefeatScreen.Awake"}
    EEVAL -->|"Derrota (Strikes o Recursos)"| EDEF["RunDefeatScreen: Menú / Cargar Día / Reintentar Día X"]
    EDEF -->|"Cargar Día"| STL2["StoryTimelineModalUI (EndScene)"]
    STL2 --> GS

    EEVAL -->|"Sobrevive · 2ª noche tras comprar última parada"| EVIC["StoryVictoryPopupUI (Autoguarda storyCompleted=true)"]
    EVIC -->|"MODO INFINITO"| ESHOP
    EVIC -->|"MENÚ PRINCIPAL (queda guardado)"| MM
    EEVAL -->|"Noche normal o Modo Infinito"| ESHOP
    ESHOP -->|"Arrancar el día (Graba Checkpoint Día N+1)"| GS
```

---

## 2. Mapa de Archivos Nuevos y Modificados

### Scripts Nuevos
| Ruta | Rol |
| :--- | :--- |
| `Assets/Scripts/Modes/GameModeType.cs` | Enums `GameModeType { Story, TimeAttack }` y `TimeAttackDifficulty { Easy, Medium, Hard }`. |
| `Assets/Scripts/Modes/TimeAttackPresetSO.cs` | `ScriptableObject` de balance por dificultad de Contrarreloj (cortes habilitados, duración, clientes esperados, slots simultáneos, paciencia, chance de extras, paisaje opcional). |
| `Assets/Scripts/Modes/StoryModeConfigSO.cs` | `ScriptableObject` de configuración del Modo Historia (ruta `LocationRouteSO`, plata inicial, stock inicial Día 1, `requiredNightsWithFinalMenu`). |
| `Assets/Scripts/Modes/GameModeCatalogSO.cs` | Catálogo central cargado vía `Resources.Load<GameModeCatalogSO>("GameModeCatalog")`. Permite que darle *Play* directo a `GameScene` o `EndScene` funcione con defaults válidos. |
| `Assets/Scripts/Modes/GameSession.cs` | Estado activo de la sesión (`ActiveMode`, `ActiveTimeAttackPreset`, `HasInfiniteStock`, `AllowMissingCutOrderChange`, banderas de victoria/derrota y resolución de ruta/desbloqueos). |
| `Assets/Scripts/Modes/TimeAttackRecords.cs` | Récords personales por dificultad de Contrarreloj almacenados dentro del archivo único `Application.persistentDataPath/save.dat`. |
| `Assets/Scripts/Saves/BinarySaveCodec.cs` | Codec binario autenticado común (`BinaryWriter`/`BinaryReader` + compresión `Deflate` + cifrado `AES-256-CBC` con IV aleatorio + firma `HMAC-SHA256` *Encrypt-then-MAC* y escritura atómica `.tmp`). |
| `Assets/Scripts/Saves/GameSaveFile.cs` | Contenedor unificado de persistencia en `Application.persistentDataPath/save.dat` (agrupa campaña de Historia + récords de Contrarreloj en un único archivo binario y limpia nombres viejos de desarrollo). |
| `Assets/Scripts/Saves/StorySaveSystem.cs` | Gestión de campaña estilo *Papers, Please* dentro de `save.dat`, hidratación de singletons DDOL y evaluación idempotente de victoria. |
| `Assets/Scripts/UI/Menus/ModeSelectPanelUI.cs` | Panel de dos columnas en `MainMenuScene` (Historia con *Continuar / Cargar Día / Nueva Historia* + Contrarreloj con *Fácil / Medio / Difícil* y récords). |
| `Assets/Scripts/UI/Menus/TimeAttackEndScreenUI.cs` | Tablero de cierre de Contrarreloj en `EndScene` (convive con `MeatTicket` a la izquierda y oculta el resto de la tienda). |
| `Assets/Scripts/UI/Menus/StoryTimelineModalUI.cs` | Modal scrolleable para elegir y rebobinar cualquier mañana (`Día N .. Día 1`), reutilizado en `MainMenuScene` y `EndScene`. |
| `Assets/Scripts/UI/Menus/StoryVictoryPopupUI.cs` | Modal de *Historia Completada* en `EndScene` con transición inmediata o diferida al **Modo Infinito**. |

### Assets de Datos Creados
| Ruta | Contenido inicial |
| :--- | :--- |
| `Assets/Resources/GameModeCatalog.asset` | Conecta `FoodCatalog.asset`, `CoalData.asset`, `StoryModeConfig.asset` y los 3 presets de Contrarreloj. |
| `Assets/Data/Modes/RutaModoHistoria.asset` | Ruta propia de Historia (clon inicial de las 4 paradas: Río Gallegos, Bariloche, Mendoza, Cachi). Lista para agregar paradas nuevas sin afectar `RutaModoRapido.asset`. |
| `Assets/Data/Modes/StoryModeConfig.asset` | `$1000` iniciales, stock Día 1 (`Chorizo x10`, `Tira de asado x8`, `CoalData x24`), `requiredNightsWithFinalMenu = 1`. |
| `Assets/Data/Modes/TimeAttack_Easy.asset` | **3 cortes** (*Chorizo, Tira de asado, Paty*), `240s`, `14` clientes esperados, `3` slots, `95s` paciencia base, `FondoRioGallegos`. |
| `Assets/Data/Modes/TimeAttack_Medium.asset` | **5 cortes** (+ *Vacío, Costillita de cerdo*), `240s`, `19` clientes esperados, `3` slots, `90s` paciencia base, `FondoBariloche`. |
| `Assets/Data/Modes/TimeAttack_Hard.asset` | **8 cortes** (carta completa), `240s`, `25` clientes esperados, `4` slots, `85s` paciencia base, `FondoCachi`. |

### Scripts Existentes Modificados (Hooks)
- `Assets/Scripts/Core/SceneManagementUtils.cs`: Métodos `StartNewStoryRun`, `ContinueStoryRun`, `LoadStoryDayCheckpoint`, `StartTimeAttack`, `RestartTimeAttack` y limpieza `DestroyImmediate` de los 4 singletons DDOL.
- `Assets/Scripts/Grill/MeatType.cs` (`MeatCutSO`): Nuevo campo `defaultOrderWeight` (`Chorizo=5`, `Tira=4`, `ChorizoTutorial=0`, resto `2`).
- `Assets/Scripts/Customers/CustomerSystem.cs`: Auto-inclusión de cortes desbloqueados del catálogo vía `defaultOrderWeight` en `GetUnlockedOrderCuts()`, aplicación de parámetros de `TimeAttackPresetSO`, corte inmediato al 3er strike en Contrarreloj y captura automática del checkpoint de mañana en `StartNight()`.
- `Assets/Scripts/Customers/CustomerView.cs`, `CustomerOrderBubble.cs`, `TutorialHintContext.cs`, `GameManager.cs`: Desactivación total del cambio de corte con click derecho (`AllowMissingCutOrderChange == false`) y de su glifo/tutorial en Contrarreloj.
- `Assets/Scripts/Stock/CoolerSystem.cs`, `ToppingStock.cs`, `UI/Panels/StockPanel/StockPanelSlot.cs`: Stock infinito en Contrarreloj para los cortes del preset + carbón, salsas inagotables, ocultamiento de `countLabel` en las celdas y métodos `ReplaceAllStock` / `ReplaceAllSauces` para restaurar saves de Historia.
- `Assets/Scripts/Core/DayClock.cs`, `DayStats.cs`, `UI/HUD/HudManager.cs`, `Run/PlayerWallet.cs`: Duración por preset, contadores `ServedToday`, `PerfectDeliveriesToday` y `TotalIncomeToday`, arranque en `$0` y placa de dificultad en HUD para Contrarreloj, `SetMoneyDirectly` para saves.
- `Assets/Scripts/Food/FoodCatalogSO.cs`, `Progression/LocationProgression.cs`, `Progression/LocationEnvironment.cs`: `FoodCatalogSO.LocationRoute` resuelve en Play Mode vía `GameSession.ResolveRoute(this)` (conservando `SerializedLocationRoute` en Edit Mode para `EconomySimulator` y `ResourceBalanceSimulator`).
- `Assets/Scripts/Grill/CoalConsumptionTracker.cs`: Contador `FinalStopUnlockedNightsCompleted`, `RegisterDayCompleted(bool countForVictory)` y `RestoreState(...)`.
- `Assets/Scripts/Shop/ShopSystem.cs`, `Shop/UI/ShopNextButtonUI.cs`: Autoguardado de tienda al entrar y tras cada compra; conversión a checkpoint de mañana (`CommitShopToNextMorningCheckpoint`) al tocar *"Arrancar el día"*.
- `Assets/Scripts/Run/RunDefeatScreen.cs`, `Strikes/StrikeEndPopup.cs`, `UI/Menus/MainMenuPanel.cs`: Apagado en Contrarreloj, integración de *Reintentar Día X* + *Cargar Día* en derrota de Historia y apertura de `ModeSelectPanelUI` desde *Jugar*.

---

## 3. Detalle Técnico: Modo Contrarreloj

1. **Reglas de Partida**:
   - Una única jornada (`06:30` → `21:00`, `240s` reales por defecto configurables en cada `TimeAttackPresetSO`).
   - `PlayerWallet` inicia en **`$0`** para que el HUD muestre exactamente lo recaudado en el intento.
   - `CoolerSystem` devuelve stock constante (`99`) exclusivamente para `preset.enabledCuts` y `CoalSO`, y `0` para los cortes no incluidos en esa dificultad (lo que hace que `StockPanelController` arme automáticamente la grilla con solo 3, 5 u 8 cortes + carbón). `StockPanelSlot` apaga `countLabel.gameObject` para no dibujar números ni depender del glifo `∞` (inexistente en las fuentes del proyecto).
   - `ToppingStock` mantiene los frascos al `100%` sin gastar salsa.
   - Click derecho sobre burbuja de cliente (`MissingCut`) deshabilitado por completo (no hay glifo en la esquina ni hint `14.PedirOtroCorte`).
2. **Condición de Derrota (3er Strike)**:
   - En `CustomerSystem.HandleStrikeLimit()`, si `GameSession.IsTimeAttack` es `true`, al alcanzar el 3er strike se detiene `DayClock` guardando la hora exacta del fallo (`GameSession.MarkTimeAttackStrikeDefeat(clock.TimeLabel)`), se frena el spawn y se llama en el acto a `GameManager.Instance.EndNight()` (sin quedarse atendiendo a los clientes restantes).
3. **Récords Personales (`save.dat`)**:
   - Se guardan en la sección de Contrarreloj dentro del archivo único `Application.persistentDataPath/save.dat` (`GameSaveFile` + `BinarySaveCodec`), de modo que reiniciar una campaña de Historia nunca borra los récords de Contrarreloj.
   - Solo se registra récord si `!TimeAttackFailedByStrikes && !TimeAttackEndedEarlyByPlayer`.
   - Criterio de **Nuevo Récord Principal**: superar `bestServed` anterior o empatar `bestServed` superando `bestIncome`.
4. **UI en `EndScene`**:
   - Controlada por el objeto raíz `TimeAttackEndController` (`TimeAttackEndScreenUI`) y el panel `ShopCanvas/Background/ShopContent/TimeAttackSummaryPanel`.
   - Apaga `Header`, `SubHeader`, `GridArea`, `Next Button`, `Tabs`, `Requirements`, `Cart`, `StrikeEndPopupCanvas`, `RunDefeatCanvas` y `TutorialHints`, dejando visible `MeatTicket` (`ShopTicketUI`) en la columna izquierda (`x: 40..320`) y el tablero de Contrarreloj a la derecha.

---

## 4. Detalle Técnico: Modo Historia, Guardado y Victoria

### A. Matemática del Desbloqueo Diferido y Condición de Victoria (2 Noches)
En la tienda (`ShopSystem`), comprar una parada `LocationSO` incrementa `CoalConsumptionTracker.LocationIndex`, pero **`UnlockedLocationIndex` permanece un paso atrás** hasta que termina la jornada siguiente (`RegisterDayCompleted()`), **haya salido bien o no**: una noche fallida (3 strikes o cierre desde la pausa) no frena el desbloqueo, solo no cuenta para la victoria. Recién al terminar esa 1ª noche en la nueva parada se desbloquean sus cortes para comprarlos en la tienda y que los clientes los pidan en la 2ª noche.

Por eso, para que el juego no termine sin haber jugado los cortes de la última parada:
1. **Compra de la última parada** (índice `route.Count - 1`, actualmente `3 = Cachi`): `LocationIndex = 3`, `UnlockedLocationIndex = 2`, `FinalStopUnlockedNightsCompleted = 0`.
2. **Fin de la 1ª noche en la última parada**:
   - En `RegisterDayCompleted()`, antes de actualizar `UnlockedLocationIndex`, se evalúa `playedWithFinalMenuUnlocked = UnlockedLocationIndex >= route.Count - 1` → da **`false`** (`2 < 3`).
   - Luego `UnlockedLocationIndex` sube a `3` (se habilitan los cortes finales en la tienda). `FinalStopUnlockedNightsCompleted` sigue en **`0`**.
3. **Fin de la 2ª noche en la última parada** (ya con el menú final activo, sin 3 strikes ni cierre desde la pausa):
   - `playedWithFinalMenuUnlocked` da **`true`** (`3 >= 3`).
   - `FinalStopUnlockedNightsCompleted` sube a **`1`** (`>= StoryConfig.requiredNightsWithFinalMenu`).
4. **Entrada a `EndScene` sin derrota (`RunDefeatScreen.Reason == None`)**:
   - `StorySaveSystem.EvaluateVictoryAndSaveShopOnEntry` marca `StoryCompleted = true`, `PendingStoryVictoryPopup = true` y **guarda inmediatamente `save.dat`**.
   - `StoryVictoryPopupUI` abre el cartel de *Historia Completada* con opciones **MENÚ PRINCIPAL** (la partida ya quedó guardada con Modo Infinito activo para retomar cuando quiera) o **MODO INFINITO** (cierra el modal y sigue comprando en la tienda para jugar `Día N+1, N+2...` sin límite).
5. **Victoria sin plata para seguir** (`Reason == InsufficientResources` en la misma noche): `RunDefeatScreen` llama a `StorySaveSystem.RegisterVictoryOnDefeat()`, que guarda la victoria, y espera (`IsWaitingForVictory`). Primero se ve *Historia Completada* con **CONTINUAR** y al cerrarlo aparece la derrota. *Reintentar* la última mañana conserva la victoria; volver a un día anterior la quita.

**Cargar Día** pide dos toques sobre la misma fila (`StoryTimelineModalUI`, 3,5 s para confirmar), en el menú y en la derrota.

### B. Sistema de Guardado Binario Unificado (`save.dat` · `GameSaveFile` + `BinarySaveCodec`)
Ubicación: **`Application.persistentDataPath/save.dat`** (en Windows: `%USERPROFILE%\AppData\LocalLow\Placeholder Studio\Parrilla 40\save.dat`, junto a `init.cfg`). Es un único archivo para todo el progreso del juego (campaña de Historia + récords de Contrarreloj); cualquier archivo viejo de desarrollo (`story_save.*` o `time_attack_records.*`) se migra automáticamente en la primera lectura y se borra.
- **Borrado selectivo vs. total**:
  - Iniciar **Nueva Historia** (`StorySaveSystem.StartNewStoryRun` / `DeleteSave`) limpia únicamente la sección de campaña dentro de `save.dat`, **conservando intactos los récords de Contrarreloj**.
  - Borrar `save.dat` manualmente del disco (o llamar a `GameSaveFile.DeleteAllSaves()`) reinicia de fábrica tanto la campaña de Historia como todos los récords de Contrarreloj.
- **Protección contra edición manual (`BinarySaveCodec.cs`)**:
  - No usa `JsonUtility` en disco ni `BinaryFormatter` (obsoleto/inseguro e incompatible con stripping de IL2CPP).
  - Serializa campo por campo con `BinaryWriter`/`BinaryReader` (`BinarySchemaVersion = 1`), comprime el stream con `DeflateStream`, lo cifra con **`AES-256-CBC`** usando un `IV` aleatorio de 16 bytes en cada guardado (`[Magic "P40B" (4B) | EnvelopeVer (1B) | IV (16B) | Ciphertext]`) y firma todo el bloque con **`HMAC-SHA256`** (32 bytes al final, esquema *Encrypt-then-MAC* con claves de 256 bits separadas para cifrado y MAC).
  - Cualquier edición de un solo byte en un editor de texto o hexadecimal invalida el `HMAC-SHA256` en tiempo constante antes de descifrar. El archivo rechazado no se borra: se aparta como `save.dat.corrupto-<fecha>` y se recupera `save.dat.bak`.
  - La escritura es atómica (`save.dat.tmp` → `File.Replace`) y deja el guardado anterior en `save.dat.bak`. Un `.tmp` completo más nuevo que `save.dat` se adopta en la próxima carga.
- **Fallas de disco (`GameSaveFile`)**:
  - Si `save.dat` existe pero no se puede abrir (antivirus, sincronización), se reintenta y, mientras siga tomado, **no se escribe**. Al liberarse se combina con lo jugado y, si había campaña, queda una copia `save.dat.previo-<fecha>`.
  - `GameSaveFile.Save()` devuelve `false` si no llegó al disco: el avance sigue en memoria y se reintenta en el próximo guardado, al abrir el selector de modo y al salir. `SaveNoticeToast` le avisa al jugador en todos los casos.
- **Identificación estable de assets**: todos los ítems dentro del payload binario se referencian por `asset.name` (`"Chorizo"`, `"CoalData"`, `"Chimichurri"`, `"CoalBurnTimeUpgrade"`), nunca por `instanceID` de Unity.
- **Campos clave de `StorySaveData`**:
  - `bool storyCompleted`: `true` permanente tras ganar la campaña.
  - `bool hasPendingShop` + `StoryDaySnapshot pendingShopSnapshot`: foto tomada automáticamente al entrar a `EndScene` sin derrota (el `ShopSystem` de `GameScene` no guarda) y actualizada tras cada compra confirmada. Permite cerrar el juego estando en la tienda y que **CONTINUAR** abra directo `EndScene` con toda la economía hidratada.
  - `List<StoryDaySnapshot> dayCheckpoints`: lista ordenada `Día 1 .. Día N` con la foto inmutable al **inicio de cada mañana**.
- **Hidratación de Singletons `DontDestroyOnLoad`**:
  - `EndScene` no contiene instancias propias de `PlayerWallet`, `CoalConsumptionTracker`, `CoolerSystem` ni `ToppingStock` (nacen en `GameScene`).
  - Por eso, `StorySaveSystem.HydrateRuntimeFromSnapshot` crea dinámicamente cualquiera de los 4 singletons si aún no existe (caso *Menú Principal → Continuar directo a Tienda en `EndScene`*) y restaura además `UpgradeSO.currentLevel` + `UpgradeSO.ApplyEffect()` (combustión de carbón) y `StrikeSystem.RestoreStreak(...)`.
- **Rebobinado de Días**:
  - `StorySaveSystem.RewindAndHydrateDay(dayK)` clona el checkpoint del `Día K`, elimina de `dayCheckpoints` todos los días `> K`, apaga `hasPendingShop`, guarda en disco y carga `GameScene`.

---

## 5. Cómo Escalar Contenido (Guía Rápida para Diseño y Arte)

### Agregar un Nuevo Corte de Carne
1. Crear el `MeatCutSO` en `Assets/Data/Cuts/` (`Create → Asado → Meat Cut`) y configurar sprites, tiempos de calor y **`defaultOrderWeight`** (ej. `2`).
2. Crear su(s) `ProductVariantSO` en `Assets/Data/Variants/` (al plato y/o en sándwich).
3. Agregar el corte y sus variantes a `Assets/Data/Config/FoodCatalog.asset` (`allCuts` y `allVariants`).
4. Asignarlo a la parada correspondiente en `unlockedCuts` / `unlockedVariants` (y a los `TimeAttackPresetSO` donde deba aparecer).
   - **No hace falta abrir `GameScene`**: `CustomerSystem.GetUnlockedOrderCuts()` detecta automáticamente todo corte desbloqueado del catálogo que no esté en la lista manual de la escena usando su `defaultOrderWeight`.

### Agregar Nuevas Localizaciones / Paradas al Modo Historia
1. Crear el `LocationSO` en `Assets/Data/Locations/` con su `basePrice`, `unlockedCuts`, `unlockedVariants`, `unlockedUpgrades`, `backgroundPrefab` y `shopBackgroundPrefab`.
2. Agregarlo al final (o en la posición deseada) de la lista `stops` en **`Assets/Data/Modes/RutaModoHistoria.asset`**.
   - La pestaña *Ruta* de la tienda, los fondos dinámicos (`LocationEnvironment`) y la condición de victoria (que siempre mira `route.Count - 1`) se adaptan automáticamente a la nueva cantidad de paradas.

### Agregar Nuevas Mejoras
1. Crear el `UpgradeSO` en `Assets/Data/Upgrades/`, registrarlo en `FoodCatalog.asset` (`allUpgrades`) y asignarlo a `unlockedUpgrades` (y `unlockedUpgradeLevels` si tiene niveles frenados por parada) en su `LocationSO`.
2. `StorySaveSystem` lo guardará y restaurará automáticamente por su `asset.name`.

---

## 6. Inventario de Placeholders Visuales a Reemplazar con Arte Final

Todos los placeholders actuales usan sprites propios del proyecto (fuera de `Assets/SinUso`):

| Ubicación | Objeto / Campo | Placeholder actual | Reemplazo sugerido cuando esté el arte |
| :--- | :--- | :--- | :--- |
| `MainMenuScene` (`ModeSelectPanel`) | `StoryColumn/StoryIcon` y `StoryModeConfig.modeIcon` | `Cartel Ruta 40.png` | Ícono dedicado del Modo Historia / Mapa Ruta 40. |
| `MainMenuScene` (`ModeSelectPanel`) | `StoryColumn/StoryBannerPlaceholder` | `Parada_RioGallegos.png` | Ilustración panorámica de campaña rutera. |
| `MainMenuScene` (`ModeSelectPanel`) | `TimeAttackColumn/TimeAttackIcon` | `HUD Icono Hora.png` | Ícono de cronómetro / reloj de parrilla. |
| `Assets/Data/Modes/TimeAttack_*.asset` | `Easy.icon` / `Medium.icon` / `Hard.icon` | `Chorizo Hecho.png` / `Tira de Asado Hecha.png` / `Matambre Hecho.png` | Medallas o sellos de dificultad Fácil / Medio / Difícil. |
| `MainMenuScene` y `EndScene` | `StoryTimelineModal/.../RowTemplate/DayIcon` | `HUD Icono Dia.png` | Ícono de almanaque o ticket de día. |
| `EndScene` (`TimeAttackSummaryPanel`) | `NewRecordBadge` y `StoryVictoryCanvas/.../SavedBadge` | `Boton_Ruta_Seleccionado.png` | Cinta o sello dorado sin flechas laterales `> <`. |
| `EndScene` (`StoryVictoryCanvas`) | `FinalStopBanner` | `Parada_Cachi.png` | Ilustración de victoria final / trofeo de la Ruta 40. |

---

## 7. Reglas Críticas de UI, Fuentes y QA

1. **Bordes `9-slice` de `Boton_Ruta`**:
   - El sprite `Boton_Ruta` tiene `border = (left: 64, bottom: 20, right: 64, top: 16)` y en estado seleccionado dibuja las flechas `>` y `<` en esas franjas laterales de `64 px`.
   - **Regla**: todo contenido interno (íconos o textos) dentro de un `Boton_Ruta` debe mantener **`>= 68-88 px` de margen izquierdo y derecho** y **`>= 20-24 px` de margen superior/inferior**, con `enableAutoSizing = true` y `enableWordWrapping = false` en renglones únicos.
2. **Márgenes internos de `Panel_Ruta_Noche`**:
   - Tiene marco blanco interno (`~16 px`) y remaches en las 4 esquinas (`~28 px`). Mantener **`>= 36-44 px` de margen horizontal** y **`>= 26 px` vertical**.
3. **Componentes de Botones y Tipografías**:
   - Todo `Button` nuevo debe llevar `UIButtonSound` y **`RetroMenuButton` O `MenuButtonHover`** (jamás ambos juntos, porque los dos escriben `localScale`).
   - **`ParripolloPixel SDF` NO posee los glifos `¡`, `!`, `¿`, `?`, `∞`, `—`, `→`** (sí posee tildes `Á É Í Ó Ú Ñ`). Nunca usar signos de exclamación/pregunta en textos renderizados con esta fuente ni regenerar su atlas (el signo `$` fue dibujado a mano en el atlas).
4. **Herramientas de Validación y QA**:
   - Menú `Tools/Localización/Validar tablas`: verifica que todas las claves en `.cs`, `.asset` y `.csv` (`Menus.csv`, `Shop.csv`, etc.) existan en `es` y `en` con placeholders `{0}..{N}` consistentes.
   - ContextMenus de prueba rápida en Inspector (en *Play Mode* en `EndScene`):
     - `TimeAttackEndScreenUI` → `QA/Previsualizar Victoria Contrarreloj` y `QA/Previsualizar Derrota 3 Strikes`.
     - `RunDefeatScreen` → `QA/Forzar derrota por recursos` y `QA/Forzar derrota por racha de strikes`.
     - `StoryVictoryPopupUI` → `QA/Mostrar Victoria Modo Historia`.
