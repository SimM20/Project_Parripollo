# ARQUITECTURA — Project_Parripollo

> Documentación técnica de referencia. Objetivo: entender el proyecto sin leer los scripts.
> Última revisión completa contra el código: **2026-09-21** (rama `merge-strikes-rota-cambios`, commit `458edca`).
> Última actualización parcial: **2026-12-29** (rama `feature/game-modes`) — **pantallas más cuadradas que 16:9** (16:10, Mac, 4:3).
> `Core/AspectCamera.cs` se agrega solo a la cámara principal de cada escena: abre la vista hasta que entra el ancho de 16:9, con el
> borde de abajo fijo; lo que se ve de más es cielo (`DayCycleBackground.ExtendSkyTo` estira el hijo `CieloCenit`, que se tiene que
> llamar así en todo fondo). En 16:9 no cambia nada. `Core/TopEdgeAnchor.cs` va en lo que esté pegado arriba en mundo (hoy, `HudCanvas`).
> ⚠️ Todo `CanvasScaler` de pantalla va con 1920x1080 y `Screen Match Mode = Expand`.
> **Más anchas que 16:9** (21:9, 32:9): barras negras a los costados. `GameSettings.LimitToDesignAspect` pide el 16:9 de esa altura y las
> barras las pone Unity (ventana sin bordes; la exclusiva pasa a ese modo). En el editor no se ven: ahí Unity ignora `SetResolution`.
> Última actualización parcial: **2026-12-29** (rama `feature/game-modes`) — **mixer de audio y volúmenes**.
> `Resources/GameAudioMixer.mixer`: Master → `Music` (menú principal y radio) y `SFX` (el resto), con `MusicVolume` y `SfxVolume`
> expuestos. `Audio/GameAudio.cs` da los grupos y aplica los volúmenes; los sliders de la pausa los guardan en `init.cfg`.
> ⚠️ Todo `AudioSource` nuevo necesita su grupo; no usar `AudioListener.volume`. En la burbuja de pedido, los nombres largos
> van en dos renglones (`TitleFontSize` 1.5). Con la noche cerrándose (`IsNightEnding`) no se aceptan entregas, y cargar un
> día que no está en el guardado vuelve al menú sin tocarlo.
> Última actualización parcial: **2026-12-22** (rama `feature/game-modes`) — **Modo Historia, Modo Contrarreloj y guardado binario unificado (`save.dat`)** (detalle completo y guía de handoff en `MODOS_DE_JUEGO.md`).
> Ambos modos comparten las escenas `MainMenuScene` → `GameScene` ↔ `EndScene` mediante `Modes/GameSession.cs` y `Resources/GameModeCatalog.asset` (`GameModeCatalogSO`).
> · **Selector de modo (`UI/Menus/ModeSelectPanelUI.cs`)**: el botón *Jugar* del menú principal abre un panel de dos columnas: **Modo Historia** (*Continuar*, *Cargar Día* vía `StoryTimelineModalUI` o *Nueva Historia*) y **Contrarreloj** (*Fácil — 3 cortes*, *Medio — 5 cortes*, *Difícil — 8 cortes*, configurados en `Data/Modes/TimeAttack_*.asset` con su mejor marca personal).
> · **Modo Contrarreloj**: jornada única (`240 s` por defecto en `TimeAttackPresetSO`), billetera inicial en `$0`, stock infinito de los cortes del preset + carbón y salsas (`CoolerSystem` / `ToppingStock`, con `StockPanelSlot.countLabel` oculto), cambio de corte por click derecho deshabilitado (`AllowMissingCutOrderChange = false`), **3er strike = derrota inmediata** (`CustomerSystem.HandleStrikeLimit` frena el reloj y llama en el acto a `GameManager.EndNight`, sin registrar récord), y cierre dedicado `TimeAttackEndScreenUI` en `EndScene` junto a `MeatTicket`.
> · **Modo Historia**: usa su propia ruta `Data/Modes/RutaModoHistoria.asset` (`StoryModeConfig.asset`, resuelta en Play Mode por `FoodCatalogSO.LocationRoute` → `GameSession.ResolveRoute`), autoguardado por mañana estilo *Papers, Please* (`dayCheckpoints` `Día 1..N`) + autoguardado vivo en tienda (`pendingShopSnapshot`), rebobinado de días desde menú o desde `RunDefeatScreen` (*Cargar Día* / *Reintentar Día X*), y **victoria a la 2ª noche tras comprar la última parada** (1ª noche desbloquea sus cortes en tienda; 2ª noche se juega con el menú final, `CoalConsumptionTracker.FinalStopUnlockedNightsCompleted >= 1`), abriendo `StoryVictoryPopupUI` con guardado inmediato (`storyCompleted = true`) y paso opcional a **Modo Infinito**.
> · **Persistencia binaria (`Saves/GameSaveFile.cs` + `BinarySaveCodec.cs`)**: todo el progreso (campaña de Historia + récords de Contrarreloj) vive en un único archivo **`Application.persistentDataPath/save.dat`** serializado con `BinaryWriter`/`BinaryReader`, comprimido con `Deflate`, cifrado con `AES-256-CBC` (IV aleatorio de 16 B) y autenticado con `HMAC-SHA256` (*Encrypt-then-MAC*, escritura atómica `.tmp`, compatible con IL2CPP).
> · **Escalabilidad de cortes**: `MeatCutSO.defaultOrderWeight` permite que `CustomerSystem.GetUnlockedOrderCuts()` incorpore automáticamente cualquier corte nuevo desbloqueado del `FoodCatalog` sin editar `availableOrderCuts` en `GameScene`.
> Última actualización parcial: **2026-12-15** (rama `development`) — **fondo e ícono de Cachi**. Con esto las 4 paradas
> tienen fondo e ícono propios. Parada 4 usa `FondoCachi.prefab` / `FondoCachiTienda.prefab` (variantes de `FondoCicloDia`, la de
> tienda guardada desde la instancia de `EndScene`; `Arboles` desactivado en las dos). `DayCycle/PaisajeCachi.png` (480x270,
> PPU 25, pivote abajo) sale de `PaisajeCachi.ase` **sin la capa `Cielo`** y sin 34 px celestes `(149,185,250)` que venían
> pintados en la capa de las montañas (`Layer 2`, x 0-13, filas 60-65): no seguirían la hora del día. Si Arte lo retoca hay que
> volver a sacarlos. **Cactus y arbustos se mecen**: en los dos prefabs `Paisaje` usa `PaisajeCachi_SinVegetacion.png` (lo de
> atrás sale del .ase sin `Layer 3`, que es solo la vegetación) y su hijo `Vegetacion` (`SpriteFrameLoop`, order **-6**, delante
> del paisaje y detrás del tránsito -5, `y = 7.4`) recorre los 16 cuadros de `PaisajeCachi_Vegetacion_Sheet.png` (480x40 = filas
> 45-84, 0,13 s): la parte alta de cada planta se corre ±1 px, desfasada por posición. Si Arte retoca el .ase hay que regenerarlos.
> **Íconos de las paradas** (`UI/Paradas/Parada_<Lugar>.png`, campo `icon` de `LocationSO`): 96x72, recorte 1:1 del paisaje,
> cielo de día en franjas (`#62a0de` hasta la fila 17, `#78b4e8` hasta la 31, `#96c8f0` abajo), marco `#1a1410` de 1 px con las
> esquinas redondeadas y un elemento típico. `Parada_Cachi` es el recorte (340,20) con el cactus grande corrido hacia adentro
> (en el fondo lo corta el borde del lienzo; se le completó el brazo derecho).
> Última actualización parcial: **2026-12-14** (rama `SpriteSheets-Fondo`) — **patitos en el lago de Bariloche**.
> `Background/LakeDucks.cs` en `FondoBariloche/Paisaje/Patos` (**solo en la jornada**, la tienda no los tiene). Tres patos en
> idle; manteniendo el click se agarran (aletean y siguen al puntero) y al soltarlos en cualquier lado vuelven volando a su lugar.
> Es solo un juguete: soltarlos sobre la parrilla o un cliente no hace nada. Sin collider y con la misma prioridad de click que
> `PenguinWalkers`; la pausa suelta al que esté en la mano. En el agua van en el orden del `Paisaje` (-7, detrás del tránsito);
> en el aire, en la sorting layer `MeatBubbleOverlay` (200). ⚠️ Las posiciones (`home`) están elegidas para que siempre asome
> alguno entre los clientes: la fila se recentra con Mesa extra, así que los huecos con 3 y con 4 lugares son distintos.
> `DayCycle/Pato/Pato_Sheet.png`: 80 cuadros de 28x26, pivote en el centro del cuerpo, mira a la derecha.
> Última actualización parcial: **2026-12-14** (rama `SpriteSheets-Fondo`) — **vacas en el menú principal**.
> `Background/CowWalkers.cs` en `Prefabs/Environment/Vacas.prefab`, agregado como hijo de `FondoCicloDia/Paisaje` **solo en la
> instancia de `MainMenuScene`**: el prefab `FondoCicloDia` no las tiene, así que no aparecen en la jornada, en la tienda ni en
> las variantes. `count` (8 por defecto) reparte las razas parejo; caminan, pastan y mastican por la tierra (filas 138-232 del
> lienzo). `DayCycle/Vaca/Vaca_Sheet.png`: 6 razas (filas) x 21 cuadros de 46x32 (idle 0-4, caminata 5-12, bajar la cabeza
> 13-14, comer 15-18, masticar 19-20), mira a la derecha. Avanzan 1 px por cuadro de caminata para que las patas no patinen.
> `SortingGroup` en -4: delante del `Transito` (-5), porque las de atrás asoman la cabeza sobre la ruta.
> Última actualización parcial: **2026-12-14** (rama `SpriteSheets-Fondo`) — **pingüinos que se caen al hacerles click**.
> `PenguinWalkers` suma los estados `Fall` → `Down` (1,2 a 2 s en el piso) → `GetUp` → idle. Cuadros en
> `DayCycle/Pinguino/Pinguino_Caida_Sheet.png` (7 de 24x16: 0-2 caída, 3-4 tirado en loop, 5-6 se levanta; pivote abajo al centro).
> Otro click mientras está en el piso no hace nada. ⚠️ **No tienen collider a propósito: el juego tiene prioridad.** Solo reciben
> el click si `InputManager.HoveredObject` es null, no hay UI bajo el puntero, no está activo `StockPlacementMode` y no hay pausa.
> Última actualización parcial: **2026-12-14** (rama `SpriteSheets-Fondo`) — **Bariloche animado: lago, pinos y pájaros**.
> En `FondoBariloche` y `FondoBarilocheTienda`, `Paisaje` usa `PaisajeBariloche_Frente.png` (pasto y ruta, order -7) y suma
> `Montanas` (order -10, un solo cuadro: `SpriteFrameLoop` solo le pasa el tinte) y `PinosLago` (order -8, 24 cuadros de
> 480x85 en grilla 2x12, 0,13 s). **Solo en la jornada**, `Pajaros` (order -9, `Background/BirdFlock.cs`): una bandada de 4 a 8
> cruza cada 15-40 s (la primera, a los 3-15 s); espera, lado, altura, velocidad y forma se sortean en cada pasada.
> `Pajaro_Sheet.png`: 8 cuadros de 12x11 (0-6 aleteo, 7 planeo), mira a la derecha. Las piezas del paisaje salen de las capas
> de `PaisajeBariloche.ase`: si Arte lo retoca hay que regenerarlas.
> Última actualización parcial: **2026-12-14** (rama `SpriteSheets-Fondo`) — **agua y barco animados en Río Gallegos**.
> En `FondoRioGallegos` y `FondoRioGallegosTienda`, `Paisaje` usa `PaisajeRioGallegos_SinAgua.png` (sin agua, barco ni
> montañas) y suma dos hijos: `Agua` (order -9, `SpriteFrameLoop`, 24 cuadros de 480x40 = filas 45-84, con las montañas
> incluidas porque el barco pasa por delante de ellas; 0,13 s) y `Barco` (order -8, `Background/FloatingBoat.cs`: sube, baja
> y cabecea de forma continua, sin spritesheet). La baranda y la vereda del `Paisaje` (-7) tapan el casco. `Pinguinos` (-6)
> no cambió. Los tres PNG salen de las capas de `PaisajeRioGallegos.ase`: si Arte lo retoca hay que regenerarlos.
> Última actualización parcial: **2026-12-14** (rama `SpriteSheets-Fondo`) — **viento en los árboles de `PaisajeRuta`**.
> `FondoCicloDia/Paisaje` usa `PaisajeRuta_SinCopas.png` (el mismo dibujo sin las copas) y su hijo `Arboles`
> (`Background/SpriteFrameLoop.cs`, order -8) recorre los 16 cuadros de `PaisajeRuta_Arboles_Sheet.png` (480x40 cada uno,
> filas 18-57 del lienzo, 0,13 s). Los dos PNG salen de `PaisajeRuta.png` separando el verde `(57,71,21)`: si Arte lo
> retoca hay que regenerarlos. ⚠️ **Toda variante que cambie el sprite de `Paisaje` tiene que desactivar `Arboles`** (ya
> está en las 4 de Bariloche y Río Gallegos). Se sacó de `GameScene` un override que ponía `PaisajeRioGallegos` en
> `FondoCicloDia`: con él, Mendoza y Cachi mostraban Río Gallegos.
> Última actualización parcial: **2026-12-14** (rama `development`) — **radio prendida/apagada y plato 61x39**.
> `Stall/Radio Prendida.png` y `Stall/Radio Apagada.png` (49x35, mismo recuadro; spec 49x36), PPU 25, pivote al centro.
> El objeto `Radio` de `GameScene` pasó de escala 0,14 a **1** (1:1); `Visual` arranca con la apagada y `Radio.cs` ya
> cambiaba entre `onSprite` / `offSprite` según `RadioStation.IsOn`: solo se asignaron. `bobHeight` = 0,04 (1 px de
> salto, antes 0,25 a escala 0,14); `BoxCollider2D` = el dibujo (1,96 x 1,4). El ícono de `RadioUpgrade` es la prendida.
> La imagen vieja (`Radio.png`, 1536x1024) pasó a `_SinUso/Sprites/Stall/`. **Plato** rehecho a 61x39 (la spec): se pisó
> `Stall/Plato.png` en el lugar (mismo GUID) y el collider de `GrillView/Plato` pasó a 2,44 x 1,56; el de 57x28 quedó
> en `_SinUso/Sprites/Stall/Plato 57x28.png`.
> Última actualización parcial: **2026-12-14** (rama `development`) — **hamburguesa, plato y tacho del artista**.
> Recortados del lienzo de 480x270, PPU 25, Point, sin compresión, Full Rect, con su `.ase` al lado.
> **Hamburguesa**: `Food/Cuts/Hamburguesa/Hamburguesa <Cruda|Jugosa|Hecha|Muy Hecha|Pasada|Quemada>.png` (20x15; la spec
> decía 24x22), pivote al centro. `Variants/Hamburguesa de paty.asset` tiene los 6 en `cookingSprites` y la `Hecha` como
> `variantSprite` (antes el placeholder de fuego). `Sandwich de vacio` sigue con el placeholder.
> **El Paty no estaba en los pedidos**: faltaba en `CustomerSystem.availableOrderCuts` de `GameScene` (la parada lo
> desbloqueaba, pero `GetUnlockedOrderCuts` solo mira esa lista). Se agregó con peso 2, como el vacío (misma parada):
> con Bariloche habilitada sale ~15% de los pedidos, siempre como hamburguesa con pan de paty. **Todo corte nuevo de una
> parada tiene que estar en `availableOrderCuts`**, si no nunca se pide.
> **Plato**: `Stall/Plato.png` (57x28; spec 61x39; rehecho a 61x39 el mismo día, ver arriba), en `GrillView/Plato` de `GameScene` a escala (1/0,81, 1) para quedar
> 1:1 (el `GrillView` está a 0,81 en x). El `BoxCollider2D` pasó a la caja del dibujo (2,28 x 1,12, sin offset): antes era
> 85x49 px por el margen transparente de la imagen vieja. `plateSurfaceScale` (0,62) quedó igual: la loza son ~35x17 px.
> **Tacho**: `Stall/Tacho.png` (18x24; spec 20x24), pivote abajo al centro. Asignado en `GrillView.prefab` y en la
> instancia de `GameScene` (escala (1/0,81, 1); el `CircleCollider2D` mantiene su zona en mundo: offset y 0,54, radio 0,795).
> Los viejos (`ChatGPT Image 1 sept 2026...png` y `Tacho Trash Buildview.aseprite`) pasaron a `_SinUso/Sprites/Stall/`.
> Última actualización parcial: **2026-12-11** (rama `development`) — **fondo de Río Gallegos con pingüinos**. Parada 1
> usa `FondoRioGallegos.prefab` / `FondoRioGallegosTienda.prefab` (variantes de `FondoCicloDia`, la de tienda guardada
> desde la instancia de `EndScene`). `Environment/DayCycle/PaisajeRioGallegos.png` (480x270, PPU 25, pivote abajo) sale de
> `PaisajeRioGallegos.ase` sin la capa `Pinguinos` y **sin la parte de cielo de la capa `Cielo`**: esa capa trae también el
> agua de la ría, así que se conservan sus filas 60+ (desde el pie de las montañas). Los pingüinos pintados pasan a ser
> animados: `Background/PenguinWalkers.cs`, en `Paisaje/Pinguinos` (hijo de la capa, para seguirla en el encuadre de la
> tienda). Crea 5 `SpriteRenderer` (repartidos por la playa) con los cuadros de `Pinguino/Pinguino.png` (8 cuadros de
> 12x14, idle 0-3 con las duraciones del `.ase`, caminata 4-7 a 0,13 s; pivote en el borde de abajo de los pies). **Van y
> vuelven** entre x = 266 y x = 462 del lienzo (desde x ≈ 451 el panel lateral los tapa: a propósito, se meten detrás) por las filas
> 77-78, alternando tramos a 6-9 px/s y pausas al azar; al arrancar cada tramo se dan vuelta con 40% de probabilidad
> (`flipX`: el dibujo mira a la derecha). Si llegan a una punta o tienen a otro a menos de 13 px adelante, frenan y el
> próximo tramo va al revés. Nunca desaparecen. Toman tinte, material y orden (+1) del `Paisaje`;
> el tránsito los tapa. Usan `Time.deltaTime` (la pausa los frena). **Solo en la jornada**: `FondoRioGallegosTienda` no
> los tiene (en la tienda es de noche, "se fueron a dormir").
> Última actualización parcial: **2026-12-10** (rama `development`) — **paradas renombradas y fondo de Bariloche**.
> Las paradas ahora son **1 · Río Gallegos, 2 · Bariloche, 3 · Mendoza, 4 · Cachi** (solo `itemName` y nombre de archivo;
> precios y desbloqueos siguen en la misma posición). Fondo nuevo del artista: `Environment/DayCycle/PaisajeBariloche.png`
> (480x270, PPU 25, pivote abajo, mismos ajustes que `PaisajeRuta`), sacado de `PaisajeBariloche.ase` **sin la capa `Cielo`**
> (el cielo lo sigue pintando el ciclo de día). Va en dos variantes de `FondoCicloDia`: `FondoBariloche.prefab` (jornada,
> solo cambia el sprite de `Paisaje`) y `FondoBarilocheTienda.prefab` (tienda: guardada desde la instancia de `EndScene`,
> así que trae su encuadre y `fallbackHour = 22`). La ruta del dibujo cae en las mismas filas que la de `PaisajeRuta`:
> los carriles del tránsito no cambian. `PaisajeRuta` (el fondo que ya traen las escenas) pasa a ser el de **Mendoza**:
> Parada 3 tiene `FondoCicloDia` en sus dos campos (mismo nombre que el de la escena → no reemplaza nada), así la 4
> (Cachi) lo hereda. Parada 1 (Río Gallegos) sin fondo → el de la escena. Gallegos y Cachi esperan su arte.
> Última actualización parcial: **2026-12-04** (rama `development`) — **tienda ordenada por parada**. En las pestañas
> Carnes y Mejoras, `ShopSystem.GetItemsForTab` ordena por la parada que desbloquea cada cosa (`SortByUnlockStop`) y,
> dentro de una parada, por su posición en `unlockedCuts` / `unlockedUpgrades`; lo que ninguna parada menciona va
> primero, en el orden del catálogo. Así lo comprable queda antes que lo bloqueado sin depender del orden de
> `FoodCatalog.allCuts` / `allUpgrades` (que no se tocó). Hoy: Chorizo, Tira, Vacío, Paty, Costillita, Chinchulín,
> Pata de pollo, Matambre; Frasco de propinas, Mesa extra, Radio, Carbón de quebracho.
> Última actualización parcial: **2026-12-04** (rama `development`) — **cortes nuevos en la ruta y "Pata de pollo"**.
> Paty (+ `Hamburguesa de paty`) se desbloquea en **Bariloche**, Chinchulín (+ `al plato`) en **Mendoza**, Pata de pollo
> (+ `al plato`) y Matambre (+ `al plato`) en **Cachi**: solo datos en `unlockedCuts` /
> `unlockedVariants` de cada parada, con el retraso de una jornada de siempre. Esas variantes quedaron en
> `isUnlocked = 0`, como las deja `UpgradeStateResetter`. La **pechuga pasó a llamarse "Pata de pollo"** (el dibujo
> del artista es una pata): `Cuts/Pata de pollo.asset` y `Variants/Pata de pollo al plato.asset` (renombrados, mismos
> GUID) y `MeatTypes.Pata_De_Pollo` (el enum no lo usa nadie). **El matambre tampoco va en sándwich**: `PlatedOnly`, sin pan,
> `sellPriceSandwich` = 0; `Sandwich de matambre.asset` salió del catálogo y de Bariloche y pasó a
> `_SinUso/Data/Variants/`. `Hamburguesa de paty` sigue con el placeholder de fuego como `variantSprite`, igual que
> `Sandwich de vacio`: falta el dibujo del artista (la hamburguesa llegó el 2026-12-14).
> Última actualización parcial: **2026-12-04** (rama `development`) — **carbón y pechuga de pollo del artista**.
> Recortados del lienzo de 480x270, PPU 25, Point, sin compresión, Full Rect, con su `.ase` al lado. **Carbón**: los 5
> `Coal/Carbon <Estado>.png` (13x14; la spec decía 15x16) se pisaron en el lugar, así `CoalData.asset` conserva las
> referencias; los `.aseprite` pasaron a `.ase` con el mismo `.meta` (el ícono de `CoalBurnTimeUpgrade` sigue
> resolviendo, ahora al dibujo nuevo). Los viejos (200x200, PPU 100) están en `_SinUso/Sprites/Coal/`. `Coal.prefab`
> (y `CoalVisual.prefab`, sin uso) pasó de escala 0,35 a **1** (1:1 en pantalla); el `BoxCollider2D` pasó de 2x2 a
> 0,7x0,7, la misma zona de click en mundo. **Pechuga de pollo**: `Food/Cuts/Pollo/Pollo <Estado>.png` (20x20; spec
> 22x22), 6 estados. `Pechuga de pollo.asset` tiene `meatSprite` y `cookingSprites` A = B; `Pechuga de pollo al
> plato.asset` tiene `variantSprite` (hecho) y `cookingSprites`. `grillSpace` sigue 1x1, como el paty (22x22).
> **La pechuga no va en sándwich**: `servingMode` = `PlatedOnly`, sin `requiredBread`, `sellPriceSandwich` = 0;
> `Sandwich de pechuga de pollo.asset` salió de `FoodCatalog.allVariants` y pasó a `_SinUso/Data/Variants/`.
> **Balance provisorio de los cortes que estaban en 0** (estimado a mano, todavía no pasado por el
> simulador). Misma idea que los existentes: escala de calor por celda entre la del chorizo (120) y la del vacío
> (195), venta ≈ 2× el costo. `timeHeatB` ≈ 0,75 × A.
>
> | Corte | Celdas | Servicio | `timeHeatA` / `B` (escala) | Costo | Plato / Sándwich |
> |---|---|---|---|---|---|
> | Paty | 1x1 | Solo sándwich (pan de paty) | 50 / 38 (150) | $60 | — / $135 |
> | Pata de pollo | 1x1 | Solo plato | 60 / 45 (180) | $75 | $160 / — |
> | Chinchulín | 2x2 | Solo plato | 170 / 130 (510) | $90 | $190 / — |
> | Matambre | 2x2 | Solo plato | 220 / 165 (660) | $125 | $250 / — |
> Última actualización parcial: **2026-12-01** (rama `development`) — **lo de una parada nueva llega una jornada
> después** y **chorizo en la mano sin girar**. Comprar una parada ya no habilita lo suyo en el momento:
> `CoalConsumptionTracker.UnlockedLocationIndex` va un paso atrás de `LocationIndex` y se pone al día en
> `RegisterDayCompleted`. Mientras tanto la tienda muestra sus cortes, mejoras y niveles con el sello "¡NUEVO!" y el
> cartel "SE DESBLOQUEA EN / LA PRÓXIMA COMPRA" (`ShopSystem.GetPendingStop`); se venden en la tienda siguiente y se
> piden desde la segunda noche después de la compra. Sección 3.6 → *Ruta de paradas*. Aparte, `StockPlacementMode`
> dibuja la pieza en la mano con el sprite de la parrilla (`GetSpriteForState(Crudo, cara A)`) y no con el del ícono:
> el chorizo del panel es horizontal y el de la parrilla (`Chorizo Crudo 90`) vertical, y se veía girar al ponerlo.
> Última actualización parcial: **2026-12-01** (rama `development`) — **vacío y chinchulín del artista**. Reemplazan a los
> placeholders de IA (100x100, PPU 100; pasaron con sus `.aseprite` a `_SinUso/Sprites/Food/Cuts/`):
> `Food/Cuts/Vacio/Vacio <Estado>.png` (24x16, acostado, para su `grillSpace` 2x1) y `Food/Cuts/Chinchulin/Chinchulin
> <Estado>.png` (21x22), 6 estados cada uno, PPU 25, Point, sin compresión, con su `.ase` al lado. `Vacio.asset` y
> `Vacio al plato.asset` ahora tienen `quemado`; `Chinchulin.asset` tiene `cookingSpritesB` (= A) y `Chinchulin al
> plato.asset` pasó a tener `variantSprite` (hecho) y `cookingSprites`. El chinchulín pasó de `grillSpace` 1x1 (valor
> por defecto) a **2x2**, igual que la costillita: en una celda (~17x17 px) el dibujo se salía y pisaba a los vecinos.
> Mismo día, **matambre**: `Food/Cuts/Matambre/Matambre <Estado>.png` (16x22; la spec decía 22x22), 6 estados, mismo
> tratamiento (viejos a `_SinUso`). `Matambre.asset` tiene `cookingSpritesB` (= A) y `Matambre al plato.asset` pasó a tener
> `variantSprite` y `cookingSprites`. Su `grillSpace` pasó de 1x1 (valor por defecto) a **2x2**: con 22 px de alto no
> entraba en una celda (en 2x1 se pisaban entre filas; 1x2 también entraba, se eligió 2x2).
> Última actualización parcial: **2026-12-01** (rama `TicketCarne`) — **radio por niveles y mejoras con requisitos**.
> `UpgradeSO` suma `requiredUpgrade` + `requiredUpgradeLevels` (nivel de otra mejora que pide cada nivel) y `LocationSO`
> suma `unlockedUpgradeLevels` (niveles de una mejora que se habilitan recién en esa parada). Radio: 2 niveles (+10% / +20%
> de paciencia), Nv 1 pide Mesa extra Nv 1 y Nv 2 pide Mesa extra Nv 3. Mesa extra y Radio pasan a Bariloche; sus niveles
> 2+ se compran desde Cachi. Cartel nuevo "REQUIERE / MESA EXTRA NV N". Sección 3.7 (*Ruta de paradas*, `UpgradeSO`).
> Última actualización parcial: **2026-11-25** (rama `development`) — **HUD y choripán del artista**. Reemplazan a los
> placeholders con el mismo nombre (los viejos, y los `.aseprite` del choripán, pasaron a `_SinUso/Sprites/`): `UI/HUD/HUD
> Placa.png` (68x19, separador en la columna 23) e íconos `HUD Icono Dia` (16x13), `Dinero` (19x20), `Clientes` (16x15) y
> `Hora` (19x19), más `Food/Cuts/Choripan/Choripan <Estado>.png` (21x15, 6 estados: `Choripan.asset` ahora tiene
> `quemado`). Todos PPU 25, Point, sin compresión, con su `.ase` al lado. El choripán mide en mundo lo mismo que antes
> (0,84x0,6 contra 0,85x0,61; `variantSpriteScale` sigue en 1). En `HudCanvas`, las 4 `HudContainer` miden 2,72x0,76
> (1:1) y **ya no usan su `HorizontalLayoutGroup`** (apagado): ícono a su tamaño nativo centrado en el hueco izquierdo de
> la placa (x = 0,50–0,52) y texto centrado en el derecho (x = 1,78, y = −0,38). `PauseButton` y `HudContainer (Strikes)`
> pasaron a 0,76 de alto (19 px, antes se aplastaban a 18,75) y la placa corta a 1,92 de ancho (48 px). Tres son overrides
> de `Prefabs/UI/HudContainer.prefab` en la escena; el prefab no cambió. Pendiente de Arte: `HUD Placa Corta` y `HUD Pausa`
> siguen con el estilo viejo.
> Última actualización parcial: **2026-11-19** (rama `development`) — **paisaje nuevo del artista y cielo en 4 franjas**.
> `Paisaje` usa `Sprites/Environment/DayCycle/PaisajeRuta.png` (480x270, PPU 25, pivote abajo, `y = -5.4`: el lienzo del
> artista es la pantalla, igual que la parrilla). Sale de `PaisajeRuta.ase` **sin la capa `CIELO`** (y sin la oculta
> `Layer 1`, una referencia): el cielo lo siguen pintando las capas del ciclo de día. Las 4 franjas de celeste que dibujó el
> artista se imitan con `CieloFranjas.png` (1x90, alfa 1 / 0,82 / 0,5 / 0 con cortes en y = 4,80 / 4,32 / 3,80) en
> `CieloCenit`: de día da casi sus mismos colores y en el resto de las horas toma el tinte de cada clave. Carriles del
> tránsito ajustados a la ruta nueva (1,46 y 0,76, también en los overrides de `MainMenuScene` y `EndScene`). En esas dos
> escenas (cámara ortográfica, raíz en `y = -0.6`) el override de `CieloCenit` pasó de 4,38 a 4,55 para que las franjas
> caigan donde las dibujó el artista respecto del paisaje; ahí la tierra del dibujo ocupa media pantalla. El paisaje nuevo
> no trae cartel de RUTA 40: se prendió `CartelRuta` (dibujo suelto del artista) donde estaba el cartel pintado viejo.
> Para que su poste quede detrás del mostrador, `Paisaje` bajó de -5 a -7 y el `SortingGroup` de `Transito` de -3 a -5. `PaisajeSinArboles.png` y `CieloDegradado.png` pasaron a `_SinUso/Sprites/FondoCicloDia/`.
> Última actualización parcial: **2026-12-01** (rama `TicketCarne`) — **ticket de anoche en la tienda**. Tabs, ayuda y
> grilla miden lo mismo (1192, las 4 tabs alineadas con las 4 columnas) y se corrieron a la derecha hasta la scrollbar;
> en la columna izquierda que quedó libre va `MeatTicket` (`ShopTicketUI` + `ShopTicketRow.prefab`): cortes entregados
> la noche anterior agrupados por tipo, con cantidad y lo cobrado, más propinas y total. Datos nuevos en
> `DayStats.CutsToday` / `RegisterCutsDelivered`, alimentados por `GameManager.TryDeliverToCustomer` con
> `DeliveryEvaluation.cutPayments`. Sección 3.1 (`GameManager`) y 3.6 → *UI de tienda*.
>
> Última actualización parcial: **2026-11-18** (rama `FeedBackEntrega`) — **carrito sin tope de plata ni mínimos**.
> `ShopSystem.CanAddToCart` solo mira que el item se venda y el tope (`blockedByMinimums` queda siempre en false, así que
> el cartel `T3.PrimeroLoMinimo` ya no sale). Al pagar: `CartOverBudget` pone el botón grande en rojo
> (`shop.next.over_budget`, `ShopNextButtonUI.overBudgetColor`) y lo deshabilita; `CartMissingMinimums` (el stock tras
> pagar no llega a `MeetsMinimums`) muestra el cartel nuevo `T5.CarritoSinMinimo` (`shop_cart_minimum`, nunca se aprende,
> prio 75) sobre el botón en la tab Toppings: solo avisa, se puede pagar igual. Valores nuevos al final de los enums:
> `HintAnchorId.ShopConfirmButton`, `HintCondition.ShopCartMissingMinimums`. El botón se lee de `ShopNextButtonUI.Current`.
> Última actualización parcial: **2026-11-12** (rama `FeedBack-Improvements`) — **carrito en la tienda**. La tarjeta ya
> no compra: su botón dice "Agregar" (`ShopSystem.TryAddToCart`) y el pago es uno solo con el botón grande, que en
> Toppings pasa por "Comprar carrito" (`TryConfirmPurchase`) antes de "Arrancar el día". Panel nuevo `Cart` en la
> columna derecha de `ShopCanvas.prefab` (`ShopCartUI` + líneas `ShopCartRowUI` / `Prefabs/Shop/ShopCartRow.prefab`
> con −, + y X). Plata y mínimos se miden contra el carrito entero. Señal nueva `ShopCartAdded` (T1/T2 de la tienda
> se completan con ella). Sección 3.6 y nota 8b.
> Última actualización parcial: **2026-11-12** (rama `development`) — **panes, guarniciones, salsas, mesa y cartel en pixel art**.
> Sprites nuevos (recortados del lienzo de 480x270, PPU 25, Point, sin compresión, `.ase` al lado): `Food/Breads/Pan Flauta`
> (13x17) y `Pan de Paty` (17x15), `Food/Sides/Papas Fritas`, `Ensalada Verde` y `Ensalada Papa y Huevo` (20x20),
> `Food/Sauces/Chimichurri` y `Salsa Criolla` (8x17), `Stall/Tabla Mesa` (480x138, pivote abajo, reemplaza a
> `Mostrador Parrilla` en `GrillView/Mostrador`: madera sin los huecos oscuros) y `Environment/DayCycle/Cartel Ruta 40`
> (19x64). Cada guarnición usa **un solo dibujo** para panel, plato y burbuja (`sideSprite` = `plateSprite`). Los `Item_*`
> de `ToppingsPanel` pasaron de escala 0,05 a **1** (1:1 en pantalla); en las salsas se compensó `PouringOrigin`
> (y = 0,34, el tope del frasco) y `barPixelSize` (0,12 → 0,006, la barra queda igual). En `Plato`, `sideVisualSize` = 0,8
> y `toppingVisualSize` = 0,4665 para que guarniciones y frascos queden 1:1 sobre el plato. Los sprites viejos (IA y
> `Mostrador Parrilla`) pasaron a `_SinUso/Sprites/`. `CartelRuta` (apagado, ver 3.9 → *Tránsito*) ya usa el dibujo nuevo.
> Última actualización parcial: **2026-11-05** (rama `development`) — **logo del estudio al abrir el juego**. Escena nueva
> `StudioSplashScene` (índice 0 del build): `StudioSplash` reproduce 60 cuadros a 25 fps desde `Sprites/Splash/StudioLogoSplash.png`
> (38 cuadros únicos, PPU 25, Point, sin compresión), queda 0,6 s quieto y pasa al menú. Se saltea con `MenuSequence.SkipPressed`.
> La escena lleva su propio `Init`, para aplicar la config antes del logo. La cámara es ortográfica de tamaño 5,4 (480x270 exactos)
> y usa el color del velo de `SceneFadeIn`. Sonido: `soundCues` (cuadro + clip + volumen, ordenados por cuadro) dispara los 5 clips de
> `Audio/SplashScreen/`: cubo cae (7), letras PLACEHOLDER (8), vibración (20), puntito de la I (32), letras STUDIO (33).
> Última actualización parcial: **2026-11-05** (rama `development`) — **parrilla y tabla en pixel art, parrilla de 5 filas**.
> Sprites nuevos `Sprites/Stall/Parrilla Pixel.png` (265x100, en `GrillView/Parrilla`) y `Tabla Pixel.png` (205x90, en
> `GrillView/ToBuild`), con su `.ase` al lado. **Todo arte dibujado sobre el lienzo de 480x270 va a PPU 25** (Point, sin
> compresión): 480 px = 19,2 unidades, el ancho del mostrador. Con el PPU 100 por defecto se ve 4 veces más chico. Además
> `GrillView` tiene escala X 0,81: sus hijos llevan `localScale.x = 1,2346` para compensarla, como el mostrador.
> La parrilla se dibujó con **5 filas de 12**: se prendió la quinta fila de `Grill` y de `CoalGrill` (120 slots activos, 60 de
> cada capa; antes 96). Ambas grillas comparten posición y ya no tienen paso propio: `GridTransformGroup.rowSpacing` tiene 5
> entradas medidas del dibujo (centro de fila y paso por fila en px × 0,04). Las celdas de las puntas son más angostas y el
> grupo solo sabe de pasos parejos: el centro del slot se corre hasta 3,8 px (0,15 u) en la fila de abajo. Respecto de la
> composición del artista (`TODOJUNTO.png`) se subió la parrilla para que entre entre las dos bandas de `MostradorFrente`.
> El collider de `ToBuild` conserva su zona de mundo, salvo el borde izquierdo (x = 1,04, el marco de la parrilla).
> `Parrilla 2.5.png` y `Tabla_correcta_2.png` quedaron sin referencias y pasaron a `_SinUso/Sprites/Stall/`.
> Última actualización parcial: **2026-11-03** (rama `refactor/sin-sendmessage`) — **sin `SendMessage` y build con IL2CPP**.
> Los eventos de puntero del mundo pasaron a interfaces (`Input/WorldPointerHandlers.cs`, `IWorldPointerXXXHandler`) y
> `GameManager` llama directo a `MeatTransferBuffer`. *Scripting Backend* de Standalone = **IL2CPP** (stripping *Minimal*).
> Las DLL de `Plugins/Roslyn` (las usa el MCP de Unity) quedaron **solo para el editor**: antes se empaquetaban en el build.
> Última actualización parcial: **2026-11-02** (rama `refactor/limpieza-legacy`) — **limpieza de legacy y carpetas nuevas**.
> Salieron el tutorial viejo (`TutorialScene`, `ShopTutorial`, `TutorialManager`, `TutorialOfferController`, `TutorialStepSO`
> y sus pasos/paneles), la bandeja (`MeatTray`, `ToBuildDraggableMeat`), `ViewManager` / `ViewType`, las notificaciones de
> parrilla, la vista Cooler y las colas legacy de `MeatTransferBuffer` / `CoalTransferBuffer`, y `SampleScene`. La carne del
> plato **ya no pasa por el undo**: solo vuelve a mano a la parrilla. Build: `MainMenuScene` → `GameScene` → `EndScene`.
> `Assets/` se reorganizó por tipo (`Art/`, `Audio/`, `Data/`, `Prefabs/`, `Scripts/`, `Settings/`); lo que el juego no usa
> quedó en `Assets/_SinUso/` para revisar. Secciones 0 y 1. **Las entradas de abajo de esta fecha pueden nombrar rutas y
> sistemas que ya no existen.**
> Última actualización parcial: **2026-09-21** (rama `development`) — dos gestos sobre el plato: agarrar **el plato** lo lleva entero al cliente (única entrega); agarrar **la carne** mueve solo la carne (reposicionar en el plato, bandeja o parrilla; nunca entrega). Sin anclaje de carne. Secciones 2.4 y 3.4, `TutorialManager.CheckPlateMeatDragAllowed`.
> Última actualización parcial: **2026-09-23** (rama `development`) — el collider de los visuales de carne se calca sobre la **silueta de cada corte** (`Build/SpriteColliderFitter.cs`) en vez de ser el mismo cuadrado del lienzo para todos: el plato ya no pierde los clicks que caían al lado de la carne. `StockPrefab.prefab` quedó **sin collider** (lo construye el fitter en runtime). Secciones 3.3, 3.4 y nota 33.
> Última actualización parcial: **2026-09-25** (rama `Store-Fixes`) — la celda de la tienda muestra cuánto se **tiene** de cada item (línea `ItemStock` → `ShopItemCellUI.stockText`; en las mejoras, el nivel) y el carbón aclara que la bolsa trae `unitsPerBag` unidades. La racha de `ShopRequirementsUI` dice "NOCHES SEGUIDAS CON STRIKES". Sección 3.6 y nota 14.
> Última actualización parcial: **2026-09-25** (rama `Store-Fixes`) — **rediseño de la tienda**: el canvas pasó a ser `Prefabs/UI/ShopCanvas.prefab`, compartido por `EndScene` y `ShopTutorial`. Header con cartel y plata, tabs en fila pareja, una línea de ayuda, tarjetas nuevas, requisitos y "Siguiente" abajo. Solo Bungee + Nunito, y chapas oscura/dorada. Sección 3.6 → *UI de tienda* y nota 34.
> Última actualización parcial: **2026-09-26** (rama `feature/gamepad-input`) — **soporte de joystick**: el input pasó al
> **Input System nuevo** detrás de un `InputManager` (carpeta `Input/`). Xbox, PlayStation (DualShock 4 / DualSense) y genéricos;
> con gamepad la **selección salta entre elementos** (stick izquierdo / cruceta, `GamepadNavigator`) y el stick derecho mueve
> un cursor libre. Los `OnMouseXXX` se reemplazaron por `OnWorldPointerXXX` (`WorldPointerDispatcher`) y el `GameManager`
> ya no lee teclas. Secciones 3.1 → *Input*, 4.3, 4.4 y nota 35.
> Última actualización parcial: **2026-09-26** (rama `feature/options-menu`) — **menú de opciones** en el menú principal y en la pausa
> (resolución, modo de pantalla, VSync, FPS máximos, tipo de control, idioma *TODO*). La config del jugador pasó a
> `Settings/GameSettings.cs` (sigue en `init.cfg`, claves nuevas); `Init` solo la aplica. `InputManager.SetInputMode`
> restringe el input a teclado+mouse o a joystick. Acción nueva `GameAction.Back` (Esc · B/○). Secciones 0, 1, 3.1 →
> *Input*, 3.10, 4.1, 4.4 y nota 36.

> Última actualización parcial: **2026-09-26** (rama `feature/localization`) — **localización español / inglés**, modular
> para sumar idiomas. Sistema propio `Localization/Loc.cs` + tablas CSV en `Resources/Localization/*.csv` (una columna por
> idioma: sumar uno = sumar una columna). `LocalizedText` traduce los textos fijos de escenas y prefabs; el código usa
> `Loc.Get/Format`. Idioma en Opciones (`SettingsData.language` pasó de enum a código "es"/"en"; default = idioma del
> sistema). Cortes y toppings **no** se traducen. Las teclas y botones del tutorial son tokens `[[Accion]]` que muestran el
> control en uso (`Input/InputPrompts.cs`). Herramientas en `Tools/Localización/`. Sección 3.11 y nota 37.

> Última actualización parcial: **2026-09-27** (rama `FTD-Sprint17`) — **rechazo de entrega más visible**. `DeliveryFeedbackText`
> dibuja un cartel detrás del texto (lo crea solo, sin setup de escena) y entra con pop; vale para todos los mensajes.
> **2026-11-18** (rama `FeedBackEntrega`): mismo estilo que los carteles del tutorial — fondo `Cartel PH` (9-slice,
> `backgroundSprite`; importado como **Full Rect** porque un `SpriteRenderer` Sliced lo pide), `ParripolloPixel SDF` bold
> crema, tamaño 3.4 con escala uniforme; sale achicándose con fundido (`exitEndScale`), sin moverse mientras se ve.
> Bajó a `y = -0.65` (entre los clientes y la parrilla) para no tapar la burbuja del cliente. El margen y las esquinas
> del cartel están en unidades del mundo (compensa la escala del texto). Cuando el rechazo lo decide el cliente
> (`DeliveryEvaluation.rejectedByCustomer`: corte equivocado o plato inválido) el cliente se sacude y se tiñe de rojo
> (`CustomerView.PlayRejectReaction`) y suena `AudioManager.deliveryRejectedClip`. En todo rechazo con cliente, el plato
> "rebota" al volver al mostrador (`PlateDeliveryDraggable.StartRejectShake`).

> Última actualización parcial: **2026-09-27** (rama `tutorialREV`) — **tutorial nuevo con carteles, fases 1 y 2** de
> `PLAN_TUTORIAL_CONTEXTUAL.md`. Los `TutorialManager.Notify*` pasaron a un hub propio, `Tutorial/TutorialSignals.cs`
> (`TutorialSignals.Raise(señal, …)` + evento `Raised`): el juego ya no sabe quién escucha, y el `TutorialManager` viejo se
> suscribe y sigue andando igual. Carteles contextuales: `TutorialHintLayer` (canvas overlay, orden 15, sin raycaster, oculto
> en pausa) + `TutorialHintView` (ícono del control + texto corto, pegado a un objeto del mundo o de UI) + `InputGlyphSetSO`
> (ícono por control físico; sin dibujo, tecla en blanco con el nombre). Prefab `Prefabs/UI/TutorialHints.prefab` en
> `GameScene`, QA en `TutorialHintDebug`. **Todavía no hay director**: ningún cartel aparece solo. Secciones 1, 2.1–2.3, 3.7 y 3.11.

> Última actualización parcial: **2026-09-27** (rama `tutorialREV`) — **tutorial nuevo, fase 3: el director**. Los carteles
> ya aparecen solos en `GameScene`: `TutorialHintDirector` (en el prefab `TutorialHints`) lee un set de `TutorialHintSO`
> (`ScriptableObjects/TutorialHints/CartelesPartida.asset`, 11 carteles de la primera noche), evalúa el contexto con
> `TutorialHintContext` y guarda lo aprendido en `TutorialProgress` (en memoria por ahora; `init.cfg` es la fase 4). Señal
> nueva `CustomerHovered` (`CustomerView.OnWorldPointerEnter`) y `CustomerOrderBubble.Panel`. Sección 3.7 → *Carteles contextuales*.

> Última actualización parcial: **2026-09-27** (rama `tutorialREV`) — **tutorial nuevo, fase 4: opción y progreso guardado**.
> Opción nueva **Ayudas: Sí / No** en el menú de opciones (`SettingsData.tutorialHints`, fila `TutorialHintsRow`). `init.cfg`
> suma `TutorialHints=true|false` y `TutorialDone=id1,id2,…` (lo aprendido, fuera de `SettingsData`): lo aprendido ya no
> vuelve al cerrar el juego, y volver a prender las ayudas reinicia el tutorial. Para que entren 7 filas sin agrandar la
> ventana, las filas pasaron a 64 px con 6 de separación. Salió de `GameScene` el diálogo de `TutorialOfferController`
> (`TutorialOffer` y su `Canvas`): la partida arranca directo, con carteles. Secciones 0, 3.7, 3.10 y 4.1.

> Última actualización parcial: **2026-09-27** (rama `tutorialREV`) — **tutorial nuevo, fase 5: la primera vez que pasa**.
> 12 carteles más en `CartelesPartida` (cenizas, rotar, pan, salsa, corte sin stock, rechazo, se quema, strikes, cierre) y
> "Plato al cliente" espera a que el plato tenga el pan y las salsas del pedido. 10 señales nuevas en el juego y
> `TutorialSignal.None`. El director: nunca dos carteles sobre el mismo objeto, avisos que se aprenden solos después de
> verse (`TutorialHintSO.completeAfterSeconds`) y la foto de la partida anota lo que solo se sabe por señal (qué pieza se
> agarró, si el cliente rechazó el plato). Sección 3.7 → *Carteles contextuales*.

> Última actualización parcial: **2026-09-27** (rama `tutorialREV`) — **tutorial nuevo, fase 6: la tienda**. `EndScene` tiene
> su instancia del prefab `TutorialHints` con el set `CartelesTienda` (4 carteles: lo mínimo para mañana, Comprar, compra
> bloqueada por los mínimos y la racha de strikes), que esperan a que se cierre el popup de strikes. Señal nueva
> `ShopPurchased` (`ShopSystem`, en cada compra) y lecturas nuevas en la tienda: `ShopItemCellUI.CanBuy` /
> `BlockedByMinimums` / `BuyButton`, `ShopGridUI.Cells` / `Viewport`, `ShopRequirementsUI.Panel` / `StreakLine` y
> `StrikeEndPopup.IsOpen`. La parte de la tienda de la foto está en `TutorialHintContext.Shop.cs`. Secciones 3.6, 3.7 y 4.

> Última actualización parcial: **2026-09-29** (rama `tutorialREV`) — **botón REINICIAR las ayudas** en Opciones (menú
> principal y pausa: es el mismo prefab `OptionsPanel`), en la fila *Ayudas*, a la izquierda del selector. Es una acción:
> borra lo aprendido al apretarlo (`TutorialProgress.Reset`), sin esperar a *Aplicar*, y pasa a decir LISTO. Apagado si
> no hay nada aprendido (`TutorialProgress.AnyLearned`) o si las ayudas están en No. Secciones 3.7 y 3.10.

> Última actualización parcial: **2026-09-29** (rama `tutorialREV`) — **3 carteles más en la partida**: "La ceniza baja el
> fuego" (11b, bajo la pila que tiene ceniza debajo de un carbón encendido), "C · Sacar la carne" (15c, carne quemada en el
> plato o un corte que no pidió nadie de los que esperan) y "Reiniciá las ayudas en Opciones" (19, bajo el botón de pausa,
> después de la primera entrega). "Plato al cliente" ya no aparece con carne cruda o quemada en el plato (entregarla cuesta
> un strike) y con esa carne tampoco se piden pan ni salsas. `HudManager.PauseButton`. Sección 3.7 → *Carteles contextuales*.

> Última actualización parcial: **2026-10-01** (rama `Barra-Coccion-Rework`) — **barra de cocción nueva** (`MeatCookHoverBar`).
> Arte de `Sprites/Arte Aseprite/UI y Botones/`: `Barra Coccion v4` (marco + los seis segmentos pintados) y `Indicador de
> Progreso` (aguja). Salieron los `Seg_*`/`Fill_*`. La aguja recorre cada segmento con el progreso de la cara activa y el
> cambio de estado cae en el centro del separador; al quemarse salta al centro del segmento negro (la cocción se frena al
> entrar en Quemado). Un velo oscuro (`PendingShade`, se crea en runtime) tapa lo que la aguja todavía no alcanzó. Desde la
> mitad de Pasado (`burnWarningStart`) la barra **tiembla y titila en rojo**, con la misma curva de urgencia que
> `PatienceBar`. Ya quemada deja de temblar: el velo vuelve a tapar todos los segmentos y la barra late en rojo más lento
> (`burnedPulseSpeed`). Las
> medidas de los segmentos están en píxeles del sprite, en el inspector. Ahora es el prefab `Prefabs/UI/MeatCookHoverBar.prefab`,
> con una instancia en `GameScene` y otra en `TutorialScene`.

> Última actualización parcial: **2026-10-01** — **burbuja de estado de la carne rediseñada** (`MeatHoverBubble`). Dejó
> de ser el círculo + texto de debug: ahora usa el mismo diseño que la burbuja de pedido del cliente (panel crema con
> borde marrón, ícono del corte en su punto y cara actuales, nombre en negrita y `Punto: X` con el mismo acento, misma
> clave `order.doneness`). Se arma por código. **La barra de cocción ahora es parte de la burbuja**: en las escenas la
> instancia de `MeatCookHoverBar.prefab` es la única hija de `MeatHoverBubble` (campo `cookBar`), y con la pieza en la
> parrilla la burbuja suma una fila al pie con la barra (`barPadding`; el panel se ensancha si la barra no entra). La
> barra ya no se ubica sola ni es singleton: la burbuja la prende/apaga y la acomoda con `SetLayoutPosition`, y el temblor
> de quemado es dentro del panel. La carne solo habla con la burbuja (`Show` / `Hide` / `HideIfTarget`). El panel dibuja
> en `4980-4983` de `MeatBubbleOverlay` para quedar debajo de la barra (`5000-5010`). La burbuja se apoya en el borde de
> arriba del sprite de la carne (`Meat.VisualTopOffset`, en reposo y con la rotación de la grilla, sin el estirón del
> flip) + `gapAboveMeat`; antes la barra estaba a un `worldOffset` fijo de `1.95` del centro de la pieza. Las piezas comunes
> (panel redondeado 9-sliced, textos, `FitSprite`) pasaron a `UI/WorldBubbleStyle.cs`, que usan las dos burbujas.
> Salió `MeatHoverText.ToHoverString()` (su único uso era la burbuja vieja); la clave `meat.state` quedó sin uso.

> Última actualización parcial: **2026-10-01** (rama `development`) — **vibración del gamepad**. `Input/GamepadHaptics.cs`
> (en `Resources/InputManager.prefab`, patrones editables en el inspector) vibra al entregar (toque), al llegar la plata al
> contador (golpe + tic-tic), al rechazar el cliente el plato, al entregar carne cruda/quemada, al quemarse un corte y con
> un latido que se acelera los últimos 3 s antes de quemarse. El DualSense va por `Input/DualSenseOutput.cs` (reporte HID
> propio: anda por Bluetooth y no apaga la barra de luz, que además destella). `InputManager.ActiveGamepad`,
> `Meat.SecondsToBurn`. Sección 3.1 → *Vibración*.
> Mismo día: también vibra cuando un cliente se va sin paciencia (`CustomerSystem.TriggerAngryLeaveFeedback`), y la barra
> de luz es un **semáforo de strikes** (verde → amarillo → naranja → rojo que respira al máximo).
> Última actualización parcial: **2026-10-03** (rama `development`) — **la radio funciona como radio**. Carpeta `Radio/`:
> `Radio` (el objeto del mostrador: click / A-✕ la prende o apaga, lista de canciones en el inspector) y `RadioStation`
> (emisora DDOL: canciones al azar sin repetir la anterior, que siguen sonando apagada, en la tienda y entre noches).
> Canciones en `Sound/Radio/` (las del demake de PS1). Sección 3.8 → *Radio* y nota 38.
> Última actualización parcial: **2026-10-13** (rama `development`) — **tránsito en la ruta del fondo**. `Background/RoadTraffic.cs`
> (objeto `Transito` del prefab `FondoCicloDia`): autos, camionetas, camiones y micros que pasan cada tanto por los dos
> carriles de la ruta, detrás de los clientes. El carril de atrás es el parallax (más chicos, más lentos, apenas más
> apagados). Se tiñen como el paisaje (`DayCycleLayer.ColorAt`, nuevo) y de noche prenden faros con haz. El poste del cartel
> RUTA 40 se recortó del paisaje (`CartelRuta`) para que los tape. Arte placeholder en `Sprites/FondoCicloDia/Vehiculos/`.
> Sección 3.9 → *Tránsito* y nota 32.
> Última actualización parcial: **2026-10-05** (rama `Toppings-Shop-Fix`) — **comprar un topping rellena el frasco**.
> `ToppingStock` dejó de contar unidades: guarda **cuánta salsa le queda a cada frasco**, y eso pasa de un día al otro.
> El frasco (`ToppingDraggable`) la lee en `Start` y la guarda al terminar cada vertida. Agarrarlo vacío avisa con
> `sauce.empty`. En la tienda la compra es de a 1, se bloquea con el frasco lleno y la celda dice `FRASCO: N%`. Los
> frascos de `TutorialScene` llevan `ignoreStock`. Secciones 2.4, 3.6, 3.7 y nota 39.
> Última actualización parcial: **2026-10-20** (rama `Fede`) — **pasada de game feel (solo presentación)**. Carpeta nueva
> `Feel/` (easing, golpe de escala, fantasmas de sprite, asentado visual, entrada de paneles, fundido de escena). Las piezas
> que se sueltan en la parrilla se ven llegar al bloque (y volver al origen si no entran) con el collider quieto en su
> lugar real; los clientes suben al mostrador, caminan al correrse de lugar y se van en un fantasma; el plato hace pop/eco
> al recibir cosas y lo limpiado se desvanece; tacho, cenizas, celdas de stock, pestañas, capa de la parrilla, HUD, pausa,
> opciones, popups de `EndScene` y compras de la tienda tienen respuesta visual. Paneles laterales opacos. Pausa con Bungee
> y texto claro. Botones de los popups de `EndScene` con las chapas del proyecto. El cartel de resultado de la entrega
> (pago y propina) pasó al diseño de las burbujas de pedido y de carne, y los montos usan una paleta común legible sobre
> crema. Ninguna regla, tiempo ni hitbox cambió. Secciones 3.5, 3.12 y nota 40.
> Última actualización parcial: **2026-10-14** (rama `Coccion-Update`) — **cartel "!" de carne por quemarse**
> (`Grill/MeatBurnAlert.cs`, prefab `Prefabs/UI/MeatBurnAlert.prefab`, arte `Sprites/Arte Aseprite/UI y Botones/Alerta Quemado`).
> Burbuja pixel art (16x17, Point, 32 PPU, pivote en la colita) que aparece sobre la pieza **1 s antes** de que la cara
> apoyada llegue a la mitad de Pasado (el umbral del temblor de `MeatCookHoverBar`; `leadSeconds`, con el calor que recibe
> ahora: `Meat.SecondsToActiveSideHeat`) y **solo con el puntero fuera de la pieza**. Transición con
> `MeatHoverBubble`: al entrar el puntero el "!" sube, crece y se desvanece por encima de la burbuja; al salir vuelve
> achicándose desde ella. Late más rápido cuanto más cerca de quemarse; se oculta al quemarse, fuera de la parrilla y
> durante el flip. `Meat` lo instancia (`burnAlertPrefab`, asignado en `Meat1.prefab`) con la primera cocción y lo destruye
> con la pieza. **No es hijo de la carne**: `GrillLayerToggle`, `GrillSystem.SetMeatVisualsVisible` y `ViewManager` prenden
> y apagan todos los `SpriteRenderer` hijos de cada pieza (y `GamepadNavTargets` los suma al área de selección); el cartel
> sigue la visibilidad del sprite de la pieza con `Meat.IsVisualShown`. Nuevos en `Meat`: `IsPointerOver` (entre el Enter y
> el Exit del dispatcher, los mismos que abren y cierran la burbuja), `IsVisualShown` e `IsCooking`. Sección 3.8 → *VFX de parrilla*.
> Última actualización parcial: **2026-10-23** (rama `development`) — **arte nuevo de chorizo, paty, tira, choripán y
> clientes**. Las fuentes vienen en lienzos de 270x480; los PNG del juego se **reencuadraron** al lienzo del sprite viejo
> (mismo archivo y GUID, así no cambió ninguna referencia) para conservar el tamaño en pantalla: chorizo y tira 100x100 a
> PPU 100 (mismo tamaño en píxeles que antes), paty 140x140 a PPU 140, choripán 130x130 a PPU 130 (un solo dibujo,
> horizontal, en los cinco puntos), clientes 300x500 a PPU 100 con los pies abajo. Todos `Point`, sin compresión.
> El chorizo nuevo viene solo horizontal: los `* 90.png` de la parrilla son ese dibujo rotado 90°. Chorizo, paty y tira
> tienen sprite de **Quemado** (antes caía al de Pasado). `CustomerSystem.customerSkins` en `GameScene` pasó a los 6
> personajes (`Personaje POV 1-6`). `Personaje 1.aseprite` no se tocó: es el prefab anidado de los clientes.
> Mismo día: **cliente especial** (el enano bostero, `Personaje POV 4`), fuera de `customerSkins`, en
> `CustomerSystem.specialSkin`. Al abrir (`StartNight`) se sortea si viene hoy (`specialSkinDayChance`, 30%) y en qué
> punto de la jornada (`specialSkinArrivalWindow`, 0.1–0.8 de `DayClock.Normalized01`); el primer cliente que entra
> después de ese punto lleva su imagen. Una vez por día como máximo; sin `DayClock` (tutorial) no viene.
> Como el enano es más bajo, `CustomerView.ApplySkin` **baja la burbuja de pedido y la barra de paciencia** lo que baja
> el borde de arriba del dibujo respecto del que trae el prefab (lo lee de los vértices del sprite, Mesh Type Tight).
> Nunca las sube: un dibujo más alto lo es por el pelo. El cartel de feedback se apoya en la burbuja y la sigue solo.
> `PatienceBar.SetBaseOffset` corre la barra sin romper su sacudón.
> Última actualización parcial: **2026-10-25** (rama `Item-Redesing`) — **carbón "en la mano"**: la celda de carbón del
> StockPanel ya **no se arrastra**. Un click la selecciona (`UI/StockPanel/CoalPlacementMode.cs`): el puntero pasa a ser el
> carbón (cursor del sistema y flecha del gamepad ocultos, `InputManager.SetPointerIconHidden`), la parrilla pasa sola a la
> capa de carbón y **cada click sobre la parrilla de carbón pone uno** (apila hasta 3). Se suelta con otro click en la celda,
> click derecho / X-□, clickeando otra cosa interactiva (que igual hace lo suyo), volviendo a la capa de carne, sin stock,
> al cerrar el panel o al pausar. La carne sigue con el arrastre de siempre; el carbón ya puesto también (mover / tacho).
> Simétrico: agarrar una carne del StockPanel pasa sola la parrilla a la **capa de carne** (`GrillLayerToggle.Toggle`).
> Gamepad: con el carbón en la mano A no "agarra": se recorren los huecos de carbón con lugar (verde) junto a lo
> clickeable. Secciones 3.1 (Input), 3.2 (`Coal`) y 3.3 (`StockPanelSlot`, `CoalPlacementMode`).
> Última actualización parcial: **2026-10-27** (rama `UI-Redesing`) — **limpieza de `GameScene`**: salieron la instancia de
> `CoolerView` (apagada; el prefab queda porque lo usan `TutorialScene` y `SampleScene`) y el par `GrillNotificationManager` +
> `UIBubble` (nunca mostraba nada con vista única). Quedaron en null `ViewManager.coolerRoot` y el `toGrillAnchor` de
> `MeatTransferBuffer` / `CoalTransferBuffer`: los dos toleran el null y solo los alimentaban los scripts deprecados de la heladera.
> Mismo día: salió `GrillNotificationManager.AutoInitialize` (sin el manager de escena colgaba su contenedor del primer
> `Canvas` que encontraba, el del `InputManager` en DDOL). `FoodAvailabilityService` y `GameManager` dejaron de serializar
> `CoolerSystem` / `PlayerWallet` y usan `.Instance`: desde la segunda noche la referencia de escena apuntaba al duplicado que
> se destruye en `Awake` y `GetAvailableCuts()` devolvía vacío (la M nunca encontraba sustituto). Nota 41.
> Última actualización parcial: **2026-10-30** (rama `Gameplay-Store`) — **carne "en la mano"**, igual que el carbón: las
> celdas de carne del StockPanel **ya no se arrastran**. `CoalPlacementMode` pasó a ser **`StockPlacementMode`**
> (`UI/StockPanel/StockPlacementMode.cs`, mismo `.meta`) y atiende las dos cosas: click en la celda = la pieza en el
> puntero (cursor oculto, vaivén, preview verde/rojo), click en la parrilla de su capa = se pone. Diferencia: el carbón
> queda en la mano (cada click pone otro), de la carne va **una sola unidad** — al ponerla la mano queda vacía y para otra
> hay que volver a la celda. R / B rota el corte en la mano. Mientras hay algo en la mano, la carne y el carbón ya puestos
> no se agarran (`CanBeginHold`) y el click derecho suelta sin dar vuelta la carne de abajo (`MeatClickable`).
> `StockPanelSlot` quedó como interruptor (sin fantasma, sin `IsDragRotated`); `StockPanelController` perdió
> `NotifyDragStarted/Ended`, `CancelActiveDrag`, `IsPointInDropArea` y los campos `dropArea` / `requireDropAreaHit`
> (estaban sin usar). Gamepad: `DragKind.StockMeat` → `DragKind.MeatPlacement`. Secciones 2.4, 3.1, 3.3.
>
> Última actualización parcial: **2026-10-31** (rama `Gameplay-Store`) — **swipe entre tabs de la tienda**:
> `ShopTabSwipeUI` (en `GridArea` del `ShopCanvas.prefab`) hace entrar el `Content` de la grilla y el `Hint` de la ayuda
> desde el costado hacia el que se va, con fade. Sale el `ShopSystem` de `ShopGridUI.Shop` (getter nuevo), así que las
> escenas no necesitan otro override. Además, **los requisitos de la tienda pasaron a 5 carteles** (título, racha,
> carne, carbón y estado) en vez de un panel único; claves nuevas `shop.req.amount` / `.meat.label` / `.coal.label` /
> `.status` / `.missing` (salieron `shop.req.meat`, `shop.req.coal` y `shop.req.deficit`). El botón "Siguiente" se
> agrandó para llenar el hueco hasta la scrollbar de la grilla con el mismo alto que los carteles. Sección 3.6 y tabla
> de Strikes.
>
> Última actualización parcial: **2026-11-02** (rama `event/leaderboard`) — **íconos del control sobre los interactuables**:
> `UI/InputPromptBadge.cs` + prefab `Prefabs/UI/InputPromptBadges.prefab` (en `GameScene` y `TutorialScene`). Q bajo la
> pestaña del StockPanel, E bajo la del ToppingsPanel y Espacio bajo el botón de capa, siempre a la vista y **según el
> control en uso**: teclado, Xbox (LB / RB / Y), PlayStation (L1 / R1 / △) o joystick genérico (hombro L / R y el botón
> de arriba del rombo). Usan el mismo `InputGlyphSetSO` que los carteles, que sumó `Device.Generic`, la tecla Espacio y
> la R, y **24 íconos placeholder de joystick** (`Sprites/UI/Input/`); los carteles del tutorial también los muestran.
> Lo tapado por un cartel lo decide `TutorialHintLayer.IsPointingAt` (el mismo que usa `SaucePourGuide`). Secciones 1, 3.1 → *Input*, 3.7 → *Carteles contextuales*, 4.4 y nota 35.
>
> Última actualización parcial: **2026-11-02** (rama `Topping-ReView`) — **salsa vertida rehecha en pixel art (solo
> presentación)**. Salieron el `LineRenderer` del chorro, el cordón de `LineRenderer` y los sprites de `Sprites/Salpicaduras/`
> (quedan en el proyecto, sin uso). El chorro se dibuja fila por fila en una textura (`Build/SauceStreamFX.cs`) y la salsa del
> plato es un campo de alturas que se escurre como salsa espesa (`Build/SauceDecal.cs`): un charco por arrastre, sobre la
> loza, con la paleta de los sprites viejos (`Build/SaucePalette.cs`). Al cortar, la cola termina de caer en gotas. Mismo
> registro, undo, stock, marcador y arrastre del plato. `BuildFoodDropZone.TryGetNearestPlateSurface` (nuevo). Sección 3.4 →
> *Verter*.
> Última actualización parcial: **2026-12-13** (rama `development`) — **respiración (idle) de los clientes**: `Personaje POV 1-6`
> tienen spritesheet en `Art/Sprites/Customers/Idle/` (cuadros de 300x500, mismo pivote y PPU que la imagen base) y un
> `CustomerIdleAnimationSO` (imagen base + cuadros + segundos por cuadro) en `Data/Customers/`. `CustomerSystem.skinIdles` los
> lista y los busca por imagen base; `CustomerView` los reproduce en su `Update` arrancando en un cuadro al azar. Una imagen
> sin SO queda quieta. `CustomerView.CurrentSkin` es ahora la imagen **base**, no el sprite que se ve: no
> comparar contra `skinRenderer.sprite`. Los cuadros salen del PNG: si cambia la imagen base hay que rehacer su spritesheet.
> **Enojo**: el mismo SO lleva `angryFrames` (spritesheets en `Art/Sprites/Customers/Enojado/`: más agitado, cejas, boca y piel
> roja). `CustomerView` cambia a esos cuadros mientras `Patience01 < urgentThreshold` (el umbral de la barra, 0.2) y vuelve a
> los tranquilos si la paciencia se recupera o si el feedback es positivo o intermedio. Sin `angryFrames` sigue con la tranquila.

---

## 0. Ficha técnica

| Campo | Valor |
|---|---|
| Motor | Unity **2022.3.62f3**, URP (2D), **Input System 1.19** (Active Input Handling = *Both*) detrás de `InputManager` — ver 3.1 → *Input* |
| Cámara | **Perspectiva** (`orthographic: 0`, FOV `56`, en `z = -10`). No es ortográfica — ver nota 22 |
| Lenguaje | C#, assembly única `Assembly-CSharp` (sin `.asmdef` en `Assets/Scripts`). `Scripts/Editor/` va a `Assembly-CSharp-Editor` |
| Código propio | `Assets/Scripts/` — **229 archivos, ~41k líneas** |
| Third-party | `Assets/AmplifyShaderEditor/` (plugin de shaders, **ignorar**), TextMesh Pro |
| Género | Simulador de parrilla argentina con **dos modos de juego** (`MODOS_DE_JUEGO.md`): **Modo Historia** (campaña multi-día por paradas de la Ruta 40 + Modo Infinito) y **Modo Contrarreloj** (1 jornada con stock infinito en Fácil / Medio / Difícil) |
| Jornada | **06:30 → 21:00** (`DayClock`: **5 min reales** en Historia; **4 min / 240 s** configurables por preset en Contrarreloj). A las 21:00 cierra y deja de entrar gente; el día termina cuando se va el último cliente (salvo 3er strike en Contrarreloj, que corta en el acto) |
| Persistencia | `init.cfg` (texto plano: pantalla, FPS, VSync, control, idioma, ayudas y carteles aprendidos — `GameSettings`, ver 3.10) **y `save.dat`** (`Application.persistentDataPath/save.dat`, binario comprimido + `AES-256-CBC` + `HMAC-SHA256` — `Saves/GameSaveFile.cs` + `BinarySaveCodec.cs`: campaña de Historia con checkpoints por mañana, tienda en curso y récords de Contrarreloj) |
| Idioma del dominio | Español (`Crudo`, `Jugoso`, `Hecho`, `Muy_Hecho`, `Pasado`, `Quemado`): nombres de enums, assets y campos |
| Idiomas del juego | **Español** (fuente) e **inglés**, por tablas CSV — ver 3.11. Cortes de carne y toppings quedan en español en todos los idiomas |

**Escenas (build order)**: `0 StudioSplashScene` → `1 MainMenuScene` → `2 GameScene` → `3 EndScene` (y "Reintentar" vuelve a `GameScene`).
Son las únicas cuatro escenas del proyecto. `StudioSplashScene` solo corre al abrir el juego: reproduce el logo del estudio (`Feel/StudioSplash.cs`) y carga `MainMenuScene` por nombre. El tutorial vive dentro de `GameScene` como carteles contextuales (3.7).

**Vista única.** Desde el refactor del 2026-08-29 (`9d0c1b5`, ver `PLAN_REFACTOR_BUILDVIEW_GRILLVIEW.md`) todo el
gameplay de una noche —cocinar, armar el plato y entregar— ocurre **dentro de `GrillView`**. Desde 2026-11-02 ya no hay
`ViewManager`: las vistas Cooler y Build y su enum se borraron.

---

## 1. Estructura de módulos

```
Assets/Scripts/
├── Core/           Orquestación de partida (GameManager), reloj de la jornada (DayClock), stats del día, pausa global, arranque (Init), utilidades de escena
├── Grill/          Parrilla: grilla (GridSlot), items arrastrables (Item, Meat, Coal), cocción, capas carne/carbón, carbón, basura, HUD de hover, VFX
├── Build/          Plato: armado (BuildStationSystem), carne del plato (MeatTransferBuffer), zona de drop, pan/guarniciones/toppings, undo, entrega por arrastre
├── Stock/          Stock persistente (CoolerSystem) y stock de salsas (ToppingStock)
├── Customers/      Clientes: spawn, paciencia, hover, burbuja de pedido y de feedback. Pedidos (Order, OrderSystem)
├── Food/           Datos base de items (ItemDataSO), catálogo (SO), validación de platos, evaluación económica (cocción + extras)
├── Shop/           Tienda (post-noche): lógica headless (ShopSystem) y captura de fondo
│   ├── UI/             Las dos capas de UI de la tienda (*UI uGUI y *2D world-space)
│   └── Upgrades/       UpgradeSO y el activador de mejoras
├── Modes/          Modos de juego (Historia y Contrarreloj): contexto de sesión (GameSession), catálogo (GameModeCatalogSO), presets y récords
├── Saves/          Guardado binario unificado (save.dat): codec Deflate+AES-256+HMAC-SHA256 (BinarySaveCodec), contenedor (GameSaveFile) y campaña por días (StorySaveSystem)
├── Run/            Estado de la run: billetera, derrota, evaluación económica, reseteo
├── Strikes/        Strikes por clientes perdidos: contador, HUD de X, aviso de gameplay, popup de cierre
├── Background/     Fondo por capas que sigue la hora del DayClock (amanecer → noche) + nubes con parallax + tránsito en la ruta
├── Input/          InputManager (Input System nuevo, teclado/mouse + gamepad), navegación por saltos, cursor, eventos de puntero del mundo
├── Settings/       GameSettings: opciones del jugador (init.cfg) — cargar, guardar, aplicar
├── Localization/   Loc (tablas CSV por idioma) y LocalizedText (textos fijos de escena/prefab)
├── Tutorial/       Tutorial: señales del juego (TutorialSignals) y carteles contextuales
├── Audio/          AudioManager
│   └── Radio/          La radio de la mejora: objeto clickeable del mostrador + emisora DDOL que nunca se corta
├── UI/
│   ├── HUD/            HudManager, HudContainer, HudDatabaseSO, MoneyPopup, RollbackButtonUI
│   ├── Menus/          Menú principal, pausa, pantalla final, UIManager, botones de menú
│   │   └── Options/        Menú de opciones: panel + fila selectora "< valor >"
│   ├── Panels/         SlidingPanel (base) + paneles laterales
│   │   ├── StockPanel/     Panel deslizante izquierdo: stock → parrilla
│   │   └── ToppingsPanel/  Panel deslizante derecho: panes / guarniciones / frascos → plato
│   └── World/          UI sobre el mundo: feedback de entrega, íconos fijos del control (InputPromptBadge), estilo de burbujas
├── Feel/           Game feel: easing, golpes de escala, fantasmas de sprite, asentado visual, entrada de paneles y de escena
└── Editor/         Solo editor: reseteo de mejoras al salir de Play, simuladores de economía, herramientas de localización
```

### Responsabilidades por carpeta

| Carpeta | Responsabilidad | Archivos clave |
|---|---|---|
| **Core/** | Comandos de input de la partida (lee `InputManager`) y árbitro de la entrega (`GameManager`), **reloj de la jornada (`DayClock`)** y stats del día (`DayStats`), pausa global (`GamePause`), arranque (`Init`), utilidades de escena (`SceneManagementUtils`) | `GameManager.cs`, `DayClock.cs`, `GamePause.cs`, `Init.cs`, `SceneManagementUtils.cs` |
| **Grill/** | Propagación de calor y spawn en grilla (`GrillSystem`), grilla (`GridSlot`), modelo base drag&drop (`Item`) y entidades físicas (`Meat`, `Coal`), datos de corte (`MeatCutSO` — **está en `MeatType.cs`**) y de carbón (`CoalSO`), consumo de carbón (`CoalConsumptionTracker`), preview de carbón (`CoalTransferBuffer`), basura (`TrashZone`), toggle capa carne/carbón, barra y burbuja de cocción por hover, contador de apilado de carbón, VFX (`BurnSmoke`, `FlipPuff`) | `GrillSystem.cs`, `GridSlot.cs`, `Item.cs`, `Meat.cs`, `Coal.cs`, `MeatType.cs`, `GrillLayerToggle.cs`, `MeatCookHoverBar.cs`, `BurnSmoke.cs` |
| **Build/** | Armado del plato (`BuildStationSystem`), **carne del plato** (`MeatTransferBuffer`: visuales, vuelta a la parrilla y preview de slots), zona de drop del plato (`BuildFoodDropZone`, **un solo corte por plato**), draggables de pan/side/topping, frascos vertibles con salsa (`ToppingDraggable`; chorro y charco pixel art: `SauceStreamFX`, `SauceDecal`, `SaucePalette`), historial de undo (patrón Command, **sin la carne**), **entrega del plato por arrastre** (`PlateDeliveryDraggable`, única vía de entrega) | `BuildStationSystem.cs`, `MeatTransferBuffer.cs`, `BuildFoodDropZone.cs`, `ToppingDraggable.cs`, `SauceStreamFX.cs`, `SauceDecal.cs`, `BuildUndoHistory.cs`, `BuildUndoActions.cs`, `PlateDeliveryDraggable.cs` |
| **Stock/** | Stock persistente `ItemDataSO → int` (`CoolerSystem`, DDOL) y stock de salsas (`ToppingStock`, DDOL) | `CoolerSystem.cs`, `ToppingStock.cs` |
| **Customers/** | Llegada de clientes según el horario del `DayClock` y la curva de afluencia, tick de paciencia, hover de entrega, view + **burbuja de pedido por cliente** (base al pecho siempre visible, expandida al hover) + recuadro, **feedback de entrega/abandono/cambio** (burbuja de 4 s con estado, pago y propina), gateo de pick bajo paneles. Pedidos: `Order` (corte + punto pedido + pan/sides/toppings) y generación ponderada (`OrderSystem`) | `CustomerSystem.cs`, `Customer.cs`, `CustomerView.cs`, `CustomerOrderBubble.cs`, `CustomerFeedbackBubble.cs`, `OrderSystem.cs`, `Order.cs` |
| **Food/** | Datos base de items (`ItemDataSO`, `ItemType`), catálogo estático (`FoodCatalogSO` : `IFoodCatalogProvider`), reglas de validez (`DishValidator`), **economía de entrega** (`CookingDeliveryEvaluator`: cocción + extras + propina), puente catálogo+stock (`FoodAvailabilityService`) | `ItemDataSO.cs`, `CookingDeliveryEvaluator.cs`, `DishValidator.cs`, `FoodCatalogSO.cs` |
| **Shop/** | Lógica de tienda headless (`ShopSystem`, `ShopConfigSO`) y captura de fondo (`ShopBackdropCapture*`). En `Shop/UI/` las **dos capas de UI paralelas**: `*UI` (uGUI/Canvas, **la activa** en `EndScene`) y `*2D` (world-space, prefab `ShopRoot` — presente pero **desactivado**). En `Shop/Upgrades/` las mejoras (`UpgradeSO`, `UpgradeUnlockActivator`) | `ShopSystem.cs`, `UI/ShopGridUI.cs`, `UI/ShopItemCellUI.cs`, `UI/ShopHeaderUI.cs`, `Upgrades/UpgradeSO.cs` |
| **Progression/** | Progresión por **paradas de la ruta** (ver 3.6 → *Ruta de paradas*): datos (`LocationSO`, `LocationRouteSO`) y lógica estática (`LocationProgression`) y **entorno por parada** (`LocationEnvironment`: cambia el fondo de la escena). Reemplaza al desbloqueo por número de noche | `LocationSO.cs`, `LocationRouteSO.cs`, `LocationProgression.cs`, `LocationEnvironment.cs` |
| **Modes/** | Arquitectura compartida de **Modo Historia** y **Modo Contrarreloj** (`MODOS_DE_JUEGO.md`): enums (`GameModeType`, `TimeAttackDifficulty`), estado activo de sesión (`GameSession`), catálogo central en `Resources/` (`GameModeCatalogSO`), presets por dificultad (`TimeAttackPresetSO`), config de campaña (`StoryModeConfigSO`) y récords por dificultad (`TimeAttackRecords`) | `GameSession.cs`, `GameModeCatalogSO.cs`, `TimeAttackPresetSO.cs`, `StoryModeConfigSO.cs`, `TimeAttackRecords.cs` |
| **Saves/** | Persistencia binaria anti-edición en `Application.persistentDataPath/save.dat`: codec autenticado `Deflate` + `AES-256-CBC` + `HMAC-SHA256` (`BinarySaveCodec`), archivo unificado Historia + Contrarreloj (`GameSaveFile`) e hidratación/rebobinado de checkpoints por mañana y tienda (`StorySaveSystem`) | `BinarySaveCodec.cs`, `GameSaveFile.cs`, `StorySaveSystem.cs` |
| **Run/** | Estado de la run entre noches: billetera (`PlayerWallet`, DDOL), derrota (`RunDefeatConfigSO`, `RunDefeatScreen`), evaluación económica (`RunEconomyEvaluator`), reseteo (`RunStateReset`) | `PlayerWallet.cs`, `RunEconomyEvaluator.cs`, `RunStateReset.cs` |
| **Strikes/** | Penalización de jornada por clientes que se van con paciencia 0 (`StrikeSystem`, singleton de escena), HUD de X (`StrikeHudView`), aviso “¡Te clavaron el cartel!” (`StrikeLimitNotice`) y popup modal de cierre anticipado en `EndScene` (`StrikeEndPopup`) | `StrikeSystem.cs`, `StrikeHudView.cs`, `StrikeLimitNotice.cs`, `StrikeEndPopup.cs` |
| **Background/** | Fondo de `GameScene` en capas (cielo, estrellas, luna, sol, nubes, paisaje). `DayCycleBackground` lee la hora del `DayClock` y se la pasa a las capas; cada `DayCycleLayer` mezcla su color (y opcionalmente su sprite) entre claves horarias; `DayCycleArc` mueve sol y luna; `ParallaxLayer` desliza las nubes; `RoadTraffic` hace pasar vehículos por la ruta; `PenguinWalkers` hace caminar pingüinos por la playa de Río Gallegos (con un click se caen y se levantan). Solo visual: no escribe la hora ni toca el gameplay | `DayCycleBackground.cs`, `DayCycleLayer.cs`, `DayCycleArc.cs`, `ParallaxLayer.cs`, `RoadTraffic.cs`, `PenguinWalkers.cs` |
| **Input/** | Única puerta de entrada del input (`InputManager`, DDOL, se crea solo desde `Resources/InputManager.prefab`): puntero unificado mouse / puntero virtual del gamepad, **navegación por saltos entre elementos** (`GamepadNavigator` + reglas en `GamepadNavTargets`), acciones de juego (`GameAction`), eventos de puntero para colliders del mundo (`WorldPointerDispatcher` → `OnWorldPointerXXX`), recuadro de selección y flecha del gamepad (`GamepadCursorView`) y configuración del módulo de UI y **nombres de teclas/botones para los textos** (`InputPrompts`, tokens `[[Accion]]`). Bindings en `Assets/Settings/Input/GameControls.inputactions` | `InputPrompts.cs`, `InputManager.cs`, `GamepadNavigator.cs`, `GamepadNavTargets.cs`, `WorldPointerDispatcher.cs`, `GamepadCursorView.cs`, `InputTypes.cs` |
| **UI/HUD/** | HUD de la partida (`HudManager`, `HudContainer`, datos en `HudDatabaseSO`), `MoneyPopup`, `RollbackButtonUI` (flecha de deshacer) | `HudManager.cs`, `HudContainer.cs`, `MoneyPopup.cs`, `RollbackButtonUI.cs` |
| **UI/Menus/** | Menú principal (`MainMenuPanel`), selector de modos (`ModeSelectPanelUI`), timeline de carga de días (`StoryTimelineModalUI`), cierre de Contrarreloj (`TimeAttackEndScreenUI`), victoria de Historia / Modo Infinito (`StoryVictoryPopupUI`), pausa (`PauseMenuHandler`), pantalla final (`EndScreen`), `UIManager`, `MenuButtonHover`, `RetroMenuButton` | `MainMenuPanel.cs`, `ModeSelectPanelUI.cs`, `StoryTimelineModalUI.cs`, `TimeAttackEndScreenUI.cs`, `StoryVictoryPopupUI.cs`, `PauseMenuHandler.cs` |
| **UI/Panels/** | **`SlidingPanel`** (base abstracta de los dos paneles laterales) | `SlidingPanel.cs` |
| **UI/World/** | UI pegada al mundo: feedback de entrega (`DeliveryFeedbackText`), `InputPromptBadge` (ícono fijo de la tecla/botón sobre un interactuable, ver 3.1 → *Input*), estilo de burbujas (`WorldBubbleStyle`) | `DeliveryFeedbackText.cs`, `InputPromptBadge.cs`, `WorldBubbleStyle.cs` |
| **Settings/** | `GameSettings` (estática): struct `SettingsData`, lectura perezosa de `init.cfg`, `ApplyAndSave`, aplicación (pantalla, VSync/FPS, `InputManager.SetInputMode`, `Loc.SetLanguage`). También guarda la lista de carteles del tutorial aprendidos (`LearnedHints`) | `GameSettings.cs` |
| **Tutorial/** | Tutorial nuevo (ver 3.7 → *Carteles contextuales*). `TutorialSignals`: hub estático por donde el juego avisa lo que hace el jugador (reemplaza a los `TutorialManager.Notify*`). Director: `TutorialHintDirector` (qué cartel, cuándo), `TutorialHintContext` (foto de la partida), `TutorialHintSO` / `TutorialHintSetSO` (datos), `TutorialProgress` (lo aprendido). Cartel: `TutorialHintLayer` (canvas y pool), `TutorialHintView`, `InputGlyphSetSO` (íconos de controles). `TutorialHintDebug` (QA) | `TutorialSignals.cs`, `TutorialHintDirector.cs`, `TutorialHintContext.cs`, `TutorialHintView.cs`, `InputGlyphSetSO.cs` |
| **Localization/** | `Loc` (estática): carga las tablas `Resources/Localization/*.csv`, idioma activo, `Get`/`Format`/`GetPool`, tokens `[[...]]`, evento `OnTextsChanged`. `LocalizedText`: componente para los textos fijos de escenas y prefabs. Herramientas de editor en `Editor/LocalizationTools.cs` | `Loc.cs`, `LocalizedText.cs` |
| **UI/Menus/Options/** | `OptionsMenuPanel` (cambios pendientes hasta *Aplicar*) y `OptionSelectorUI` (fila con flechas, en vez de Dropdown para que ande con la navegación del gamepad). Prefab `Prefabs/UI/OptionsPanel.prefab` | `OptionsMenuPanel.cs`, `OptionSelectorUI.cs` |
| **UI/Panels/StockPanel/** | Panel izquierdo: estado y layout (`StockPanelController : SlidingPanel`), celda-interruptor (`StockPanelSlot`), stock en la mano → parrilla (`StockPlacementMode`), pestaña (`StockPanelTab`) | `StockPanelController.cs`, `StockPanelSlot.cs`, `StockPlacementMode.cs`, `StockPanelTab.cs` |
| **UI/Panels/ToppingsPanel/** | Panel derecho: hospeda los GameObjects reales de panes/guarniciones/frascos y los acomoda en grilla (`ToppingsPanelController : SlidingPanel`) | `ToppingsPanelController.cs` |
| **Audio/** | `AudioManager` (singleton de sesión: clips de feedback y efectos). Botones de UI: `UIButtonSound` va en cada `Button` (press/back, hover sí/no) y `UISfxPlayer` (DDOL, se crea solo desde `Resources/UISfxPlayer.prefab`: clips, volumen y variación de pitch) reproduce. **Todo botón nuevo necesita su `UIButtonSound`**. `GameAudio` (estática): grupos `Music` / `SFX` del mixer y volúmenes | `GameAudio.cs`, `AudioManager.cs`, `UIButtonSound.cs`, `UISfxPlayer.cs` |
| **Audio/Radio/** | `Radio` (el objeto del mostrador que activa la mejora `RadioUpgrade`: prender/apagar, lista de canciones, salto al ritmo) y `RadioStation` (emisora DDOL creada en runtime: elige, encadena y funde las canciones) | `Radio.cs`, `RadioStation.cs` |
| **Feel/** | Solo presentación, sin lógica de juego. `FeelEase` (curvas), `ScalePunch` (golpe/pop de escala para transforms **sin collider**), `SpriteGhost` (copia pooleada de un sprite que se anima y desaparece), `SettleOffset` (corrimiento visual que se apaga solo, para piezas con collider compensado), `UIPopIn` (entrada de ventanas de UI), `SceneFadeIn` (fundido de salida y entrada de escena, se crea solo), `MainMenuIntro` (amanecer + entrada del menú principal, ver 4.1) | `SpriteGhost.cs`, `SettleOffset.cs`, `ScalePunch.cs`, `UIPopIn.cs` |
| **Editor/** | `UpgradeStateResetter`: al salir de Play devuelve `UpgradeSO.currentLevel = 0` y restaura los `CoalSO`. Simuladores de economía (`EconomySimulator`, `ResourceBalanceSimulator`, leen `Data/Config/*.asset` por ruta) y `LocalizationTools` | `UpgradeStateResetter.cs`, `EconomySimulator.cs`, `LocalizationTools.cs` |

### Estructura de `Assets/`

```
Assets/
├── Art/
│   ├── Fonts/          Bungee, Nunito, ParripolloPixel (+ sus SDF de TextMesh Pro). El `.ttf` no trae `$`: el glifo
│   │                   (S + barra de 1 unidad) se dibujó a mano en el atlas de `ParripolloPixel SDF` (2026-12-03,
│   │                   índice 66). ⚠️ "Update Atlas" / regenerar el SDF desde el TTF lo borra: volver a agregarlo
│   │                   después. `ParripolloPixel SDF Sombra.mat` = mismo atlas con underlay
│   ├── Materials/      Materiales de VFX, humo, distorsión de calor y fondo de la tienda
│   ├── Shaders/        Distorsión de calor (URP 2D) y dither de la tienda
│   ├── Textures/       Ruido de calor; VFX/ texturas de humo
│   └── Sprites/
│       ├── Coal/           Carbón por estado + íconos
│       ├── Customers/      Clientes (POV) y retratos
│       ├── Environment/    DayCycle/ fondo por capas (+ Vehicles/)
│       ├── Food/           Cuts/<corte>/ (sprite por punto, .aseprite al lado), Sides/, Breads/, Sauces/ (+ Splatters/)
│       ├── Stall/          El puesto: mostrador, parrilla, tacho, radio, fuego
│       └── UI/             Buttons/, CookBar/, Cursor/, Elements/, HUD/, Input/ (glifos de controles), Menus/, StockPanel/, Tutorial/
├── Audio/              SFX/ efectos, Music/ canciones de la radio
├── Data/               ScriptableObjects (ver abajo)
├── Prefabs/            Managers/ ([MANAGERS], [SYSTEMS], TransferBuffer), Grill/, Customers/, Environment/, Shop/, UI/
├── Resources/          Lo que se carga por nombre: GameModeCatalog, InputManager, TipRules, ParripolloPixel SDF, Localization/*.csv
├── Scenes/             MainMenuScene, GameScene, EndScene
├── Scripts/            Ver arriba
├── Settings/           URP (UniversalRP, Renderer2D, global settings), Input/GameControls.inputactions, plantilla de escena
├── _SinUso/            Arte, fuentes y audio que ningún asset usa, con su ruta original adentro. Para revisar y borrar
├── AmplifyShaderEditor/, TextMesh Pro/, Plugins/   Third-party (no tocar)
```

Los `.aseprite` / `.psd` fuente van en la misma carpeta que su PNG. Lo que va en `Resources/` se carga por nombre desde el
código: si se mueve adentro de una subcarpeta hay que actualizar la ruta del `Resources.Load`.

### Assets de datos

```
Assets/Data/
├── Cuts/            MeatCutSO   — Chinchulin, Chorizo, ChorizoTutorial, Costillita de cerdo, Matambre, Pata de pollo, Paty, Tira de asado, Vacio
├── Breads/          BreadSO     — Pan de paty, Pan flauta
├── Sides/           SideSO      — Fritas, Ensalada verde, Ensalada de papa y huevo
├── Toppings/        ToppingSO   — Chimichurri, Salsa criolla
├── Variants/        ProductVariantSO — platos y sándwiches
├── Upgrades/        UpgradeSO   — CoalBurnTimeUpgrade, CustomerCapacityUpgrade, TipUpgrade, RadioUpgrade
├── Locations/       LocationSO (Parada 1..4) + LocationRouteSO (RutaModoRapido) — paradas y ruta base / simuladores
├── Modes/           StoryModeConfig, RutaModoHistoria (LocationRouteSO de Historia), TimeAttack_Easy/Medium/Hard (TimeAttackPresetSO)
├── TutorialHints/   TutorialHintSO / TutorialHintSetSO — Partida/, Tienda/, InputGlyphs
├── Coal/            CoalData.asset (CoalSO)
├── Customers/       CustomerFeedbackSO.asset (CustomerFeedbackConfigSO: tiempos, colores y sprites del feedback; las frases están en las tablas)
├── UI/              HudDatabase.asset (HudDatabaseSO)
└── Config/          FoodCatalog, ShopConfig, RunDefeatConfig
```

```
Assets/Resources/Localization/   Tablas de textos (key,es,en). Se cargan todas: el reparto es solo por orden
├── Menus.csv       idioma, menú principal, selector de modos, timeline de días, opciones, pausa, oferta de tutorial
├── Gameplay.csv    HUD, entrega (rechazos, preview), armado del plato, aviso de strikes
├── Customers.csv   puntos de cocción, pedido, burbuja de reacción, frases de clientes
├── Shop.csv        tienda, requisitos, popup de strikes, derrota, cierre Contrarreloj, victoria Historia, EndScreen
├── Items.csv       carbón, panes, guarniciones, mejoras (nameKey / descriptionKey de los SO)
├── Tutorial.csv    paneles del tutorial
└── Input.csv       nombres de teclas y botones para los tokens [[Accion]]
```

Prefabs relevantes: `Prefabs/Grill/GrillView.prefab` (contiene `StockPanel`, `ToBuild`), `Prefabs/Managers/[SYSTEMS].prefab`
(las escenas son instancias; ahí viven `GrillSystem`, `CustomerSystem`, `UpgradeUnlockActivator`…), `Prefabs/Managers/[MANAGERS].prefab`
(`GameManager`), `Prefabs/UI/StockPanel.prefab`, `Prefabs/UI/PauseCanvas.prefab`, `Prefabs/Customers/Cliente*.prefab`,
`Prefabs/Environment/FondoCicloDia.prefab` (fondo de `GameScene`, ver 3.9), `Prefabs/UI/MeatCookHoverBar.prefab` (barra de
cocción por hover, hija de `MeatHoverBubble`), `Prefabs/UI/InputPromptBadges.prefab` (íconos fijos de Q / E / Espacio, ver
3.1 → *Input*), `Prefabs/Shop/ShopCanvas.prefab` (tienda de `EndScene`).

---

## 2. Flujo de datos y comunicación

### 2.1 Grafo de dependencias

```mermaid
graph TD
    subgraph DDOL["DontDestroyOnLoad (sobreviven cambio de escena)"]
        PW[PlayerWallet]
        CCT[CoalConsumptionTracker]
        CS_[CoolerSystem]
        TS[ToppingStock]
    end

    IM[InputManager<br/>DDOL · Input System]
    GM[GameManager<br/>comandos + entrega]
    VM[ViewManager]
    CUS[CustomerSystem]
    GS[GrillSystem]
    BSS[BuildStationSystem]
    MTB[MeatTransferBuffer<br/>plato + bandeja]
    CTB[CoalTransferBuffer]
    SHOP[ShopSystem]
    TM[TutorialManager]
    UIM[UIManager]
    SP[SlidingPanel<br/>StockPanel / ToppingsPanel]

    GM -->|SerializeField| VM & CUS & GS & BSS & SHOP
    GM --> MTB
    GM -->|Validate / EvaluateCut / EvaluateExtras / EvaluateDeliveryFeedback| EVAL[CookingDeliveryEvaluator]
    GM -->|Add pago+propina| PW
    GM -->|MoneyPopup.Spawn| HUD[HudManager]
    GM -->|TriggerDeliveryFeedback / TriggerMissingCutChange| CUS
    GM -->|EndNight| CCT
    GM -->|Toggle por acción| SP
    IM -->|WasPressed GameAction| GM
    IM -->|IWorldPointerXXXHandler| MEAT & PDD & SP & CV

    CUS -->|event OnNightEnded| GM
    DC[DayClock] -->|event OnClosingTime| CUS
    CUS -->|StartDay| DC
    CUS --> OS[OrderSystem] --> ORD[Order]
    CUS --> FAS[FoodAvailabilityService] --> CAT[FoodCatalogSO]
    CUS -->|ShowFeedback| CV[CustomerView] --> FB[CustomerFeedbackBubble]
    CV --> AUD[AudioManager]
    FAS --> CS_

    SP -->|static OnAnyPanelOpenChanged| CV
    CS_ -->|event OnInventoryChanged| SP
    SP -->|StockPlacementMode: TryTake + TrySpawn*AtPoint| GS
    SP -.->|hover preview| MTB & CTB

    GS --> GRID[GridSlot ×N]
    GRID -->|Cook heat| MEAT[Meat]
    GRID -->|Burn| COAL[Coal]

    MEAT -->|drop sobre ToBuild: TryPlateMeatFromGrill| MTB
    MTB -->|TryAcceptMeatAt| BDZ[BuildFoodDropZone]
    BDZ -->|AddCut/SetBread/AddSide/AddTopping| BSS
    MTB & BDZ -->|Push| BUH[BuildUndoHistory]
    BSS -->|event OnAssemblyCleared| BUH
    MTB -->|AddComponent| PDD[PlateDeliveryDraggable]
    PDD -->|TryDeliverToCustomer| GM
    PDD -->|SetDeliveryDragHover| CUS
    PDD -->|TryReturnPlateMeatToTray / ToGrill| MTB

    SHOP --> PW & CS_ & TS & CAT
    SHOP -->|events OnTabChanged/OnCartChanged/OnPurchaseResult| SUI["Shop*UI (activa) / Shop*2D (off)"]
    SUI -->|SetTab / TryAddToCart / TryConfirmPurchase| SHOP

    PW -->|event OnMoneyChanged| UIM & WD[WalletDisplay] & SUI
    UIM --> HUD --> HC[HudContainer]

    MEAT -.->|TutorialSignals / Check*Allowed| TM
    COAL -.->|TutorialSignals| TM
    SP -.->|TutorialSignals / Check*Allowed| TM
    VM -->|event OnViewChanged| TM & SP
```

### 2.2 Patrones usados

| Patrón | Dónde | Detalle |
|---|---|---|
| **Singleton** (`static Instance`) | `GameManager`, `UIManager`, `AudioManager`, `PlayerWallet`*, `CoolerSystem`*, `ToppingStock`*, `CoalConsumptionTracker`*, `TutorialManager`, `BuildUndoHistory`, `GrillNotificationManager`, `HudManager`, `StockPanelController`, `ToppingsPanelController`, `MeatHoverBubble`, `CustomerSelectionFrame`, `DeliveryFeedbackText`, `CustomerFeedbackConfigSO` | `*` = además `DontDestroyOnLoad`. Los de escena se reasignan en `Awake` sin guard. `GrillLayerToggle` usa `private static instance` |
| **Observer** (`event Action`) | Ver tabla 2.3 | Suscripción en `OnEnable`/`Start`, desuscripción en `OnDisable`/`OnDestroy` |
| **Static notification hub + gates** | `TutorialSignals.Raise(...)` y `TutorialManager.Check*Allowed(...)` | 14 señales `TutorialSignal` (evento estático `Raised`, no-op sin suscriptores: el juego no sabe quién escucha) y 12 `Check*Allowed` (devuelven `true` si `Instance == null`) → en `GameScene` no hay `TutorialManager` y ningún gate bloquea |
| **Command** | `IBuildUndoAction` + `BuildUndoHistory` (pila) | `AddSideUndoAction`, `AddToppingUndoAction`, `SetBreadUndoAction`, **`AddMeatUndoAction`** (devuelve el corte a la bandeja) |
| **Buffer / staging area** | `MeatTransferBuffer`, `CoalTransferBuffer` | `BufferedMeatData`/`BufferedCoalData` (POCO con tiempos de cocción) + visuales. `MeatTransferBuffer` hoy administra **plato + bandeja**; la cola `ToGrill/MeatHolder` es legado |
| **Interfaces de eventos de puntero** | `WorldPointerDispatcher`→ colliders del mundo (`IWorldPointerDown/Drag/Up/Click/Enter/Over/ExitHandler`, en `Input/WorldPointerHandlers.cs`; equivalen a los `OnMouseXXX` nativos) | `GetComponents<T>` + llamada directa. Sin `SendMessage` en el código de juego desde 2026-11-03 |
| **Registro estático de instancias** | `Coal.ActiveCoals`, `BuildFoodDropZone.ActiveZones`, `TrashZone.ActiveZones`, `ToppingDraggable.ActiveInstances`, `PlateDeliveryDraggable.Instances`, `SlidingPanel.OpenPanels` | Alta en `OnEnable`, baja en `OnDisable`/`OnDestroy`. Habilita APIs estáticas tipo `TryAcceptAt`, `ClearAllSplatters`, `AnyPanelOpen` |
| **Data-driven (ScriptableObject)** | `ItemDataSO` → `MeatCutSO`, `CoalSO`, `UpgradeSO`; `BreadSO`, `SideSO`, `ToppingSO`, `ProductVariantSO`, `FoodCatalogSO`, `ShopConfigSO`, `TutorialStepSO`, `HudDatabaseSO`, `CustomerFeedbackConfigSO` | ⚠️ Los SO mutan en runtime (`isUnlocked`, `UpgradeSO.currentLevel`, `CoalSO._maxBurnTime`) → **el estado persiste entre sesiones de Editor** (ver `UpgradeStateResetter`) |
| **Service / Facade** | `FoodAvailabilityService` | Cruza `FoodCatalogSO` (estático) con `CoolerSystem` (stock live) |
| **Static utility / Extension methods** | `DishValidator`, `CookingDeliveryEvaluator`, `SceneManagementUtils`, `MeatHoverText.GetStateDisplayName()`, `OrderText.ToHoverString()` (sin uso), `WorldBubbleStyle`, `CustomerFeedbackExtensions.GetCategory()` | Sin estado, testeables aisladamente |
| **Object pool** | `GrillNotificationManager.groupPool`, `StockPanelController` (slots) | Reutilizan instancias |
| **Construcción procedural de UI** | `GrillNotification*UI.CreateProcedural*`, `CustomerSelectionFrame.BuildBars`, `ToppingDraggable.CreateSauceBar`, `CustomerFeedbackBubble.EnsureVisualHierarchy`, `CustomerOrderBubble.Build` / `MeatHoverBubble.Build` (con `WorldBubbleStyle`), `MoneyPopup`, `GridSlot.MakeRadialGlowSprite` | Generan jerarquía + sprites (`Texture2D`) en runtime si falta prefab |
| **Template Method** | `Item` → `Meat` → `MeatInstance`; `GridSlot` → `GrillSlot`; **`SlidingPanel` → `StockPanelController` / `ToppingsPanelController`** | `virtual OnWorldPointerUp/HandleHeldInput/OnPickedUp/UpdateHoverPreview/Cook`; hooks `OnPanelStarted/OnEnteredGrillView/OnPanelClosing/OnPanelOpened/CanOpen/ValidateReferences` |

### 2.3 Catálogo de eventos

| Emisor | Evento | Consumidores |
|---|---|---|
| `CoolerSystem` | `OnMissingItemRequested(ItemDataSO)` | (sin consumidor actual — hook futuro) |
| `BuildStationSystem` | `OnAssemblyChanged`, `OnAssemblyCleared` | `BuildUndoHistory.Clear` |
| `BuildUndoHistory` | `OnHistoryChanged` | `RollbackButtonUI` (habilita/deshabilita) |
| `PlayerWallet` | `OnMoneyChanged(float)` | `UIManager`, `WalletDisplay`, `ShopHeaderUI`, `ShopGridUI` (→ `RefreshVisuals` de cada celda), (2D: `ShopGrid2D`, `ShopHeader2D`) |
| `ToppingStock` | `OnStockChanged` | `ShopGridUI`, (2D: `ShopGrid2D`, `ShopDetailPanel2D`) |
| `ShopSystem` | `OnTabChanged` | `ShopGridUI` (rebuild), `ShopBreadcrumbUI`, `ShopSubtitleUI`, `ShopNextButtonUI`, (2D: `ShopTabBar2D`, `ShopGrid2D`) |
| `ShopSystem` | `OnCartChanged`, `OnPurchaseResult(bool,string)` | Solo la capa 2D. **La UI activa compra directo y no usa carrito** |
| `GamePause` | `static OnPaused` | Todos los draggables con un arrastre en curso (cancelan y vuelven al origen) |
| `Loc` | `static OnTextsChanged` | Cambió el idioma o un token (se pasó de teclado a joystick): `LocalizedText`, `HudManager` (día), `CustomerOrderBubble`, `StrikeLimitNotice`, `Shop*UI`, `TutorialHintView` (texto e ícono del control) |
| `TutorialSignals` | `static Raised(TutorialSignal, TutorialSignalArgs)` | `TutorialHintDirector` (carteles de `GameScene`), `TutorialManager` (escenas de tutorial), `TutorialHintDebug` (QA). Lo disparan el stock, la parrilla, la carne, el plato, la entrega y el hover de los clientes (ver 3.7) |
| `InputManager` | `static OnSchemeChanged`, `static OnGamepadFamilyChanged` | `InputPrompts` (→ `Loc.RefreshTexts`), resto de la navegación del gamepad |
| `SceneManagementUtils` | `OnSceneLoaded` (static) | (disponible; suscrito vía `RuntimeInitializeOnLoadMethod`) |
| `ShopButton2D` / `ShopTabButton2D` | `OnClicked`, `OnTabClicked(ShopTabType)` | Celdas, barras de tabs |
| `CoalStock` | `OnChanged(int)` | (clase legacy, sin uso activo) |

### 2.4 Secuencia: del stock al cliente (todo dentro de `GrillView`)

```
StockPanel [Q] ──click (en la mano) + click──► GridSlot de la parrilla
   │  StockPanelSlot.OnWorldPointerDown → StockPlacementMode.Arm(item, celda): la pieza sigue al puntero
   │                              → pasa la parrilla a la capa del ítem; hover preview vía
   │                                MeatTransferBuffer.UpdateMeatHolderHover / CoalTransferBuffer.UpdateCoalHolderHover
   │  Click sobre la parrilla de esa capa → CoolerSystem.TryTake(item,1)
   │                              → GrillSystem.TrySpawnMeatAtPoint / TrySpawnCoalAtPoint
   │                              → si el spawn falla: CoolerSystem.Add(item,1)  [rollback], la pieza sigue en la mano
   │  Carbón: sigue en la mano (otro click, otro carbón). Carne: una sola unidad, la mano queda vacía.
   │  Otro click en la celda / click derecho / otra cosa interactiva suelta sin tocar el stock. Sin buffer intermedio.

Parrilla (cocción por frame)
   │  GrillSystem.Update      → UpdateHeatPropagation() reparte calor entre slots
   │  GridSlot.Update         → coal.Burn(); CalculateInternalHeat(); meat.Cook(totalHeatReceived)
   │  Meat.Cook               → acumula SOLO la cara activa; clamp en burnThreshold
   │  Click derecho           → MeatClickable → Meat.Flip() (cambia cara activa) + FlipPuff

Parrilla ──drag a la zona "ToBuild" (superficie naranja = plato)──► PLATO
   │  Meat.OnWorldPointerUp → prioridad: TrashZone → MTB.TryPlateMeatFromGrill(meat, punto) → grilla → origen
   │  TryPlateMeatFromGrill → BuildFoodDropZone.TryAcceptMeatAt (rechaza si el plato YA tiene un corte)
   │                        → BuildStationSystem.AddCut(cut, state, A, B)   [conserva tiempos de cocción]
   │                        → destruye el Meat, AdoptVisualIntoPlate(punto del drop) → AddComponent<PlateDeliveryDraggable>
   │                        → la carne queda DONDE SE SOLTÓ: es libre dentro del plato, no hay anclaje
   │                        → BuildUndoHistory.Push(AddMeatUndoAction)

ToppingsPanel [T] ──drag──► plato
   │  BuildDraggableFoodItem (pan / side) → BuildFoodDropZone.TryAcceptAt → SetBread / AddSide + visual + Push(undo)
   │  ToppingDraggable (botella squeeze)  → verter sobre PouringZone → AddTopping + charco (SauceDecal) + Push(undo)
   │                                         la salsa sale de ToppingStock (nota 39); vacío → aviso sauce.empty
   │                                         sin visual extra en el plato: el charco es la salsa
   │  Los visuales de side/topping sólido van a SLOTS fijos alrededor de la carne (SpawnPlateVisual(sprite, kind)),
   │  con tamaño normalizado y sorting por DEBAJO del corte: acompañan, nunca tapan (ver 3.4 → Layout del plato)

Undo  [RollBackButton → BuildUndoHistory.UndoLast]
   │  Pan/side/topping: se quitan del armado y del plato
   │  Carne: AddMeatUndoAction → MTB.TryReturnPlateMeatToTray → el corte pasa a la BANDEJA (MeatTray, superficie gris)

Bandeja (MeatTray) ──drag (ToBuildDraggableMeat)──► plato   → MTB.TryPlateFromTrayById
                    ──drag──────────────────────► parrilla → MTB.TryDropFromTrayById  (vuelve a cocinarse con sus tiempos)

Carne del plato ──drag agarrando LA CARNE (PlateDeliveryDraggable, modo MeatOnly)──► se mueve SOLO la carne
   │  Dentro del plato      → queda donde se soltó (la carne es libre, se reposiciona)
   │  Sobre la bandeja      → MTB.TryReturnPlateMeatToTray
   │  Sobre hueco de grilla → MTB.TryReturnPlateMeatToGrill (preview verde/rojo de slots, R rota el footprint)
   │  Sobre un cliente / cualquier otro lado → vuelve a donde estaba. La carne sola NUNCA entrega
   │  Gate: TutorialManager.CheckPlateMeatDragAllowed (false con tutorial activo → agarrar la carne lleva el plato entero)

Entrega — ÚNICA vía: arrastrar EL PLATO (PlateDeliveryDraggable, modo WholePlate) hasta un cliente
   │  Update (pick propio, sin OnWorldPointerXXX) → agarrar el plato (BuildFoodDropZone.PlateBody, cualquier parte que no sea la carne)
   │                  → se lleva el plato COMPLETO como bloque (sprite del plato + carne + sides/toppings); el plato vacío no se agarra
   │  Durante el drag → Physics2D.OverlapPointNonAlloc busca CustomerView bajo el mouse
   │                  → CustomerSystem.SetDeliveryDragHover(view) → recuadro + burbuja con PREVIEW ($ + propina o motivo)
   │                  → GameManager.ShowDeliveryPreviewOnPlate → tinte por corte
   │  Soltar sobre cliente → GameManager.TryDeliverToCustomer(view.Customer)
   │        false (rechazo) → el plato vuelve intacto a su sitio
   │        true            → la comida se destruye y el sprite del plato vuelve VACÍO al mostrador
   │  Soltar en cualquier otro lado → el plato vuelve INTACTO al mostrador, con la carne donde estaba.
   │                      Arrastrar el plato nunca saca la carne: para eso está el drag de solo-carne, el undo o ClearPlate (C / LT)

  TryDeliverToCustomer(Customer) → bool
   │     1. EvaluateDelivery (puro): cliente válido y no en feedback → HasAnyCut → corte == order.PrimaryCut
   │        → TryBuildSandwich / TryBuildPlatedDish → CookingDeliveryEvaluator.Validate (Crudo/Quemado → STRIKE)
   │        → EvaluateCut por corte → EvaluateExtras (toppings/pan) → EvaluateDeliveryFeedback (propina + estado)
   │     2. Rechazo: DeliveryFeedbackText → return false (el plato vuelve intacto)
   │     3. Aceptada: nota de extras (si hay) · limpiar plato
   │        3a. causesStrike (crudo/quemado): CustomerSystem.TriggerBadCookingLeaveFeedback(customer, burned)
   │            (EntregaCrudaOQuemada, $0, +1 strike) → return true · SIN mensaje en pantalla: avisa la burbuja
   │            NO cobra, NO cuenta como atendido, NO avisa al tutorial
   │        3b. normal: MoneyPopup.Spawn · PlayerWallet.Add
   │            → CustomerSystem.TriggerDeliveryFeedback (burbuja 4 s, el slot sigue ocupado) → al terminar RemoveCustomer
```

---

## 3. Clases centrales

### 3.1 Orquestación

#### `GameManager` — `Core/GameManager.cs` · Singleton
Traduce las acciones de `InputManager` a comandos de la partida y es el árbitro de la entrega. **No** lee
teclas ni botones (eso es de `InputManager`) y **no** contiene lógica de cocción ni de vistas.

| Campos clave | |
|---|---|
| `[SF] customerSystem, grillSystem, coolerSystem, viewManager, buildStationSystem, shopSystem, wallet, grillLayerToggle, foodAvailabilityService, catalog` | Referencias de inspector |
| `[SF] MeatTransferBuffer meatTransferBuffer` | Visuales de la carne del plato: limpiar, teñir durante el preview de entrega |
| `[SF] Color previewExactTint / OffByOne / OffByTwo / Blocked` | Header *Delivery Preview Tints* |

```csharp
public CustomerSystem Customers { get; }          // acceso para PlateDeliveryDraggable
public struct DeliveryEvaluation { accepted, rejectReason, rejectShort, cookingBlocked, validation,
                                   payment, tip, worstOffset, feedbackState, extras, extrasNote, cutOffsets,
                                   cutPayments }   // cobro por corte (suma payment; recorte de extras repartido; 0 si crudo/quemado)
public DeliveryEvaluation EvaluateDelivery(Customer) // reglas de entrega SIN efectos: preview + entrega real
public void ShowDeliveryPreviewOnPlate(DeliveryEvaluation), ClearDeliveryPreviewOnPlate()
public bool TryDeliverToCustomer(Customer)        // ÚNICO lugar con efectos de entrega
public void EndNight()   // desuscribe, DayClock.StopDay(), tracker.RegisterDayCompleted(), carga "EndScene"
                         // (con tutorial activo sale antes por TutorialManager.TryExitTutorial: no cierra un día)
// privados: TryToggleGrillLayer, ClearBuildAssembly, CleanAshes
```

`Start()` fuerza `grillSystem.SetMeatVisualsVisible(true)` (vista única: la parrilla siempre se ve y siempre
cocina), se suscribe a `OnNightEnded` y publica la noche en el HUD. `Update()` solo consulta
`InputManager.WasPressed(GameAction.X)` y ejecuta el comando (ver 4.4); no hay transiciones de vista. Los bindings
se cambian en `GameControls.inputactions`, no acá.

**Evaluación vs. efectos.** Las reglas viven en `EvaluateDelivery(Customer)`, que es puro. `TryDeliverToCustomer`
la llama y aplica los efectos. `CustomerSystem.SetDeliveryDragHover` también la llama para el **preview** en la
burbuja mientras se arrastra el plato (`$X + $Y propina` / `$X - sin propina` /
`Crudo - se va sin pagar (+1 strike)` / motivo del rechazo en rojo): lo que muestra la burbuja es exactamente lo
que va a pasar al soltar. Al tocar una regla, tocar solo `EvaluateDelivery`.

Orden de las reglas: cliente válido y **no en feedback** → `HasAnyCut` → corte == `order.PrimaryCut` (si no, todos los
`cutOffsets` en `CutBlocked`) → `TryBuildSandwich`/`TryBuildPlatedDish` → `Validate` (cocción) → `EvaluateCut` por corte
→ **`EvaluateExtras`** (toppings y pan, ver 3.4) → si hay crudo/quemado: `causesStrike = true`, `accepted = true`,
`payment = tip = 0`, `feedbackState = EntregaCrudaOQuemada`, `strikeShort` = `Crudo` / `Quemado` / `Crudo y quemado`
→ si no, `EvaluateDeliveryFeedback` con `catalog.GetTipMultiplier()`.

Una entrega con crudo/quemado **se concreta igual** (el plato se consume) y saca al cliente por
`CustomerSystem.TriggerBadCookingLeaveFeedback(customer, burned)`, el mismo camino del que se queda sin paciencia pero
con su propio estado de burbuja. **A propósito no muestra nada en pantalla**: el único aviso es la reacción del cliente
(`EntregaCrudaOQuemada`, ver 3.6). `strikeReason` —los cortes afectados— va sólo al log de la consola. No cobra, no
suma a `servedToday` y no llama a `TutorialManager.NotifyProductDelivered`. Si la entrega se acepta y cobra pero con extras
mal (`extrasNote != null`), el mensaje de `DeliveryFeedbackText` explica por qué cobró menos.

**Ticket de la tienda:** `TryDeliverToCustomer`, con toda entrega aceptada (también la cruda/quemada, en $0) y
**antes** de `ClearBuildAssembly`, llama `DayStats.RegisterCutsDelivered(AssembledCuts, eval.cutPayments)`: suma
cantidad y cobro por tipo de corte en `DayStats.CutsToday` (se vacía en `ResetDay`). La propina no se reparte por
corte: el ticket la muestra aparte con `DayStats.TipsToday`.

`cutOffsets` (uno por corte, `CutBlocked = -1`) alimenta `ShowDeliveryPreviewOnPlate` → tintes por
`MeatTransferBuffer.SetPlateMeatTints(List<Color>)`; al salir del cliente `ClearDeliveryPreviewOnPlate` →
`ClearPlateMeatTints`. Un tinte nuevo corta un flash en curso; un `Clear` con flash en curso no hace nada.

`MissingCut` (`M` / View-Share): busca un sustituto con `FindSubstituteCut`: primero un corte sin quemar en la
parrilla (`grillSystem.slots[].currentMeat`), después uno sin quemar en el plato (`buildStationSystem.AssembledCuts`) y
recién al final stock de heladera (`foodAvailabilityService.GetAvailableCuts()`); hasta 2026-12-10 miraba solo la
heladera y decía "no hay otros cortes" con carne en la parrilla. Después llama
`customerSystem.TriggerMissingCutChange(cliente, sustituto)` (cambia el pedido, anula la propina, burbuja de
feedback amarilla). Sin sustituto, solo avisa.

#### `ViewManager` — `UI/ViewManager.cs`
```csharp
ViewType CurrentView { get; }
event Action<ViewType> OnViewChanged;
void Show(ViewType)
void NextView(), PreviousView()     // DEPRECADOS: no-op
```
`grillRoot` se oculta desactivando **renderers/colliders/canvases** (queda activo, sigue cocinando);
`coolerRoot`/`buildRoot`/`shopRoot` usan `SetActive` real.

⚠️ **Solo existe la vista `Grill`.** `Show(Cooler)` y `Show(Build)` **redirigen a `Grill`** con warning, así que
`OnViewChanged` nunca dispara durante una noche. `Show` además pide permiso a `TutorialManager.CheckViewChangeAllowed`.
Los miembros `ViewType.Cooler` / `Build` se conservan porque el enum se serializa como `int` en los assets de tutorial
(`TutorialStepSO.requiredView`) y quitarlos correría `Build` y `Shop`. `ViewType.Shop` lo usa el tutorial para el gate
del paso `ShowShop`.

#### `UIManager` — `UIManager.cs` · Singleton
```csharp
bool IsPaused { get; }
void PauseGame(), UnPauseGame()
void SetActualDay(int), SetTotalCustomers(int), SetActualCustomers(int), SetActualMoney(float)
int  GetActualDay(), GetActualMoney(), GetTotalCustomersPerDay(), GetActualCustomers()
```
Instancia `pauseCanvasPrefab` on-demand y delega el estado a `GamePause.SetMenuPaused`.
`IsPaused` refleja `GamePause.IsMenuPaused`, no el canvas. Delega el render a `HudManager` → `HudContainer`.
`PauseMenuHandler` es el script de los botones del `PauseCanvas` (incluye **OPCIONES**, ver 3.10). `UnPauseGame` cierra
las opciones antes de apagar el canvas, así la próxima pausa abre en el menú y no en Opciones.

#### `HudManager` / `MoneyPopup` — plata con juice
`HudManager` es singleton de escena (`Instance`). Al cobrar, `GameManager.TryDeliverToCustomer` hace
`MoneyPopup.Spawn(posCliente, pago + propina)` **antes** de `PlayerWallet.Add`: el popup (`TextMeshPro`
world-space creado en runtime, fuente `TMP_Settings.defaultFontAsset`) hace pop, sube, y vuela hasta el
contenedor `Money` del HUD (`HudCanvas` es world-space; el destino se proyecta al plano z del popup por
cámara — nota 22). Como `MoneyPopup.InFlight > 0` cuando llega `UpdateMoneyText`, el HUD **no** pisa el
número: espera `OnMoneyPopupArrived` (o un fallback de la duración del vuelo), hace punch de escala y
cuenta animado hasta el valor real. Bajas de plata (tienda) y subas sin popup se aplican al instante.
Estilo del popup y del punch: `HudManager` → header *Money Popup* (`MoneyPopupStyle`).

#### `GamePause` — `Core/GamePause.cs` · estática
```csharp
bool IsPaused, IsMenuPaused, IsDialogPaused
event Action OnPaused                           // una vez por transición no pausado → pausado
void SetMenuPaused(bool), SetDialogPaused(bool), Reset()
```
**Único escritor** de `Time.timeScale`, `Camera.main.eventMask` y `AudioListener.pause`. Dos fuentes
independientes (menú de `Esc` vía `UIManager`; `SetDialogPaused` para un diálogo modal, que hoy no usa ninguna escena:
el de `TutorialOfferController` salió de `GameScene`): el juego queda
pausado mientras cualquiera esté activa.

- `timeScale = 0` congela todo lo que usa `deltaTime` / `Time.time` / `WaitForSeconds`: cocción,
  carbón, paciencia, `SpawnLoop`, feedback de clientes, flips, salsas, burbujas.
- `eventMask = 0` apaga los `OnWorldPointerXXX` de los colliders del mundo (`WorldPointerDispatcher` lo respeta igual
  que el `SendMouseEvents` nativo): solo responde la UI del canvas de pausa. El cursor del gamepad se sigue moviendo
  (usa `unscaledDeltaTime`).
- `AudioListener.pause = true` silencia los SFX en curso.
- `OnPaused` cancela los arrastres en curso: cada draggable se suscribe al agarrar y se desuscribe al
  soltar/cancelar, y al pausar vuelve a su origen (`Item`, `MeatHolderDraggableMeat`,
  `CoalHolderDraggableCoal`, `ToBuildDraggableMeat`, `BuildDraggableFoodItem`, `ToppingDraggable`,
  `PlateDeliveryDraggable`). `StockPlacementMode` suelta lo que hay en la mano (sin animación).
- `SceneManagementUtils` llama `Reset()` antes de cada carga: `timeScale` y `AudioListener.pause`
  persisten entre escenas.

#### Input — `Input/` · `InputManager` Singleton + DDOL
**Única puerta de entrada del input.** Nadie más usa `UnityEngine.Input`, `OnMouseXXX` ni lee dispositivos: todos
preguntan intenciones a `InputManager`. Corre con `[DefaultExecutionOrder(-1000)]`, así el resto lee un estado ya
resuelto para el frame.

```csharp
static Vector3 PointerPosition;            // píxeles de pantalla, reemplaza a Input.mousePosition
static bool PrimaryPressed, PrimaryHeld, PrimaryReleased;   // click izquierdo  ·  A / ✕
static bool SecondaryPressed;              // click derecho  ·  X / □   (flip de la carne)
static bool WasPressed(GameAction);        // flanco, como GetKeyDown
static InputScheme ActiveScheme;           // KeyboardMouse | Gamepad
static GamepadFamily ActiveGamepadFamily;  // Xbox | PlayStation | Generic → para íconos de botones
static bool HasNavFocus; static NavTarget NavFocus;   // elemento seleccionado por la navegación (recuadro)
static bool FreeCursorActive;              // se está moviendo el cursor libre (stick derecho)
static GameObject PressedObject;           // lo que recibió el Down del botón principal en curso
static bool PointerIconHidden;             // un modo dibuja su ícono en el puntero (carbón en la mano)
static void SetPointerIconHidden(bool);    // oculta cursor del sistema + flecha del gamepad; quien oculta devuelve
static InputMode Mode;                     // Auto | KeyboardMouse | Gamepad  (tipo de control de Opciones)
static void SetInputMode(InputMode);       // lo llama GameSettings al aplicar; ver 3.10
static event Action<InputScheme> OnSchemeChanged;
static event Action<GamepadFamily> OnGamepadFamilyChanged;   // Xbox ↔ PlayStation: cambian los nombres de los botones
static string GetBindingPath(string action, InputScheme);     // "<Keyboard>/q", "<Gamepad>/leftShoulder" (para InputPrompts)
void ConfigureUIModule(InputSystemUIInputModule)
```

| Pieza | Qué hace |
|---|---|
| `Assets/Input/GameControls.inputactions` | Mapa **`Gameplay`**: una acción por cada `GameAction` (mismo nombre) + `Navigate` (stick izq. + cruceta), `CursorMove` (stick der.), `PointerPrimary`, `PointerSecondary` (solo gamepad: los botones del mouse se leen directo del mouse real). Mapa **`UI`**: `Point/Click/RightClick/MiddleClick/ScrollWheel` desde cualquier `<Mouse>`, `Navigate` (flechas), `Submit` (Enter), `Cancel` (Esc). Control schemes `KeyboardMouse` y `Gamepad` |
| `Resources/InputManager.prefab` | `InputManager` + `GamepadCursorView`. `InputManager.Bootstrap` (`BeforeSceneLoad`) lo instancia antes de la primera escena, así existe en todas sin setup. Ahí se ajustan velocidad y curva del cursor y los umbrales de cambio de esquema |
| **Esquema activo** | Pasa a `Gamepad` al mover el stick o apretar un botón del gamepad; vuelve a `KeyboardMouse` al mover el mouse (≥ 3 px), scrollear o clickear. **El teclado no cambia el esquema** (se puede apretar una tecla con el cursor del gamepad). Si se desconecta el último gamepad, vuelve al mouse |
| **Tipo de control** (`InputMode`) | `Auto` = lo de arriba. `KeyboardMouse` **deshabilita** (`InputSystem.DisableDevice`) todos los `Gamepad`/`Joystick`; `Gamepad` deshabilita los mouse reales (no el virtual) y fija el esquema en `Gamepad`. El teclado queda siempre prendido. Deshabilitar el dispositivo (y no solo ignorarlo) hace que la UI tampoco lo vea. **Solo joystick sin ningún joystick conectado deja el mouse andando** (se reevalúa al conectar/desconectar, `HandleDeviceChange`), para no dejar el juego sin control. `SetScheme` además rechaza el esquema no permitido. `OnDestroy` vuelve a prender todo: si no, el Editor quedaría con el mouse o el joystick apagados al salir de Play |
| **Navegación por saltos** (`GamepadNavigator`) | Con gamepad el puntero es virtual y **se apoya sobre el elemento seleccionado**: el stick izquierdo / la cruceta saltan al elemento más cercano en esa dirección (en pantalla: avance + desvío lateral × 2.5, cono de ~65°; repite a los 0.32 s y cada 0.12 s manteniendo). Agarrar, soltar y clickear siguen pasando por el mismo puntero, así que no hay lógica de juego duplicada. Al apretar A la selección se suelta y el puntero queda quieto (lo agarrado lo sigue); **arrastrando, los saltos recorren solo destinos**; al soltar se re-selecciona lo que quedó bajo el puntero (radio 8 % de la pantalla). Al abrirse un panel lateral se selecciona su primer elemento (arriba a la izquierda). Si lo seleccionado deja de valer (panel cerrado, cliente que se va), busca lo más cercano |
| **Qué se puede seleccionar** (`GamepadNavTargets`) | **Sin nada agarrado:** botones de UI (`Selectable` interactuable, visible y que sea lo primero que toca el raycast de UI en su centro: descarta los tapados por un popup o recortados por máscara) y, en el mundo, celdas del stock con unidades (panel abierto), panes/guarniciones/frascos (panel de toppings abierto), pestañas de los paneles, botón de capa, carne y carbón de la capa activa, carne de la bandeja, carne del plato, **el plato** (punto del plato fuera de la carne, preferentemente el borde de abajo: ahí el agarre lleva el plato entero) y clientes (hover = ver el pedido). **Arrastrando** (`DragKind` según lo que recibió el Down): carne de la bandeja → bloques de la parrilla y plato; carne de la parrilla → bloques, plato, tacho; carbón → huecos de carbón (`CanPlaceItem`), tacho; carne del plato → bandeja, bloques, plato; plato entero → clientes; pan/guarnición → plato; frasco → su zona de vertido. **Stock en la mano** (`DragKind.CoalPlacement` / `MeatPlacement`, sin botón apretado): lo de "sin nada agarrado" menos la carne y el carbón puestos, más los destinos — huecos de carbón con lugar (verde), o los bloques libres del corte en la mano; A pone la pieza (con carbón la selección se queda en el hueco; con carne la mano queda vacía) y `GamepadNavigator` trata `holding` como false. Al rotar (B) la carne en la mano se busca el bloque más cercano con el footprint nuevo. Las celdas del stock ya no son un arrastre (`DetectDrag` → `None`). Nada tapado por un panel abierto (salvo lo del propio panel). Con el juego en pausa, solo UI |
| **Bloques de carne** | La carne no recorre huecos sueltos: sus destinos en la parrilla son **todos los bloques libres del tamaño real del corte** (`GrillSpace`, rotado si corresponde), enumerados con `GridSlot.CollectContiguousPlacements` — la misma búsqueda que usa `TryFindContiguousPlacement` para decidir dónde cae, así que el bloque seleccionado es exactamente donde queda. Cada salto corre el bloque un slot; el recuadro cubre el bloque entero. El footprint sale de `GamepadNavTargets.TryGetMeatFootprint` (stock en la mano: `StockPlacementMode.HeldCut` / `HeldCutRotated`; parrilla: `Meat.IsGridRotated`; bandeja: `ToBuildDraggableMeat.IsGridRotated`; plato: `PlateDeliveryDraggable.TryGetDraggedCut`). Al empezar a arrastrar carne de la parrilla se selecciona su propio bloque; al rotar (B) el bloque deja de valer y se elige el más cercano con el footprint nuevo. `InputManager.TryGetGridSnap` da el centro del bloque: la bandeja y la carne del plato, que se arrastran con agarre desplazado, lo usan para dibujar el corte justo sobre los slots (la carne de la parrilla y la del stock en la mano ya siguen al puntero, que está en ese centro). Con `visualOffset` distinto de cero habría que sumarlo ahí |
| **Cursor libre** | El stick derecho mueve el puntero libre (velocidad `cursorSpeed` = 0.8 alturas de pantalla/s, curva `cursorResponseExponent`, `unscaledDeltaTime` para que ande en pausa): suelta la selección y muestra la flecha. Sirve para apuntar fino (ubicar la carne en un punto del plato, mover el frasco mientras vierte) |
| **Visual** (`GamepadCursorView`) | Canvas overlay propio, por encima de todo. **Recuadro de esquinas con latido** alrededor de lo seleccionado: amarillo = algo para agarrar/clickear, verde = destino. **Flecha** solo con el cursor libre o sin nada seleccionado (sprite asignable; si no hay, la genera en runtime; se achica mientras se mantiene A). El cursor del sistema se oculta con gamepad |
| **Íconos fijos del control** (`UI/InputPromptBadge`) | Prefab `Prefabs/UI/InputPromptBadges.prefab` (en `GameScene` y `TutorialScene`): canvas overlay **orden 4** (abajo del aviso de strikes, 5, y de los carteles, 15), `CanvasScaler` 1920×1080 / 0.5, **sin `GraphicRaycaster`** y con `raycastTarget` apagado. Tres hijos, uno por interactuable: `StockPanel` (`ToggleStockPanel`, Q · LB · L1), `ToppingsPanel` (`ToggleToppingsPanel`, E · RB · R1) y `GrillLayer` (`ToggleGrillLayer`, Espacio · Y · △). Cada `InputPromptBadge` tiene una `GameAction`, el `InputGlyphSetSO` de los carteles y un objetivo: `Anchor` (`StockTab`, `ToppingsTab`, `LayerButton`; se buscan solos por tipo, igual que en `TutorialHintContext`, así el prefab no lleva referencias de escena) o `Custom` + `target`. Cada `LateUpdate` proyecta el `Renderer` (o `Collider2D`) del objetivo con la cámara en perspectiva y se apoya en `targetPoint` de ese rectángulo con su `badgePivot` + `offset` (hoy: colgando debajo, al medio), sin salirse de la pantalla: la pestaña se desliza con su panel y el ícono la sigue. El ícono sale de `InputGlyphSetSO.Resolve(HintPrompt.For(acción))` y se rehace con `Loc.OnTextsChanged`, que también salta al cambiar de esquema o de familia (`InputPrompts`). Sin dibujo propio, tecla o botón en blanco con el nombre. Alto: `glyphHeight` (56 en Q/E, 44 en Espacio); el ancho sale del sprite. Se desvanece (`fadeSeconds`, sin escalar) en pausa (`GamePause.IsPaused`), con el objetivo apagado (`activeInHierarchy` y `Renderer.enabled`: `ViewManager` apaga renderers), si la acción no tiene binding en el control en uso y mientras un cartel del tutorial apunta al mismo objeto (`TutorialHintLayer.IsPointingAt`, `hideUnderTutorialHint`). Al apretar la acción hace un `ScalePunch` (`pressPunch`). Para sumar otro: un hijo más del prefab con otra `GameAction` y un `Anchor` nuevo (al final del enum) o `Custom` con override de escena |
| **UI (uGUI)** | El gamepad maneja un `Mouse` **virtual** (`VirtualCursorMouse`, `InputSystem.QueueStateEvent`): para el `InputSystemUIInputModule` es un mouse más, así que botones, hovers (`MenuButtonHover`) y scroll de Canvas andan con el cursor sin código extra. Los `EventSystem` de las 5 escenas usan `InputSystemUIInputModule` con el mapa `UI`; si aparece un `StandaloneInputModule` (o un módulo sin configurar, como el que crea `TutorialManager`) `InputManager` lo reemplaza/configura en runtime con un warning |
| **`WorldPointerDispatcher`** | Reemplazo de `SendMouseEvents` para los colliders del mundo con el puntero de `InputManager`: `OnWorldPointerDown/Drag/Up/Click/Enter/Over/Exit` ≡ `OnMouseDown/Drag/Up/UpAsButton/Enter/Over/Exit`. Misma semántica que el nativo: raycast 3D y 2D por cámara (por `depth`), máscara `cullingMask & eventMask`, `eventMask == 0` corta, `Drag`/`Up` siempre al objeto del `Down`. Entrega: a todos los componentes del objeto que implementen la interfaz del evento (`IWorldPointerXXXHandler`); nada si el objeto está inactivo, y una excepción en un receptor no corta a los demás. Un receptor nuevo implementa la interfaz y su método `public` |
| **Familia del gamepad** | `DualShockGamepad` (incluye DualSense) → `PlayStation`; `XInputController` → `Xbox`; el resto → `Generic`. Un genérico en modo DirectInput que Unity no reconozca como `Gamepad` entra como `Joystick`: solo mueve el cursor (`<Joystick>/stick`) y hace click (`<Joystick>/trigger`) |

⚠️ **Gamepad y `Submit` de UI.** El mapa `UI` **no** tiene bindings de gamepad para `Navigate`/`Submit`/`Cancel` a
propósito: después de clickear un botón con el cursor (p. ej. RollBack) el botón queda seleccionado, y un `Submit` en
A lo volvería a disparar cada vez que se agarra algo. La navegación con D-pad de menú principal y tienda queda para
cuando se adapten esas pantallas (ver nota 35).

---

#### Vibración — `Input/GamepadHaptics.cs` + `Input/DualSenseOutput.cs`
`GamepadHaptics` (singleton, componente del prefab `Resources/InputManager.prefab`, `[DefaultExecutionOrder(1000)]`) es la
única que hace vibrar. Vibra **solo `InputManager.ActiveGamepad`** (el último gamepad usado) y solo con
`InputManager.UsingGamepad`: jugando con mouse no vibra nada. Se calla en pausa (`GamePause.IsPaused`: descarta lo que
estaba sonando, salvo los patrones con `playsDuringPause`, hoy solo `SceneTransition`), al perder el foco y al cambiar de
escena; al salir resetea los motores.

Patrones: los del prefab mandan. Un `HapticEvent` que el prefab no tiene suena con su patrón de fábrica
(`DefaultPatterns`), así que agregar un evento no rompe nada; para poder editarlo, menú contextual del componente →
*Agregar patrones que faltan*. ⚠️ Los eventos nuevos van **al final** del enum: el prefab guarda el número.

```csharp
static void Play(HapticEvent id, float strength = 1f)   // evento suelto
static void ReportBurnRisk(float secondsToBurn)         // cada corte cocinándose, una vez por frame (Meat.Update)
static bool Enabled                                     // prender/apagar todo (pensado para una opción futura)
```

| `HapticEvent` | Quién lo dispara | Patrón de fábrica |
|---|---|---|
| `DeliveryAccepted` | `GameManager.TryDeliverToCustomer` al cobrar | toque suave (el golpe fuerte es la plata) |
| `MoneyLanded` | `HudManager.OnMoneyPopupArrived` (≈1 s después: pop + hold + vuelo del popup) | golpe seco + 5 tics que se apagan durante el conteo · destello verde |
| `DeliveryRejected` | `TryDeliverToCustomer` con `rejectedByCustomer` (corte equivocado o plato inválido) | dos golpes pesados · destello rojo |
| `BadCookingDelivered` | `TryDeliverToCustomer` con `causesStrike` (crudo/quemado) | golpe largo que se apaga · destello rojo |
| `MeatBurned` | `Meat.Cook`, cuando cualquier cara cruza el umbral de Quemado (esté seleccionada o no) | golpe + chamuscado que se apaga · destello |
| `CustomerLeftAngry` | `CustomerSystem.TriggerAngryLeaveFeedback` (paciencia en 0) | un golpe y un rumor que se apaga · destello rojo |
| `PieceGrabbed` | `Item.OnWorldPointerDown` (carne/carbón), `StockPlacementMode` (al tomar del stock), `ToBuildDraggableMeat`, `PlateDeliveryDraggable` (plato y solo-carne), `BuildDraggableFoodItem`, `ToppingDraggable` | clic apenas perceptible |
| `MeatOnGrill` | `Meat.OnWorldPointerUp` (entra) y `Meat.PlayDropSettle` (stock, bandeja, plato); aterrizaje del flip con fuerza 0.6 | apoyo + chisporroteo |
| `CoalOnGrill` | `Coal.OnWorldPointerUp` (entra) y `Coal.PlayDropSettle` | golpe seco y pesado |
| `ActionRefused` | Pieza que no entra y vuelve (carne, carbón, stock fuera del panel, bandeja, pan/side, carne del plato), corte faltante sin sustituto, compra rechazada | dos tics suaves |
| `MeatFlipped` | `Meat.FlipRoutine` al despegar | tic |
| `PieceRotated` | Rotar footprint (`Meat`, `StockPlacementMode`, `ToBuildDraggableMeat`, `PlateDeliveryDraggable`) | tic mínimo |
| `MeatOnPlate` | `MeatTransferBuffer.AdoptVisualIntoPlate` (desde parrilla o bandeja) | golpe medio |
| `PiecePlaced` | Pan/side/topping aceptado (`BuildDraggableFoodItem`), carne del plato a la bandeja | toque |
| `SaucePouring` | `ToppingDraggable`, con cada tic de la vertida en el plato (`splatterInterval`, 0.05 s) | zumbido fino |
| `PlateCleared` | `GameManager` (C / LT) si el plato tenía algo (`BuildStationSystem.IsEmpty`) | barrido |
| `UndoDone` | `BuildUndoHistory.UndoLast` | tic-toc |
| `Trashed` | `TrashZone.Consume` | golpe sordo + rebote |
| `AshesCleaned` | `GameManager.CleanAshes` si limpió algo | tres pasadas |
| `GrillLayerToggled` | `GrillLayerToggle.Toggle` (botón y Y / △) | clic |
| `PanelToggled` | `SlidingPanel.Open` (aceptado) y cierre por `Toggle` (fuerza 0.6) | roce |
| `DeliveryTargetHover` | `PlateDeliveryDraggable.SetHoveredView` al entrar sobre un cliente | tic mínimo |
| `CustomerArrived` | `CustomerSystem.SpawnCustomer` | rumor grave que crece + campanita (sin golpe doble: no confundir con `MeatStateChanged`) |
| `OrderChanged` | `GameManager`, corte faltante con sustituto | toque doble |
| `ClosingTime` | `DayClock.Close` (hora de cierre o límite de strikes) | campanazo · destello ámbar |
| `PurchaseDone` | `ShopSystem.OnPurchaseResult(true)` (se suscribe en su `Start`) | tic + golpe · destello verde |
| `MeatStateChanged` | `Meat.PlayStateAdvanceFeedback`, solo si `MeatHoverBubble.IsShowing(this)` (la pieza seleccionada); no en Quemado | tuc tuc suave |
| `SceneTransition` | `SceneFadeIn.BeginOut`: toda carga de escena (botones de menú/pausa/tienda/fin, y el fin de noche automático) | golpe firme y cola corta · suena en pausa |

Sin vibración a propósito: botones de menú que no cambian de escena (opciones, −/+ y pestañas de la tienda, volver).

**Aviso de quemado.** `Meat.SecondsToBurn` = calor que le falta a la cara apoyada ÷ calor por segundo que recibe
(infinito si no se cocina, si esa cara ya está quemada o con `TutorialManager.IsCookingPaused`). Con menos de
`burnWarningSeconds` (3 s) arranca un latido en el motor grande que se acelera (0.8 s → 0.3 s entre latidos) y se
intensifica; con varios cortes manda el más urgente. Se puede apagar con `burnWarning` en el prefab.

**Mezcla.** Cada patrón es una lista de `HapticPulse` (`low`/`high` 0..1, duración, silencio, repeticiones con caída). Lo
que suena a la vez se combina con el **máximo** por motor, no se suma. Un golpe más corto que un frame igual se siente:
cuenta si se superpone con el intervalo del frame. Solo se le escribe al control cuando cambia algún valor.

**DualSense.** El `SetMotorSpeeds` del Input System 1.19 para `DualSenseGamepadHID` **solo anda por USB** (por Bluetooth no
calcula el CRC: FIXME en el paquete) y **reescribe la barra de luz** en cada llamada (sin color fijado, la apaga).
`DualSenseOutput` arma el reporte de salida a mano: `0x02` por USB, `0x31` por Bluetooth con secuencia y CRC32 (semilla
`0xA2`); USB/Bluetooth se distingue por el `outputReportSize` del descriptor HID (48 = USB). Formato del reporte: el del
driver `hid-playstation` de Linux y SDL. Se llena con `MemoryMarshal` sobre un struct de tamaño fijo, sin código `unsafe`
(el proyecto no lo habilita). `dualSenseRumble`: `Improved` (emulación mejorada, firmware ≥ 2.24) o `Classic` (firmware de
fábrica; si un DualSense no vibra, probar esta). **No es la háptica HD de PS5**: esa es un canal de audio del control
(solo USB, plugin nativo); acá se usa la emulación de motores, que en los actuadores del DualSense igual da golpes cortos y
nítidos. Los gatillos adaptativos no se usan (todavía).

**Barra de luz** (DualSense y DualShock 4, `useLightbar`): **semáforo de strikes** de la noche (`StrikeSystem.Instance`).
`strikeColors` va de más tranquilo a peor y se indexa por **lo que falta para el máximo**, no por los strikes que se
llevan: con `maxStrikes = 3`, 0 = verde, 1 = amarillo, 2 = naranja ("te queda uno"), 3 = rojo, que además **respira**
(`limitBreathSeconds`) mientras no entra más gente. Si cambia el máximo, rojo sigue siendo el límite y naranja el último
aviso. Entre colores hay un fundido (`strikeColorFadeSeconds`). Sin `StrikeSystem` (menú, tienda) usa `lightbarIdle`
(blanco). Encima van los destellos por evento (`HapticPattern.flashSeconds`/`flashColor`; la plata destella en blanco
porque el verde es "sin strikes") y el latido rojo del aviso de quemado; si un destello se parece demasiado al color de
abajo (rojo sobre rojo) parpadea a negro (`flashContrastThreshold`). Los cambios de color solo se mandan hasta
`lightbarMaxUpdatesPerSecond` (30) veces por segundo; los motores no se limitan. Al salir queda en azul (`lightbarOnQuit`). DualShock 4 y el resto de los gamepads usan el `SetMotorSpeeds` del Input System (DS4:
`SetMotorSpeedsAndLightBarColor`, un solo comando).

#### `DayClock` — `Core/DayClock.cs` · Singleton (opcional por escena)
**Única fuente de la hora del juego.** Mapea la franja del local sobre segundos reales.

```csharp
event Action OnClosingTime;               // una sola vez, al llegar a la hora de cierre
bool  IsRunning, HasClosed, IsOpen;
float OpeningHour, ClosingHour, DayDurationSeconds;
float CurrentHour;                        // horas decimales: 6.5 = 06:30
float Normalized01;                       // 0 apertura → 1 cierre; entrada de la curva de afluencia
float RemainingRealSeconds;
string TimeLabel, HudLabel;               // "06:30" · HudLabel pasa a Loc(closedLabelKey) ("CERRADO"/"CLOSED") al cerrar
void StartDay(), StopDay();
void CloseEarly(string reason);          // salta al cierre y dispara OnClosingTime (lo usa el 3er strike)
static string FormatHour(float hour, int minuteStep = 1);
```

| Campo de inspector | `GameScene` | |
|---|---|---|
| `openingHour` / `closingHour` | `6.5` / `21` | Horas decimales |
| `dayDurationSeconds` | `300` | Partida de 5 minutos |
| `displayMinuteStep` | `5` | El HUD salta de 5 en 5 minutos de juego: a esta velocidad, mostrar cada minuto es ilegible |
| `closedLabelKey` | `hud.closed` | Clave del texto que reemplaza la hora en el HUD desde el cierre |

Corre con `Time.deltaTime`, así que **`GamePause` lo congela solo** (`timeScale = 0`) — no hay
que pausarlo a mano. Empuja el texto al HUD (`UIManager.SetDayTime`) **solo cuando cambia**, no por frame.
El reloj **no termina el día**: al llegar al cierre se detiene y avisa; quién cierra la jornada es
`CustomerSystem` (ver 3.5 y 4.5). La hora la lee también el fondo (`DayCycleBackground`, ver 3.9) para el cielo.
⚠️ Es **opcional**: una escena sin `DayClock` (el tutorial) mantiene el modo viejo de cupo fijo de clientes.

### 3.2 Parrilla y cocción

#### `GrillSystem` — `Grill/GrillSystem.cs`
```csharp
List<GridSlot> slots;  GameObject meatPrefab, coalPrefab;
bool SpawnMeat(MeatCutSO, bool rotateFootprint = false)
bool TrySpawnMeatAtPoint(MeatCutSO, Vector3, out Meat, bool rotateFootprint = false)
bool TrySpawnCoalAtPoint(CoalSO, Vector3, out Coal)   // → CoalConsumptionTracker.ReportConsumption(1)
Meat GetCookedMeat(MeatCutSO)                         // ⚠️ sin llamadores
void RemoveMeat(Meat)                                 // ⚠️ idem
void SetMeatVisualsVisible(bool)
```
`Awake` → `GridSlot.AssignGridCoordinates(slots)`. `Update` → `UpdateHeatPropagation()`:

```
reset:      slot.totalHeatReceived = slot.internalHeat
vecinos:    |dx|<=1 && |dy|<=1  → factor 0.35 (ortogonal) / 0.20 (diagonal)
columna:    |dx|<=1 && source.gridY > target.gridY && dy<=3 → factor 0.4 / dy
clamp:      AddExternalHeat → Mathf.Min(10f, ...)
```

#### `GridSlot` — `GridSlot.cs`
```csharp
ItemType acceptsType;  GameObject currentItem;  List<Coal> stackedCoals;  // MAX_COAL = 3
float internalHeat, totalHeatReceived;  int gridX, gridY;
bool IsOccupied { get; }   Meat currentMeat { get; }

void PlaceItem(GameObject), PlaceMeat(Meat), ClearSlot(), RemoveCoal(Coal)
bool CanPlaceItem(ItemType, GameObject)     // respeta GrillLayerToggle.IsItemTypeAllowed
void SetHoverPreview(bool, bool), ClearHoverPreview()
static bool TryFindPreviewPlacement(..., out List<GridSlot>, out bool isValid)  // preview: capa equivocada → bloque en rojo
static void ConfigurePlacementPreview(...)   // la llama GrillSystem (header Placement Preview)

static List<List<GridSlot>> BuildLogicalRows(IList<GridSlot>)
static void AssignGridCoordinates(IList<GridSlot>)
static bool TryFindContiguousPlacement(IList<GridSlot>, Vector2Int size, Vector3 worldPoint,
                                       ItemType, GameObject incoming, out List<GridSlot>)
static void ConfigureHeatGlow(...)
```
`Update`: quema carbones → `CalculateInternalHeat()` (pila: `×1.0`, `×0.307`, `×0.153`) → `meat.Cook(totalHeatReceived)`.
Las filas se agrupan por Y mundial (`AXIS_TOLERANCE = 0.1`); **la columna es índice de orden dentro de la fila y por `acceptsType`** — nunca X mundial.

#### `Meat : Item` — `Meat.cs`
```csharp
MeatCutSO cut;  float sideACookTime, sideBCookTime;  bool isSideA;  MeatStates state;

float SideAProgress01, SideBProgress01, CookedPercent01, ActiveSideProgress01
float HeatScale, BurnThreshold
MeatStates SideAState, SideBState, ActiveSideState
bool IsAnySideBurned, IsOnGrill, IsSideAActive, IsGridRotated

virtual void Cook(float heatFromSlot)   // no-op si TutorialManager.IsCookingPaused; 1 vez por frame
void Flip()                             // invierte cara → FlipPuff + TutorialManager.NotifyMeatFlipped
void SetCut(MeatCutSO), SetGridRotation(bool), ToggleGridRotation()
void RegisterOccupiedSlot(GridSlot), UnregisterOccupiedSlot(GridSlot), ReleaseOccupiedSlots()
void RefreshState()                     // deriva estado del calor → NotifyMeatStateChanged
```
`OnWorldPointerUp` prioriza: `TrashZone` → `MeatTransferBuffer.TryPlateMeatFromGrill` (gateado por
`TutorialManager.CheckMeatDragToBuildAllowed`) → si el punto cae sobre un plato **ya ocupado** vuelve al origen
(`BuildFoodDropZone.IsPlateOccupiedAt`, para no caer en los slots que el plato tapa) → colocación en grilla → origen.
`GameAction.Rotate` (`R` / B-○) mientras se arrastra rota el footprint. Click derecho / X-□ da vuelta la carne (`MeatClickable`). `MeatInstance : Meat` añade audio de chisporroteo.
VFX: `smokePrefab` (con `BurnSmoke`) se instancia cuando `IsAnySideBurned` pasa a `true`; `FlipPuff` (hijo,
`ParticleSystem` emitido a mano) dispara en cada `Flip()` sin importar el estado.

#### `MeatCutSO : ItemDataSO` — **`Grill/MeatType.cs`** (nombre de archivo ≠ clase)
```csharp
string cutName => itemName;   Vector2Int GrillSpace;   Vector3 visualOffset;
CookingSprites cookingSpritesA, cookingSpritesB;   float timeHeatA, timeHeatB, heatScale;
ServingMode servingMode;   BreadSO requiredBread;   bool isUnlocked;
float sellPricePlate, sellPriceSandwich;

float GetHeatScale()        // heatScale, o timeHeat*3 si es 0
float GetStateBandHeat()    // S / 6
float GetBurnThreshold()    // 5S / 6  ← tope de acumulación por cara
MeatStates GetStateForHeat(float)   // floor(heat / band), clamp 0..5
Sprite GetSpriteForState(MeatStates, bool sideA)
```

**Modelo de cocción — la escala `S` se divide en 6 bandas iguales:**

| Índice | Estado | Rango de calor acumulado |
|---|---|---|
| 0 | `Crudo` | `[0, S/6)` — entregable, pero cuesta un strike |
| 1 | `Jugoso` | `[S/6, 2S/6)` |
| 2 | `Hecho` | `[2S/6, 3S/6)` |
| 3 | `Muy_Hecho` (UI: "Bien Hecho") | `[3S/6, 4S/6)` |
| 4 | `Pasado` | `[4S/6, 5S/6)` — último punto válido |
| 5 | `Quemado` | `>= 5S/6` — irreversible; entregable, pero cuesta un strike |

Cada cara acumula por separado. Solo acumula la cara **apoyada** (`isSideA`).

#### `Coal : Item` — `Coal.cs`
```csharp
static readonly List<Coal> ActiveCoals;   // registro global (usado por CleanAshes)
CoalSO coalData;  float currentBurnTime;  CoalStates state;
float MaxBurnTime => coalData != null ? coalData.maxBurnTime : maxBurnTime (fallback 60)
float GetCurrentHeatOutput()   // 6.5 * (1 - burnTime/MaxBurnTime), solo si Encendido
void Burn(), SetVisualVisibility(bool), RegisterOccupiedSlot(GridSlot), ReleaseOccupiedSlots()
```
`enum CoalStates { Apagado, Encendido, Ceniza }` — `Apagado` pasa a `Encendido` en el primer `Burn()`.
Mientras está `Encendido` el sprite pasa por **Prendido Fase 1 → 2 → 3** según `currentBurnTime / maxBurnTime`
(`CoalSO.GetSpriteForBurn`, umbrales `_phase2At` = 1/3 y `_phase3At` = 2/3, editables en `CoalData.asset`). Las fases son
**solo visuales**: el estado sigue siendo `Encendido` y el calor no cambia (ya decae linealmente con el tiempo quemado).
`CoalSO._maxBurnTime` es el valor real (60 por defecto; la mejora `CoalBurnTime` lo sube a 200 vía `SetMaxBurnTime`).
Con carbón del stock en la mano (`StockPlacementMode.IsActive`) un carbón puesto **no se agarra** (`CanBeginHold`, hook
virtual de `Item` que sobreescriben `Coal` y `Meat`): el click sobre él apila otro. Lo mismo con una carne del stock en
la mano: la carne puesta no se agarra y el click pone la de la mano en el bloque libre más cercano.

#### `GrillLayerToggle` — `Grill/GrillLayerToggle.cs`
```csharp
enum GrillLayer { Meat, Coal }
GrillLayer CurrentLayer { get; }
static bool IsItemTypeAllowed(ItemType)   // gatea GridSlot.CanPlaceItem
void Toggle(), ShowLayer(GrillLayer), RefreshVisibility()
```
La capa inactiva queda visible con `inactiveAlpha` y colliders desactivados.
Dos entradas para `Toggle()`: el `OnWorldPointerDown` del propio botón en la escena y `ToggleGrillLayer`
(`Space` / Y-△) desde `GameManager.TryToggleGrillLayer()` (funciona también con una pieza en la mano). Ambas pasan por `ShowLayer`,
así que el icono del botón y `TutorialManager.NotifyGrillLayerChanged` quedan siempre sincronizados.

#### Mapa de calor (`GridSlot.LateUpdate`)

Cada slot de carne cuelga en runtime un hijo `HeatGlow`: `SpriteRenderer` con un **degradado radial**
generado por código (`MakeRadialGlowSprite`, 64px, 1×1 unidades), color `Lerp(heatMapLowColor,
heatMapHighColor, k)` y alpha `k × heatMapMaxAlpha × flicker`, con `k = clamp01(totalHeatReceived /
heatMapFullHeat)`. Por qué un resplandor y no un tinte del slot: la parrilla está en perspectiva y el
sprite rectangular del slot (escala 0.85×0.49, alineado a pantalla) delataba el escorzo con sus
bordes; un degradado no tiene bordes, y como es hijo del slot hereda su escala aplastada y sale como
elipse escorzada. `heatMapGlowScale` (1.6) lo hace más grande que el slot para que los vecinos se
fundan en un campo continuo. `heatMapSortingOrder = -1`: sobre el fondo `Parrilla` (-2) y **debajo de
las barras** (`Grill`, 0), así el calor se ve entre las barras como brasa. Config en `GrillSystem` →
header *Heat Map* (`[SYSTEMS].prefab`), aplicada a todos los slots vía `GridSlot.ConfigureHeatGlow`
(estática; `OnValidate` la refresca en Play). Solo `acceptsType == Meat` y solo con la capa Meat
activa. Se apaga con `showHeatMap = false`.

#### Preview de colocación (`GridSlot.SetHoverPreview`)

Ya no tiñe el sprite del slot: cada slot cuelga en runtime un hijo `PlacementPreview` (recuadro redondeado
generado por código, `SpriteDrawMode.Sliced`, escala del slot anulada para que el borde no se deforme),
`sortingOrder = 0` (sobre el mapa de calor, debajo de carne/carbón en 2), con fundido corto y respiración leve
en tiempo sin escalar. Colores cálidos: válido amarillo-verdoso, inválido rojo-naranja. Config en `GrillSystem` →
header *Placement Preview*. Los llamadores (`Meat`, `Coal`, `MeatTransferBuffer`, `CoalTransferBuffer`) usan
`GridSlot.TryFindPreviewPlacement`: con la capa equivocada (carne en modo carbón o al revés) y el puntero sobre la
parrilla, pinta en rojo el bloque donde caería en su capa. `StockPanelSlot` ya no limpia el preview por capa.

#### `CoalStackCounter` — `Grill/CoalStackCounter.cs`

Contiene también `CoalStackCounterStyle`. Feedback visual del stack de carbón: etiqueta `TextMeshPro`
(world-space) con el texto `x{N}` en la esquina **inferior derecha** del sprite de cada `GridSlot`
de tipo `Coal`.

| Aspecto | Detalle |
|---|---|
| Creación | `GrillSystem.Start()` → `SetupCoalStackCounters()` engancha un `CoalStackCounter` a cada slot con `acceptsType == ItemType.Coal` (60 en `GameScene`). No hay setup manual por slot |
| Anclaje | Hijo del slot. `rectTransform.pivot = (1,0)` + `localPosition` calculada desde `spriteRenderer.sprite.bounds` (esquina `max.x`, `min.y`) + offset configurable. Escala heredada del slot |
| Umbral | Solo visible con **2 o más** carbones apilados (`MIN_VISIBLE_COUNT = 2`). Con 1 o 0 no se muestra texto |
| Ocultamiento | También se oculta si la capa activa no es Coal (`GrillLayerToggle.IsItemTypeAllowed`) o si `GrillSystem.SetMeatVisualsVisible(false)` (`SetViewVisible`) |
| Refresco | `LateUpdate` por slot; solo reasigna texto y `SetActive` cuando el conteo o la visibilidad cambian |

**Configuración** (`GrillSystem` → header *Coal Stack Counter*, serializada en `Assets/Prefabs/[SYSTEMS].prefab`,
del que las escenas son instancias):

| Campo | Valor por defecto |
|---|---|
| `font` | `Assets/Fonts/Bungee-Regular SDF.asset` |
| `fontSize` | `4` (slot ≈ 0.52 × 0.55 unidades de mundo) |
| `textColor` | Blanco |
| `offset` | `(-0.06, 0.06)` — unidades locales hacia adentro desde la esquina inferior derecha |
| `sortingOrder` | `50` — por encima del sprite de carbón (`sortingOrder = 2`) |

**Gotcha (TMP 3.0.7)**: el `TextMeshPro` se agrega con el GameObject todavía en la raíz y **después** se
parenta al slot. Los slots pueden estar inactivos al arrancar; si se
parenta primero, el `Awake` de TMP no corre, `m_renderer` queda null y asignar `.font` tira
`NullReferenceException` en `TMPro_Private.cs:526`. Por el mismo motivo el setup va en `Start()` y no en `Awake()`.

---

### 3.3 Inventario, paneles laterales y staging

#### `CoolerSystem` — `Cooler/CoolerSystem.cs` · Singleton + DDOL
```csharp
event Action OnInventoryChanged;
event Action<ItemDataSO> OnMissingItemRequested;

int  GetCount(ItemDataSO)
IEnumerable<KeyValuePair<ItemDataSO,int>> EnumerateStock()
void Add(ItemDataSO, int = 1)          // carbón capeado a 40
void SetStockDirectly(ItemDataSO, int)
bool TryTake(ItemDataSO, int = 1)
void InformMissingItem(ItemDataSO)
static void PrepareForNewGame()        // invalida el backup estático
```
Guarda un `static stockBackup` en `OnDestroy` para sobrevivir a destrucciones inesperadas del DDOL; `SceneManagementUtils.ReturnToMainMenu()` lo limpia.

#### `SlidingPanel` — `UI/SlidingPanel.cs` · **abstracta**, base de los dos paneles laterales
Resuelve deslizamiento, gateo por vista, área de cancelación de drops y el registro global de paneles abiertos.
Los nombres de los campos serializados son los que tenía `StockPanelController` (`slidingRoot`, `panelBackground`,
`viewManager`, `openLocalX`, `closedLocalX`, `slideDuration`), así los prefabs y overrides viejos siguen resolviendo.

```csharp
bool IsOpen, IsAnimating, CanBeginDrag;           // CanBeginDrag = IsOpen && !animando
static bool AnyPanelOpen;                         // OpenPanels.Count > 0
static event Action<bool> OnAnyPanelOpenChanged;  // dispara cada vez que un panel entra o sale del registro
static bool IsAreaCoveredByOpenPanel(Bounds)      // solapamiento XY contra el fondo de cada panel en su posición ABIERTA
bool IsPointOverPanel(Vector3), SetViewManager(ViewManager)
void Toggle(), Open(), Close(bool instant = false)

// hooks para las subclases
protected virtual void OnPanelStarted(), OnEnteredGrillView(), OnPanelClosing(), OnPanelOpened()
protected virtual bool CanOpen()                  // false rechaza Open() (lo usa el tutorial)
protected virtual void ValidateReferences()       // el hijo llama base.ValidateReferences()
```

- `Start()`: activa `slidingRoot`, `OnPanelStarted()`, `Close(true)`. Arranca **cerrado** porque `ViewManager.Show(Grill)`
  inicial no dispara `OnViewChanged`.
- `Open()` → `CanOpen()` → `SetOpenState(true)` → deslizar → **`AudioManager.PlayTableSlide()`** → `OnPanelOpened()`.
  El sonido va acá y no en `GameManager` porque la pestaña lateral también abre el panel.
- La corrutina de deslizamiento usa **`Time.unscaledDeltaTime`** (la pausa pone `timeScale = 0`).
- Los estáticos (`OpenPanels`, `OnAnyPanelOpenChanged`) se limpian con `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`
  por si el Editor entra a Play sin domain reload.
- `IsAreaCoveredByOpenPanel` mide el panel **en su posición final abierta** (`GetOffsetToOpenPosition`), así la respuesta
  no depende de que el deslizamiento haya terminado. Lo consume `CustomerView` (ver 3.5).

#### `StockPanelController : SlidingPanel` — `UI/StockPanel/StockPanelController.cs` · Singleton
Panel izquierdo de stock. Reemplaza a la Cooler View. Vive anidado en `Prefabs/GrillView.prefab` como instancia de
`Prefabs/UI/StockPanel.prefab`.

```csharp
static StockPanelController Instance;
GrillSystem Grill; MeatTransferBuffer MeatBuffer; CoalTransferBuffer CoalBuffer;   // para StockPlacementMode
StockPlacementMode Placement;   // serializado; vacío = GetComponent / AddComponent en el mismo GameObject (Awake)
void RefreshSlots()
// hooks: OnPanelStarted → RefreshSlots · OnEnteredGrillView → RefreshSlots · OnPanelClosing → Placement.Disarm
//        OnPanelOpened → TutorialManager.NotifyStockPanelOpened · CanOpen → TutorialManager.CheckStockPanelOpenAllowed
```

- **No duplica stock**: se suscribe a `CoolerSystem.OnInventoryChanged` y repinta. Las cantidades salen siempre de `GetCount`.
- **Orden de slots determinista**: `FoodCatalogSO.GetAllCuts()` filtrado por `stock > 0`, después los cortes con stock que no estén en el catálogo (ordenados por `itemName` — así aparece `ChorizoTutorial`), y el carbón **siempre último y siempre visible**, gris cuando está en 0. Nunca usar `EnumerateStock()` directo: el orden del `Dictionary` no es determinista.
- Layout de grilla manual (`columns`, `cellSpacing`, `firstCellLocalOffset`), slots pooleados, sin scroll.
- Un refresh que cambia el ítem de la celda de lo que está en la mano (p. ej. se terminó ese corte) lo suelta solo
  (`StockPlacementMode.StillArmed`): ya no hay refresh diferido.
- `GameManager` lo abre con `Q` solo si ya está abierto o `TutorialManager.CheckStockPanelOpenAllowed()`.

#### `StockPanelSlot` — `UI/StockPanel/StockPanelSlot.cs`
Una celda = una variedad. `Bind(ItemDataSO, count, owner)`, `SetSortingOrder(int)`, `IconRenderer`. `FitIconToSlot()`
escala el ícono por `sprite.bounds`. **No se arrastra**: es un interruptor de `StockPlacementMode` para carne y carbón
(click = su ítem en la mano, otro click = soltarlo; mientras está en la mano el ícono late, `iconArmedPulse`). Tomar
otra celda devuelve a la suya lo que hubiera en la mano. Antes de `Arm` valida panel (`CanBeginDrag`), stock > 0 y
`TutorialManager.CheckStockDragAllowed(item)`.

#### `StockPlacementMode` — `UI/StockPanel/StockPlacementMode.cs`
Stock "en la mano" (antes `CoalPlacementMode`, mismo `.meta`). Vive junto a `StockPanelController` (que lo crea si falta y
lo suelta al cerrar el panel). El componente queda **apagado** mientras no hay nada seleccionado (sin `Update` ocioso).

```csharp
static bool IsActive;                       // lo leen Coal/Meat.CanBeginHold, MeatClickable y GamepadNavigator
static bool IsCoalActive, IsMeatActive;
static MeatCutSO HeldCut; static bool HeldCutRotated;   // footprint para los bloques del gamepad
bool IsArmed; StockPanelSlot SourceCell;
void Arm(ItemDataSO, StockPanelSlot)        // carbón o carne; la celda ya validó stock, panel y tutorial
void Disarm(bool animateReturn)             // sin tocar el stock; con animación la pieza vuelve volando a la celda
```

- `Arm`: pasa la parrilla a la capa del ítem con `GrillLayerToggle.Current.Toggle()` (mismo camino que el botón: gate del
  tutorial, ícono, eco). Oculta el cursor (`InputManager.SetPointerIconHidden(true)`), muestra la pieza y vibra
  `PieceGrabbed`; con carne además señal `PieceGrabbed` (`Target` = la pieza del puntero, para el cartel de rotar).
- Click (`InputManager.PrimaryPressed`, después del dispatcher): si lo apretado es una celda del panel, ya resolvió ella;
  sobre el panel, nada; si lo apretado es nada / `GridSlot` / una pieza de esa capa (`Coal` o `Meat`, que no se agarran)
  **y** el punto cae sobre la parrilla de esa capa (`GridSlot.IsOverSlotsOfType`), pone la pieza: `TryTake` →
  `TrySpawnCoalAtPoint` / `TrySpawnMeatAtPoint` (rollback si falla) → `PlayDropSettle` desde la pieza del puntero.
  - **Carbón**: eco en el hueco, aplastado, señales `CoalDraggedToGrill` / `CoalPlacedOnGrill`, y **sigue en la mano**.
  - **Carne**: **una sola unidad** — se suelta sola (`Disarm(false)`, sin vuelta: ya está en la parrilla) y después
    señales `MeatDraggedToGrill` / `MeatPlacedOnGrill`. Para otra hay que volver a la celda.
  - Si no entra: sacudida rojiza + `ActionRefused`, la pieza sigue en la mano. Cualquier otro objeto apretado (plato,
    cliente, toppings…) hace lo suyo y la pieza se suelta. El gate de la parrilla es necesario:
    `TryFindContiguousPlacement` busca el hueco libre más cercano **sin límite de distancia**, así que sin él un click
    en un cliente ponía la pieza.
- `GameAction.Rotate` (R / B) rota el footprint de la carne en la mano (cortes con `CanRotate`): la pieza gira
  `rotatedAngleZ`, el preview se rehace, `PieceRotated` (vibración y señal). R sigue disparando también `CleanAshes`.
- Se suelta solo: click derecho / X-□ (que no da vuelta la carne de abajo: `MeatClickable` lo ignora con algo en la
  mano), stock en 0, salir de la capa de la pieza, la celda pasa a otro ítem, `GamePause.OnPaused` (sin animación), `OnDisable`.
- Pieza del puntero: un `SpriteRenderer` reusado (`StockPlacementGhost`, `sortingOrder` 6000, escala del prefab que se
  va a spawnear) con pop de entrada, vaivén y balanceo, aplastado al poner y sacudida al rechazar; tiempo sin escalar.
  Preview con `CoalTransferBuffer.UpdateCoalHolderHover` / `MeatTransferBuffer.UpdateMeatHolderHover` solo sobre la
  parrilla de su capa, rehecho al mover el puntero, al rotar o cada `previewRefreshSeconds`.

#### `StockPanelTab` — `UI/StockPanel/StockPanelTab.cs`
Pestaña lateral con `BoxCollider2D` + `OnWorldPointerDown` → `controller.Toggle()`.

#### `ToppingsPanelController : SlidingPanel` — `UI/ToppingsPanel/ToppingsPanelController.cs` · Singleton
Panel derecho (espejo del StockPanel, arriba a la derecha). Reemplaza al `FoodItemsContainer` de la Build View.
**No es data-driven**: hospeda los GameObjects reales de panes, guarniciones y frascos, que conservan su propia
lógica (`BuildDraggableFoodItem`, `ToppingDraggable`). Solo aporta deslizamiento, layout en grilla
(`itemsParent`, `columns`, `cellSpacing`, `firstCellLocalOffset`, `itemSortingOrder = 100` para quedar sobre el
fondo del panel) y `OnPanelClosing` → `ToppingDraggable.CancelDrag()` de cada frasco. `autoLayoutItems` apagado
respeta las posiciones puestas a mano. Casillas de fondo: `slotsParent` (hermano de `itemsParent`, mismo origen)
con un `SpriteRenderer` sliced `HUD Casilla` (orden 99) por item; `LayoutItems` alinea el hijo i al item i. Misma
grilla que el StockPanel (4 col, paso 1.05×1.15) y mismo sprite que `StockPanelSlot.prefab`.
No tiene prefab: vive como override de instancia en `GameScene`.
`GameManager` lo abre con `T`.

#### `MeatTransferBuffer` — `Core/MeatTransferBuffer.cs` (1145 líneas, el archivo más grande)
Staging de cortes **fuera de la parrilla, dentro de `GrillView`**. Dos destinos vivos + una cola legado:

```
Plato   (plateMeatCuts / plateMeatVisuals)  — cortes montados en BuildStationSystem. Entran desde la parrilla
                                              (TryPlateMeatFromGrill) o desde la bandeja (TryPlateFromTrayById)
Bandeja (trayCuts / trayVisuals, anchor MeatTray) — cortes que salieron del plato por undo o por arrastre.
                                              Vuelven al plato o a la parrilla conservando la cocción
ToGrill → MeatHolder                        — LEGADO de la Cooler View. Nadie lo alimenta
```

`BufferedMeatData` (POCO privado): `cut`, `sideACookTime`, `sideBCookTime`, `isSideA`, `state`, `isGridRotated`;
`FromMeat`, `FromCut`, `ApplyTo(Meat, rotate)`.

```csharp
// Parrilla → Plato
bool TryPlateMeatFromGrill(Meat, Vector3)             // TryAcceptMeatAt → destruye el Meat → AdoptVisualIntoPlate → Push(AddMeatUndoAction)
// Bandeja → Plato / Parrilla
bool TryPlateFromTrayById(int entryId, Vector3)       // TryAcceptMeatAt → recicla el visual → Push(AddMeatUndoAction)
bool TryDropFromTrayById(int entryId, Vector3, bool rotateFootprint)   // TrySpawnMeatAtPoint + ApplyTo
// Plato → Bandeja / Parrilla
bool TryReturnPlateMeatToTray(GameObject plateVisual = null)          // undo (AddMeatUndoAction) y drag de solo-carne; null = último
bool TryReturnPlateMeatToGrill(GameObject plateVisual, Vector3[, bool rotateFootprint])  // solo si hay hueco libre; sin bool usa la rotación del corte
bool TryGetPlateMeatInfo(GameObject plateVisual, out MeatCutSO, out bool isGridRotated)  // para el preview de slots del drag de solo-carne
bool IsOverMeatTray(Vector3)                          // mide SOLO el subárbol del anchor MeatTray
// Visuales del plato (los 3 los llama GameManager)
void ClearPlateMeatVisuals(), SetPlateMeatTints(List<Color>), ClearPlateMeatTints()
void SetPlateMeatVisualsVisible(bool), UpdatePlateMeatSprite(Sprite)
bool TryCaptureLastPlateMeatVisual(out GameObject, out Sprite, out Vector3, out Vector3)  // undo del pan
void RestorePlateMeatVisual(GameObject, Sprite, Vector3, Vector3)                          // undo del pan
// Legado (Cooler View) — sin llamadores salvo el hover preview del StockPanel
void EnqueueToGrill(MeatCutSO), EnqueueToGrillAtPoint(...), MoveToMeatHolder()
bool TryDropFromMeatHolder[ById](..., bool rotateFootprint)
void UpdateMeatHolderHover(MeatCutSO, Vector3, bool), ClearMeatHolderHover(), RefreshVisuals()
```

`AdoptVisualIntoPlate(entry, visual, punto)` es **el único lugar que crea visuales de carne en el plato**: instancia
`visualPrefab` (o recicla el de la bandeja), lo deja en mundo con `fixedWorldScale`, sprite del estado, `sortingOrder`
= `plateMeatSortingBase (400) + índice`, destruye cualquier `ToBuildDraggableMeat` y agrega `PlateDeliveryDraggable` (cuyo `Awake` recalca el collider sobre la silueta del corte recién asignado — el sprite se pone **antes** del `AddComponent`, y ese orden importa; ver nota 33).
El `punto` que recibe **es el del drop**: la carne queda donde el jugador la soltó dentro del plato (libre, sin
anclaje). Hubo un anclaje fijo (`meatAnchorOffset`) durante unas horas el 2026-09-21 y se descartó: clavaba la carne.
Anclas por nombre si faltan en el inspector: `ToBuild` y **`MeatTray`** bajo `GrillView` (`MeatTray` es el viejo
`MeatHolder` de la Cooler View, renombrado). `IsOverMeatTray` mide solo el subárbol del anchor porque su padre es el
root de `GrillView` y medirlo entero tragaba media parrilla.

#### `ToBuildDraggableMeat` — `Core/ToBuildDraggableMeat.cs`
Draggable de los cortes de la **bandeja** (el nombre es histórico). `Setup(cut, buffer, entryId, rotated)`.
`OnWorldPointerUp` → `TryPlateFromTrayById` y, si falla, `TryDropFromTrayById`; si ambos fallan vuelve a la bandeja.
`R` rota el footprint. Se suscribe a `GamePause.OnPaused` al agarrar. Su collider lo recalca `SpriteColliderFitter.Fit` sobre la silueta del corte en `Awake` y en cada `Setup` (el sprite cambia con el estado de cocción y los visuales se reciclan entre entradas de la bandeja) — ver nota 33.

#### `CoalTransferBuffer` — `CoalTransferBuffer.cs`
Dos colas (`ToGrill` → `CoalHolder`) heredadas de la Cooler View: `EnqueueToGrill[AtPoint]`, `MoveToCoalHolder()`,
`TryDropFromCoalHolderById(int, Vector3)`, `UpdateCoalHolderHover`, `ClearCoalHolderHover`, `RefreshVisuals`.
Hoy solo se usa el **hover preview** desde `StockPlacementMode`; el carbón va del panel a la grilla sin pasar por acá.

---

### 3.4 Armado y entrega

#### `BuildStationSystem` — `Core/BuildStationSystem.cs`
```csharp
struct CutSideStates { MeatStates sideA, sideB; bool IsBurned, IsRaw; }

event Action OnAssemblyChanged, OnAssemblyCleared;
IReadOnlyList<MeatCutSO>     AssembledCuts
IReadOnlyList<MeatStates>    AssembledCutStates
IReadOnlyList<CutSideStates> AssembledCutSideStates
BreadSO AssembledBread;  IReadOnlyList<SideSO> AssembledSides;  IReadOnlyList<ToppingSO> AssembledToppings
bool HasAnyCut, HasBread

void AddCut(MeatCutSO, MeatStates state, MeatStates sideA, MeatStates sideB)
void RemoveLastCut(), RemoveCutAt(int), SetBread(BreadSO), AddSide(SideSO), AddTopping(ToppingSO)
void RemoveLastSide(SideSO), RemoveLastTopping(ToppingSO)   // usados por el undo
void ClearAssembly()
PlatedDish TryBuildPlatedDish(out string reason)
Sandwich   TryBuildSandwich(out string reason)
ProductVariantSO TryResolveVariant()
```

#### `BuildFoodDropZone` — `Build/BuildFoodDropZone.cs`
Zona del plato (collider en `GrillView/Plato`). Registro estático `ActiveZones` + APIs estáticas:
`TryAcceptAt(punto, BuildDraggableFoodItem)`, `TryAcceptMeatAt(punto, cut, state, A, B)`,
`IsPlateOccupiedAt(punto)`, **`IsOverPlateAt(punto)`** (cualquier zona, con o sin carne), `ClearActivePlateVisuals()`,
`SetActivePlateVisualsVisible(bool)`, `CollectActivePlateVisuals(List<Transform>)`, **`CollectActivePlateBodies(List<Transform>)`** (sprite del plato de cada
zona con carne montada), `Zones` (lectura). De instancia: `SpawnPlateVisual(Sprite, PlateVisualKind)`,
`RemoveLastPlateVisual()`, **`PlateBody`** / **`HasLoadedPlate`** / **`ContainsPoint(punto)`** (para el agarre por el
plato desde `PlateDeliveryDraggable`).

`plateRenderer` (inspector, o el `SpriteRenderer` del propio objeto si falta) es **el sprite del plato en sí**. En
`GameScene`/`TutorialScene` es el mismo GameObject `Plato` que tiene la zona: al arrastrar el plato se mueve el
objeto entero (sprite + collider de la zona). Es seguro porque hay un solo mouse: mientras dura el arrastre nadie
puede soltar nada sobre la zona, y `RestorePositions` la devuelve al soltar.

⚠️ **El plato admite un solo corte** (desde `45f2d74`, 2026-09-09): `TryAcceptMeatAt` devuelve `false` si
`HasAnyCut`, y el corte sobrante vuelve a su origen. `IsPlateOccupiedAt` existe para que `Meat.OnWorldPointerUp` no
deje caer ese corte en los slots de la grilla que el plato tapa. Las listas `AssembledCuts` siguen siendo listas
(el evaluador itera), pero en la práctica tienen 0 o 1 elemento.

**Layout del plato** (desde 2026-09-21). Antes los visuales de sides/toppings salían del centro del plato en fila
(`plateVisualWorldSpacing/Direction`), a escala fija `0.12` y con `sortingOrder 500`: el primero caía justo sobre
la carne (400) y la tapaba. Ahora la zona es dueña de la composición:

| Campo (header *Plate Layout*) | Valor en `GameScene` | Qué hace |
|---|---|---|
| *(la carne no tiene slot)* | — | El corte queda **donde se soltó** dentro del plato (parrilla → plato y bandeja → plato). Es libre |
| `sideRowY` | `0.3` | Altura de la fila de guarniciones (centrada en X) |
| `sideVisualSize` | `0.9` | Tamaño objetivo de cada guarnición |
| `toppingRowY` | `-0.55` | Altura de la fila de toppings (frascos), al frente, más chicos |
| `toppingVisualSize` | `0.55` | Tamaño objetivo de cada topping |
| `itemSpacing` / `minItemSpacing` | `0.85` / `0.45` | Paso entre centros de vecinos (fracción del tamaño) y el mínimo al que se juntan si la fila no entra |
| `plateEdgeMargin` | `0.1` | Margen hasta el borde del plato (óvalo inscripto en el collider) |
| `sideTopSortingOrder` | `390` | Base de sides/toppings (+ índice). **Debajo** de `plateMeatSortingBase` (400): nunca tapan al corte |

- Todos los offsets son **unidades de mundo desde el centro de la zona**: el transform de `Plato` está escalado a
  ~0.22, así que los visuales se crean sin padre (como siempre) y los offsets locales serían ilegibles.
- Cada visual guarda su `PlateVisualKind` (`Side` / `Topping`). Desde 2026-09-27 no hay slots fijos: `LayoutRow` acomoda
  todos los del tipo **centrados en su fila**, en orden de llegada, y se vuelve a llamar en cada alta y en cada undo
  (`RemoveLastPlateVisual`, que sigue sacando el último sin mirar el tipo). Si la fila no entra en el ancho del plato a
  esa altura (`RowWidthAt`), primero se juntan hasta `minItemSpacing` y después se achican. Antes los que sobraban de
  los slots seguían en diagonal hacia la derecha y se salían del plato.
- La escala se normaliza con `FitScale`: `targetSize / sqrt(ancho × alto)` del sprite. Se usa la **media geométrica**
  y no el lado mayor porque las papas (sprite apaisado 26×16) quedaban enanas al lado de un bol cuadrado.
- El sprite de un side en el plato sale de `SideSO.plateSprite` (porción servida, sin bowl); si está vacío se usa el
  sprite del ítem del panel. Desde 2026-10-24 los tres sides lo tienen (`ensalada_plato.png`,
  `ensaladahuevo_plato.png`, `papas_plato.png`). El panel y el globo del pedido (`sideSprite`) siguen mostrando el bowl.
- `OnDrawGizmosSelected` dibuja el ancho utilizable de la fila de sides (amarillo) y de toppings (verde) en la Scene view
  para ajustar sin entrar en Play.
- `SampleScene` conserva las claves viejas serializadas (`plateVisualWorldSpacing`…); Unity las ignora y toman
  los defaults del script, que coinciden con los valores de `GameScene`.

#### `PlateDeliveryDraggable` — `Build/PlateDeliveryDraggable.cs`

Arrastre de lo que hay sobre el plato, con **dos gestos según qué cae bajo el click** (`DragMode`):

- **`WholePlate`** — agarrar **el plato** (cualquier parte que no sea la carne): se lleva el plato servido entero hasta
  un cliente. **Es la única vía de entrega**; termina en `GameManager.TryDeliverToCustomer`.
- **`MeatOnly`** — agarrar **la carne**: se mueve solo la carne. Dentro del plato se reposiciona (es libre); sobre la
  bandeja → `TryReturnPlateMeatToTray`; sobre un hueco libre de la grilla → `TryReturnPlateMeatToGrill` (con el preview
  verde/rojo de slots de `UpdateMeatHolderHover`, `R` rota el footprint); sobre un cliente o en cualquier otro lado
  vuelve a donde estaba. **La carne sola nunca entrega.** Gate `TutorialManager.CheckPlateMeatDragAllowed`: con el
  tutorial activo este modo se apaga y agarrar la carne lleva el plato entero (los pasos de entrega siguen valiendo).

```csharp
public void RefreshCollider()   // recalca el collider sobre la silueta del sprite actual (SpriteColliderFitter)
// resto: Update (pick + drag + drop) + helpers estáticos
```

| Aspecto | Detalle |
|---|---|
| Creación | **Cero setup de escena.** `MeatTransferBuffer.AdoptVisualIntoPlate` lo hace `AddComponent` sobre cada visual de carne que entra al plato |
| **Agarre (pick)** | **No usa `OnWorldPointerDown`/`Drag`/`Up`.** El pick se resuelve en `Update` (con `InputManager.PrimaryPressed` y `PointerPosition`): `PickUnderPointer(out mode)` recorre las instancias, proyecta el mouse sobre el plano z de **cada candidato** (`GetMouseWorldPos`) y prueba `selfCollider.OverlapPoint`. Gana el de `sortingOrder` más alto → `MeatOnly` (o `WholePlate` si el tutorial lo veta). Si ninguna carne está bajo el mouse, `PickPlateBodyUnderPointer()` prueba **el plato en sí** (`BuildFoodDropZone.Zones` con `HasLoadedPlate` + `ContainsPoint`, proyectando al z del plato) → `WholePlate`, conduce la primera carne viva. Chequea `GamePause.IsPaused`. Ver nota 22 |
| Qué se arrastra | `WholePlate`: el plato **completo como bloque**: el sprite del plato (`BuildFoodDropZone.CollectActivePlateBodies`) + todas las instancias de `PlateDeliveryDraggable` + los visuales de sides/toppings (`CollectActivePlateVisuals`) + las salpicaduras de salsa sobre el plato (`ToppingDraggable.CollectPlateSplatters`). El plato conserva su orden relativo: `0 + 5000` queda debajo de sides (`390 + 5000`) y carne (`400 + 5000`). `MeatOnly`: solo el `transform` de la instancia agarrada |
| Estado del arrastre | `static`: la instancia que conduce (`activeDragger`), el modo (`activeMode`), el frame del último pick y las posiciones + `sortingOrder` de origen de cada visual. El `sortingOrder` sube `+5000` mientras dura y se restaura al soltar. `MeatOnly` guarda además el `MeatTransferBuffer` y `cut` + rotación (`TryGetPlateMeatInfo`) para el preview |
| Gate de paneles | Si el punto cae sobre un `SlidingPanel` abierto (`StockPanelController` / `ToppingsPanelController` → `IsPointOverPanel`) el pick devuelve `null`: el click es del panel |
| Al agarrar | `GamePause.OnPaused += CancelDrag`. Solo `WholePlate`: `CustomerView.SetDeliveryDragActive(true)` (los clientes tapados por paneles vuelven a ser detectables) y `TutorialManager.NotifyDeliverySelectionBegun()`. Solo `MeatOnly`: arranca el preview de slots |
| Hover de cliente | `Physics2D.OverlapPointNonAlloc` sobre un buffer estático de 16 (sin GC por frame) → `GetComponentInParent<CustomerView>()` → `CustomerSystem.SetDeliveryDragHover(view)` |
| Drop sobre cliente | `TryDeliverToCustomer`. `RestorePositions` corre **siempre**: si devuelve `false`, cada visual vuelve a su posición sobre el plato y **un rechazo del cliente deja el plato intacto** (los clientes pueden pisar slots de la parrilla; sin ese gate la carne rechazada volvía a cocinarse); si devuelve `true`, la comida ya fue destruida (Destroy diferido) y lo que vuelve al mostrador es el plato vacío |
| Drop al vacío (`WholePlate`) | El plato vuelve **intacto** al mostrador, con la carne donde estaba. Arrastrar el plato nunca saca la carne: para eso está el modo `MeatOnly`, el undo (→ bandeja) o la tecla `C` |
| Drop (`MeatOnly`) | `EndMeatOnlyDrag`: limpia el preview; si el punto cae sobre el plato (`BuildFoodDropZone.IsOverPlateAt`) la carne **queda donde se soltó**; si no, primero `RestorePositions` y recién después, **solo si no hay un cliente bajo el mouse**, `IsOverMeatTray` → `TryReturnPlateMeatToTray`, si no `TryReturnPlateMeatToGrill(visual, punto, rotación)`. Si falla, ya está de vuelta en el plato. El gate del cliente evita que el corte se cocine bajo un cliente parado sobre la grilla |
| Cancelación | `OnDisable`/`OnDestroy` del visual que conduce llaman `CancelDrag()`: restauran posiciones y `sortingOrder` sin intentar el drop |
| Collider | `SpriteColliderFitter.Fit(gameObject, selfRenderer, GrabPadding = 0.04)`: un `PolygonCollider2D` calcado sobre la **silueta del corte**, no una caja. Se re-mide en `Awake` y cada vez que el pan cambia sprite/escala/rotación del visual (`MeatTransferBuffer.UpdatePlateMeatSprite` y `RestorePlateMeatVisual` llaman a `RefreshCollider()`). Ver nota 33 |

La salsa del plato (`SauceDecal`, uno por arrastre de frasco, creados por `ToppingDraggable`) viaja con él
(`ToppingDraggable.CollectPlateSplatters`: la raíz del charco es el centro de la loza, filtra con
`BuildFoodDropZone.IsOnPlateSurface`): desde 2026-10-24 es el único visual de la salsa (ya no se agrega el sprite del
frasco al plato). Todo se limpia con `ToppingDraggable.ClearAllSplatters()` en la entrega.

**Verter (desde 2026-10-24; pixel art desde 2026-11-02).** Los frascos son botellas squeeze (`chimi_botella.png`,
`criolla_botella.png`) que giran 180° en la `PouringZone`; `PouringOrigin` va en la punta del pico. La botella se aprieta
a pulsos mientras vierte (`squeezeAmount`); la barra de salsa compensa esa escala. Todo lo de la salsa es pixel art a
`saucePixelSize` (0.02 ≈ 2 px de pantalla a 1080p) sobre una misma grilla de mundo, con la paleta de cada frasco
(`SaucePalette`: `sauceOutlineColor` / `Shadow` / `sauceColor` / `Light` / `Highlight`, sacados de los sprites viejos de
`Sprites/Salpicaduras/`; alfa 0 = derivado de `sauceColor`) y los trocitos de `sauceChunkColors` (criolla: cebolla y
morrón; chimi: hierbas, ajo y ají).

| Pieza | Detalle |
|---|---|
| Chorro (`SauceStreamFX`, sorting 5998) | La forma la sigue calculando `ToppingDraggable.UpdateSauceThread` (caída que acelera, arqueo al mover, vaivén); el FX la dibuja **fila por fila** en una textura que sigue al chorro: contorno a los costados, luz a la izquierda, sombra a la derecha. Se afina al acelerar (mismo caudal, más rápido), late con los apretones de la botella (bajan a la velocidad de la caída) con un brillo que baja con cada uno, y lleva trocitos de 1 px (`streamChunkRate`). Donde toca el plato el pie se abre y salta una corona de pixeles a 14 fps. Al cortar la vertida (`Release`) la cola se suelta de la boca, se estrangula en gotas y lo que quedaba en el aire **llega al plato** y se suma al charco (si todavía no había tocado, cae derecho y arma el charco igual). Las gotitas (`landingSplashCount` al tocar, `dropletChance` por tic) vuelan en arco y mojan el charco donde caen, siempre dentro de la loza |
| Charco (`SauceDecal`, sorting `splatterSortingOrder` + n) | Grilla que cubre la loza (`TryGetNearestPlateSurface`); la salsa no la pasa. Es un **campo de alturas**: el chorro deja `pourVolumeRate` por segundo en una campana (en línea entre frames, sin huecos) y la salsa se escurre hacia sus vecinas mientras el desnivel supere `sauceThickness` (vecinos, diagonales y saltos de caballo, así sale redondo; en vertical aguanta más por la perspectiva, así sale ovalado). Quieto se junta un charco que crece (~0.35 de radio tras 1 s); moviendo el frasco queda un cordón más fino cuanto más rápido. Solo se simula donde la salsa se mueve y se duerme al asentarse. Lo mojado no se seca (bordes estables) y el borde se ondula con ruido suave |
| Dibujo del charco | Luz de arriba a la izquierda como los sprites viejos: borde de arriba claro, contorno abajo y a la derecha, panza oscura sobre el contorno, relieve donde se encima salsa, un reflejo corto arriba a la izquierda y brillos sueltos, sombrita sobre el plato (1 px bajo el borde) y halo de aceite/jugo (`sauceHaloColor`, 1 px por fuera). Trocitos fijos por celda (`puddleChunkDensity`): no se mueven cuando el charco crece. Ondas claras salen del impacto mientras se vierte quieto (`rippleInterval`) |
| Varias vertidas | Un charco por arrastre (el undo de esa vertida lo saca entero). El arrastre siguiente del mismo frasco **arranca con la salsa del anterior** (`TryInherit`) y lo esconde, así la salsa nueva se junta con la vieja sin dos contornos; `RemoveSplattersFrom` vuelve a mostrar el anterior. Cada charco nuevo va un sorting más arriba: la salsa que cae después queda encima de la otra |

`splatterSpread` / `puddleStartSpread` / `puddleGrowTime` / `splatterSize` siguen reservando el charco al acercar el
impacto al borde del plato (no cambió dónde cae la salsa); el aro abraza el más grande entre ese y el charco dibujado.

**Barra de salsa.** Pixel art procedural (`CreateSauceBar`): marco de madera con la paleta de `Barra Coccion v4`,
`barWidthPixels` (44) de ancho y `barPixelSize` (0.12 = un pixel del arte del frasco). El relleno avanza de a pixel
entero y cambia por tramos: verde ≥ `barHighThreshold` (0.6), amarillo ≥ `barLowThreshold` (0.3), rojo debajo.
Mientras vierte se agranda a `barPouringScale` (3×) con rebote (`FeelEase.OutBack`, `barGrowDuration` / `barShrinkDuration`,
tiempo sin escala) creciendo hacia arriba; `LateUpdate` solo trabaja durante esa animación.

#### `SpriteColliderFitter` — `Build/SpriteColliderFitter.cs` · **static**
Ajusta el `Collider2D` de un visual a la **silueta real del sprite que está mostrando**.

```csharp
static Collider2D Fit(GameObject go, SpriteRenderer renderer, float padding = 0f)
```

Existe porque los visuales de carne salen todos del **mismo prefab genérico** (`StockPrefab`: `Transform` +
`SpriteRenderer` vacío, **sin collider**) y el sprite del corte se les asigna después. Como **todos los cortes se dibujan sobre un
lienzo de 100x100 px**, `sprite.bounds` da `1x1` para cualquiera de ellos: el chorizo ocupa 84x53 px de ese lienzo,
el vacío 92x59, el paty 82x87 y el choripan 70x90. Medir el collider así daba **la misma caja para todos** y, en el
plato, donde además llevaba un `* 1.2f` de margen, la caja del corte tapaba el plato de alrededor: al querer
levantar el plato se levantaba la carne.

| Paso | Detalle |
|---|---|
| Contorno | `sprite.GetPhysicsShapeCount()` / `GetPhysicsShape(i, ...)`. Los PNG de cortes se importan con `spriteGenerateFallbackPhysicsShape: 1`, así que Unity genera el contorno por alfa sin dibujar nada a mano (14-19 puntos por corte) |
| Resultado | Un `PolygonCollider2D` (se crea si falta) con un path por shape válido. **El collider no viene del prefab: lo construye el fitter en runtime.** Si encuentra una `BoxCollider2D` (la dejó un fallback anterior) la **apaga**, no la destruye |
| `padding` | Margen de agarre en **unidades locales del sprite** (100 px = 1 unidad). Empuja cada punto desde el centro del **contorno**, no del lienzo, para no deformar cortes dibujados descentrados. `PlateDeliveryDraggable` y `ToBuildDraggableMeat` usan `0.04` |
| `flipX` / `flipY` | El `SpriteRenderer` espeja el **dibujo** pero no el physics shape: el fitter lo espeja a mano alrededor del centro del sprite (y reinvierte el sentido del path si el espejo fue en un solo eje). Sin esto la cara B de un corte queda con el collider de la cara A |
| Fallback | Sin sprite o sin physics shape: `BoxCollider2D` de `sprite.bounds` (comportamiento viejo, sin el `1.2`), **creada en el momento** si el objeto no tenía, y apaga el polígono viejo si lo había |

Tamaños resultantes en el plato (visual escalado a `fixedWorldScale = 0.5`, con el `padding` de `0.04`), contra la
caja anterior de **0.60 x 0.60 para todos**: chorizo `0.48 x 0.32`, vacío `0.52 x 0.36`, paty `0.47 x 0.49`,
choripan `0.41 x 0.51`. Ver nota 33.

#### `CookingDeliveryEvaluator` — `Food/CookingDeliveryEvaluator.cs` · **static**
Núcleo de la economía. Constantes: `ReducedPriceMultiplier = 0.5`, `TipPercentOfPrice = 0.2`, `MinimumPerfectTip = 1`.

```csharp
struct CutResult          { int worstOffset; float price; bool tipEligible; }
struct DeliveryValidation { int rawCount, burnedCount; List<int> rawIndices, burnedIndices; bool CausesStrike; }
struct ExtrasResult       { int offset; List<ToppingSO> missingToppings, extraToppings; bool extraBread; bool HasIssues; }

static DeliveryValidation Validate(IReadOnlyList<CutSideStates>,
                                   IReadOnlyList<MeatCutSO>, Func<MeatCutSO,bool> isCookingExempt)
static CutResult EvaluateCut(MeatStates sideA, MeatStates sideB, MeatStates requested, float basePrice)
static float  ApplyReducedPrice(float price)                                   // floor(price × 0.5)
static ExtrasResult EvaluateExtras(requestedToppings, assembledToppings, bool breadRequested, bool breadAssembled)
static string BuildExtrasMessage(ExtrasResult)                                 // "Falta X · Sobra Y · Sobra el pan" | null
static float  CalculateTip(float basePrice, float patience01)                  // ⚠️ CÓDIGO MUERTO — nadie lo llama
static string BuildBadCookingMessage(int rawCount, int burnedCount)
static DeliveryFeedbackEvaluation EvaluateDeliveryFeedback(Customer, float basePrice,
                                                           int worstOffset, float tipMultiplier = 1f)
```

**Cocción.** `worstOffset = max(|A−pedido|, |B−pedido|)` por corte decide el pago (`EvaluateCut`):

| `worstOffset` | Pago | Propina |
|---|---|---|
| `0` | 100 % | ✅ (según tipo de cliente y paciencia) |
| `1` | 100 % | ✅ solo con paciencia `>= 30 %` |
| `>= 2` | `floor(base × 0.5)` | ❌ |

**Extras (toppings, guarniciones y pan).** `EvaluateExtras` compara pedido vs. armado **como conjuntos**, toppings y
guarniciones por separado (verter dos veces la misma salsa no es error), y detecta pan de más (pidieron al plato y
hay pan). Como un sándwich nunca pide extras, cualquier salsa o guarnición puesta sobre el pan cuenta como sobrante.
La sobrecarga de 4 argumentos (sin guarniciones) queda para `EconomySimulator`. El bonus de complejidad de la
propina cuenta salsas + guarniciones pedidas. La falta de pan no entra acá: la
bloquea antes `TryBuildSandwich`. Cada faltante/sobrante suma **1 de desfase en la misma escala que la cocción**:
`worstOffset = max(cocción, extras.offset)`. Con `extras.offset >= 2` se aplica `ApplyReducedPrice` **solo sobre la
parte del pago que todavía cobraba precio completo** (lo ya recortado por cocción no se vuelve a partir). El
mensaje de `BuildExtrasMessage` se muestra al entregar.

**Propina** — `EvaluateDeliveryFeedback`. `basePrice` es el del **primer corte** del pedido. La
propina se multiplica por `tipMultiplier` (mejora de tienda `TipPercent`, `1` = sin mejoras) **antes**
del redondeo y del piso de `$1`. Único llamador: `GameManager.EvaluateDelivery`.

| Condición | Estado | Propina |
|---|---|---|
| `customer == null` o `IsTipAnulada` | `SinPropina` | `0` |
| offset `0` + `CustomerType.Turista` | `TuristaFeliz` | `max(1, round(base × 0.20 × mult))` |
| offset `0` + paciencia `>= 50 %` | `EntregaExcelente` | `max(1, round(base × 0.10 × mult))` |
| offset `0` + paciencia `< 50 %` | `EntregaAceptable` | `max(1, round(base × 0.05 × mult))` |
| offset `1` + paciencia `>= 30 %` | `EntregaAceptable` | `max(1, round(base × 0.05 × mult))` |
| offset `1` + paciencia `< 30 %` | `SinPropina` | `0` |
| offset `>= 2` | `SinPropina` | `0` |

`CustomerFeedbackSelfCheck` (`Customers/`, `[RuntimeInitializeOnLoadMethod]`) **assertea estos montos
con `mult` por defecto (`1`)** sobre `basePrice = 1000`. No es donde se calcula la propina: es un test
que corre solo al entrar en Play, **solo en el editor**, y cada falla sale como `LogError` con su nombre. Si cambian los porcentajes, hay que actualizar sus asserts.

⚠️ `CalculateTip` y las constantes `TipPercentOfPrice` / `MinimumPerfectTip` son **código muerto**:
quedaron de la fórmula vieja de propina. `tipEligible` de `CutResult` tampoco lo lee nadie.

**Strike por cocción** (`DeliveryValidation.CausesStrike`): cualquier cara `Crudo` o `Quemado` **no impide entregar**. La entrega se concreta, no paga nada, suma 1 strike y el cliente se retira asqueado (`EntregaCrudaOQuemada`) igual que si no lo hubieran atendido. `Quemado` tiene prioridad sobre `Crudo`. `isCookingExempt` solo lo usa el tutorial (`TutorialManager.IsCookingDeliveryExempt`): el chorizo tutorial crudo o quemado se cobra como cualquier corte, para que el cliente no se vaya a mitad del guion.

#### `DishValidator` — `Food/DishValidator.cs` · **static**
```csharp
static bool ValidatePlatedDish(PlatedDish, out string reason)   // rechaza SandwichOnly al plato
static bool ValidateSandwich(Sandwich, out string reason)       // rechaza PlatedOnly; exige requiredBread
static ProductVariantSO ResolveVariant(PlatedDish|Sandwich, FoodCatalogSO)
```

#### `BuildUndoHistory` — `Build/BuildUndoHistory.cs` · Singleton
```csharp
interface IBuildUndoAction { void Undo(); }
int Count { get; }   event Action OnHistoryChanged;
void Push(IBuildUndoAction), UndoLast(), Clear()
```
Se autolimpia con `BuildStationSystem.OnAssemblyCleared`. Acciones (`Build/BuildUndoActions.cs`):
`AddSideUndoAction`, `AddToppingUndoAction`, `SetBreadUndoAction` y **`AddMeatUndoAction`**, que llama
`MeatTransferBuffer.TryReturnPlateMeatToTray(visual)`: **la carne sí se deshace**, y va a la bandeja (no se destruye,
conserva la cocción). `RollbackButtonUI` es el botón de la escena.

---

### 3.5 Clientes y pedidos

#### `CustomerSystem` — `Customers/CustomerSystem.cs`
```csharp
Action OnNightEnded;                      // campo público, no `event`
Customer currentCustomer;                 // compat (lo usa `M`)
Customer SelectedCustomer { get; }        // legado del flujo por teclado; hoy solo lo mueve el propio sistema
bool IsDeliverySelectionActive { get; }
bool IsReadyForSpawning { get; }
IReadOnlyList<Customer> ActiveCustomers { get; }
int  MaxSimultaneousCustomers { get; }    // base del inspector + mejoras compradas
float PatienceMultiplier { get; }
FoodCatalogSO Catalog { get; }            // vía FoodAvailabilityService

void StartNight()                         // arranca el DayClock y la llegada de clientes; se suscribe a OnClosingTime y a StrikeSystem.OnLimitReached
void SpawnCustomer(bool ignoreNightLimit = false)          // → CustomerView.ApplySkin(PickCustomerSkin()) + AudioManager.PlayNewClientBell
void SelectCustomer(Customer), SelectAdjacentCustomer(int), BeginDeliverySelection(), EndDeliverySelection()  // sin llamadores externos
void ShowSelectedOrderBubble()
bool IsCustomerActive(Customer)             // sigue esperando (no se fue, no fue atendido, no está en feedback)
void SetDeliveryDragHover(CustomerView)     // resaltado + preview durante el arrastre del plato; null limpia
void CompleteCustomer(Customer)             // atajo → TriggerDeliveryFeedback(..., EntregaExcelente)
void TriggerDeliveryFeedback(Customer, float payment, float tip, CustomerFeedbackState)
void TriggerAngryLeaveFeedback(Customer)                       // paciencia 0 → NoPagaSeVa
void TriggerBadCookingLeaveFeedback(Customer, bool burned)     // entrega cruda/quemada → EntregaCrudaOQuemada
// las dos comparten el núcleo privado TriggerLeaveWithStrike(customer, state, burnedVariant, leaveReason)
void TriggerMissingCutChange(Customer, MeatCutSO)   // tecla M → cambia el pedido, IsTipAnulada = true, CambioPorFaltante
CustomerView GetViewForCustomer(Customer)
```
`SetDeliveryDragHover` reusa `CustomerSelectionFrame` + la `CustomerOrderBubble` del cliente apuntado (la expande con
la línea de preview) y llama `GameManager.EvaluateDelivery`; ignora clientes `IsInFeedback`. Si el cliente resaltado
se va a mitad del arrastre, `RemoveCustomer` suelta el recuadro antes de destruir la view.
`ShowSelectedOrderBubble` ya no muestra/oculta una burbuja compartida: recorre los slots y deja expandida solo la del
cliente seleccionado (el arrastre manda sobre la selección). `CollapseAllOrderBubbles()` las devuelve a tamaño base —
nunca las oculta, porque la base vive siempre sobre el pecho del cliente.

**Clientes esperados en la jornada**: `min(customersFirstNight + (noche−1) × customersAddedPerNight, maximumCustomersPerNight)`
(por defecto `20 + 5·(n−1)`, cap `70`; en `GameScene`: `21 + 4·(n−1)`, cap `63`).
Con `DayClock` **no es un cupo**: fija el ritmo promedio de llegada
(`BaseSpawnIntervalSeconds = DayDurationSeconds / esperados` → `300/21 ≈ 14,3 s` la noche 1).
Subir los clientes de la noche es **apretar el ritmo**, no alargar la jornada: la jornada dura siempre lo mismo.
Sin reloj (tutorial) vuelve a ser el cupo fijo de siempre y manda `spawnIntervalSeconds`.

**Curva de afluencia** (`affluenceCurve`, `AnimationCurve` de `0` = apertura a `1` = cierre):
multiplica el ritmo y **se divide por su propio promedio**, así que cambia *cuándo* entra la gente,
nunca *cuánta*. Por defecto: mañana floja, pico del mediodía, bajón de la siesta y pico de la noche
→ con la config de `GameScene`, un cliente cada `34 s` a las 06:30, cada `8 s` a las 12:30,
cada `21 s` a las 15:30 y cada `8 s` a las 20:00. **Una curva plana en `1` = llegada pareja.**
**Clientes simultáneos** = `maxSimultaneousCustomers` (default `4`, **`3` en `GameScene`**) +
`Catalog.GetMaxSimultaneousCustomersBonus()`. Se resuelve **una sola vez en `Start`** (dimensiona
`slotViews` y limita el `SpawnLoop`), así que una mejora comprada en la tienda recién impacta en la
noche siguiente. Sin `availabilityService` asignado no hay catálogo → warning y se usa solo la base.
⚠️ Los slots extra se posicionan con `autoFirstSlotPos + right × autoSlotSpacing × i`: al subir la
capacidad hay que verificar que los últimos slots sigan entrando en cámara.

**Pinta del cliente** (`customerSkins`, `List<Sprite>`): pool **compartido por todos los tipos**. `PickCustomerSkin()`
sortea uno en cada spawn y `CustomerView.ApplySkin` lo pisa sobre el `skinRenderer` del prefab. Con
`avoidRepeatedSkinsOnScreen` (default `true`) se descartan las imágenes que ya lleva puestas algún cliente en
pantalla; si hay más clientes simultáneos que imágenes se repite igual antes que dejar a alguien sin skin.
Pool vacío (o todo `null`) → warning **una sola vez por noche** y cada prefab se queda con su propia imagen.

`Update` descuenta paciencia (salteando los `IsInFeedback`, salvo los `PatienceRunsDuringFeedback`: la reacción al cambio de pedido por faltante no frena la paciencia, porque cambiarlo en loop dejaba al cliente esperando para siempre; si se le acaba ahí, se va al terminar la burbuja) y a los `IsAngry` les dispara
`TriggerAngryLeaveFeedback` en vez de expulsarlos en seco (ahí se suma el strike, ver 3.6).
`CompactSlots()` corre las views a la izquierda al liberarse un slot y llama
`view.RefreshPickingState()` (el slot nuevo puede quedar bajo un panel).

**Fin de la noche** — lo resuelve `TryEndNight()`, único lugar que dispara `OnNightEnded` (y una sola vez,
con guarda `nightEnded`). Se lo llama desde `RemoveCustomer`, `HandleClosingTime`, `HandleStrikeLimit` y al salir del
`SpawnLoop`; dispara solo si **`!DoorsOpen && activeCustomers == 0`**:

| | Con `DayClock` | Sin reloj (tutorial) |
|---|---|---|
| `DoorsOpen` | `!StrikeSystem.IsSpawnBlocked && !clock.HasClosed` | `!StrikeSystem.IsSpawnBlocked && spawnedTonight < customersTargetTonight` |

Es decir: a las 21:00 cierra el local y deja de entrar gente, **pero la partida sigue** hasta que se
va el último cliente de adentro — por más que ya sea de noche. El HUD muestra `CERRADO` en ese tramo.
El **tercer strike** produce el mismo cierre pero antes de hora: `HandleStrikeLimit` → `DayClock.CloseEarly()`
(el reloj salta a 21:00, se detiene y dispara `OnClosingTime` como si hubiera llegado solo).

Paciencia de cada cliente al spawnear: `basePatienceSeconds` (default `30`, **`80` en `GameScene`**) ×
`entry.patienceMultiplier` (por tipo) × `PatienceMultiplier` (`Catalog.GetPatienceMultiplier()`, resuelto en `Start`).
El `OrderSystem` se construye con el pool de toppings del catálogo y `maxToppingsPerOrder` (`2`).

#### `Customer` — POCO
`type`, `order`, `patience`, `maxPatience`, `slotIndex`; `bool IsAngry`; `float Patience01`; **`bool IsInFeedback`**
(`StartFeedback()`/`EndFeedback()`); **`bool IsTipAnulada`**; `Init(...)`, `UpdatePatience(float)`.

#### `CustomerView` — `Customers/CustomerView.cs`
- **Imagen del cliente** (`skinRenderer`, hijo `Personaje 1` en los prefabs `Cliente*`): `ApplySkin(Sprite)` la
  pisa en el spawn con la que sorteó `CustomerSystem.PickCustomerSkin()`. **La pinta no depende del tipo**: el
  prefab define el comportamiento (paciencia, peso de spawn) y el pool define el dibujo, así que el mismo puede
  tocarle a un apurado o a un camionero. Con `skinRenderer` sin asignar, `Awake` lo busca entre los hijos
  descartando la barra de paciencia y la burbuja de feedback; con pool vacío se respeta la imagen del prefab.
- **Barra de paciencia** (`patienceFill`, hijo `Completo` de `BarraPAciencia` en los prefabs `Cliente*`):
  `RefreshPatience()` escala el fill en X, **lo tiñe** (`patienceHighColor` → `Mid` en 50 % → `Low`) y **hace temblar
  el contenedor** por debajo de `urgentThreshold` (0.2). El temblor mueve `patienceFill.parent`, nunca el cliente.
- **Gateo de pick por paneles** (`ApplyPickingState`): los paneles deslizantes se abren encima de los slots de
  clientes y comparten z, así que un cliente tapado le robaba el `OnWorldPointerDown` a las celdas (softlock: no se podía
  agarrar el carbón). Se apaga `pickCollider` **solo** si `SlidingPanel.AnyPanelOpen && IsCoveredByOpenPanel()`
  (`SlidingPanel.IsAreaCoveredByOpenPanel(área del collider)`) y no hay arrastre de plato activo. El área se cachea
  en `Awake` desde `BoxCollider2D.offset/size` (con el collider apagado `bounds` no sirve). Se re-evalúa con
  `OnAnyPanelOpenChanged`, `OnDeliveryDragActiveChanged` y `RefreshPickingState()` (cambio de slot).
- ⚠️ **El `BoxCollider2D` del cliente no puede bajar de `y = 0` en mundo.** Los clientes se paran en `y = 1.94`
  justo encima de la parrilla, cuyo borde superior está en `y ≈ -0.66` (fila de slots más alta en `-0.93`, slot de
  0.54 de alto). Los colliders venían de fábrica con `offset.y` −0.79 a −1.18 y `size.y` 3.11 a 3.84, o sea bajaban
  hasta `y = -2.75 … -4.26`: cada cliente se comía una franja de 2 unidades de ancho sobre **la mitad superior de la
  parrilla**, y como con cámara en perspectiva el pick manda `OnWorldPointerDown`/`Enter` al collider más cercano, el
  cliente le robaba el click a los cortes y al carbón (y el hover le abría la burbuja de pedido). Hoy los cinco
  prefabs están en `offset.y = -0.03`, `size.y = 1.88` → **`y` de 0.00 a 3.76**, que es el cuerpo visible: de ahí
  para abajo el gráfico de la parrilla ya tapa las piernas. El eje X queda como venía (≈2 de ancho, siguiendo el
  cuerpo de cada personaje). Si se retoca, verificar con `Physics2D.OverlapPointAll` sobre los 120 `GridSlot` que
  ningún cliente aparezca.
- `static SetDeliveryDragActive(bool)`: durante el arrastre del plato los clientes vuelven a ser detectables aunque
  haya paneles abiertos (la entrega los busca con `Physics2D`, no con eventos de mouse).
- `ShowFeedback(state, payment, tip, isMissingReplacement, onComplete, config)`: marca `IsInFeedback`, apaga
  selección/collider/hover, oculta la barra, elige el SFX por categoría (`AudioManager.PlayPositive/Intermediate/NegativeFeedback`)
  y delega en `CustomerFeedbackBubble` (busca uno en hijos o lo crea). `GetDishSprite()` para la burbuja.

#### `CustomerOrderBubble` — `Customers/CustomerOrderBubble.cs` · Una por cliente (hijo `OrderBubble` del prefab)
Burbuja de pedido. **Un solo panel con dos estados**, no dos burbujas:

| | Base | Expandida |
|---|---|---|
| Cuándo | siempre, a la altura del pecho | hover, selección por teclado, arrastre del plato |
| Tamaño | `baseSize` 1.95 × 0.9 | `expandedSize.x` 3.2; el **alto lo calcula `ComputeExpandedSize()`** según los renglones |
| Contenido | ícono del plato + nombre del corte + fila de íconos de acompañamientos | **mismo ícono** + corte + `Punto: X` + al plato / en pan + acompañamientos por nombre + preview del arrastre |
| Orden de dibujo | 20–23 | 30–33 |

- El ícono (`CustomerView.GetDishSprite`, el plato en el punto pedido) es **el mismo en los dos estados**: si cambia
  al expandir parece otro pedido. El dibujo es la identidad del plato; el punto como **texto** es lo que aporta la
  expandida. `GetNeutralOrderSprite()` queda de reserva para los cortes sin sprite por punto.
- ⚠️ `GetDishSprite()` resuelve en **tres escalones**: variante del catálogo en el punto pedido → **sprite del propio
  corte en el punto pedido** → null. El escalón del medio existe por el tutorial: `FoodCatalogTutorial` tiene 1 corte
  y **cero variantes**, así que `GetVariantForOrder` siempre devuelve null y sin ese escalón la burbuja caía al
  `GetDefaultSprite()` del corte — el chorizo **crudo**, con un punto que nunca era el del pedido. `ChorizoTutorial`
  sí trae sus sprites por punto (`Chorizo Jugoso/Hecho/Muy Hecho/Pasado 90`).
- El panel es un 9-sliced procedural (`SpriteDrawMode.Sliced` + `size`), así que **crece sin deformar las esquinas**.
  Crece hacia arriba (`growUpwards`): el borde de abajo queda fijo y la transición se lee como una sola burbuja.
- Los íconos de acompañamientos **se desvanecen al expandir** porque ahí los mismos acompañamientos ya van escritos:
  la chica cuenta con dibujos (no entra texto) y la grande con palabras.
- `Awake` normaliza la escala contra el `lossyScale` del padre (los prefabs de cliente vienen en x2), así que todas
  las medidas del inspector son **unidades de mundo** y la burbuja mide lo mismo aunque se reescale al personaje.
- ⚠️ La animación usa `Time.unscaledDeltaTime`: con `Time.deltaTime` se congelaba a medio crecer cada vez que el
  juego pausaba (`timeScale` 0).
- ⚠️ Base y expandida usan **bandas de sorting distintas** para que la burbuja abierta pase por delante de las de los
  clientes de al lado, y las dos quedan **por debajo de los paneles deslizantes** (90) para que un panel abierto las tape.
- El panel, los textos y `FitSprite` vienen de `UI/WorldBubbleStyle.cs`, compartido con `MeatHoverBubble` (la burbuja
  de estado de la carne usa el mismo diseño). Un cambio de estilo ahí cambia las dos.
- `WorldBubbleStyle.FitSprite` ajusta cada ícono **por alto** (con tope de ancho 1.3×) y lo recentra por el centro real de sus `bounds`:
  los sprites vienen en lienzos de proporciones distintas (`criolla` es 2048x1266, `chimi` es cuadrado) y normalizar
  por el lado mayor los dejaba de tamaños muy dispares en la misma fila.

API: `Bind(Customer, CustomerView)`, `Refresh()`, `SetExpanded(bool, string preview = null)`,
`SetExpandedImmediate(...)`, `HideAll()` / `ShowBase()` (el feedback apaga la burbuja de pedido y la devuelve
en el cambio por faltante, ya releyendo el pedido nuevo). `CustomerView` la expone como `OrderBubble` y la
envuelve en `SetOrderBubbleExpanded` / `RefreshOrderBubble`.

> **Borrado (2026-09-22): `CustomerHoverBubble`.** Era la burbuja compartida del hover y del arrastre: una sola en la
> escena, que aparecía al pasar el mouse y seguía al cliente en `LateUpdate`. La reemplazó `CustomerOrderBubble`. Se
> eliminaron el script, el objeto `dialgo` de `GameScene` / `TutorialScene` / `SampleScene` y `Prefabs/Dialogo.prefab`.

#### Feedback de entrega — `CustomerFeedbackBubble` / `CustomerFeedbackConfigSO` / `CustomerFeedbackState`
Implementa el spec "Sistema Feedback de Entrega y Reacción del Cliente" (2026-09-08).

| Estado | Categoría / color | Cuándo |
|---|---|---|
| `TuristaFeliz` (1) | Positive · verde | offset 0 + Turista |
| `EntregaExcelente` (2) | Positive · verde | offset 0 + paciencia ≥ 50 % |
| `EntregaAceptable` (3) | Intermediate · amarillo | offset 0 con poca paciencia, u offset 1 |
| `SinPropina` (4) | Negative · rojo | offset ≥ 2, offset 1 sin paciencia, o `IsTipAnulada` |
| `CambioPorFaltante` (5) | Intermediate · amarillo | tecla `M` → `TriggerMissingCutChange` |
| `NoPagaSeVa` (6) | NegativeSevere · rojo fuerte | paciencia 0 → `TriggerAngryLeaveFeedback` |
| `EntregaCrudaOQuemada` (7) | NegativeSevere · rojo fuerte | le entregaron una cara `Crudo`/`Quemado` → `TriggerBadCookingLeaveFeedback` |

`CustomerFeedbackBubble.Show(...)` corre una corrutina en 4 etapas: **reacción** (ícono + frase al azar, con
rebote) → tras `economicFeedbackDelay` (0.35 s) **resultado económico** (`Pedido: $X` / `Propina: $Y` en dos renglones,
o "pendiente"/"anulada" en el cambio por faltante) → **permanencia** hasta completar `feedbackDuration` (4 s) →
**salida** (`exitAnimationDuration` 0.25 s) y callback. El callback de entrega/abandono es `RemoveCustomer`; el de
cambio por faltante deja al cliente en su slot con el pedido nuevo. Los dos estados `NegativeSevere` muestran
`Pedido: $0` / `Propina: $0` en rojo (la rama la elige la **categoría**, no el estado, así un estado severo nuevo
entra solo). Durante el feedback el slot **sigue ocupado**
(cuenta para `MaxSimultaneousCustomers`) y el cliente no responde a hover/click/arrastre. Todo usa
`WaitForSeconds` → se congela con la pausa.

**Diseño del cartel (desde 2026-10-20).** Es una burbuja más de la familia de `WorldBubbleStyle`, igual que la de
pedido y la de la carne: panel crema 9-sliced con borde, ícono a la izquierda (el sprite del estado si Arte lo carga en
la config; si no, el plato del pedido, `CustomerView.GetDishSprite`), frase en negrita y abajo los dos renglones de
montos alineados en columna (`<pos=48%>`). Aparece **en el lugar de la burbuja de pedido** (que se apaga durante el
feedback; mismo borde de arriba, `cardOffset` desde el `OrderBubble`), así que no tapa la cara ni se pisa con los
vecinos (`cardSize` 2.25 × 1.3, en unidades de mundo: normaliza la escala x2 del cliente). El color de la categoría tiñe
el **borde** (`borderCategoryTint`) y apenas el panel; los montos usan la **paleta de montos** de `WorldBubbleStyle`
(`MoneyGood/Warn/Half/Bad`, oscuros para leerse sobre crema), la misma que la línea de preview del arrastre
(`CustomerSystem.BuildDeliveryPreviewLine`). Se arma por código en `EnsureVisualHierarchy`; la jerarquía vieja del
prefab `FeedbackBubble 1` (fondo oscuro, LiberationSans, que cada prefab de cliente pisaba distinto) queda referenciada
en `legacyRoot` y se oculta. Entrada con rebote y fundido, salida achicándose y desvaneciéndose; los tiempos de la
secuencia no cambiaron. Config única en `ScriptableObjects/CustomerFeedbackSO.asset`
(`CustomerFeedbackConfigSO.Instance` con fallback a `Resources`): tiempos, colores por categoría, sprites por estado
(opcionales). **Las frases viven en `Customers.csv`** como pools numerados `feedback.phrase.<estado>.1..N`
(`GetPhrasePoolKey` da el prefijo, `Loc.GetPool` los junta): cada idioma puede tener su propia cantidad.

`EntregaCrudaOQuemada` es el único estado con **dos pools**: `feedback.phrase.raw` y `feedback.phrase.burnt`. Los
elige el flag `burnedVariant` que viaja `GameManager` → `TriggerBadCookingLeaveFeedback` → `CustomerView.ShowFeedback`
→ `CustomerFeedbackBubble.Show` → `GetRandomPhrase(state, burnedVariant)`, porque quejarse de carne cruda no es lo
mismo que quejarse de un carbón. `GameManager` lo saca de `validation.burnedCount > 0` (quemado tiene prioridad).

#### `OrderSystem` / `Order` — `Orders/`
```csharp
OrderSystem(List<WeightedOrderCut> cuts, IReadOnlyList<ToppingSO> toppings, float toppingChance, int maxToppingsPerOrder,
            IReadOnlyList<SideSO> sides, float sideChance, int maxSidesPerOrder);
Order GenerateOrder();
// punto pedido aleatorio en [Jugoso .. Pasado] — nunca Crudo ni Quemado
// sándwich si servingMode == SandwichOnly, o Both con 50 % de probabilidad → bread = cut.requiredBread
// toppings y guarniciones: SOLO pedidos al plato (el pan bloquea los dos); cada tipo se tira por separado
// (AddRandomDistinct, Fisher-Yates parcial): 0..maxToppingsPerOrder salsas y 0..maxSidesPerOrder guarniciones
```
Pools: `FoodCatalog.availableToppings` (chimichurri, criolla) y `FoodCatalog.availableSides` (fritas, ensalada verde,
ensalada de papa y huevo). Inspector de `CustomerSystem` (prefab `[SYSTEMS]`): `toppingOrderChance` 0.4 /
`maxToppingsPerOrder` 2 y `sideOrderChance` 0.4 / `maxSidesPerOrder` 1. Un plato puede salir solo (~37 % de los
pedidos al plato con esos valores), con salsa, con guarnición o con las dos. `TutorialScene` pisa las dos
probabilidades en `0`. Hasta 2026-10-27 `OrderSystem` ignoraba `availableSides`: solo se pedían salsas.
`Order`: `meat` (legacy) + `cuts`, `requestedStates`, `bread`, `sides`, `toppings`; `IsSandwich`, `PrimaryCut`,
`SetSingleCut(cut, state)`, `GetRequestedState(int)`. `TriggerMissingCutChange` reescribe `cuts`/`bread`/`toppings`
respetando el `servingMode` del sustituto.

---

### 3.6 Progresión, economía y tienda

#### `CoalConsumptionTracker` — `CoalConsumptionTracker.cs` · Singleton + DDOL
**Fuente de verdad del progreso de la partida.**
```csharp
int   TotalCoalConsumed { get; }
int   DaysPlayed { get; }
int   CurrentNight => DaysPlayed + 1;
float AverageCoalPerDay { get; }
int   LocationIndex { get; }          // parada de la ruta alcanzada (0 = la inicial)
void  ReportConsumption(int), RegisterDayCompleted(), SetLocationIndex(int), ResetProgress()
```
Tiene serializado el `FoodCatalogSO` (`catalog`): en su `Awake` llama `LocationProgression.ApplyUnlocks(catalog)`,
así los `isUnlocked` quedan al día antes de que cualquier sistema de la escena los lea. Ya **no** desbloquea
por número de noche (se fueron `cutUnlocks` / `ConfigureCutUnlocks` y `NightUnlock.cs`).

#### Ruta de paradas — `Progression/` (desde 2026-11-13)
Progresión del modo rápido: se junta plata y se compran **ubicaciones** en orden; cada una habilita cortes,
variantes y mejoras. Ruta **lineal**. Cada parada puede además cambiar el fondo (ver *Entorno por parada*, más
abajo); hoy las cuatro tienen el suyo. Precios y repartos son placeholders: ver *Guía para diseño*.

```csharp
// LocationSO : ItemDataSO — una parada. basePrice = su precio (pasa por tarjeta, carrito y mínimos como cualquier item)
Sprite icon;  List<MeatCutSO> unlockedCuts;  List<ProductVariantSO> unlockedVariants;  List<UpgradeSO> unlockedUpgrades;
List<UpgradeLevelUnlock> unlockedUpgradeLevels;   // { UpgradeSO upgrade; int fromLevel } — niveles >= fromLevel se compran desde acá
string DescribeUnlocks()                       // "Vacío, Mesa extra, Radio" / "Mesa extra Nv 2": cortes + mejoras + niveles, para la tarjeta

// LocationRouteSO — la ruta de UN modo de juego. stops[0] es la inicial (no se cobra)
int Count;  LocationSO GetStop(int);  int IndexOf(LocationSO);
LocationSO FindStopUnlocking(MeatCutSO | UpgradeSO)   // para el "Se desbloquea en X" de la tienda
LocationSO FindStopUnlockingLevel(UpgradeSO, int level) // entrada de unlockedUpgradeLevels con el fromLevel más alto <= level; null = sin freno
void ApplyUnlocks(int reachedIndex)                   // isUnlocked = (índice de su parada <= reachedIndex). Idempotente

// LocationProgression — static, sin estado propio (los índices viven en CoalConsumptionTracker)
int CurrentIndex;   // parada comprada (LocationIndex)
int UnlockedIndex;  // parada cuyo contenido ya está habilitado (UnlockedLocationIndex): un paso atrás tras comprar
LocationSO GetCurrent(catalog), GetNext(catalog);  bool IsNext(catalog, location)
bool IsUnlocked(catalog, location)   // índice <= UnlockedIndex
bool IsPending(catalog, location)    // UnlockedIndex < índice <= CurrentIndex: comprada, todavía sin habilitar
void ApplyUnlocks(catalog)           // aplica UnlockedIndex, no CurrentIndex
bool TryAdvanceTo(catalog, location) // no cobra (lo maneja ShopSystem) y no habilita lo de la parada
```

**Lo de una parada llega una jornada después (desde 2026-12-01).** Comprar la parada en la tienda tras la noche N
mueve `LocationIndex`, pero sus cortes, variantes, mejoras y niveles siguen bloqueados: en esa misma tienda se ven con
el sello "¡NUEVO!" (esquina, `shop.cell.new`) y el cartel "SE DESBLOQUEA EN / LA PRÓXIMA COMPRA"
(`shop.cell.pending_title` + `pending_subject`) en lugar del −/+ y el Agregar. Lo decide `ShopSystem.GetPendingStop(item)`
(la parada que lo trae, si `IsPending`); `GetStopLockingNextLevel` usa `IsUnlocked`, así que los niveles de
`unlockedUpgradeLevels` esperan igual. La noche N+1 no se piden. Al terminarla, `RegisterDayCompleted` iguala
`UnlockedLocationIndex` a `LocationIndex` y aplica: en la tienda siguiente ya se venden (sin sello) y desde la noche
N+2 se piden. El fondo de la parada (`LocationEnvironment`) y los logros siguen usando la parada comprada.
⚠️ Los simuladores de balance (`EconomySimulator`, `ResourceBalanceSimulator`) no modelan esta espera.

| Pieza | Dónde vive |
|---|---|
| Qué ruta se usa | `FoodCatalogSO.LocationRoute` (`locationRoute`). El modo historia tendrá otra `LocationRouteSO` con las mismas `LocationSO` u otras y sus precios |
| Parada alcanzada | `CoalConsumptionTracker.LocationIndex`. Se reinicia sola: el tracker se destruye en `RestartRun` y en `ReturnToMainMenu` |
| Quién aplica los desbloqueos | `ApplyUnlocks` es idempotente y se llama en: `CoalConsumptionTracker.Awake` y `RegisterDayCompleted`, `CustomerSystem.Start` (antes de `GetUnlockedOrderCuts`), `ShopSystem.Start` y `TryAdvanceTo` (este último ya no cambia nada: la parada recién comprada queda pendiente) |
| Qué queda afuera | Lo que **no figura en ninguna parada** no se toca: conserva el `isUnlocked` de su asset. Desde 2026-12-04 todos los cortes de juego están en alguna parada |
| Pestaña propia | `ShopTabType.Route` ("4. Ruta", entre Mejoras y Toppings). El enum la tiene **al final** (los botones lo serializan como int); el orden en pantalla y el de "Siguiente" los da `ShopTabs` (`OrderOf`, `Next`). El botón **no está en el prefab**: `ShopBreadcrumbUI.EnsureRouteTab` clona el de Mejoras en `Awake` y reparte las 5 pestañas en el mismo ancho. Solo aparece si `ShopSystem.HasRouteTab` |
| Compra | La pestaña lista **toda la ruta** (`GetItemsForTab(Route)`), una tarjeta por parada. `IsPurchasable` = es la próxima; cantidad máxima 1; al pagar el carrito `Deliver` → `TryAdvanceTo` → `OnCatalogChanged` → `ShopGridUI.RebuildAll` |
| Riesgo | Una parada se puede comprar aunque deje los mínimos del próximo día fuera de alcance (`CanAddToCart` no la frena). `StopRisksRun` pinta el aviso rojo en la tarjeta; `CartRisksRun` hace que "Comprar carrito" pida un segundo click (`shop.next.buy_cart_risk` → `shop.next.risk_confirm`). Si se paga, `RunDefeatScreen` escucha `OnPurchaseResult` y muestra la derrota por recursos ahí mismo |
| Tarjeta | `ShopItemCellUI`: nombre `shop.cell.stop_name` ("Parada: X"), descripción `shop.cell.stop_unlocks` ("Desbloquea: …"). Parada ya alcanzada (`ShopSystem.IsStopOwned`): sin velo ni precio, stock "ESTÁS ACÁ" / "YA PASASTE" y botón "Ya es tuya". La próxima: "PARADA 2/4" y Agregar. Las de más adelante: velo + cartel "PRIMERO: X". Los cortes y mejoras bloqueados por la ruta (o el próximo nivel de una mejora, `ShopSystem.GetStopLockingNextLevel`) llevan el cartel `shop.cell.locked_until` ("SE DESBLOQUEA EN X"); una mejora frenada por otra (`UpgradeSO.MeetsNextLevelRequirement`), `shop.cell.upgrade_needs` + `shop.cell.upgrade_level` ("REQUIERE / MESA EXTRA NV 1"). Van **encima del velo**: es un TMP que la celda crea sola clonando el nombre (`ShowLockedLabel`) |
| Editor | `UpgradeStateResetter` devuelve los `isUnlocked` de cada ruta a "solo la parada inicial" al salir de Play, para que los assets en disco no cambien por jugar |
| Simuladores | No modelan la decisión de comprar paradas: suponen una cada 2 noches (`NightsPerStop`) |

Ruta base y de simuladores (`Data/Locations/RutaModoRapido.asset`) y ruta activa del Modo Historia (`Data/Modes/RutaModoHistoria.asset`, resuelta en Play Mode por `FoodCatalogSO.LocationRoute` → `GameSession.ResolveRoute`; `SerializedLocationRoute` conserva `RutaModoRapido` para los simuladores de Edit Mode). Precios pasados por el simulador el 2026-11-17
(`Docs/Balance/balance_economia.md`, que usa los nombres viejos La Quiaca / Cafayate / Malargüe / Bariloche): el
jugador promedio llega a la parada 2 en la noche 4 y a la 3 en la 10; el eficiente, a la 4 en la 11. `ResourceBalanceSimulator` compra la próxima parada cuando le alcanza para
reponer y cumplir los mínimos (la fila *Simuladores* de arriba describe el supuesto viejo del `EconomySimulator`):

| Parada | Precio | Cortes | Mejoras |
|---|---|---|---|
| 1 · Río Gallegos (inicial) | — | Chorizo, Tira de asado | Frasco de propinas |
| 2 · Bariloche | `$1800` | Vacío, Paty | Mesa extra (Nv 1), Radio (Nv 1, pide Mesa extra Nv 1) |
| 3 · Mendoza | `$3000` | Costillita de cerdo, Chinchulín | Carbón de quebracho |
| 4 · Cachi | `$5000` | Pata de pollo, Matambre | Mesa extra Nv 2-3, Radio Nv 2 (pide Mesa extra Nv 3) — vía `unlockedUpgradeLevels` |

> ⚠️ Los números de arriba (llegadas por noche) son de antes de mover Mesa extra y Radio a la parada 2: volver a pasar el
> simulador. `ResourceBalanceSimulator` ya respeta `unlockedUpgradeLevels` y `requiredUpgrade` (aunque puede comprar
> el requisito y la mejora en la misma tienda; el juego real no, ver `UpgradeSO`).

##### Entorno por parada — `Progression/LocationEnvironment.cs` · **static**

Cada parada puede traer su propio fondo; alcanza con asignar el prefab en el asset de la parada, sin tocar código ni
escenas. Hoy: 1 · Río Gallegos `FondoRioGallegos` (con pingüinos, `PenguinWalkers`) / `FondoRioGallegosTienda` (sin pingüinos), 2 · Bariloche `FondoBariloche` /
`FondoBarilocheTienda`, 3 · Mendoza `FondoCicloDia` en los dos campos (es el de la escena: no reemplaza nada, pero
corta la herencia de Bariloche) y 4 · Cachi `FondoCachi` / `FondoCachiTienda`.

```csharp
// LocationSO
GameObject backgroundPrefab;       // fondo de la jornada (GameScene)
GameObject shopBackgroundPrefab;   // fondo de la tienda (EndScene)

// LocationRouteSO
GameObject ResolveBackground(int reachedIndex, bool forShop)   // el de la parada o, si no tiene, el de la anterior más cercana

// DayCycleBackground
void CopySettingsFrom(DayCycleBackground other)   // fallbackHour, catchUp y override de hora
```

| Regla | Cómo |
|---|---|
| Cuándo cambia | `LocationEnvironment` se engancha solo a `SceneManager.sceneLoaded` (`RuntimeInitializeOnLoadMethod`): corre después de los `Awake` y antes de los `Start`. **No hay ningún componente que poner en las escenas** |
| En qué escenas | Solo `GameScene` (usa `backgroundPrefab`) y `EndScene` (usa `shopBackgroundPrefab`), reconocidas **por nombre**, la misma convención de `SceneManagementUtils`. El menú principal nunca cambia: no hay run ni tracker |
| Herencia | Una parada sin fondo propio muestra el de la parada anterior más cercana que tenga uno. Si ninguna tiene, queda el fondo que trae la escena |
| Cómo reemplaza | Busca el `DayCycleBackground` de la escena, instancia el prefab en su mismo padre, orden y transform de raíz, le copia la configuración de hora (`CopySettingsFrom`) y destruye el viejo. Si el prefab se llama igual que el fondo de la escena, no hace nada |
| Por qué dos prefabs | La instancia de `EndScene` pisa posiciones de capas, carriles del tráfico, altura del arco del sol y `fallbackHour = 22`: la tienda encuadra el fondo distinto y de noche. Esos ajustes viven en la escena, no en el prefab, así que un fondo nuevo para la tienda tiene que venir ya encuadrado en su propio prefab. `GameScene` no pisa nada salvo la raíz |
| Compra en la tienda | El fondo cambia **al cargar la escena**: comprar una parada no cambia el fondo de la tienda en el momento, se ve desde la jornada siguiente |

**Para agregar un fondo nuevo:** duplicar `Prefabs/Environment/FondoCicloDia.prefab` (o hacer una variante), cambiarle
el arte, **darle otro nombre** y arrastrarlo al campo `Background Prefab` de la parada. Tiene que conservar el
`DayCycleBackground` en la raíz para seguir la hora del día (si falta, se avisa por consola y el fondo queda fijo).
Para la tienda, lo mismo con `Shop Background Prefab`, acomodando las capas como las tiene la instancia de `EndScene`.

Hoy el entorno es solo el fondo. Para sumar otras cosas por parada (tráfico, música, clientes) el lugar es el mismo:
un campo más en `LocationSO` y su lectura en `LocationEnvironment` (o en el sistema dueño de esa variable, leyendo
`LocationProgression.GetCurrent(catalog)` en su `Start`).

##### Guía para diseño: cambiar las paradas sin tocar código

Todo lo de la ruta son **datos** en `Assets/Data/Locations/`. Los nombres, precios y repartos actuales son
**placeholders** puestos al implementar el sistema (localidades de la Ruta 40, de norte a sur), no una decisión de
diseño: se pueden cambiar todos.

| Quiero… | Qué tocar |
|---|---|
| Cambiar el nombre de una parada (p. ej. "Cachi" → "La Boca") | Campo **`Item Name`** del asset de la parada. Es lo único que ve el jugador. El nombre del archivo (`Parada 4 - Cachi.asset`) es solo para ordenarse en el proyecto: renombrarlo desde Unity es opcional y no rompe nada |
| Traducir el nombre | Por defecto no se traduce (sale `Item Name` tal cual). Para traducirlo, cargar una clave en `Name Key` y agregarla a `Resources/Localization/Items.csv` |
| Cambiar el precio | Campo **`Base Price`** de la parada. El de la primera no se usa (es la inicial, no se compra) |
| Cambiar qué desbloquea | Listas `Unlocked Cuts`, `Unlocked Variants` y `Unlocked Upgrades` de la parada. Las variantes (plato / sándwich) conviene ponerlas junto con su corte |
| Que los niveles altos de una mejora lleguen después | La mejora va en `Unlocked Upgrades` de una parada (habilita el Nv 1) y en `Unlocked Upgrade Levels` de otra más adelante, con `From Level` = primer nivel que se habilita ahí. Es la excepción a "no repetir mejoras": son listas distintas |
| Que una mejora pida otra | En el asset de la mejora: `Required Upgrade` + `Required Upgrade Levels` (elemento 0 = lo que pide el Nv 1, elemento 1 = el Nv 2…; 0 = nada) |
| Cambiar el orden, agregar o sacar paradas | En **Modo Historia**, editar la lista `Stops` de **`Data/Modes/RutaModoHistoria.asset`** (y `Data/Locations/RutaModoRapido.asset` si se quiere reflejar en los simuladores). El orden de la lista **es** el orden de la ruta; la primera es donde se arranca. Para una parada nueva: *Create → Asado → Progresión → Parada* y sumarla a la lista. La tienda y la condición de victoria de Historia (`route.Count - 1`) se adaptan solas |
| Ponerle un fondo propio | Campos `Background Prefab` / `Shop Background Prefab` (ver *Entorno por parada*) |
| Otra ruta para otro modo de juego | *Create → Asado → Progresión → Ruta*, con las mismas paradas u otras, y asignarla en `StoryModeConfig.asset` (`locationRoute`) o en `FoodCatalog.asset` (`Location Route`) |

Reglas a tener en cuenta:

- **Todo lo que figura en una parada queda bloqueado hasta llegar a ella.** Un corte o una mejora que tiene que estar
  desde el arranque va en la **primera** parada.
- **Lo que no figura en ninguna parada no lo maneja la ruta**: queda como diga el `Is Unlocked` de su propio asset.
  Desde 2026-12-04 todos los cortes (salvo `ChorizoTutorial`) están en alguna parada.
- **No poner el mismo corte o mejora en dos paradas**: gana la última de la lista y el cartel de la tienda puede
  nombrar la parada equivocada.
- **No hace falta mantener el `Is Unlocked`** de los cortes, variantes y mejoras de la ruta: el juego lo recalcula
  al arrancar cada escena y el Editor lo devuelve al estado inicial al salir de Play.
- Para que un corte nuevo **se pida**, alcanza con que tenga precio de compra/venta, esté desbloqueado por su parada (o incluido en el `TimeAttackPresetSO` activo) y tenga **`defaultOrderWeight > 0`** en su `MeatCutSO`: `CustomerSystem.GetUnlockedOrderCuts()` auto-incluye cualquier corte desbloqueado del `FoodCatalog` que no figure manualmente en `Available Order Cuts` de `GameScene` (dejar `defaultOrderWeight = 0` únicamente en cortes especiales como `ChorizoTutorial`).
- Los textos fijos de la tienda ("Se desbloquea en", "Primero comprá", "Parada: X") están en
  `Resources/Localization/Shop.csv`, claves `shop.cell.stop_*` y `shop.cell.locked_until`.

#### `PlayerWallet` — Singleton + DDOL
`float Money { get; }` · `event Action<float> OnMoneyChanged` · `CanAfford(float)`, `TrySpend(float)`, `Add(float)`. Arranca en `1000` (`startingMoney`).

#### `UpgradeSO` — `UpgradeSO.cs` · `ItemDataSO`
Mejora de tienda **por niveles**, data-driven. Los assets viven en `ScriptableObjects/Upgrades/` y se
registran en `FoodCatalogSO.allUpgrades` (de ahí los toma el tab `Upgrades`).
```csharp
bool isUnlocked;  int maxLevel = 1;  int currentLevel = 0;   // currentLevel muta y persiste
UpgradeEffectType effectType;        // CoalBurnTime | MaxSimultaneousCustomers | TipPercent | CustomerPatience
CoalSO targetCoal;  float upgradedMaxBurnTime;               // efecto CoalBurnTime
int customersPerLevel = 1;                                   // efecto MaxSimultaneousCustomers
float tipBonusPerLevel = 0.5f;                               // efecto TipPercent
float patienceBonusPerLevel = 0.15f;                         // efecto CustomerPatience
UpgradeSO requiredUpgrade;  int[] requiredUpgradeLevels;     // [i] = nivel de requiredUpgrade que pide el nivel i+1 (0 = nada)

int   CurrentLevel { get; }  int MaxLevel { get; }  bool IsMaxed { get; }
int   RequiredUpgradeLevelFor(int level)      // 0 si ese nivel no pide nada
int   NextLevelRequiredUpgradeLevel { get; }  bool MeetsNextLevelRequirement { get; }   // lee el nivel COMPRADO, no el carrito
int   MaxSimultaneousCustomersBonus { get; }  // CurrentLevel × customersPerLevel, 0 si no aplica
float TipMultiplierBonus { get; }             // CurrentLevel × tipBonusPerLevel, 0 si no aplica
float PatienceMultiplierBonus { get; }       // CurrentLevel × patienceBonusPerLevel, 0 si no aplica
bool  Purchase()                              // +1 nivel y ApplyEffect(); false si ya está al máximo
void  ApplyEffect()                           // idempotente: fija valor absoluto, no acumula
```
Dos maneras de aplicar el efecto, según a quién le pertenezca la variable:

| Efecto | Dónde vive el valor | Cómo se aplica |
|---|---|---|
| `CoalBurnTime` | `CoalSO._maxBurnTime` | `ApplyEffect()` → `targetCoal.SetMaxBurnTime(upgradedMaxBurnTime)`. Impacta al instante |
| `MaxSimultaneousCustomers` | el propio `currentLevel` | `ApplyEffect()` es no-op. `CustomerSystem.Start()` **lee** el bonus del catálogo. Impacta en la noche siguiente |
| `TipPercent` | el propio `currentLevel` | `ApplyEffect()` es no-op. `GameManager.EvaluateDelivery` **lee** `catalog.GetTipMultiplier()` en cada entrega. Impacta en la noche siguiente |
| `CustomerPatience` | el propio `currentLevel` | `ApplyEffect()` es no-op. `CustomerSystem.Start()` **lee** `catalog.GetPatienceMultiplier()` y lo cachea en `resolvedPatienceMultiplier`. Impacta en la noche siguiente |

> Una variable de MonoBehaviour de escena (como `maxSimultaneousCustomers`) no se puede mutar desde la
> tienda: `EndScene` no tiene `CustomerSystem`. El patrón es guardar el nivel en el SO — que sobrevive
> al cambio de escena — y que el sistema de `GameScene` lo lea al arrancar.

| Asset | Efecto | Precio | Niveles |
|---|---|---|---|
| `CoalBurnTimeUpgrade` | `maxBurnTime` del carbón → `200` | `$1200` | 1 |
| `CustomerCapacityUpgrade` | `+1` cliente simultáneo por nivel | `$2500` / nivel | 3 |
| `TipUpgrade` | `+25%` de propina por nivel (**aditivo**: ×1.25 / ×1.5 / ×1.75) | `$400` / nivel | 3 |
| `RadioUpgrade` | `+10%` de paciencia por nivel (+20% en Nv 2) + desde Nv 1 activa el GO `Radio` de `GameScene` (una radio que suena de verdad, 3.8 → *Radio*). Nv 1 pide Mesa extra Nv 1; Nv 2 pide Mesa extra Nv 3 | `$1500` / nivel | 2 |

`ShopSystem.IsPurchasable(UpgradeSO)` = `isUnlocked && !IsMaxed && GetStopLockingNextLevel == null && MeetsNextLevelRequirement`.
El requisito mira el nivel **ya comprado**: comprar Mesa extra y Radio en el mismo carrito no se puede (la radio se
habilita en la tienda siguiente).

⚠️ `currentLevel` se serializa en el asset: **si se compra en el Editor, queda comprado**.
`Scripts/Editor/UpgradeStateResetter.cs` lo limpia solo al salir del Play Mode (ver abajo).

#### `UpgradeStateResetter` — `Scripts/Editor/UpgradeStateResetter.cs` · **solo editor**
`[InitializeOnLoad]` + `EditorApplication.playModeStateChanged`. No entra en las builds (carpeta `Editor`).

| Evento | Qué hace |
|---|---|
| `ExitingEditMode` | Guarda el `maxBurnTime` de todos los `CoalSO` en `SessionState` |
| `EnteredEditMode` | `currentLevel = 0` en todos los `UpgradeSO` + restaura los `CoalSO` al valor guardado → `SaveAssets()` |

> Barre `AssetDatabase.FindAssets("t:UpgradeSO")`, así que **cualquier mejora nueva queda cubierta sola**.
> Los efectos que solo leen `currentLevel` (`MaxSimultaneousCustomers`, `TipPercent`, `CustomerPatience`)
> no necesitan snapshot: al bajar el nivel a 0 el multiplicador vuelve a `1`.
> El snapshot va a `SessionState` y no a un campo estático porque entrar a Play descarga el dominio.
> Hay que restaurar el carbón aparte: `CoalBurnTime` escribe un **valor absoluto** en `CoalSO._maxBurnTime`,
> así que bajar `currentLevel` a `0` no lo desharía.

⚠️ Solo toca mejoras y carbones. Los otros SO que mutan en runtime (`MeatCutSO.isUnlocked`,
`ProductVariantSO.isUnlocked` — ver `CustomerSystem` y `CoalConsumptionTracker`) siguen a mano.

#### `UpgradeUnlockActivator` — `Core/UpgradeUnlockActivator.cs`
Activa un GameObject de escena cuando su `UpgradeSO` tiene `CurrentLevel >= 1`. Dos campos serializados
(`upgrade`, `target`) y un `SetActive` en `Start`.
⚠️ **No puede vivir en el objeto que activa** (arranca desactivado → su `Start` nunca correría): va en un
root siempre activo. En `GameScene` está en `[SYSTEMS]`, apuntando a `RadioUpgrade` + el root `Radio`.
El `SetActive` es solo de runtime: la escena guardada deja el `Radio` desactivado.

#### `ShopSystem` — `Shop/ShopSystem.cs`
Lógica pura, sin UI. Vive en `EndScene` y en `ShopTutorial` (también hay una copia en `GameScene`).
```csharp
ShopTabType CurrentTab { get; } = Coal   // Coal → Meat → Upgrades → Route → Toppings (orden: ShopTabs)
event Action OnCartChanged, OnTabChanged;  event Action<bool,string> OnPurchaseResult;

void SetTab(ShopTabType)                                // no-op si ya es el tab actual
IReadOnlyList<ItemDataSO> GetItemsForCurrentTab() / GetItemsForTab(ShopTabType)
IReadOnlyList<ToppingSO>  GetToppings()
bool IsPurchasable(ItemDataSO), IsToppingPurchasable(ToppingSO)
int  GetMaxPurchaseQty(ItemDataSO)                      // UpgradeSO → 1; resto → UnlimitedQty (int.MaxValue)
int  GetMaxPurchaseQty(ToppingSO)                       // siempre 1: la compra rellena el frasco hasta el tope
int  GetSuggestedCoalUnits(), GetSuggestedCoalBags()    // max(0, consumoPromedio − stock)
int  GetTotalCoalUnits()                                // suma TODO el stock CoalSO del cooler
int  GetCartQty(ItemDataSO);  void SetQty(...), IncrementQty(...), ClearCart()
float CartTotal(), MoneyAfterPurchase();  int CartCoalBags()
List<MeatCutSO> GetLowStockCuts()
bool CanAddToCart(ItemDataSO|ToppingSO, int qty, out bool blockedByMinimums)  // tope, plata y mínimos CON el carrito
bool TryAddToCart(ItemDataSO|ToppingSO, int qty)         // ← botón "Agregar" de la tarjeta y + de la línea
void RemoveFromCart(ItemDataSO|ToppingSO)                 // ← X de la línea (no pasa por IsPurchasable)
bool HasCartItems;  bool CanConfirmCart()                 // alcanza la plata y no rompe los mínimos
IEnumerable<…> EnumerateCart() / EnumerateToppingCart()
bool TryConfirmPurchase(out string)                      // ← "Comprar carrito" (capa activa); repite el guard de mínimos
bool TryBuyNow(ItemDataSO, int qty, out string)          // compra individual: sin uso en la UI desde el carrito
bool TryBuyToppingNow(ToppingSO, int qty, out string)    // compra individual: sin uso en la UI desde el carrito
```

**Fuentes de items por tab** (`GetItemsForTab`):

| Tab | Origen | Filtro `IsPurchasable` |
|---|---|---|
| `Coal` | `ShopConfigSO.coal` (un solo item) | siempre `true` |
| `Meat` | `FoodCatalogSO.GetAllCuts()` | `cut.isUnlocked` |
| `Upgrades` | `FoodCatalogSO.GetAllUpgrades()` | `up.isUnlocked && !up.IsMaxed` |
| `Route` | Todas las paradas de `FoodCatalogSO.LocationRoute`, en orden | es la próxima de la ruta (`LocationProgression.IsNext`) |
| `Toppings` | `GetToppings()` → `catalog.GetAvailableToppings()` (devuelve `ToppingSO`, **no** `ItemDataSO`) | `IsToppingPurchasable`: hay `ToppingStock` y el frasco **no** está lleno |

> El tab `Toppings` es el único que **no** pasa por `GetItemsForTab`: la UI llama a `GetToppings()` y bindea `ToppingSO`. Por eso `ShopGridUI` y `ShopItemCellUI` tienen una rama y un `Bind` por cada tipo.

**Carrito (capa uGUI, la activa, desde 2026-11-12):**

```
ShopItemCellUI: −/+ ajustan un `pendingQty` LOCAL de la celda (tope: GetMaxPurchaseQty)
   → botón "Agregar" → ShopSystem.TryAddToCart(item|topping, qty) → SetQty/SetToppingQty → OnCartChanged
     + TutorialSignal.ShopCartAdded. El botón dice "En el carrito" si ya está el máximo (mejoras, toppings).
   CanAddToCart mide Wallet.CanAfford(CartTotal + costo) y los mínimos proyectando el carrito entero
   (BuildRunStatus(CartTotal + costo, carne del carrito + qty, carbón del carrito + unidades)).
ShopCartRowUI (una por línea): − → IncrementQty(-1) (apagado en 1) · + → TryAddToCart(1) · X → RemoveFromCart
ShopNextButtonUI en Toppings: con carrito → "Comprar carrito" → TryConfirmPurchase()
   → Wallet.CanAfford → CartKeepsRunAlive (sacar una línea puede dejar el resto fuera de los mínimos)
   → Wallet.TrySpend → CoalSO: Cooler.Add(coal, unitsPerBag × qty) · UpgradeSO: up.Purchase() · resto: Cooler.Add
   → ToppingSO: Toppings.Refill · vacía el carrito → OnCartChanged + OnPurchaseResult(true) + ShopPurchased
   → el botón pasa a "Arrancar el día" (o "Faltan recursos"); 0.4 s de bloqueo para que un doble click no lo saltee.
   Sin carrito → directo "Arrancar el día". Si el carrito no se puede pagar → "Primero, lo mínimo" deshabilitado.
```
`TryBuyNow` / `TryBuyToppingNow` (compra individual) siguen en `ShopSystem` pero la UI ya no los llama.
Dos carritos separados: `cart` (`ItemDataSO`) y `toppingCart` (`ToppingSO` → `ToppingStock`).
`UpgradeSO` está capado a cantidad 1 en ambos caminos (`GetMaxPurchaseQty`): **una compra = un nivel**.

#### UI de tienda (capa uGUI activa) — `Shop/*UI.cs` · `Prefabs/UI/ShopCanvas.prefab`

**Un solo prefab para las dos escenas.** Desde el rediseño del 2026-09-25 el canvas de la tienda es
`Prefabs/UI/ShopCanvas.prefab`, instanciado en `EndScene` y en `ShopTutorial`. Cada instancia solo pisa la
referencia `shop` de los scripts (cada escena tiene su propio `ShopSystem`: catálogo y `enforceRunMinimums`
distintos). Un cambio visual se hace **en el prefab**, no en la escena. En `ShopTutorial` el panel de requisitos
se oculta solo (`EnforceRunMinimums == false`) y `TutorialManager.canvasParent` apunta a la instancia.

Layout (referencia 1920×1080, fondo `PauseMenubg` con la puerta a la derecha):

```
[ NamePlate "PARRILLA 40" | "Hoy vinieron N clientes"            MoneyPlate "$1.000" ]  ← caja de la persiana (Header)
            [ 1. CARBÓN ][ 2. CARNES ][ 3. MEJORAS ][ 4. TOPPINGS ]                     ← Tabs
            [ línea de ayuda de la tab (Nunito) ]                                        ← SubHeader
            [ tarjeta ][ tarjeta ][ tarjeta ][ tarjeta ]   (4 columnas, scroll vertical)  ← GridArea
[ PARA ARRANCAR MAÑANA ][ NOCHES SEGUIDAS CON STRIKES ]  (racha solo con strikes)
[ CARNE ][ CARBÓN ][ ESTADO / FALTA COMPRAR ]   [    SIGUIENTE: CARNES    ]  ← abajo (Requirements + Next Button, mismo alto)
                                                                     [ CARRITO ] ← columna derecha (Cart), de las tabs hasta abajo
```

- **Carrito (`ShopContent/Cart`):** anclado a la derecha y estirado en alto (`anchorMin = (1,0)`, `anchorMax = (1,1)`,
  `offsetMin = (-312, 34)`, `offsetMax = (-40, -134)` → x 1608–1880 en 16:9: 7 u. de aire con el `litScale` del
  "Siguiente", y el borde derecho alineado con `MoneyPlate`). Sub-`Canvas` + `GraphicRaycaster` propios (cambia seguido,
  no reconstruye el canvas grande). Chapa `Panel_Ruta_Noche` sliced como las tarjetas, título "CARRITO", `ScrollRect`
  vertical (`RectMask2D`, `VerticalLayoutGroup`, scrollbar clonada de la grilla, se oculta sola), aviso de vacío y
  "SUBTOTAL" en Bungee amarilla. Con `Screen Match Mode = Expand` el canvas nunca
  mide menos de 1920 de ancho: en 16:10 y 4:3 el carrito ya no pisa la grilla.

- **Ticket de anoche (`ShopContent/MeatTicket`, desde 2026-12-01):** columna izquierda, anclado arriba a la
  izquierda en `(40, -134)`, 280 de ancho y alto según el contenido (`VerticalLayoutGroup` + `ContentSizeFitter`).
  Sub-`Canvas` + `GraphicRaycaster` propios (el hover cambia estilos y no tiene que reconstruir el canvas grande).
  Papel crema `Art/Sprites/UI/Ticket/TicketPaper.png` (24×24, dientes de 3 texeles arriba y abajo, borde 9-slice
  `(0,4,0,4)`, `Tiled` con `pixelsPerUnitMultiplier = 1/3` → 3 u. por texel) y sombra negra 35 % corrida (6, -6);
  separadores con `TicketDash.png` (6×1, `Tiled`). Todo en `ParripolloPixel SDF`, tinta `#2B2723` y gris `#6E655B`.
  Orden: título "Ticket de anoche" → raya → líneas (`Rows`) o aviso de vacío → raya → Propinas → Total.
  Línea (`Prefabs/Shop/ShopTicketRow.prefab`, 46 de alto): nombre del corte arriba a lo ancho (auto-size 13–17,
  hay nombres de 19 letras como "Costillita de cerdo") y abajo cantidad (`3x`, gris) y lo cobrado. Hover: negrita +
  fondo apenas marcado.

- Tabs, ayuda y grilla están anclados en `x = 833/1920` (centro de la persiana, sin la puerta): siguen al fondo
  estirado en pantallas que no son 16:9.
- **Bloque tabs + ayuda + tarjetas pegado a la derecha (desde 2026-12-01, rama `TicketCarne`):** los tres miden lo
  mismo que la fila de 4 tarjetas (4 × 280 + 3 × 24 = **1192**) y quedan en x 361–1553 en 16:9. `Tabs` y `SubHeader`:
  `sizeDelta.x = 1192`, `anchoredPosition.x = 124`. `GridArea`: `1234` de ancho y `x = 133` → borde derecho en 1583
  (scrollbar en 1573–1583, igual que antes; el "Siguiente" no cambió). Las 4 tabs del prefab son de 280 con aire de
  24 (alineadas a las columnas) y `ShopBreadcrumbUI.tabGap = 24`, así que con Ruta quedan 5 de ~219 en el mismo ancho.
  A la izquierda, x 40–320, va el ticket de anoche (`MeatTicket`, ver abajo).
  Con la scrollbar oculta (tabs con ≤ 4 items) el `Viewport` se expande 18 y las filas incompletas centradas se corren
  9 a la derecha.
- El botón "Siguiente" (desde 2026-10-31) llena el hueco entre los requisitos y la scrollbar de la grilla:
  `anchorMin.x = 0` con `offsetMin = (996, 34)` y `anchorMax.x = 0.43385` (el ancla de `GridArea`) con
  `offsetMax = (750, 194)` → el borde derecho sigue al de la grilla en cualquier aspecto (1583 en 16:9, 587 de ancho)
  y el alto es el de los carteles (160). Los 32 de aire a la izquierda son a propósito: el `litScale 1.06` de
  `RetroMenuButton` lo agranda ~18 por lado y no tiene que pisar el cartel de estado. Marco escalado parejo 1.6x
  (`pixelsPerUnitMultiplier = 0.625`); texto a 80 de cada borde (las flechitas del marco) y auto-size 22–30, así mide
  casi lo mismo en todas las tabs.
- **Lenguaje visual:** dos fuentes — **Bungee** (títulos, botones, números) y **Nunito** (texto corrido). Chapas:
  `Boton Continuar.png` (oscura: cartel, plata, tabs inactivas, ayuda, requisitos, tarjetas) y
  `Boton Comenzar.png` (dorada: tab activa, Comprar, Siguiente). Las dos tienen `spriteBorder = 28` para usarse
  `Sliced`; el grosor del marco se ajusta con `Image.pixelsPerUnitMultiplier` (≈ `100 / alto`).
- **Botones (tabs, Siguiente, Comprar, −/+):** `ColorTint` marcado (hover `0.78`, apretado `0.62`, deshabilitado
  `0.5` con alfa `0.85`) + `MenuButtonHover` (agranda al hover: `1.06`, el −/+ `1.1`). `Navigation = None`: si no,
  el click deja el botón *Selected*, y ese estado le gana al hover y lo apagaba. En la tarjeta,
  `ShopItemCellUI.SetInteractable` además apaga el texto del botón deshabilitado (alfa `0.45`), así no se confunde
  con un hover.
- **Clientes del día:** `Header/CustomersPlate`, una chapa oscura chica que se ajusta al ancho del texto
  (`HorizontalLayoutGroup` + `ContentSizeFitter`). Singular con 1 cliente (`shop.header.customers.one`).
- **Textos:** todos salen de `Shop.csv` (`shop.*`); los componentes escuchan `Loc.OnTextsChanged`. `shopName` ("Parrilla 40")
  sigue serializado: es la marca y no se traduce.

Todos los componentes cuelgan de un `ShopSystem` asignado por inspector y usan el mismo patrón
`OnEnable` (suscribir) / `Start` (`started = true` + `Refresh`) / `OnDisable` (desuscribir);
el flag `started` evita refrescar antes del primer `Start`.

| Componente | Rol |
|---|---|
| `ShopBreadcrumbUI` | Puente entre los 4 `ShopTabButtonUI` y el `ShopSystem`. Se suscribe a `OnTabClicked` de cada botón → `shop.SetTab(tab)`; con `OnTabChanged` repinta cuál está activo (`SetActiveState`) |
| `ShopTabButtonUI` | `[RequireComponent(Button)]`. Expone `ShopTabType Tab` y `Action<ShopTabType> OnTabClicked`. `SetActiveState(bool)` cambia el `label` de color y la chapa de `background`: si tiene `activeSprite`/`inactiveSprite` cambia de sprite (chapa dorada/oscura), si no, tiñe con los colores de fondo |
| `ShopHeaderUI` | Header: nombre de la tienda (`shopName`), plata (`$N0`) y clientes de la jornada (`shop.header.customers`, `"Hoy vinieron {0} clientes"`, desde `DayStats`). `totalCoalText` quedó **sin asignar** en el rediseño (el carbón ya se ve en requisitos y en la tarjeta), pero el campo sigue vivo. Se suscribe a `Wallet.OnMoneyChanged` **y** `Cooler.OnInventoryChanged` |
| `ShopGridUI` | Reconstruye la grilla al cambiar de tab. `AdjustCellCount` instancia/destruye celdas (`ShopItemCell 1.prefab`) bajo el `Content` del ScrollView y las bindea. Ante cambios de stock/plata solo llama `RefreshVisuals()` de cada celda (no reconstruye) |
| `ShopItemCellUI` | Celda: icono, nombre, descripción, precio, **stock actual** (`stockText`, hijo `ItemStock` bajo el precio: `"TENÉS: N"` desde `Cooler.GetCount` / `ToppingStock.GetCount`, `"TENÉS: N U."` en carbón, `"NIVEL X/Y"` en mejoras), `pendingQty`, subtotal. El carbón agrega el tamaño de bolsa al nombre (`"Carbón x10"` / `"Charcoal x10"`) y a la descripción (`"Bolsa de 10 unidades"`) cuando `unitsPerBag > 1`. La descripción (`ItemDesc`) va en **Nunito** con auto-size 11–16, en una caja de 224×50 sin márgenes (no se sale de la tarjeta ni pisa el precio): antes era Bungee Hairline 12 y sus trazos, más finos que un píxel a ese tamaño, se dibujaban cortados. Los textos salen de las claves `shop.cell.*`; el nombre de cada item es `DisplayName` (y `DisplayDescription` en mejoras). Sin `stockText`, el nivel de la mejora vuelve a la descripción. Dos `Bind` (`ItemDataSO` / `ToppingSO`). Deshabilita `−` en `qty == 1`, y `Comprar` si el item no es comprable o no alcanza la plata. **Oculta el −/+ (`stepperRoot`) si el item se compra de a uno** (mejoras) y muestra el total (`shop.cell.subtotal`, `"Total: $N"`) **solo con cantidad > 1**. `lockedOverlay` es un velo oscuro sobre toda la tarjeta (`LockedOverlay`, sin `raycastTarget`) + icono atenuado para lo no comprable (bloqueado o mejora al máximo). Si el item no tiene sprite, el icono se apaga (un `Image` sin sprite dibuja un cuadrado blanco). Tarjeta de 280×480 |
| `ShopSubtitleUI` | Una línea de ayuda por tab (`detailText`, Nunito). `titleText` es **opcional** y en el prefab está sin asignar: la tab activa ya dice en qué sección estás. En `Coal` el detalle es dinámico: `shop.help.coal` (`"Venís usando {0} unidades de carbón por jornada."`) o `shop.help.coal.first_night` si `DaysPlayed == 0` |
| `ShopNextButtonUI` | Avanza `Coal → Meat → Upgrades → Toppings` cambiando el label (`"Siguiente: Carnes"`…`"Arrancar el día"`). En `Toppings`, con algo en el carrito dice `"Comprar carrito"` y paga (`TryConfirmPurchase`); vacío, carga `GameScene`. Escucha `OnCartChanged` |
| `ShopCartUI` | Panel `Cart`. Lee el `ShopSystem` de `ShopGridUI.Shop` (sin override por escena). Con `OnCartChanged` (y plata/stock/frascos) re-bindea una `ShopCartRowUI` por línea: las recicla (apaga, no destruye). Subtotal `$N0` con golpe cuando sube; `emptyState` sin líneas |
| `ShopTicketUI` | Panel `MeatTicket`. Lee `DayStats.CutsToday` (en la tienda todavía es la jornada que terminó): una `ShopTicketRowUI` por tipo de corte, ordenadas por lo cobrado (desc), recicladas como las del carrito. Abajo `DayStats.TipsToday` y total = ventas por corte + propinas. Sin `ShopSystem`: se arma en `Start` y con `Loc.OnTextsChanged` (los datos no cambian con la tienda abierta). Claves `shop.ticket.*` |
| `ShopTicketDebug` | En `MeatTicket`. **Solo Editor y Development Build** (`#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`; los campos quedan fuera del `#if`): con **P** inventa `deliveries` (40) entregas de cortes de la tab Carnes (10 % en $0, 20 % a mitad de precio, propina al azar), las suma a `DayStats` y llama `ShopTicketUI.Refresh()`. Acumula: cada P suma otra tanda |
| `ShopTicketRowUI` | Línea del ticket: `Bind(nombre, cantidad, cobrado)`. `IPointerEnter/ExitHandler` → `FontStyles.Bold` en los tres textos y tiñe `highlight` (el `Image` transparente del root, que es el blanco del raycast). `OnDisable` la desmarca |
| `ShopCartRowUI` | Línea (`ShopCartRow.prefab`, 232×92): icono en `Vidriera`, nombre (`ShopItemCellUI.ResolveIcon/ResolveName`, ahora `public static`), −/cantidad/+ (oculto si el item se compra de a uno), subtotal de la línea y X. Solo llama a `ShopSystem` |
| `ShopTabSwipeUI` | En `GridArea`. Con `OnTabChanged` hace entrar sus `targets` (`Content` de la grilla, 420 u., recortado por el `Mask` del `Viewport`; `Hint` de la ayuda, 120 u.) desde la derecha si la tab nueva va después en el enum y desde la izquierda si va antes, con fade (`CanvasGroup`, se agrega solo) y ease-out cúbico en `duration` (0.25 s, tiempo unscaled). Solo anima la entrada (la grilla se reconstruye en el mismo evento) y solo toca la `x`: la `y` del `Content` es del `ScrollRect`. El `ShopSystem` lo lee de `ShopGridUI.Shop`, no tiene campo `shop` propio |

Lecturas para los carteles del tutorial (no cambian nada de la tienda): `ShopItemCellUI.CanBuy` y `BlockedByMinimums`
(separan el Comprar apagado por plata del apagado por los mínimos) y `BuyButton`; `ShopGridUI.Cells` y `Viewport`;
`ShopRequirementsUI.Panel` y `StreakLine`. `ShopSystem` dispara `TutorialSignal.ShopPurchased` en cada compra. Ver 3.7 →
*Carteles de la tienda*.

Navegación por tabs: **dos entradas** — el breadcrumb (salto directo a cualquier tab) y el botón
"Siguiente" (avance secuencial). Ambas terminan en `ShopSystem.SetTab`, así que el estado visual
queda sincronizado por el evento `OnTabChanged`. En `ShopTutorial`, además, `TutorialManager` fuerza el tab
con `TutorialStartAction.SetShopTab*`.

---

#### Strikes por clientes perdidos — `Strikes/` (spec “Sistema de Strikes por Clientes Perdidos” v0.1, 2026-09-21)

Penalización de jornada: cada cliente que **se va enojado** suma 1 strike. Dos causas: su **paciencia llegó a 0**,
o le **entregaron un corte crudo/quemado** (ver 3.3). Al llegar al
máximo dejan de entrar clientes nuevos, pero la noche sigue hasta que se atiende (o se pierde) al último activo;
recién ahí termina anticipadamente y se pasa a la tienda con un popup explicativo. Sin castigo económico.

```csharp
// StrikeSystem — singleton de escena (GameScene: [SYSTEMS]/StrikeSystem). Null-safe: sin instancia no pasa nada.
int   CurrentStrikes, MaxStrikes;          // maxStrikes (3) y limitNoticeSeconds (5) son [SerializeField], sujetos a playtesting
bool  IsLimitReached;                      // estado de cierre por strikes (hasta terminar la noche)
static bool IsSpawnBlocked;                // Instance != null && IsLimitReached
static bool LastNightEndedByStrikes;       // sobrevive el cambio de escena; lo consume el popup de EndScene
event Action<int,int> OnStrikeAdded;  event Action OnLimitReached, OnReset;
void ResetForNewNight();  bool RegisterStrike();  void MarkNightEndedByStrikes();  static bool ConsumeNightEndedByStrikes();
```

| Regla del spec | Dónde vive |
|---|---|
| Reset al empezar la noche | `CustomerSystem.StartNight()` → `ResetForNewNight()` (strikes 0, spawn habilitado, HUD reiniciado) |
| **Dos causas**: paciencia 0 · entrega cruda/quemada | Las dos pasan por `CustomerSystem.TriggerAngryLeaveFeedback(customer, leaveReason)` → `RegisterStrike()` + `AudioManager.PlayStrike()`. La primera la dispara el tick de paciencia en `Update`; la segunda, `GameManager.TryDeliverToCustomer` cuando `eval.causesStrike`. El guard `IsInFeedback` garantiza **una sola suma por cliente**. El faltante (`M` → `TriggerMissingCutChange`) no pasa por ahí → no suma |
| Contador saturado | `RegisterStrike` devuelve `false` al máximo: el cliente se va igual, sin strike ni SFX |
| Bloqueo de spawn | `DoorsOpen` devuelve `false` con `IsSpawnBlocked` (corta `SpawnLoop` tras el intervalo e invalida el spawn pendiente) y `SpawnCustomer` devuelve temprano — también el forzado del tutorial. Con `DayClock`, `HandleStrikeLimit` además lo fuerza al cierre (`CloseEarly`): el reloj marca 21:00 / `CERRADO` |
| Fin anticipado | `TryEndNight`: con `!DoorsOpen && activeCustomers == 0`, si `IsSpawnBlocked` → `MarkNightEndedByStrikes()` antes de `OnNightEnded` (el flujo sigue por `GameManager.EndNight` → `EndScene` como siempre) |
| HUD de X | `HudCanvas/MainPanel/HudContainer (Strikes)` + `StrikeHudView`: genera `MaxStrikes` X en `Start`/`OnReset` (se adapta al máximo), rojo al activarse, shake + punch sobre la nueva (duración/intensidad configurables). X procedural si no hay `strikeSprite` (placeholder hasta que Arte defina el estilo) |
| Aviso “¡Te clavaron el cartel!” | `StrikeNoticeCanvas/Notice` + `StrikeLimitNotice`: overlay **sin `GraphicRaycaster`** y sin `raycastTarget` → no bloquea ni pausa; fade in/out, visible `LimitNoticeSeconds`; `WaitForSeconds` → se congela con la pausa. Posicionado arriba, por delante de los clientes y sin tapar la parrilla |
| Popup de cierre | `EndScene/StrikeEndPopupCanvas` (order 20, sobre `ShopCanvas` 10) + `StrikeEndPopup`: en `Start` consume `LastNightEndedByStrikes`; si es `true` activa el root (fondo negro `raycastTarget` = tienda bloqueada) y “Ir a la tienda” lo cierra. Ilustración `illustration` = `Sprites/AngryCustomer.png` (cliente enojado); si el slot queda sin sprite, el `Image` se apaga solo |
| Límite después del cierre | Si el 3er strike llega con el local ya cerrado (los que quedaban esperando se fueron enojados), `StrikeSystem.LimitReachedAfterClosing` → `LastNightLimitAfterClosing`. Cuenta igual para la racha, pero el día no se cortó: el aviso usa `strike.notice.body.after_close` y el popup `strike.popup.*.after_close` ("Cerraste con el cartel clavado") en vez de "Se terminó el día antes de tiempo" |
| SFX de strike | `AudioManager.strikeClip` (TBD por Audio: vacío = silencio). Suena aparte del `PlayNegativeFeedback` de la burbuja |
| QA | `StrikeSystem` → menú contextual del componente en Play: *QA/Sumar un strike*, *QA/Reiniciar strikes* |

> `Fondo para Textos Corto.png` ahora tiene `spriteBorder = 45` para usarse `Sliced` en el aviso y el popup; los usos `Simple` existentes no cambian.
> El popup vive en la tienda porque hoy no hay pantalla de resumen; si se agrega, `StrikeEndPopupCanvas` se muda ahí sin tocar código.

---

#### Derrota Total de la Run — `Run/` (spec "Sistema de Derrota y Finalización Anticipada del Día" v0.1, puntos 4-7)

Segundo nivel de derrota, por encima de los strikes: los strikes terminan **una jornada**, esto termina **la run**.
Se evalúa al llegar a `EndScene`. Si la run está perdida **no se pasa por la tienda**: `RunDefeatScreen` apaga
`ShopCanvas` y `StrikeEndPopupCanvas` en su `Awake` y muestra la pantalla de derrota.

**Dos condiciones de derrota**, en ese orden de prioridad:

| Motivo (`RunDefeatReason`) | Cuándo |
|---|---|
| `StrikeStreak` | `StrikeSystem.ConsecutiveStrikeNights >= MaxConsecutiveStrikeNights` (3 noches **seguidas** cerradas con el cartel clavado). Regla acordada fuera del spec |
| `InsufficientResources` | `!RunEconomyStatus.CanContinue`: no se llega a los mínimos del próximo día con el stock y la plata disponibles |

```csharp
// RunDefeatConfigSO — Assets/ScriptableObjects/RunDefeatConfig.asset
int GetMeatRequirement(int day)   // 5 + 1*(N-1)   configurables (era +2/día hasta 2026-11-17)
int GetCoalRequirement(int day)   // 10 + 1*(N-1)  configurables
bool strikeStreakDefeatEnabled;  int MaxConsecutiveStrikeNights;   // 3

// RunEconomyEvaluator — static PURO, mismo criterio que CookingDeliveryEvaluator
RunEconomyStatus Evaluate(day, config, meatStock, coalStock, money,
                          cheapestCutPrice, anyCutForSale, anyCoalForSale,
                          coalBagPrice, coalUnitsPerBag)
// RunEconomyStatus: MeetsMinimums · CanAfford · HasBlockingGap · CanContinue · MoneyAfterMinimums
```

`N` sale de `CoalConsumptionTracker.CurrentNight`: en `EndScene` ya vale el **próximo** día, porque
`GameManager.EndNight()` llama `RegisterDayCompleted()` antes de cargar la escena. "Día alcanzado" en la
pantalla de derrota es `DaysPlayed`.

| Pieza | Dónde vive |
|---|---|
| Racha de noches | `StrikeSystem.ConsecutiveStrikeNights` (**static**, sobrevive el cambio de escena igual que `LastNightEndedByStrikes`). La mueve `RegisterNightResult(bool)` desde `GameManager.EndNight()`, el único embudo de fin de jornada. ⚠️ `ResetForNewNight()` **no** la toca |
| Qué suma a la racha | Una noche cerrada por el límite de strikes **o** cerrada a mano con el botón "terminar el día" del menú de pausa (`GameManager.EndNightEarly()` ← `PauseMenuHandler.EndGame`). Terminar a mano es abandonar la jornada. Cualquier otro cierre la vuelve a 0 |
| Reset de la racha | `ResetStreak()` desde `SceneManagementUtils.RestartRun` **y** desde `ReturnToMainMenu`. ⚠️ Es un estático: sin limpiarlo en los dos caminos, la run siguiente hereda la racha anterior y, si venía en el tope, pierde en su primer `EndScene`. Los strikes del día se reinician solos (`StrikeSystem` es singleton **de escena**) más `ResetForNewNight()` desde `CustomerSystem.StartNight` |
| Tope y switch de la racha | Cacheados en estáticos desde el SO en `StrikeSystem.Awake` — el SO no existe en `EndScene` |
| Conteo de stock | `ShopSystem.GetTotalMeatCuts()` (espejo de `GetTotalCoalUnits()`, filtra `entry.Key is MeatCutSO`). Sin mínimo por tipo de corte: cualquier combinación sirve |
| Costo del faltante | `GetCheapestPurchasableCutPrice()` × cortes faltantes + `ceil(faltante/unitsPerBag)` × precio de bolsa |
| Bloqueo de compras | `ShopSystem.CanAddToCart(...)` simula el carrito entero más lo que se agrega y exige `CanContinue` (`IsPurchaseAllowedByRunMinimums` hace lo mismo para una compra suelta). La UI apaga "Agregar" (`ShopItemCellUI`) y el + de la línea; el guard real está en `TryAddToCart` y se repite en `TryConfirmPurchase` |
| Gate de "arrancar el día" | `ShopNextButtonUI`: en el tab `Toppings` pide `MeetsMinimums`. Ahora escucha además `OnMoneyChanged` / `OnInventoryChanged` y usa `SceneManagementUtils.LoadSceneByName` |
| Estado visual en tienda | `ShopRequirementsUI` en `ShopCanvas.prefab/.../ShopContent/Requirements` (abajo a la izquierda, 924×160, termina a 194 del borde = donde termina la grilla). Desde 2026-10-31 son **5 carteles** `Panel_Ruta_Noche` (`Sliced`, `pixelsPerUnitMultiplier = 2`, el marco del "Hoy vinieron") colgados de `Panel` (contenedor sin imagen; `ShopRequirementsUI.Panel` lo sigue devolviendo): arriba, alto 50, `TitlePlate` ("PARA ARRANCAR MAÑANA", `LocalizedText`) y `StreakPlate` (`"NOCHES SEGUIDAS CON STRIKES: N / M"`, `strikeStreakRoot`: se prende entero **solo con racha > 0** y es lo que devuelve `StreakLine`); abajo, alto 100, `MeatCard` y `CoalCard` (etiqueta `shop.req.*.label` por `LocalizedText` + número `shop.req.amount` `"{0} / {1}"`) y `StatusCard` (etiqueta `deficitLabelText`: `shop.req.status` "ESTADO" o `shop.req.missing` "FALTA COMPRAR"; valor "LISTO PARA ARRANCAR" o la lista de faltantes). Verde/rojo según se cumpla. Fuente ParripolloPixel |
| Pantalla de derrota | `EndScene/RunDefeatCanvas` (order **30**, sobre `StrikeEndPopupCanvas` 20 y `ShopCanvas` 10) + `RunDefeatScreen`. Clon del popup de strikes: hijo `Popup` inactivo con fondo opaco `raycastTarget` |
| Arte (desde 2026-12-03) | "Cartel clausurado": `Panel` 1120×840 con `Art/Sprites/UI/Menus/Panel_Ruta_Clausurado.png` (el `Panel_Ruta` de Opciones sucio: óxido, barro, chorreado, perdigonazos; **Simple**, no 9-slice, porque la mugre no se puede estirar) y `Faja` encima (`Faja_Clausurado.png`, rotada −38°, `Shadow`, texto TMP `defeat.closed`). Todo en `ParripolloPixel SDF` en mayúsculas (`FontStyles.UpperCase`: en minúscula la fuente dibuja versalitas) con el material `Art/Fonts/ParripolloPixel SDF Sombra.mat` (underlay). Las cajas de texto miden ~1,7× la fuente: el autosize de TMP achica si la línea no entra en alto. Sprites generados por script a partir de la paleta de `Panel_Ruta` (pixel de arte = 4 px) |
| Botones | *Menú principal* → `ReturnToMainMenu()` · *Reintentar* → `SceneManagementUtils.RestartRun(catalog)`. `Boton_Ruta` Sliced 460×100 + `RetroMenuButton` (como la pausa; *Reintentar* con `selectOnEnable`). Sin `MenuButtonHover`: los dos tocan la escala |
| Reset de run | `RunStateReset`: snapshot de `CoalSO.maxBurnTime` (primera llamada gana) y vuelta de `UpgradeSO.currentLevel` a 0. **Corre al empezar cada run**, en el `Awake` del `CoalConsumptionTracker` que queda como instancia (nace una vez por run: menú → nueva partida, derrota → nueva partida, cualquier camino). Antes solo lo hacía "Nueva partida" de la derrota y la del menú arrancaba con las mejoras de la run anterior. Los `isUnlocked` (cortes, variantes, mejoras) se corrigen solos: la ruta vuelve a la parada inicial con el tracker nuevo |
| QA | `StrikeSystem` → *QA/Sumar noche cerrada por strikes*, *QA/Reiniciar racha de noches*. `RunDefeatScreen` → *QA/Forzar derrota por recursos*, *QA/Forzar derrota por racha de strikes* |

`ShopSystem.enforceRunMinimums` va en `true` en `GameScene` y `EndScene` (lo apagaba solo el tutorial viejo).

**Sin tope de carbón.** Desde 2026-11-03 el stock de carbón no tiene máximo: antes `CoolerSystem.CoalStorageCap`
(40) lo recortaba y, como el mínimo es `10 + (N-1)`, desde el día 32 la run quedaba perdida sí o sí.

Desde 2026-12-04 **todos los cortes tienen `basePrice`** (`Paty` $60, `Pata de pollo` $75, `Chinchulín` $90 y
`Matambre` $125 son provisorios, ver la entrada de esa fecha arriba). Antes estaban en 0 y, como el costo de la carne
faltante usa el corte comprable más barato, completar el mínimo de carne podía salir **$0** si alguno se desbloqueaba.

---

### 3.7 Tutorial

#### `TutorialManager` — `UI/TutorialManager.cs` · Singleton
Máquina de estados data-driven sobre `List<TutorialStepSO>` (**28 pasos** en total). **Solo arranca si
`SceneManagementUtils.GetCurrentName()` es `"TutorialScene"` o `"ShopTutorial"`**. Cada escena tiene su propio
objeto `TutorialManager` con su lista: `TutorialScene` los pasos 1-18 (canvas `TutorialCanvas`) y `ShopTutorial`
los 19-28 (canvas `ShopCanvas`).

```csharp
static bool IsCookingPaused { get; }      // leído por Meat.Cook
static bool IsBurnedDeliveryExempt(MeatCutSO)
static bool TryExitTutorial()             // "terminar jornada" en el tutorial: sale a GameScene sin cerrar un día
bool IsTutorialActive; int CurrentStepIndex; TutorialStepSO CurrentStep;
void StartTutorial(), AdvanceStep()

// Gates (static Check* → true si Instance == null; instancia Is*Allowed → mira CurrentStep.conditionType):
static bool CheckViewChangeAllowed(ViewType), CheckStockPanelOpenAllowed(), CheckStockDragAllowed(ItemDataSO),
            CheckGrillLayerToggleAllowed(GrillLayer), CheckMeatFlipAllowed(), CheckMeatDragToBuildAllowed(),
            CheckBuildAssemblyAllowed(), CheckDeliveryStartAllowed(), CheckDeliveryConfirmAllowed(),
            CheckCleanAshesAllowed(), CheckClearBuildPlateAllowed()   // estos dos: siempre false en tutorial

// Avance por lo que hace el jugador: se suscribe a TutorialSignals.Raised en Awake y HandleSignal
// manda cada señal a su handler (OnStockPanelOpened, OnMeatPlacedOnGrill...), como antes los Notify*.
```

- `StartTutorial()`: asegura un `EventSystem` (con `InputSystemUIInputModule` configurado por `InputManager`), hace backup del stock del `CoolerSystem` y lo sustituye por el del
  tutorial: **todos** los cortes con stock pasan a 0 (no una lista fija: la run puede traer cortes comprados y el
  StockPanel muestra cualquiera con unidades), `ChorizoTutorial = tutorialCutAmount` (3) y carbón =
  `tutorialCoalAmount` (3). Después `ShowStep(0)`.
- `ShowStep(i)`: cancela corrutinas del paso anterior, destruye el panel previo, aplica `pauseCooking`, ejecuta
  `startAction`, instancia `panelPrefab` bajo el canvas (agrega `GraphicRaycaster` si falta), escribe `instructionText`,
  engancha `AdvanceStep` al botón si `conditionType == ConfirmButton`, y lo hace pulsar.
- **Pausa al llegar al punto**: cuando se cumple `MeatReachesDoneness`, la cocción queda frenada **durante el paso
  siguiente** (llevar la carne al plato) y se reanuda al salir de él. Antes se reanudaba en el mismo frame.
- `EndTutorial()`: restaura el stock, pone `IsCookingPaused = false` y carga `GameScene`. `OnDestroy` también lo
  resetea: es estático, y salir al menú a mitad de un paso con pausa dejaba la partida siguiente sin cocinar.
- `TryExitTutorial()`: lo llama `GameManager.EndNight` antes que nada. Con un tutorial activo, el botón "terminar
  jornada" del menú de pausa sale por `EndTutorial()` — **no** registra un día ni suma a la racha de strikes.
- **Gates**: cada acción del jugador pregunta antes (`Check*Allowed`). Fuera del paso que la pide, la acción se rechaza
  (por ejemplo, `R` y `C` nunca funcionan en tutorial; el StockPanel solo abre en pasos de arrastre).
  `CheckBuildAssemblyAllowed` no tiene llamadores: el panel derecho (`E`) no está gateado.

`TutorialConditionType` (16): `ChangeView, ConfirmButton, DragMeatToGrill, DragMeatToBuild, DragCoalToGrill,
DragMeatToGrillSlots, ToggleGrillLayer, DragCoalToGrillSlots, FlipMeat, MeatReachesDoneness, DragMeatToMeatHolder,
BeginDeliverySelection, DeliverProduct, DragMeatToBuildZone, OpenStockPanel, ShowShop`.

`TutorialStartAction`: `None, SpawnCustomer, ShowShop (carga ShopTutorial), SetShopTabCoal/Meat/Upgrades/Toppings`.

**Secuencia** (`ScriptableObjects/Tutorial/`, un asset `N.Nombre` por paso; el texto vive en el prefab del panel,
`Prefabs/PanelesTutos/`, porque `instructionText` está vacío en todos):

| # | Paso | Condición | Qué pide / explica |
|---|---|---|---|
| 1 | `IntroStep` | Confirm | Bienvenida |
| 2-3 | `InfoPuesto`, `InfoJornada` | Confirm | Vista única (parrilla + plato + HUD) · jornada 06:30 → 21:00, reloj frenado en el tutorial |
| 4-6 | `AprenderCocinar`, `SpawnCustomer`, `InfoCliente` | Confirm (5: `SpawnCustomer`) | Llega el cliente, hover para ver el pedido · paciencia y strikes |
| 7 | `AbrirStock` | `OpenStockPanel` | `Q` o la pestaña |
| 8 | `ArrastrarCarneGrill` | `DragMeatToGrillSlots` (`ChorizoTutorial`) | Stock → parrilla, `R` rota |
| 9-11 | `CambiarLayerCarbon`, `ArrastrarCarbonGrill`, `CambiarLayerCarne` | `ToggleGrillLayer` / `DragCoalToGrillSlots` | Capas con `Espacio` o el botón; carbón debajo o al lado |
| 12-14 | `CarneInfo` (pausa), `FlipCarne`, `EstadoCarne` | Confirm / `FlipMeat` / `MeatReachesDoneness` | Puntos de cocción, click derecho, cocinar al punto del pedido |
| 15 | `LlevarCarnePlato` | `DragMeatToBuild` | Parrilla → plato en un gesto (cocción frenada durante el paso) |
| 16-17 | `EntregarPlato`, `EntregaCompleta` | `DeliverProduct` / Confirm | Arrastrar el plato al cliente · pago y propina |
| 18 | `ForzarShop` | `ShowShop` (+ acción `ShowShop`) | Carga `ShopTutorial` |
| 19-23 | `Explicacion*` | Confirm (19-22 cambian de tab) | Carbón, carnes, mejoras, toppings · **23: mínimos para abrir y derrota** |
| 24-27 | `PantallasFinal1-3`, `PantallasAtajos` | Confirm | Cenizas (`R`), acompañamientos y toppings (panel derecho, `E`), atajos (deshacer, `C`, `M`) |
| 28 | `PantallasFinal4` | Confirm | Cierre → `EndTutorial` → `GameScene` |

Paneles de los pasos de acción: los que se hacen sobre la parrilla o el stock van **arriba a la derecha** (8, 10, 14,
16) o centrados (9, 11), para no tapar el panel de stock (arriba a la izquierda), la parrilla ni el plato. Un paso
`ConfirmButton` **tiene** que tener un `Button` en el panel: si no, el tutorial no avanza.

Los pasos 3/5/19 de la versión anterior (`ChangeView` hacia/desde `Build`), el "modo delivery" (`BeginDeliverySelection`)
y el paso separado de montar en el plato (`DragMeatToBuildZone`) se eliminaron: con la vista única no existen. Las
condiciones siguen en el enum (serializadas como int).

#### `TutorialScene` — clon de `GameScene`
Se rehízo copiando `GameScene` (se conserva el GUID de `TutorialScene`). Difiere **solo** en:

| Qué | Valor en el tutorial |
|---|---|
| Sin `DayClock` | Modo "sin reloj" de `CustomerSystem`: con reloj el spawn se reparte por la jornada e ignora `spawnIntervalSeconds` |
| `TutorialManager` + `TutorialCanvas` | Overlay, orden 0, al final de la raíz: sobre la burbuja de pedidos, debajo de la pausa (que se instancia en runtime) |
| Catálogo | `FoodCatalogTutorial` en `GameManager`, `BuildStation`, `FoodAvailabilityService`, `StockPanel` y `shopSystem` |
| `CoolerSystem.initialStock` | `ChorizoTutorial 10`, `CoalData 10` (solo cuenta si se prueba la escena suelta) |
| `CustomerSystem` | Solo `ClienteTutorial` (paciencia ×3) · solo `ChorizoTutorial` · `spawnIntervalSeconds 9999` (lo spawnea el paso 5) · `toppingOrderChance 0` · **`basePatienceSeconds 150`** (450 s: 240 no alcanzaba para leer con calma, y si el cliente se va el tutorial se traba) |
| `FondoCicloDia.fallbackHour` | `6.5`: amanecer fijo, a juego con la hora del HUD (`06:30`, el texto guardado: sin reloj nadie lo escribe) |
| Frascos (`Item_Chimichurri`, `Item_SalsaCriolla`) | `ToppingDraggable.ignoreStock = true`: arrancan llenos y no gastan la salsa de la run, que llega por DDOL desde `GameScene` (nota 39) |

⚠️ Los cambios de `GameScene` **no llegan solos**: si se agrega o se mueve algo del gameplay, hay que repetirlo acá (o
volver a clonar y reaplicar la tabla).

#### `TutorialOfferController` — `UI/TutorialOfferController.cs`
Era el diálogo al entrar a `GameScene` ("sí" cargaba `TutorialScene`). Ya no está en ninguna escena: salió de `GameScene`
en la fase 4 del tutorial nuevo. El script se borra en la fase 7.

#### Carteles contextuales (tutorial nuevo) — `Tutorial/`
Reemplazo en curso del tutorial de arriba: en vez de pasos con paneles que frenan el juego, carteles chicos (ícono del
control + 2-4 palabras) en la zona de la acción, dentro de la partida real. Nada bloquea ni pausa. Plan y catálogo de
carteles en `PLAN_TUTORIAL_CONTEXTUAL.md`. **Hechas las fases 1 a 6**: señales, cartel, director, los carteles de la
primera noche, los de la primera vez que pasa algo y los de la tienda, opción *Ayudas* y lo aprendido guardado en
`init.cfg`. Faltan el arte (fase 0) y borrar el tutorial viejo (fase 7).

```csharp
// TutorialSignals — estática. Único punto por donde el juego avisa al tutorial.
static event Action<TutorialSignal, TutorialSignalArgs> Raised;
static void Raise(TutorialSignal, MeatCutSO cut = null, CoalSO coal = null, Meat meat = null,
                  GrillLayer layer = default, Transform target = null)   // con meat, cut y target salen de la carne
// TutorialSignalArgs: Cut, Coal, Meat, Layer, Target (lo que conviene señalar: la carne, el carbón, la carne ya en el plato)
// TutorialSignal.None (= -1): "ninguna", para los carteles que no se aprenden con una señal. Raise la ignora

// TutorialHintLayer — singleton de escena, en el canvas del prefab TutorialHints
TutorialHintView Show(HintPrompt, string textKey, Transform target, HintPlacement, Vector2 offset = default)
void HideAll(bool completed = false)
// TutorialHintView
void Dismiss(bool completed)          // cumplido: sale con un pop; si no, se desvanece
int Generation; bool IsShowing, IsInUse; Transform Target

// TutorialHintDirector — uno por escena, en el prefab TutorialHints: set (TutorialHintSetSO), maxVisible (2), evaluateInterval (0.2 s)
void Reevaluate(), LearnAll()          // QA
// TutorialProgress — estática. Lo aprendido va a init.cfg (TutorialDone) a través de GameSettings
static bool HintsEnabled;              // opción Ayudas (SettingsData.tutorialHints). Apagadas: los directores retiran todo
static bool IsLearned(string id); static void MarkLearned(string id), Reset()
static event Action OnReset;           // el director olvida también cuánto se vio cada aviso
```

**Cómo decide el director.** Las señales solo se anotan (con sus datos); se procesan en su `Update`, así un error del
tutorial nunca corta una acción del juego a mitad de camino. Revisa unas 5 veces por segundo (tiempo sin escalar) y
enseguida después de cada señal; en pausa, nada. En cada revisión rearma la foto (`TutorialHintContext.Refresh`) y:
1. **Anota** en la foto lo que solo se sabe por una señal (`TutorialHintContext.Observe`): qué corte se agarró
   (`PieceGrabbed`) y si el cliente rechazó el plato (`DeliveryRejected`).
2. **Aprende**: cada señal anotada da por aprendidos los carteles con ese `completeOn` si valen sus `completeOnlyIf`, se
   estén viendo o no (si el jugador ya lo hizo, el cartel no aparece). Además, los que tienen `completeAfterSeconds` se
   aprenden solos cuando suman ese tiempo a la vista (en la sesión, sumando todas las veces que aparecieron) y se desvanecen.
3. **Elige**: candidatos = sin aprender + `requires` aprendidos + todas sus `showWhile` + zona resuelta. Se ordenan por
   `priority` (empate: orden del set) y entran los primeros `maxVisible`, **uno por objeto**: si dos apuntan a lo mismo
   (la pestaña, el mismo cliente) queda el de mayor prioridad.
4. **Retira** los que no entran: cumplido (pop) si dejaron de valer por algo que el jugador acaba de hacer (apretó Q y se
   abrió el panel); fundido si solo cedieron su lugar. **Muestra** los nuevos, y si la zona cambió de objeto (otro cliente,
   otra carne) el cartel se va y reaparece en el nuevo.

⚠️ Los carteles son UI de pantalla y se dibujan encima de todo. Los que apuntan a una carne (`MeatOnGrill`, `MeatToFlip`,
`MeatAboutToBurn`, todos `Above`) tapaban la burbuja de la carne con su barra de cocción cuando el mouse estaba encima.
`TutorialHintView.TryGetTargetScreenRect` suma al rectángulo de la carne el del panel de `MeatHoverBubble`
(`TryGetPanelBounds`) mientras la burbuja muestra esa pieza, así el cartel se pone por fuera de las dos. El objetivo sigue
siendo la carne y no la burbuja: si cambiara con cada hover, el director retiraría el cartel y lo volvería a mostrar.

| Señal (`TutorialSignal`) | La dispara |
|---|---|
| `StockPanelOpened` / `ToppingsPanelOpened` | `StockPanelController` / `ToppingsPanelController` → `OnPanelOpened` (Q/E, LB/RB o la pestaña) |
| `MeatDraggedToGrill` + `MeatPlacedOnGrill` | `StockPlacementMode` (con la carne creada); `MeatPlacedOnGrill` también desde la bandeja y el plato (`MeatTransferBuffer`) |
| `CoalDraggedToGrill` + `CoalPlacedOnGrill` | `StockPlacementMode` (con el carbón creado) |
| `GrillLayerChanged` | `GrillLayerToggle.ShowLayer` (también en su `Start`) |
| `MeatFlipped` / `MeatStateChanged` | `Meat.Flip` / `Meat.RefreshState` |
| `MeatDraggedToBuild` + `MeatPlacedOnBuildZone` | `MeatTransferBuffer` (parrilla → plato; bandeja → plato solo la segunda). `Target` = la carne ya en el plato |
| `DeliverySelectionBegun` / `ProductDelivered` | `PlateDeliveryDraggable` al agarrar el plato / `GameManager.TryDeliverToCustomer` (entrega cobrada, no la cruda/quemada) |
| `CustomerHovered` | `CustomerView.OnWorldPointerEnter` (se agranda la burbuja; con joystick, al seleccionarlo) |
| `AshesCleaned` | `GameManager.CleanAshes` (R), si limpió algo |
| `PieceGrabbed` / `PieceRotated` | Agarrar un corte: `StockPlacementMode.Arm` (`Target` = la pieza del puntero; el cartel de rotar vale con ella en la mano aunque no haya botón apretado) y `Meat.OnPickedUp`. Rotar (R): las cinco piezas que se mueven (`StockPlacementMode`, `Meat`, `ToBuildDraggableMeat`, `MeatHolderDraggableMeat`, carne del plato en `PlateDeliveryDraggable`) |
| `BreadAdded` / `ToppingAdded` | `BuildFoodDropZone.TryAcceptAt` (pan o topping sólido soltado en el plato) / también `ToppingDraggable.RegisterTopping` (salsa vertida) |
| `MissingCutUsed` | `GameManager`, acción `MissingCut` (M) sobre el cliente elegido, haya o no otro corte para ofrecerle |
| `CustomerClicked` | `CustomerView.OnWorldPointerDown` (el jugador elige al cliente; el `SelectCustomer` automático no la dispara) |
| `DeliveryRejected` | `GameManager.TryDeliverToCustomer` cuando rechaza el cliente (`rejectedByCustomer`: corte equivocado o plato que no le sirve) |
| `PlateCleared` / `UndoUsed` | `GameManager`, acción `ClearPlate` (C) / `BuildUndoHistory.UndoLast` (botón ↶) |
| `ShopPurchased` | `ShopSystem`, en cada compra que sale bien (`TryBuyNow`, `TryBuyToppingNow`, `TryConfirmPurchase`), junto a `OnPurchaseResult(true, …)` |
| `ShopCartAdded` | `ShopSystem.TryAddToCart`, cuando algo entra al carrito ("Agregar" de la tarjeta o + de la línea) |

⚠️ `TutorialSignal`, `HintInput`, `HintPlacement`, `HintAnchorId` y `HintCondition` se serializan como `int` en los assets de
carteles: **valores nuevos siempre al final**. ⚠️ `GrillLayerChanged` también sale en el `Start` de `GrillLayerToggle`, con la
capa inicial: un cartel que se aprenda con esa señal necesita un `completeOnlyIf` que el arranque no cumpla.

| Pieza | Qué hace |
|---|---|
| `TutorialHintLayer` + prefab `Prefabs/UI/TutorialHints.prefab` | Canvas **Screen Space Overlay**, orden **15** (arriba de la tienda, 10; abajo de los popups de `EndScene`, 20/30; el cursor del joystick va en 32000), `CanvasScaler` 1920×1080 / 0.5 como la tienda. **Sin `GraphicRaycaster`** y todos los gráficos con `raycastTarget` apagado: no le saca clicks ni hovers a nada. Se apaga el canvas mientras `GamePause.IsPaused` (menú y diálogo). Crea y recicla los carteles. Está en `GameScene` y en `EndScene` (una instancia del prefab en cada una, al final de la raíz) |
| `TutorialHintView` + prefab `Prefabs/UI/TutorialHint.prefab` | Un cartel. Fondo 9-slice (`Background`, **fuera del layout**: un `Image` Sliced informa como tamaño preferido la suma de sus bordes sin el `pixelsPerUnitMultiplier` y agrandaba el cartel), ícono, texto (`Loc.Get(textKey)`, fuente `ParripolloPixel SDF`: atlas estático, cada `hint.*` nuevo tiene que usar caracteres que estén en él) y flecha. Cada `LateUpdate` mide su objetivo — objeto del mundo: `Renderer` o `Collider2D` del objeto, 8 esquinas proyectadas con la cámara en perspectiva; UI: `RectTransform` con la cámara de su canvas — y se pone del lado pedido (`HintPlacement`), con la punta de la flecha a `gap` px. No se sale de la pantalla: se corre y la flecha compensa sobre su borde. Entra con pop, vaivén hacia el objetivo y sale con pop (cumplido) o fundido; todo en tiempo sin escalar. Si el objetivo se destruye, se va solo. Escucha `Loc.OnTextsChanged`: cambia texto e ícono al cambiar idioma o control |
| `InputGlyphSetSO` — `ScriptableObjects/TutorialHints/InputGlyphs.asset` | Ícono de cada `HintPrompt` (una `GameAction`, click, click derecho, arrastrar o pasar por encima) para el control en uso. Busca por **control físico del binding** (`InputPrompts.GetControl`), así que cambiar una tecla en `GameControls.inputactions` cambia el ícono solo. Con dibujo (`LetraQ`, `LetraE`, `LetraR`, `LetraSpace`, los del mouse y los de joystick) lo usa entero; si no, **tecla o botón de joystick en blanco con el nombre** (`InputPrompts.GetLabel(acción, esquema, familia)`): cualquier binding y cualquier joystick andan sin arte nuevo. **Joystick por familia** (`Device`: `Xbox`, `PlayStation`, `Generic`; el enum se serializa como `int`, nuevos al final): botones de cara y hombros/gatillos (`buttonSouth/East/West/North`, `left/rightShoulder`, `left/rightTrigger`) con **placeholders** en `Sprites/UI/Input/` — `Xbox A/B/X/Y/LB/RB/LT/RT`, `PS Cruz/Circulo/Cuadrado/Triangulo/L1/R1/L2/R2` y `Joystick Norte/Sur/Este/Oeste/Hombro L/R/Gatillo L/R`. El genérico (Switch Pro, 8BitDo…) dibuja **la posición** del botón en un rombo y no una letra, porque la letra cambia de marca a marca (en el Switch, arriba es X); un control sin dibujo genérico cae al de Xbox. Los placeholders salieron de un script con la paleta de `LetraQ` (pixel art ×12, `Point`, sin compresión): reemplazar el PNG conserva el GUID y la referencia. Start/Select (Menu/Options, View/Share) no tienen dibujo y salen como botón en blanco con el nombre. También lo usa `InputPromptBadge` (3.1 → *Input*). Con joystick, arrastrar = mantener A/Cruz y pasar por encima = seleccionar con el stick (`leftStick`, sin dibujo todavía: queda solo el texto) |
| `TutorialHintDirector` (en el prefab) | Ver *Cómo decide el director*. No busca nada por frame: la foto la arma `TutorialHintContext`. Set por escena: `CartelesPartida` en `GameScene` (el del prefab) y `CartelesTienda` en `EndScene` (override de la instancia) |
| `TutorialHintContext` | Foto de solo lectura: paneles abiertos (`IsOpen`), capa (`GrillLayerToggle.IsItemTypeAllowed`), carbón (`Coal.ActiveCoals`, la ceniza no cuenta), plato (`BuildFoodDropZone.Zones` → `HasLoadedPlate`), clientes que esperan (`IsCustomerActive`) y carnes en la parrilla (slots de carne del `GrillSystem`, una vez por corte aunque ocupe varios). Resuelve las zonas: pestañas (`StockPanelTab.Controller`), botón de capa, **slot de carne del medio de la fila de arriba** (el sprite de la parrilla tiene mucho margen transparente), `PlateBody`, la carne y **la burbuja (`CustomerOrderBubble.Panel`) del primer cliente que espera y se puede señalar**: con un panel abierto encima, el juego le apaga el collider (`CustomerView.PickCollider`) y no se le puede pasar el puntero, así que ahí "Ver pedido" no aparece. Las piezas fijas se buscan una sola vez: además de las de arriba, las X de strikes (`StrikeHudView`), la hora (`HudContainer` de tipo `Time`), el botón ↶ (`RollbackButtonUI`) y los panes y frascos del panel derecho (`BuildDraggableFoodItem`, `ToppingDraggable.ToppingData`). **Plato**: su cliente es el primero que espera el corte que hay en el plato; de ahí salen el pan y las salsas que faltan y dónde están en el panel. **Sin stock**: un cliente que pide un corte con stock 0 y sin ninguno en la parrilla ni en el plato (la bandeja no se mira); la M va al elegido (`CustomerSystem.SelectedCustomer`), así que se separa el elegido de los demás. **Lo que anota de las señales**: la pieza agarrada vale mientras exista, esté activa y siga apretado el botón (`InputManager.PrimaryHeld`); el rechazo, hasta que el plato se vacía. **Tienda** (`TutorialHintContext.Shop.cs`, parte de la misma clase): lista si la grilla está activa y el popup de strikes no está abierto (con la derrota total el canvas está apagado); de las tarjetas que se ven dentro del viewport de la grilla, el primer Comprar habilitado y el primero apagado por los mínimos; la línea de la racha si está activa. Sin `ShopGridUI` en la escena (`GameScene` tiene un `ShopSystem` sin UI) esta parte no hace nada |
| `TutorialHintSO` + `TutorialHintSetSO` | Un cartel: `id` (vacío = nombre del asset; no cambiarlo una vez publicado), `prompt`, `textKey`, `anchor` + `placement` + `offset`, `requires`, `showWhile` (todas), `priority`, `completeOn` (`None` = ninguna) + `completeOnlyIf` (todas) y `completeAfterSeconds` (> 0: se aprende solo después de verse ese tiempo; para avisos, o para no insistir con algo opcional como rotar). El set los ordena; en empate de prioridad gana el primero |
| `TutorialProgress` | Qué carteles se aprendieron (por `id`) y si las ayudas están prendidas (opción *Ayudas*, `GameSettings.Current.tutorialHints`). Lee la lista de `GameSettings.LearnedHints` la primera vez y la reescribe en `init.cfg` (`SaveLearnedHints`) con cada cartel aprendido: sobrevive a cerrar el juego. `Reset` la vacía: el botón REINICIAR de Opciones, volver a prender las ayudas o *QA/Reiniciar*. `AnyLearned` dice si hay algo que reiniciar |
| `TutorialHintDebug` (en el prefab) | QA, menú contextual en Play: *QA/Reiniciar las ayudas (todo sin aprender)*, *QA/Dar todas por aprendidas* (estas dos se guardan en `init.cfg`), *QA/Mostrar el cartel de prueba* (objetivo, control, clave, lado, offset y señal que lo retira, del inspector) y *QA/Ocultar los carteles* (los del director vuelven en la próxima revisión si siguen valiendo) |
| Arte provisorio — `Sprites/UI/Tutorial/* PH.png` | Fondo y flecha del cartel, tecla y botón de joystick en blanco (9-slice, dibujados a 2x: `pixelsPerUnitMultiplier = 2`) e íconos de mouse. Para reemplazar por arte final. `LetraQ` y `LetraE` pasaron a tener **mipmaps**: en el cartel se ven ~12 veces más chicas. `LetraR` y `LetraSpace` no se usan: vienen en lienzos de 1536×1024 casi vacíos (hay que recortarlas) y `LetraSpace` a ese tamaño no se lee |

**Carteles de la primera noche** (`CartelesPartida`, en `ScriptableObjects/TutorialHints/Partida/`; máximo 2 a la vista):

| Asset (`id`) | Cartel | Zona | Se ve mientras | Se aprende con | Prio |
|---|---|---|---|---|---|
| `01.VerCarnes` (`open_stock`) | Q · Ver carnes | pestaña del stock, abajo | stock cerrado | `MeatPlacedOnGrill` | 50 |
| `02.VerToppings` (`open_toppings`) | E · Ver panes y toppings | pestaña derecha, abajo | panel derecho cerrado | `ToppingsPanelOpened` | 0 |
| `03.ArrastrarAParrilla` (`drag_to_grill`) | 🖱 Arrastrá a la parrilla | parrilla, arriba | stock abierto + capa carne | `MeatPlacedOnGrill` | 60 |
| `04.CapaCarbon` (`coal_layer`) | Espacio · Capa de carbón | botón de capa | hay carne, sin carbón, capa carne | `CoalPlacedOnGrill` | 70 |
| `04b.SacarCarbon` (`get_coal`) | Q · Sacá carbón | pestaña del stock | hay carne, sin carbón, capa carbón, stock cerrado | `CoalPlacedOnGrill` | 70 |
| `05.CarbonAbajo` (`coal_under`) | 🖱 Poné carbón abajo | la carne | hay carne, sin carbón, capa carbón, stock abierto | `CoalPlacedOnGrill` | 70 |
| `06.VolverACarne` (`meat_layer`) | Espacio · Volver a la carne | botón de capa | hay carne y carbón, capa carbón | `GrillLayerChanged` si capa carne **y** hay carbón | 80 |
| `07.VerPedido` (`see_order`) | 🖱 Ver pedido (pasar por encima) | burbuja del cliente, abajo | cliente esperando y señalable | `CustomerHovered` | 40 |
| `08.DarVuelta` (`flip`) | Click derecho · Dar vuelta | la carne a dar vuelta | cara de abajo ya no cruda, la de arriba sí + capa carne | `MeatFlipped` | 85 |
| `09.CarneAlPlato` (`to_plate`) | 🖱 Carne al plato | plato | carne a un punto o menos de un pedido (sin crudo ni quemado) + plato vacío + capa carne | `MeatPlacedOnBuildZone` | 90 |
| `10.PlatoAlCliente` (`deliver`) | 🖱 Plato al cliente | plato | un cliente que espera pidió el corte del plato, y el plato tiene el pan y las salsas que pidió, sin carne cruda ni quemada | `ProductDelivered` | 95 |

**La primera vez que pasa algo** (mismo set y carpeta; cualquier noche):

| Asset (`id`) | Cartel | Zona | Se ve mientras | Se aprende con | Prio |
|---|---|---|---|---|---|
| `11.LimpiarCenizas` (`clean_ashes`) | R · Limpiar cenizas | la primera ceniza, arriba | hay ceniza | `AshesCleaned` | 75 |
| `11b.CenizaBajaElFuego` (`ash_heat`) | La ceniza baja el fuego | la pila de carbón (el `GridSlot`), abajo | en una pila hay ceniza debajo de un carbón encendido | 5 s a la vista | 74 |
| `12.Rotar` (`rotate`) | R · Rotar | la pieza que se arrastra, arriba | se arrastra un corte rotable; requiere el 03 | `PieceRotated`, o 10 s a la vista | 65 |
| `13.AgregarPan` (`add_bread`) | 🖱 Agregá el pan | el pan pedido en el panel, abajo | panel derecho abierto + el plato necesita pan | `BreadAdded` | 96 |
| `13b.ServirSalsa` (`add_sauce`) | 🖱 Serví la salsa | el frasco de la primera salsa que falta, arriba | panel derecho abierto + al plato le falta una salsa | `ToppingAdded` | 96 |
| `13c.AbrirExtras` (`open_extras`) | E · Ver panes y toppings | pestaña derecha, abajo | panel derecho cerrado + al plato le falta pan o salsa | `ToppingsPanelOpened` con eso todavía cierto | 96 |
| `14.PedirOtroCorte` (`missing_cut`) | M · Pedir otro corte | burbuja del cliente elegido, abajo | el elegido pide un corte sin stock | `MissingCutUsed` | 89 |
| `14b.ElegirCliente` (`pick_customer`) | 🖱 Elegí al cliente | burbuja de ese cliente, abajo | lo pide otro cliente, no el elegido | `CustomerClicked` si el elegido pasa a ser ese | 88 |
| `15.VaciarPlato` (`clear_plate`) | C · Vaciar plato | plato, arriba | el cliente rechazó el plato y ningún otro que espera quiere ese corte | `PlateCleared` | 93 |
| `15b.Deshacer` (`undo`) | 🖱 Deshacer | botón ↶, arriba | lo mismo | `UndoUsed` | 92 |
| `15c.SacarCarne` (`remove_meat`) | C · Sacar la carne | plato, arriba | el plato tiene carne quemada, o un corte que no pidió ningún cliente de los que esperan (con al menos uno esperando) | `PlateCleared` | 91 |
| `16.SeQuema` (`burning`) | Se quema | la carne, arriba | la cara de abajo de una carne llegó a Pasado | 4 s a la vista | 99 |
| `17.Strikes` (`strikes`) | 3 strikes y cerrás | las X del HUD, abajo | hay strikes y todavía no se llegó al límite | 5 s a la vista | 98 |
| `18.Cerrado` (`closed`) | Cerrado: atendé a los que quedan | la hora del HUD, abajo | cerró a la hora (no por strikes) y quedan clientes | 5 s a la vista | 97 |
| `19.ReiniciarAyudas` (`reset_hints_tip`) | Reiniciá las ayudas en Opciones | botón de pausa del HUD, abajo | requiere el 10 (después de la primera entrega); espera un lugar libre | 6 s a la vista | 5 |
| `20.PorSiTeConfundiste` (`undo_tip`) | 🖱 Por si te confundiste | botón ↶, arriba | el plato tiene una guarnición o salsa (`PlateHasTopping`; el pan no cuenta) | `UndoUsed`, o 6 s a la vista | 94 |

Mientras un cartel apunta al botón ↶ (`TutorialHintLayer.IsPointingAt`), `RollbackButtonUI` prende
`MenuButtonHover.Attention`: el botón late (escala 1 → `attentionScale` 1.08, `attentionRate` 1.2/s, tiempo sin escalar).
Hover y click le ganan; deshabilitado no late. Vale para "20" y para "15b".

Por qué baja el fuego la ceniza: el calor de un slot de carbón pesa cada carbón por su lugar en la pila (`GridSlot.
CalculateInternalHeat`: 100 %, 30,7 % y 15,3 %) y la ceniza da 0. Con ceniza abajo, el carbón nuevo que se pone encima
calienta a un tercio o menos, y la pila tiene un lugar menos (`MAX_COAL`). "11b" y "11" pueden verse juntos: uno abajo de
la pila y el otro arriba de la ceniza. "15c" y "15" apuntan al plato: después de un rechazo queda "15" (mayor prioridad),
y la C aprende los dos. Con carne cruda en el plato no sale ninguno: lo que conviene es devolverla a la parrilla.

La E arranca junto a la Q y, con la prioridad más baja, cede su lugar en cuanto hace falta otro cartel. Un hover
cualquiera sobre un cliente aprende "Ver pedido" (es el gesto que enseña). `13c` es la misma E pero con prioridad alta,
en el momento en que el plato necesita algo del panel: si 02 y 13c valen a la vez, apuntan a la misma pestaña y queda 13c.
Textos: claves `hint.*` en `Tutorial.csv`, sin signos que no estén en el atlas de Nunito: un `&` en inglés le agregaba el
glifo al atlas dinámico, y **tampoco están `¡ ! ¿ ?`** ("Se quema", sin exclamación). "3 strikes" está escrito en el texto:
si cambia `StrikeSystem.maxStrikes`, cambiarlo también.
Ubicación probada a 1920×1080 con clientes: al costado de la pestaña izquierda el cartel le tapa la cara al primer cliente;
debajo de cada pestaña no tapa nada. En el panel derecho (grilla de 3 columnas: los dos panes y las fritas arriba, las
ensaladas y la criolla en el medio, el chimichurri abajo) el pan va abajo y la salsa arriba: así cada cartel tapa solo
guarniciones. ⚠️ Desde 2026-10-27 los pedidos de `GameScene` **sí** llevan guarniciones: un cartel puede tapar la que
pide el cliente. Si se reordena el panel, revisar esos dos lados.

**Carteles de la tienda** (`CartelesTienda`, en `ScriptableObjects/TutorialHints/Tienda/`; director en `EndScene`). Todos
piden `ShopReady`: mientras el popup de cierre por strikes tapa la tienda, esperan.

| Asset (`id`) | Cartel | Zona | Se ve mientras | Se aprende con | Prio |
|---|---|---|---|---|---|
| `T1.LoMinimo` (`shop_minimum`) | Lo mínimo para mañana | panel de requisitos, arriba | la tienda está lista (y aplica mínimos) | `ShopCartAdded`, o 6 s a la vista | 50 |
| `T2.Comprar` (`shop_buy`) | 🖱 Agregar al carrito | el primer Agregar habilitado, abajo | hay uno a la vista | `ShopCartAdded` | 60 |
| `T3.PrimeroLoMinimo` (`shop_blocked`) | Primero, lo mínimo | un Comprar apagado por los mínimos, abajo | se ve uno: se puede pagar, pero dejaría los mínimos fuera de alcance | 5 s a la vista | 70 |
| `T4.Racha` (`shop_streak`) | Con 3, perdés la partida | la línea de la racha, a la derecha | racha > 0 | 5 s a la vista | 80 |

Al entrar sin racha se ven T2 + T1; con racha, T4 + T2 y T1 cuando T4 se va. T3 no sale en los Comprar apagados por
plata (`CanBuy` y `BlockedByMinimums` separan los dos casos): en la práctica aparece en Mejoras o Toppings con la plata
justa. T4 va a la derecha de su línea porque arriba tapa la del carbón: el rect del texto ocupa el ancho del panel, así
que el cartel cae en el hueco entre los requisitos y "Siguiente". "Con 3" está escrito en el texto: si cambia
`MaxConsecutiveStrikeNights`, cambiarlo también.

---

### 3.8 Audio y VFX

#### `AudioManager` — `AudioManager.cs` · Singleton · `[RequireComponent(AudioSource)]`
```csharp
void PlayTaskCompleted(), PlayNewClientBell(), PlayOnUseTopping()
void PlayTableSlide()                                   // SlidingPanel.Open()
void PlayPositiveFeedback(), PlayIntermediateFeedback(), PlayNegativeFeedback()   // CustomerView.ShowFeedback
```
Los tres de feedback eligen un clip al azar de su array **sin repetir el último**; positivo/intermedio caen a
`taskCompleted` si el array está vacío, negativo no suena. Llamadores: `CustomerSystem.SpawnCustomer` (campana),
`BuildDraggableFoodItem` (topping), `SlidingPanel` (deslizamiento), `CustomerView` (feedback).

#### Chisporroteo — `Grill/MeatInstance.cs` (`AudioSource` propio en el prefab de carne, loop)
El sonido de cocción se decide **una vez por frame y por corte**, en `LateUpdate` (después de la propagación de
calor y de `GridSlot.Update`), a partir de `Meat.GetTotalHeatReceived()` (suma del calor de todos los slots que
ocupa) dividido por la cantidad de slots. No vive en `Cook()`: `GridSlot` llama `Cook` una vez por slot, y un corte
de 2×1 con brasa bajo un solo slot recibía `Play()` y `Stop()` en el mismo frame.

**Mezcla continua, no switch de clip.** En `Start` crea un hijo `SizzleAudio` con dos `AudioSource` en loop
(`softSound` = `MeatCookingSoft.wav`, `hardSound` = `MeatCookingHard.wav`) que heredan mixer group, `spatialBlend` y
prioridad del `AudioSource` del prefab; ese source queda libre para los one-shots (`Meat.PlayFlipSound()`), así el flip
suena siempre a volumen pleno. `flipSound` vacío = flip mudo (TBD por Audio); **no** cae a `softSound`, porque ese es el
loop de cocción de 18 s y como one-shot sonaba a chisporroteo sin calor. Los dos loops arrancan juntos y se funden por volumen:

| Paso | Detalle |
|---|---|
| Chisporrotea | `IsOnGrill` y no `IsCookingPaused` y calor total > 0.01 |
| Mezcla objetivo | `InverseLerp(softOnlyHeat = 2, hardOnlyHeat = 7, calorPorSlot)` → 0 = solo soft, 1 = solo hard |
| Suavizado | `SmoothDamp` con `mixSmoothTime` (0.6 s): poner/sacar carbón no salta |
| Crossfade | Potencia constante: `soft = cos(mix·π/2)`, `hard = sin(mix·π/2)`. Lineal bajaba de volumen en el medio |
| Volumen global | `Lerp(volumeAtLowHeat = 0.65, 1, mix)` × fade |
| Fade | `fadeInTime` 0.35 s al apoyar; `fadeOutTime` 0.25 s al levantar o quedarse sin calor; los loops se paran al llegar a 0 |
| Variación | Pitch ±`pitchVariation` (0.04) por corte y arranque en un punto aleatorio del clip, para que varios cortes no sumen en fase |

El calor de un slot va de 0 a 10 (`GridSlot.AddExternalHeat` clampea); un carbón fresco aporta 6.5. Si falta uno de
los dos clips, el otro cubre todo el rango. `OnDisable` silencia sin fade.

#### VFX de parrilla — `Grill/BurnSmoke.cs`, `Grill/FlipPuff.cs`
- `BurnSmoke`: humo **continuo** de un corte quemado. Va en el prefab que `Meat` instancia cuando `IsAnySideBurned`
  pasa a `true` (`smokePrefab`, bajo el `FxRoot` del corte); se apaga solo al desactivarse. Bocanadas superpuestas generadas por código.
- `FlipPuff`: puff **breve** al dar vuelta la carne. Feedback de la acción, no del estado. `ParticleSystem` nativo
  emitido a mano con cantidad/tamaño/velocidad aleatorios por flip. Hijo del prefab de carne; `Meat.EmitFlipPuff()`.
- `MeatBurnAlert`: cartel "!" pixel art de **carne por quemarse**, uno por corte (`burnAlertPrefab`), **suelto en la escena**
  y no bajo la pieza (los toggles de capa y de vista prenden todos los renderers hijos). Avisa si la pieza se cocina y se ve
  (`Meat.IsVisualShown`), a la cara apoyada le falta menos de `leadSeconds` (1 s, con el calor de ahora) para llegar a
  `warningStart` de Pasado (0.5, igual que la barra) o ya lo pasó, y no está quemada ni en flip. Fases: `PopIn` (primera vez) → `Shown`; con `Meat.IsPointerOver` → `ToBubble` (sube `bubbleRise`, crece a
  `bubbleScale` y se desvanece, en orden 5020 por encima de la burbuja) → `Hidden`; al salir el puntero → `FromBubble`
  (el camino inverso) → `Shown`. Transiciones en tiempo sin escalar, latido en tiempo de juego. Se ubica y escala en mundo
  cada `LateUpdate` (`gapAboveMeat` 0.2 sobre `Meat.VisualTopOffset`, `height` 0.55), en `MeatBubbleOverlay` orden 4950.

#### Radio — `Radio/Radio.cs` · `Radio/RadioStation.cs` (DDOL, se crea sola)
La mejora `RadioUpgrade` deja una radio en el mostrador (`UpgradeUnlockActivator`) que funciona como una radio de verdad,
igual que en el demake de PS1 (`parripollo-ps1/src/radio.c`).

```csharp
// Radio (objeto de GameScene)                      // RadioStation (estática hacia afuera)
AudioClip[] songs; float volume = 0.5f;             static bool IsOn { get; }          // sobrevive entre noches, arranca prendida
float fadeDuration = 0.4f;                          static void Tune(Radio, AudioClip[], float volume, float fade)  // Radio.OnEnable
Sprite onSprite, offSprite;   // opcionales        static void Leave(Radio)          // Radio.OnDisable
void Toggle()                 // OnWorldPointerDown static void SetOn(bool), Toggle()
                                                    static void Shutdown()            // SceneManagementUtils: run nueva / menú
```

| Regla | Cómo |
|---|---|
| **Nunca se corta** | La emisora es DDOL: `GameScene` se recarga cada noche y una radio de escena arrancaría de cero. Arranca con la primera `Radio` que aparece y desde ahí la canción sigue sonando **apagada, en la tienda y entre noches**; prender/apagar solo funde el volumen (`fadeDuration`), así que al prenderla sigue por donde iba |
| **Suena solo con la radio en escena y prendida** | Volumen objetivo = `volume` si hay una `Radio` registrada (`Tune`/`Leave`) y `IsOn`; si no, 0 (la canción corre igual) |
| **Al azar, sin repetir seguida** | Al terminar una canción elige otra de `songs` al azar excluyendo la que sonó; con una sola, se repite. Huecos `null` se saltean. Sin canciones, la radio se prende y apaga igual, muda |
| **Arranca "ya sonando"** | La primera canción de la emisora empieza en un punto al azar hasta el 60 % (al comprar la radio ya estaba sonando algo) |
| **Fin de canción** | `!isPlaying` cuenta como "terminó" solo después de haberla visto sonar: con *Load In Background* el clip tarda unos frames en cargar. Si ya cargó y no arrancó (un `Play` perdido por una pausa durante la carga), reintenta el `Play` cada 0,5 s; si en 10 s no arranca (clip roto), pasa a otra. Con el audio pausado (menú o pausa del Editor) no se evalúa |
| **Pausa** | El menú de pausa la pausa con el resto del audio (`GamePause` → `AudioListener.pause`; `ignoreListenerPause = false`) y al salir sigue donde estaba. A diferencia de PS1, donde seguía sonando. Mientras el audio está pausado no se evalúa el fin de canción (`isPlaying` da false) ni corre el plazo de arranque; el salto del sprite usa `Time.time` y también se frena |
| **Run nueva** | `SceneManagementUtils.RestartRun` / `ReturnToMainMenu` llaman `RadioStation.Shutdown()`: se corta y vuelve a prendida; la próxima run arranca en otra canción |

En `GameScene`, el root `Radio` tiene el `BoxCollider2D` (ajustado al dibujo, sin el margen transparente que pisaba la
bandeja) y el componente `Radio`; el sprite está en el hijo `Visual`, que es lo que salta mientras suena (así el collider
y el recuadro del gamepad quedan quietos). El root está en `z = -0.01` y `Visual` compensa en z local para que el sprite
quede donde estaba: así el raycast le gana a `PouringZone` (zona de vertido de salsas, `z = 0`, que la tapa casi entera;
las salsas la miden con `OverlapPoint`, así que no les afecta). Es seleccionable con gamepad (`GamepadNavTargets`, idle).
Canciones: `Sound/Radio/RadioSong*.mp3`, importadas como **Streaming** + Vorbis (son temas de 3-4 min).

### 3.9 Fondo con ciclo de día

El fondo de `GameScene` (`Prefabs/FondoCicloDia.prefab`, raíz de escena) está hecho de capas que siguen la hora del
`DayClock`: a la apertura (06:30) amanece, pasa por el día, la hora dorada y el atardecer, y hacia el cierre (21:00) es
de noche — y sigue de noche mientras se atiende a los últimos clientes, porque el reloj queda clavado en 21:00.
**Solo visual**: no escribe la hora ni toca el gameplay.

> El fondo de `GameScene` y el de `EndScene` pueden ser reemplazados al cargar la escena por el de la parada
> alcanzada en la ruta (3.6 → *Entorno por parada*). Nada de la escena debe guardar una referencia serializada
> a esas dos instancias: se destruyen si la parada trae su propio fondo. La de `MainMenuScene` no se toca.

#### `DayCycleBackground` — `Background/DayCycleBackground.cs` · raíz del prefab
```csharp
interface IDayCycleVisual { void ApplyHour(float hour); }   // lo implementan las capas; se juntan en Awake (hijos, incluso inactivos)
float VisualHour;                         // hora que muestra el fondo; durante un salto va detrás del reloj
void SetScriptedHour(float hour);         // hora fijada por código (intro del menú): gana sobre reloj y fallbackHour, sin catchUp
void ClearScriptedHour();                 // vuelve al reloj / fallbackHour
```

| Campo de inspector | Valor | |
|---|---|---|
| `fallbackHour` | `12` | Hora fija si la escena no tiene `DayClock` (tutorial) |
| `catchUpHoursPerSecond` | `3` | Tope de avance. El cierre anticipado (3er strike, salto a 21:00) se ve como un time-lapse de ~4 s en vez de un corte. El reloj normal va a ≈0,05 h/s: nunca lo toca |
| `overrideHour` / `overrideHourValue` | `false` / `6.5` | **Debug en Play**: ignora el reloj y muestra la hora del slider |

Reaplica **solo cuando la hora cambia** (en pausa o ya cerrado no hace nada). No es `[ExecuteAlways]`: en modo edición la
escena se ve con los colores guardados en cada `SpriteRenderer` (el look de mediodía), así no ensucia la escena.

#### Capas (hijos del prefab)
| Capa | Sprite | `sortingOrder` | Componentes | Qué hace |
|---|---|---|---|---|
| `CieloHorizonte` | `CieloBase` (blanco, Sliced 22×4) | -60 | `DayCycleLayer` | Color del cielo en el horizonte |
| `CieloCenit` | `CieloFranjas` (1×90 px a PPU 25, Point; Sliced 22×3,6) | -55 | `DayCycleLayer` | Color del cenit. Sobre el anterior arma el cielo en **4 franjas** como las del dibujo del artista (alfa 1 / 0,82 / 0,5 / 0, cortes en y = 4,80 / 4,32 / 3,80 en `GameScene`) |
| `Estrellas` | `Estrellas` | -50 | `DayCycleLayer` | Solo alfa: aparecen desde ~19:25; a las 06:30 quedan unas pocas |
| `Luna` | `Luna` | -45 | `DayCycleLayer` + `DayCycleArc` | Sale 19:24 por la derecha; a las 21:00 ya está alta |
| `Sol` | `Sol` | -40 | `DayCycleLayer` + `DayCycleArc` | Sale 05:30 por la derecha (a las 06:30 asoma sobre los árboles), se pone 19:30 por la izquierda |
| `NubesLejanas` | `NubesLejanas` (Tiled ×2) | -30 | `DayCycleLayer` + `ParallaxLayer` (`0.08` u/s) | 3 nubes, más lentas y apenas más apagadas: se distinguen cuando se cruzan |
| `NubesCercanas` | `NubesCercanas` (Tiled ×2) | -20 | `DayCycleLayer` + `ParallaxLayer` (`0.16` u/s) | 2 nubes grandes, al doble de velocidad |
| `Paisaje/Arboles` | `PaisajeRuta_Arboles_Sheet` (16 cuadros) | -8 | `SpriteFrameLoop` | Copas mecidas por el viento, detrás del pasto. Toma el tinte del `Paisaje` |
| `Paisaje` | `PaisajeRuta_SinCopas` (480×270, PPU 25, pivote abajo) | -7 | `DayCycleLayer` | Árboles, alambrado, ruta y tierra, sin cielo. `y = -5.4`: el lienzo de 480×270 cae sobre la pantalla |
| `Transito` | — (vehículos creados en runtime) + hijo `CartelRuta` | `SortingGroup` en -5 | `RoadTraffic` | Autos y camiones por la ruta, delante del paisaje y detrás de parrilla y clientes. Ver *Tránsito* abajo |

Sol y luna salen por la **derecha** (lo correcto en el hemisferio sur mirando al norte) a propósito: la fila de clientes
ocupa la mitad izquierda (slots en `x = −6, −3.4, −0.8…`, cabezas hasta `y ≈ 3.9`) y tapaba el amanecer y la luna.

#### `DayCycleLayer` — `Background/DayCycleLayer.cs` · `[RequireComponent(SpriteRenderer)]`
Claves `{ label, hour, color, sprite }` **en cualquier orden**; entre la anterior y la siguiente interpola lineal y
después de la última vuelve a la primera pasando por la medianoche. Las capas de cielo, nubes y paisaje comparten 10
claves: Madrugada 04:30 · Pre-alba 05:45 · **Amanecer 06:30** · Mañana 07:45 · Día 09:00 · Tarde 16:30 · Hora dorada 18:00 ·
Atardecer 19:00 · Anochecer 20:00 · **Noche 20:45**. El color **multiplica** al sprite: los dibujados en blanco (cielo,
sol, luna, estrellas) toman el color tal cual; en los que tienen arte (paisaje, nubes) blanco = el dibujo original.
`sprite` por clave es opcional: si las dos claves que rodean a la hora tienen sprites distintos se **funden** con un hijo
`Fundido` creado en runtime en `sortingOrder + 1`. Está para cuando Arte pinte la capa por momento del día en vez de teñirla.

#### `DayCycleArc` — `Background/DayCycleArc.cs`
Solo posición: `riseHour` → `risePoint`, `setHour` → `setPoint` (locales al padre, apenas bajo el horizonte para que el
paisaje los tape), `arcHeight` sobre la recta. `setHour < riseHour` = cruza la medianoche (luna). Fuera del arco espera
en la punta más cercana; ocultarlo es trabajo del alfa de su `DayCycleLayer`. Con el objeto seleccionado dibuja el recorrido (gizmo).

#### `ParallaxLayer` — `Background/ParallaxLayer.cs` · `[RequireComponent(SpriteRenderer)]`
Con la cámara quieta, el parallax es **deriva**: la capa se desliza en `x` a `driftSpeed` y la profundidad sale de la
diferencia de velocidades. El renderer pasa a `Tiled` con `tiles` (2) copias y el objeto se corre ±½ sprite; al dar la
vuelta salta un sprite entero y, como el dibujo se repite, no se ve. Requiere sprite al menos tan ancho como la vista
(19,2 u vs ~18,9 u a 16:9) y `Mesh Type = Full Rect`. Corre con `Time.deltaTime`: la pausa frena las nubes.

#### Arte — `Sprites/FondoCicloDia/`
Salen de `Fondo Vista Ruta.aseprite` (una sola capa, 14 colores planos) **separando por color**: el celeste del cielo
`(113,173,218)` pasa a transparente y el blanco de las nubes `(224,227,225)` va a dos tiras de 1920 px. Sol, luna y
estrellas son nuevos, dibujados en blanco con píxel de 4 px (PPU 25) para que peguen con los bloques de los árboles.
Todo `Point`, sin compresión, `Full Rect`. El `.aseprite` original no se tocó (lo sigue usando `SampleScene`).
`TutorialScene` usa el mismo prefab con `fallbackHour = 6.5`: sin `DayClock`, el cielo queda fijo en el amanecer.
⚠️ Si Arte retoca el fondo, hay que regenerar las capas — lo ideal es pasar el `.aseprite` a capas separadas.

**Para ajustar colores/horarios**: en Play, prender `overrideHour` en la raíz y mover el slider; editar claves en Play
se ve al instante (`OnValidate` reaplica), pero como todo cambio en Play **se pierde al salir**: pasar los valores al prefab.

#### Tránsito — `Background/RoadTraffic.cs` · objeto `Transito` · `[RequireComponent(SortingGroup)]`
Vehículos que pasan cada tanto por la ruta dibujada en el `Paisaje`. Implementa `IDayCycleVisual` (la hora le llega del
`DayCycleBackground`, igual que a las capas). Todo es runtime: en modo edición la ruta se ve vacía.

| Campo de inspector | Valor | |
|---|---|---|
| `vehicleTypes` | 6 tipos | `{ label, bodies[], lights, rollCycles[], lightsFrames[], cycleDistance, weight, speed (mín, máx) }`. Auto (4 colores, peso 3), Auto chico (3, 2), Camioneta (3, 2), Camión (2, 1,2), Camión con acoplado (2, 1), Micro (2, 0,6). Autos ~2,5–3,6 u/s, camiones ~1,8–2,5 |
| `lanes` | 2 carriles | `{ label, y, towardsRight, scale, speedMultiplier, haze, sortingOrder, spawnInterval }`. **Atrás**: `y = 1.46`, hacia la izquierda, escala 1,6 y velocidad × 0,8, `haze` azulado, order 0, cada 6–16 s. **Adelante**: `y = 0.76`, hacia la derecha, escala 2 y velocidad × 1, order 10, cada 5–14 s. Con escala 2 un pixel de arte mide lo mismo que el de los clientes; el camión con acoplado llega a la altura del cuello de un cliente y deja cielo libre arriba |
| `roadHalfLength` | `9.6` | Media ruta (el `Paisaje` mide 19,2 u): los vehículos entran y salen justo afuera |
| `minGap` | `3` | Espacio mínimo con el de adelante para entrar (en unidades: si se cambia la escala de los carriles, escalarlo igual) |
| `densityByHour` | curva 0–24 | Divide el intervalo del carril: 1 de 08:00 a 19:00, ~0,5 de madrugada y de noche. 0 = no pasa nadie |
| `tintSource` | `Paisaje` | Capa de la que toman el tinte vehículos y recortes (`DayCycleLayer.ColorAt(hora)`) |
| `lightsByHour` | curva 0–24 | Alfa de las luces: prendidas hasta 05:45, apagadas a las 07:15, se prenden de 19:00 a 20:00 |
| `occluders` | `CartelRuta` | Recortes del paisaje que van delante de la ruta |
| `prewarmSeconds` | `12` | Tránsito simulado al cargar, para no arrancar con la ruta vacía |

- **Carriles.** Se maneja por la derecha: mirando al norte (el sol sale por la derecha), el carril cercano va hacia la
  derecha y el lejano hacia la izquierda. El de atrás es el **parallax**: vehículos más chicos, más lentos y con bruma,
  dibujados detrás de los de adelante. `y` es la línea donde apoyan las ruedas; con `Transito` seleccionado se dibujan
  los carriles con una flecha (gizmo).
- **Sin sobrepasos.** El que entra nunca va más rápido que el último que entró en su carril mientras siga en la ruta, y
  espera `minGap` de espacio (si no, reintenta a los 0,5 s). Con velocidades constantes, nunca se pisan.
- **Color.** Carrocería = tinte del `Paisaje` × `haze` del carril: de noche quedan tan oscuros como el asfalto. Las luces
  (hijo `Luces`, order del carril + 1) **no se tiñen**: solo cambian de alfa con `lightsByHour`.
- **Ruedas y rebote.** `rollCycles` tiene un ciclo de frames por carrocería, **en el mismo orden que `bodies`**. El frame
  sale de la distancia recorrida (`distancia / (cycleDistance × escala del carril)`), no del tiempo: las ruedas giran según
  la velocidad y se frenan con la pausa. `lightsFrames` trae las luces de cada frame, para que sigan el rebote; tiene que
  tener la misma cantidad que los frames o se ignora. Lo que no tenga frames pasa quieto, con `bodies` / `lights`.
  Lo tienen los 6 tipos. `cycleDistance` según la rueda: 2,01 autos y micro (8 px), 2,51 camioneta (10 px), 1,51 camiones (6 px).
- **Orden de dibujo.** Dentro del `SortingGroup` (-5): carril de atrás 0/1, adelante 10/11, `CartelRuta` 100. El grupo
  entero queda sobre el `Paisaje` (-7) y su fundido (-6), y **debajo del mostrador** (`Mostrador`, -4), de `Grill`/`ToBuild`
  (-3), la parrilla (-2) y los clientes (10/11). Hasta 2026-11-19 el grupo iba en -3 y el paisaje en -5: el mostrador (-4)
  quedaba detrás del tránsito, y el poste del cartel, que baja más que la ruta, se dibujaba encima. El cuerpo del cliente (`Personaje`) va en 0
  y lo tapa `MostradorFrente/MostradorBorde` (12, solo el borde superior recortado de `Mostrador Parrilla Frente`, en
  `GameScene`): las piernas quedan detrás del mostrador. La `Radio` va en 13 para seguir apoyada delante del borde.
- **`CartelRuta`.** El poste del cartel RUTA 40 cruza la ruta por delante, así que se recortó del `Paisaje` (los 3 colores
  del cartel, que no aparecen en ningún otro lado del dibujo) a `Sprites/FondoCicloDia/CartelRuta.png` (68×258 px, PPU 100,
  pivote al centro) y se ubicó **pixel exacto** sobre el original (`x = -7.38, y = 1.25`). Toma el mismo tinte que el
  paisaje: sin un vehículo detrás no se distingue. ⚠️ Si Arte mueve o redibuja el cartel en el `Paisaje`, hay que
  regenerar el recorte. Si el `Paisaje` pasa a usar sprites por clave (fundido), el recorte no los sigue.
  **Desde 2026-11-19** el `Paisaje` (`PaisajeRuta`) **no trae cartel** y `CartelRuta` vuelve a estar **prendido en el
  prefab** (las tres escenas) con `Cartel Ruta 40.png` (19x64, PPU 25), en `x = -7.42, y = 0.2`: mismo centro de poste y
  mismo borde de arriba de la placa (y = 1,48) que el cartel pintado en `PaisajeSinArboles`. Es más grande que aquel porque
  está dibujado a la escala del paisaje nuevo. Tapa el carril de adelante (order 100 en el `SortingGroup`) y en `GameScene` el
  poste queda detrás del mostrador. El artista lo exportó también sobre el lienzo de 480x270 en (231,104), pero se usó la
  ubicación del cartel viejo.
  **Desde 2026-11-12** el `SpriteRenderer` está **apagado** (el `Paisaje` de entonces, `PaisajeSinArboles`, traía su propio
  cartel chico de ~13x30 px) y el sprite es el dibujo nuevo del artista, `Cartel Ruta 40.png` (19x64, PPU 25), que ya no
  calza con el pintado. Para usarlo hay que borrar el cartel del `Paisaje` y ubicarlo donde corresponda.
- **Pool.** Los vehículos (`Vehiculo` + hijo `Luces`, dos `SpriteRenderer` con el material del `Paisaje`) se crean al
  necesitarlos y se reusan; los mueve el propio `RoadTraffic` en su `Update`, con `Time.deltaTime` (la pausa los frena).
- **Arranque.** Simula `prewarmSeconds` en el primer `Update` y no en `Start`: para entonces el `DayCycleBackground` ya
  pasó la hora (en su `Start`), así los primeros vehículos salen con el color que corresponde.
- Como va en el prefab, hay tránsito también en `MainMenuScene` (a las 06:30, con luces) y en `EndScene`.

**Arte — `Sprites/FondoCicloDia/Vehiculos/` (placeholder).** Pixel art generado por script con la paleta del `Paisaje`,
a **PPU 25** (un pixel de arte = 4 px, como sol y luna; con la escala 2 del carril de adelante, 8 px), `Point`, sin compresión. Por tipo: `<Tipo>_<Color>.png` (una
carrocería por color) y `<Tipo>_Luces.png` (faros, haz de luz y luces traseras prendidos). **Requisitos para reemplazarlos**:
dibujados **mirando a la derecha** (el carril que va a la izquierda los espeja con `flipX`); carrocerías y luces de un tipo
en el **mismo lienzo** (la carrocería + el largo del haz por delante) y con el **mismo pivote**, al pie (`y = 0`) del
**centro de la carrocería**, así al espejar el vehículo queda en el lugar y el haz pasa al otro lado. Las luces van
dibujadas a pleno color: el script solo les cambia el alfa.

**Spritesheets animados — `Sprites/Environment/DayCycle/Vehicles/<Tipo>_<Color>_Sheet.png`.** 24 frames (grilla 6×4; el micro y el acoplado 4×6, para no pasar los 2048 px de `maxTextureSize`) a
resolución x4 y **PPU 100**: miden lo mismo que el sprite quieto, pero la carrocería puede moverse de a 1/4 de pixel de
arte. Son 2 vueltas de rueda (12 posiciones de 60°, 2 frames cada una) y un rebote: baja 1/2 pixel en los frames 10 a 14.
`<Tipo>_Luces_Sheet.png` tiene solo las 3 alturas del rebote (0, 1/4 y 1/2 pixel), que `lightsFrames` repite según el
frame. El sprite quieto sigue en uso: da el tamaño del vehículo al entrar.

---

### 3.10 Opciones del jugador

#### `GameSettings` — `Settings/GameSettings.cs` · estática
```csharp
struct SettingsData { resolutionWidth, resolutionHeight, FullScreenMode displayMode, int targetFps /* <= 0 = sin límite */,
                      bool vSync, InputMode inputMode, string language /* "es", "en" */, bool tutorialHints,
                      float musicVolume, float sfxVolume /* 0..1 */;
                      static Defaults; bool Equals(SettingsData) }
static SettingsData Current;               // carga perezosa de init.cfg en el primer acceso
static void ApplyCurrent();                // Init.Awake
static void ApplyAndSave(SettingsData);    // botón Aplicar del menú de opciones
static void SetVolumes(float music, float sfx);  // sliders de la pausa: se escucha ya, sin tocar el disco
static void SaveVolumes();                 // al cerrarse la pausa, solo si cambiaron
static void ApplyVolumes();                // Init.Start: el mixer ignora los SetFloat del Awake de la primera escena
static event Action<SettingsData> OnApplied;
static IReadOnlyList<string> LearnedHints;                // ids de los carteles del tutorial ya aprendidos
static void SaveLearnedHints(IEnumerable<string> ids);    // la reemplaza y guarda (la llama TutorialProgress)
```
`init.cfg` (`persistentDataPath`) sigue siendo `Clave=Valor`: `ResolutionX`, `ResolutionY`, `DisplayMode`
(`ExclusiveFullScreen`/`FullScreenWindow`/`Windowed`), `TargetFPS`, `VSync`, `InputMode`, `Language`, `TutorialHints`
(`true`/`false`), `MusicVolume` / `SfxVolume` (0 a 1, punto decimal) y `TutorialDone` (ids separados por coma). El `Fullscreen=true/false`
viejo se sigue leyendo si falta `DisplayMode`. Claves desconocidas se conservan al reescribir. Sin archivo, se crea con
los defaults: **resolución nativa del monitor**, sin bordes, VSync **sí** (lo mismo que ya tenía el Quality `Ultra`),
120 FPS, control `Auto`, **idioma del sistema** (`Loc.DetectSystemLanguage`: el del SO si hay columna para él, si no inglés)
y ayudas **sí**. `Language` guarda el código (`es`, `en`); un `init.cfg` viejo con `Spanish`/`English` se sigue leyendo
(`Loc.Resolve`).

`TutorialDone` es **progreso, no una opción**: no pasa por `SettingsData` ni por el menú (así *Aplicar* y *Volver* no lo
tocan). Lo maneja `TutorialProgress` (ver 3.7 → *Carteles contextuales*), que reescribe el archivo con cada cartel aprendido.

Aplicar: `Screen.SetResolution` **solo si cambió** algo (Init corre cada vez que se vuelve al menú y reaplicar parpadea la
ventana) · `QualitySettings.vSyncCount` y `Application.targetFrameRate` (con VSync va `-1`: Unity ignora el tope) ·
`InputManager.SetInputMode` · `Loc.SetLanguage(language)`. Si las ayudas pasan de *No* a *Sí*, `TutorialProgress.Reset()`:
prenderlas es pedir el tutorial de nuevo. Apagarlas no borra nada.

#### Menú de opciones — `UI/Options/` · prefab `Prefabs/UI/OptionsPanel.prefab`
Dos instancias, las dos arrancan apagadas:
- **`MainMenuScene`**: hijo del `Canvas`, hermano de `MainMenuPanel`. El botón **OPCIONES** llama
  `MainMenuPanel.OpenOptions`, que oculta `hideWhileOptionsOpen` (subtítulo y botones; el título queda) y abre el panel;
  al cerrarse (`OnClosed`) los vuelve a mostrar.
- **`PauseCanvas.prefab`** (prefab anidado, ventana centrada): el botón **OPCIONES** (entre *Terminar jornada* y *Salir
  del juego*, sin ícono) lo abre desde `PauseMenuHandler`, que oculta `VerticalContainer` (sliders + botones) mientras
  está abierto. Sirve en `GameScene` y `TutorialScene`. Para que entraran cuatro botones, `ButtonContainer.spacing`
  bajó a 12 y `VerticalContainer` subió 45 px.

**7 filas en la misma ventana.** En el menú principal la ventana (1100×740, 110 px debajo del centro) ya toca el título
"PARRILLA 40", así que no puede crecer hacia arriba, y abajo le quedan 60 px. Con la fila *Ayudas* se achicó el paso:
filas de **64 px con 6 de separación** (eran 68 + 8), `Rows` en −118 con 490 de alto y `Header` en −20 (era −30). Una
fila más no entra así: habría que agrandar la ventana y bajar el título, o pasar a pestañas.

**Esc con Opciones abierto en la pausa.** En teclado `Back` y `Pause` son la misma tecla. `OptionsMenuPanel.AnyOpen`
(hay un panel abierto **o se cerró este frame**) lo consulta `GameManager` antes de alternar la pausa: Esc cierra las
opciones y el juego sigue pausado, corra primero el `Update` que corra. Con gamepad el panel se cierra con B (`Back`)
**o con Start/Options (`Pause`)**: `OptionsMenuPanel.Update` escucha las dos acciones, porque en teclado Esc es las dos
cosas y con gamepad el botón de pausa es otro — si solo escuchara `Back`, Start no haría nada (GameManager lo ignora).

| Pieza | Qué hace |
|---|---|
| `OptionsMenuPanel` | Al abrir copia `GameSettings.Current` a un `pending` y llena las filas. Las flechas editan `pending`; **APLICAR** (habilitado solo si `pending` difiere de lo guardado) llama `ApplyAndSave`; **VOLVER**, `GameAction.Back` (Esc · B/○) o `GameAction.Pause` (Start/Options) cierra y **descarta** lo no aplicado. Resoluciones = `Screen.resolutions` sin repetir por frecuencia (+ la guardada si no está). FPS: 30/60/120/144/240/sin límite; con VSync la fila se apaga y muestra "VSYNC". Pantalla: completa (exclusiva, solo Windows) / sin bordes / ventana. Controles: automático / teclado y mouse / joystick. Idioma: una opción por columna de las tablas (`Loc.Languages`), con el nombre de cada idioma en su idioma (`language.name`). Ayudas (`TutorialHintsRow`, clave `options.hints`): sí / no, y a la izquierda del selector el botón **REINICIAR** (`ResetButton`, copia chica de VOLVER; `resetHintsButton` + `resetHintsLabel`). **Es la única acción del menú**: al apretarlo llama `TutorialProgress.Reset()` y el texto pasa a LISTO hasta cerrar el panel; no espera a APLICAR y VOLVER no lo deshace. En la partida los carteles vuelven al reanudar. Se apaga (chapa y texto a 0.45) si no hay nada aprendido o si la fila está en No; el texto lo escribe el script (`options.hints.reset` / `.done`), sin `LocalizedText` |
| `OptionSelectorUI` | Fila "ETIQUETA  < valor >". `SetOptions`, `SetIndex`, `SetInteractable` (apaga flechas + `CanvasGroup.alpha`), `SetDisplayOverride`, `SetNote`, `event OnValueChanged(int)`. Las flechas son `Button` comunes: entran solas en la navegación del gamepad (nota 35) |

### 3.11 Localización — `Localization/` · `Resources/Localization/*.csv`

Sistema propio, sin paquetes (se descartó `com.unity.localization` por el setup que pide). **Español es el idioma
fuente**: cualquier celda vacía cae al español y, si tampoco está, se muestra la clave (con un warning, una vez).

#### `Loc` — `Localization/Loc.cs` · estática
```csharp
const string SourceLanguage = "es";
static event Action OnTextsChanged;            // cambió el idioma o un token: los textos visibles se reescriben
static Func<string,string> TokenResolver;      // resuelve [[Accion]] (lo instala InputPrompts)
static string Current;                         // "es" / "en"
static IReadOnlyList<string> Languages;        // columnas de las tablas, en orden
static string Get(key), Format(key, params args), GetOrDefault(key, fallback)
static bool TryGet(key, out value), Has(key)
static List<string> GetPool(prefix)            // prefix.1, prefix.2... (frases de clientes)
static string GetLanguageName(code)            // fila language.name: "Español", "English"
static void SetLanguage(code), RefreshTexts(), Reload()
static string Resolve(code), DetectSystemLanguage()
```
Carga perezosa: el primer acceso lee **todas** las tablas de la carpeta (`Resources.LoadAll<TextAsset>`) y toma el idioma de
`GameSettings`. `GameSettings.Apply` llama `SetLanguage` (menú de opciones), que dispara `OnTextsChanged`. En modo edición
(fuera de Play) siempre responde en español.

**Formato de las tablas.** Primera fila `key,es,en,...` (el encabezado es el código ISO del idioma); una fila por clave.
Separador autodetectado (`,` `;` o tab: Excel en español guarda con `;`), comillas RFC 4180, `\n` dentro de una celda =
salto de línea, filas vacías o que empiezan con `#` = comentarios. Se editan en Excel/Sheets (UTF-8).
`{0}` son argumentos de `Loc.Format`. `[[Accion]]` es un token: ver `InputPrompts`.

**Sumar un idioma:** agregar la columna (p. ej. `pt`) en cada CSV y su fila `language.name`. El menú de opciones lo lista
solo. `DetectSystemLanguage` ya mapea los idiomas comunes de `SystemLanguage` a su código. Revisar que las fuentes tengan
sus caracteres (nota 30).

| Pieza | Qué hace |
|---|---|
| `LocalizedText` | Componente sobre un `TMP_Text` con un texto **fijo** (botón, título, panel del tutorial): `key` serializada; escribe `Loc.Get(key)` en `OnEnable` y en cada `OnTextsChanged`. En el Editor el TMP conserva el texto en español. Está en 129 textos: menú principal, opciones, pausa, oferta de tutorial, tienda, popups de `EndScene`, `EndScreen` y los 27 paneles de tutorial en uso |
| Textos armados por código | `Loc.Get`/`Loc.Format` en el script que escribe el texto (HUD, burbujas, tienda, derrota, strikes, mensajes de entrega). Los que pueden quedar en pantalla al cambiar el idioma escuchan `OnTextsChanged` |
| Nombres de ítems | `ItemDataSO.nameKey` → `DisplayName`, `UpgradeSO.descriptionKey` → `DisplayDescription`, y lo mismo en `BreadSO` / `SideSO`. Clave vacía = se muestra el nombre serializado tal cual: es lo que pasa con **cortes y toppings, que no se traducen**. Los puntos de cocción: `MeatHoverText.GetStateDisplayName` (`cooking.*`: Raw, Rare, Medium, Well Done, Overcooked, Burnt) |
| `InputPrompts` — `Input/InputPrompts.cs` | Resuelve `[[Accion]]` (nombres de `GameAction` + `PointerPrimary`/`PointerSecondary`) con la tecla o botón **del binding real** en el control activo: teclado (`input.key.<control>`, o la tecla en mayúsculas), Xbox/genérico (`input.xbox.<control>`) o PlayStation (`input.ps.<control>`). Devuelve en negrita. Al cambiar de esquema o de familia de gamepad llama `Loc.RefreshTexts`, así el tutorial pasa de "Q" a "LB"/"L1" en vivo. `GetControl(acción, esquema)` da el control físico del binding ("q", "leftShoulder") y `GetLabel(acción, esquema, familia)` el nombre para un control que no es el activo: los usa `InputGlyphSetSO` para los íconos de los carteles |
| `LocalizationTools` — `Editor/` | Menú `Tools/Localización/`: **Validar tablas** (celdas vacías, `{n}` o `[[tokens]]` que no coinciden con el español, tokens inexistentes, claves usadas en código o assets que no están), **Recargar tablas**, **Siguiente idioma (Play)** (solo la sesión) y abrir la carpeta. Inspector de `LocalizedText` con el texto de cada idioma |

### 3.12 Game feel — `Feel/` (solo presentación)

Regla de la carpeta: **el feedback acompaña al resultado lógico, nunca lo demora ni lo cambia**. Nada de esperas, bloqueos de
input, hit-stop ni `Time.timeScale`. Un objeto con collider (algo que se agarra, se clickea o recibe drops) **no se escala ni
se mueve** para un efecto: o se corre solo el dibujo con el collider compensado (`SettleOffset`), o se anima un fantasma
(`SpriteGhost`), o se usa otro canal (color).

| Pieza | Qué hace | Dónde se usa |
|---|---|---|
| `FeelEase` | `OutCubic`, `InCubic`, `InQuad`, `OutBack`, `Bump` (campana 0→1→0). Puras, sin allocations | Todo lo de abajo, `SlidingPanel`, `GrillLayerToggle`, `StockPanelSlot` |
| `ScalePunch` | `Punch(t, amount, dur, unscaled)` / `PopIn(t, from, dur, unscaled)`. Se agrega solo al transform. Reiniciable sin acumular; si otro script reescribe la escala en el medio (un layout), esa pasa a ser la base. Se apaga solo al terminar | Visuales de sides/toppings del plato (`BuildFoodDropZone.SpawnPlateVisual`), contador de la celda de stock, contenedores de clientes y hora del HUD, ícono y stock de la tarjeta de tienda, cantidad −/+ |
| `SpriteGhost` | `Spawn(SpriteRenderer, Motion)`: copia sprite, color, flip, orden, material y tamaño en mundo; sin collider. `Motion.Echo` (onda detrás de algo apoyado), `Vanish` (se achica, sube y se apaga), `Into(punto)` (viaja y se apaga). Pool estático (se vacía solo al cambiar de escena); tiempo escalado por defecto (la pausa lo congela) | Corte que entra al plato (eco) y pan que lo vuelve sándwich (`MeatTransferBuffer`), plato limpiado o entregado (desvanecido), undo de side/topping, tacho (`TrashZone`: lo tirado cae por la boca + eco del tacho), cenizas (`GameManager.CleanAshes`), cliente que se va (`CustomerView.PlayLeave`), pieza del stock en la mano que vuelve a la celda, eco del botón de capa |
| `SettleOffset` | POCO: corrimiento que arranca en *dónde se ve − dónde quedó* y se apaga (OutCubic + saltito opcional). El dueño lo suma a la posición y le resta lo mismo al `offset` del collider | `Meat` (mismo canal que el flote: `floatOffset`, así `RestPosition`, burbuja, humo y aviso quedan en el lugar real), `Coal`, `BuildDraggableFoodItem` (vuelta al panel), `CustomerView` (llegada y cambio de lugar, sobre la raíz visual) |
| `UIPopIn` | En cada `OnEnable`: fundido (CanvasGroup, se agrega solo) + crecimiento con rebote, tiempo sin escalar. Nunca bloquea raycasts. `Ensure(window)` lo suma por código | `PauseCanvas/Panel/VerticalContainer`, `OptionsPanel/Window` (en los prefabs); popups de `EndScene` (`StrikeEndPopup` y `RunDefeatScreen` lo agregan en `Awake`) |
| `SceneFadeIn` | DDOL creado en `BeforeSceneLoad`: toda carga de `SceneManagementUtils` funde a negro en 1 s (`FadeOutThenLoad`; la carga real y la limpieza de `RestartRun`/`ReturnToMainMenu` corren recién en negro) y cada escena nueva entra desde negro en 1.35 s, ambas con `InOutCubic`. En la salida bloquea clicks de UI y descarta cargas repetidas (gana la primera); en la entrada no bloquea. Debajo del cursor del gamepad, orden 31000. ⚠️ Toda carga se demora 1 s: no llamar `SceneManager.LoadScene` directo | Todas las escenas |

**Comportamientos por sistema** (todos con valores en el inspector, header *Feedback* / *Drop Settle* / *Arrival…*):

- **Parrilla.** `Meat.OnWorldPointerUp`: la lógica coloca la pieza igual que antes y el dibujo llega desde donde se soltó
  (`settleSeconds` 0.12, `settleHop` 0.06) y larga el puff del flip al apoyarse; si no entra, vuelve deslizando al origen
  (`rejectReturnSeconds`). Agarrarla a mitad de un asentado lo corta y toma su lugar real como origen; el flip también lo
  corta. `Meat.PlayDropSettle(desde)` lo usan el stock, la bandeja y el plato al devolverla a la grilla. `Coal` igual
  (`PlayDropSettle`). ⚠️ Soltar carne en cualquier lado la sigue llevando al bloque libre más cercano (regla existente).
- **Capas.** `GrillLayerToggle`: los colliders cambian al instante; el alfa de cada capa se funde en `layerFadeSeconds` (0.12,
  sin escalar) y el botón larga un eco. Buffers reusados, sin `GetComponentsInChildren` con array.
- **Stock.** `StockPanelSlot`: el ícono (hijo sin collider) crece con el puntero encima y late mientras su ítem está en la
  mano. `StockPlacementMode`: la pieza del puntero aparece con pop, se mece, se sacude rojiza si el click no pudo y, al
  soltarla sin usarla, vuelve volando a la celda (el stock no se tocó). El contador
  da un golpe cuando cambia la cantidad de la misma variedad y se tiñe (`lowCountColor`) con `lowCountThreshold` (3) o menos.
  `StockPanelTab`: aclara al hover y destella solo si el panel realmente cambió (un rechazo del tutorial no destella).
- **Paneles.** `SlidingPanel`: ease-out (responde en el mismo frame) con rebote leve al abrir (`openOvershoot`), cerrar sin
  rebote; `opaqueBackground` fuerza alfa 1 en el fondo (con espacio de color lineal el 0.96 dejaba ver nubes y autos).
- **Plato.** Side/topping nuevo con pop; corte que entra con eco; limpiar (C) o entregar desvanece lo que había (en el plato o
  sobre el cliente). `BuildDraggableFoodItem` crece al agarrarlo (collider compensado en tamaño y offset) y, si el plato no lo
  acepta, vuelve deslizando; aceptado vuelve al toque porque el plato ya lo muestra.
- **Clientes.** `CustomerView.Awake` pasa todos los hijos a una raíz `Visual` (posiciones locales intactas): el collider de
  pick queda en la raíz. Llegada: sube `arrivalRise` y el cuerpo aparece. `CompactSlots` llama `MoveToSlot`: la posición real
  cambia al instante y el dibujo camina con un paso. `RemoveCustomer` llama `PlayLeave` antes del `Destroy` (fantasma del
  cuerpo hacia la izquierda, `leaveDrift`). Reacción de rechazo y feedback terminan la llegada antes de tocar el color.
- **HUD.** Golpe del contador de clientes al llegar uno; la hora se tiñe (`closedTimeColor`) y golpea al cerrar el local.
  Pausa y deshacer usan `MenuButtonHover` (agregado por código: `MenuButtonHover.Ensure`).
- **Menús.** Botones de la pausa con `MenuButtonHover`, Bungee y texto claro (antes LiberationSans gris oscuro sobre chapa
  oscura). Botones de los popups de `EndScene`: chapa dorada (acción principal) / oscura (secundaria) en `Sliced` con
  `pixelsPerUnitMultiplier` 1.333 (antes usaban el riel de un slider, `Barra Sin Bolita`, que tachaba el texto).
- **Tienda.** Compra concretada: golpe del ícono y del stock de la tarjeta; −/+ golpean la cantidad.
- **Cartel de resultado (propinas).** `CustomerFeedbackBubble` pasó al diseño de las burbujas de pedido y de carne (ver
  3.5 → *Feedback de entrega*). `WorldBubbleStyle` suma la paleta común (`PanelColor`, `BorderColor`, `TitleColor`,
  `DetailColor`) y la de montos (`MoneyGood/Warn/Half/Bad` + `*Hex`), que también usa la preview del arrastre: antes
  era verde y amarillo claros (`#4ADE80`, `#FACC15`) sobre el panel crema y casi no se leía.

## 4. Puntos de entrada e inicialización

### 4.1 Arranque de la aplicación

```
MainMenuScene (build index 0)
  ├── Init.Awake() → GameSettings.ApplyCurrent()   ← aplica las opciones del jugador (ver 3.10)
  │     lee %USERPROFILE%/AppData/.../init.cfg  (Application.persistentDataPath)
  │     aplica Screen.SetResolution (si cambió) + vSyncCount/targetFrameRate + InputManager.SetInputMode + Loc.SetLanguage
  ├── MainMenuIntro (en MainMenuPanel, Feel/MainMenuIntro.cs): intro cada vez que se abre la escena, saltable
  │     (cualquier tecla, click, A/B/Start). Todo es función del tiempo transcurrido (Evaluate): saltar = ir al final.
  │     · Fundido inicial (anticipación): velo IntroVeil creado en runtime, último hijo del Canvas, sin raycast, color del
  │       velo de SceneFadeIn. 0,2 s en negro + 0,9 s a la noche quieta. Los tiempos de abajo cuentan desde ahí (~4,2 s total)
  │     · Amanecer: DayCycleBackground.SetScriptedHour 05:00 → 06:30 (InOutCubic, 0,3–2,7 s). Se fija en Awake, antes
  │       del Start del fondo, para que el primer frame ya sea de noche. Al terminar, ClearScriptedHour (fallbackHour = 6.5)
  │     · HaloSol (objeto de escena, no del prefab; Sprites/FondoCicloDia/HaloSol.png, 160 px a PPU 25, anillos de alfa
  │       escalonado, order -42: sobre el cielo, detrás de sol, nubes y árboles): sigue al sol, crece 0,25 → 1 y se apaga
  │     · Título: Text y Shadow caen con OutBack, la sombra 0,05 s después · Subtítulo: letra por letra (maxVisibleCharacters)
  │     · BandaTitulo (primer hijo de Title, desde 2026-11-19): Image negra con alfa 0,5 y sprite
  │       Sprites/UI/Menus/BandaTitulo.png (degradé vertical, Bilinear), 4000x451 px del canvas, de y=17 a y=468 desde
  │       arriba: oscurece el paisaje detrás del título y el subtítulo para que no se pierdan entre los árboles.
  │       No se anima: aparece con el CanvasGroup del título. Sin raycast. La oscuridad se ajusta con el alfa del color
  │     · Botones: sube el contenedor Buttons y cada botón entra por alfa (CanvasGroup agregado en runtime). No se anima
  │       escala ni posición por botón: RetroMenuButton escribe la escala cada frame y el VerticalLayoutGroup la posición
  │     · Desplazamientos de UI redondeados a 4 px de referencia (pixelStep). Tiempo unscaled, delta topeado a 1/30
  │     · El CanvasGroup del menú bloquea clicks y Submit hasta el final; tras un salto se libera 0,15 s después, así la
  │       misma tecla no aprieta JUGAR. Se bloquea en Start (no Awake): JUGAR ya quedó seleccionado en su OnEnable
  ├── MainMenuOutro (en MainMenuPanel, Feel/MainMenuOutro.cs): salida de ~3,75 s al apretar SALIR, "se cierra la jornada".
  │     Arranca apagado; MainMenuPanel.ExitGame lo prende con Play(Quit) y bloquea el CanvasGroup del menú.
  │     · 0–0,6 s: botones se hunden y apagan de arriba a abajo, subtítulo se borra desde el final, título sube y se va
  │     · 0,4–3,0 s: time-lapse del día entero, de la hora actual del fondo a 21:00 (InOutCubic): el sol cruza y se pone
  │       por la izquierda hacia t ≈ 2,4 s, con destello del HaloSol (1,95–2,65 s, antes de que sea de noche)
  │     · 2,8–3,6 s: fundido a negro (velo OutroVeil, color de SceneFadeIn) + 0,15 s en negro → Quit
  │     · Cualquier tecla/click/A/B/Start sale en el acto, salvo los primeros 0,25 s (la pulsación que apretó SALIR)
  │     Helpers compartidos con la intro (Progress, Snap, velo, halo, entrada de salto): Feel/MenuSequence.cs (estática)
  └── MainMenuPanel: versión (Application.version) · Jugar → ModeSelectPanelUI (Modo Historia: Continuar / Cargar Día / Nueva Historia · Contrarreloj: Fácil / Medio / Difícil) · Opciones → OptionsPanel · Salir → MainMenuOutro, después Quit (en Editor, sale de Play; sin outro asignado cierra en el acto)
        botones con MenuButtonHover (escala al hover/click, unscaled) sobre sprites Boton Comenzar / Boton Continuar
        └── Al elegir modo, SceneManagementUtils prepara GameSession + StorySaveSystem (hidrata save.dat si corresponde) y carga GameScene (o EndScene directo si Historia quedó guardada en tienda): si las ayudas están prendidas, los carteles del tutorial aparecen solos (TutorialHints, ver 3.7)

[RuntimeInitializeOnLoadMethod]
  InputManager.ResetStatics()                SubsystemRegistration  → Instance / OnSchemeChanged a null
  InputManager.Bootstrap()                   BeforeSceneLoad        → instancia Resources/InputManager.prefab (DDOL)
  SceneManagementUtils.Initialize()          BeforeSceneLoad        → engancha SceneManager.sceneLoaded
  SlidingPanel.ResetStaticState()            SubsystemRegistration  → limpia OpenPanels / OnAnyPanelOpenChanged
  Loc.ResetStatics() / GameSettings          SubsystemRegistration  → tablas e idioma se releen en el primer acceso
  GameModeCatalogSO.ResetCache()             SubsystemRegistration  → limpia caché de Resources/GameModeCatalog
  GameSession.ResetForDomainReload()         SubsystemRegistration  → vuelve sesión activa a defaults limpios
  GameSaveFile.ResetForDomainReload()        SubsystemRegistration  → invalida caché en memoria de save.dat
  StorySaveSystem.ResetForDomainReload()     SubsystemRegistration  → limpia banderas de hidratación de Historia
  TimeAttackRecords.ResetCache()             SubsystemRegistration  → invalida vista cacheada de récords
  InputPrompts.Install()                     BeforeSceneLoad        → Loc.TokenResolver + refresco al cambiar de control
  CustomerFeedbackSelfCheck                  AfterSceneLoad         → asserts de la tabla de propinas
```

### 4.2 Orden de inicialización en `GameScene`

| Fase | Qué corre |
|---|---|
| `Awake` | Singletons se registran (`GameManager`, `UIManager`, `AudioManager`, `CoolerSystem`+DDOL, `PlayerWallet`+DDOL, `ToppingStock`+DDOL, `CoalConsumptionTracker`+DDOL, `BuildUndoHistory`, `HudManager`, `StockPanelController`, `ToppingsPanelController`). `GrillSystem.AssignGridCoordinates`. `CoolerSystem.BuildInitialStockRuntime()` (o restaura backup). `CustomerView.CachePickBounds` |
| `OnEnable` | Paneles y UI se suscriben a `OnViewChanged` / `OnInventoryChanged` / `OnMoneyChanged`; `CustomerView` a `OnAnyPanelOpenChanged` |
| `Start` | `ViewManager.Show(Grill)` · `SlidingPanel.Start` → `OnPanelStarted` + `Close(true)` (arrancan cerrados) · `GrillSystem.SetupCoalStackCounters` · `CustomerSystem` calcula la noche, resuelve capacidad y paciencia, crea `OrderSystem` y lanza `StartNight()` (arranca el `DayClock`) · `GameManager` fuerza visibles los visuales de carne, se suscribe a `OnNightEnded` y publica el día en el HUD · `MeatTransferBuffer.RefreshVisuals()` · `UpgradeUnlockActivator` activa `Radio` si corresponde |
| `Update` | Ver 4.3 |

> ⚠️ `TutorialManager.Start` y `CustomerSystem.Start` pueden correr en cualquier orden: el spawn forzado del tutorial espera un frame y reintenta hasta 5 s.

### 4.3 Game loop (por frame)

| Componente | `Update` |
|---|---|
| `InputManager` (**primero**, orden -1000) | Esquema activo → puntero (mouse o cursor virtual) y flancos de los botones → alimenta el mouse virtual de la UI → configura el módulo del `EventSystem` si cambió → `WorldPointerDispatcher.Tick` (manda los `OnWorldPointerXXX` del frame, antes de cualquier otro `Update`, como el `SendMouseEvents` nativo) |
| `GameManager` | `Pause` → `UIManager.PauseGame/UnPauseGame` (ignorada durante el diálogo de oferta); con `GamePause.IsPaused` corta el resto de los comandos. Acciones de 4.4 |
| `GrillSystem` | `UpdateHeatPropagation()` — recalcula el calor de todos los slots |
| `GridSlot` (×N) | Quema carbones → calcula calor interno → `meat.Cook(totalHeatReceived)`; `LateUpdate`: heat glow |
| `Meat` | Efectos (humo de quemado); si está agarrado: `HandleHeldInput` + `UpdateHoverPreview` |
| `PlateDeliveryDraggable` (×cortes en plato) | Pick propio + drag + hover de cliente + drop |
| `CustomerSystem` | Descuenta paciencia (salvo `IsInFeedback`; el cambio por faltante no la frena) y dispara `TriggerAngryLeaveFeedback` a los `IsAngry` |
| `CustomerView` | `RefreshPatience` (color + temblor) |
| `GrillNotificationManager` | Si la vista ≠ `Grill`: reagrupa carnes y refresca burbujas. **Nunca ocurre** con vista única. Ya no está en `GameScene` y no se crea solo (solo queda la instancia de `TutorialScene`) |
| `DayClock` | Avanza la hora con `Time.deltaTime`; al llegar al cierre se detiene y emite `OnClosingTime`. Escribe el HUD solo cuando cambia el texto |
| `DayCycleBackground` | Lee `DayClock.CurrentHour` (o la hora fija / el override), la acerca con tope `catchUpHoursPerSecond` y, **solo si cambió**, se la pasa a las capas (`DayCycleLayer` → color/sprite, `DayCycleArc` → posición). Ver 3.9 |
| `ParallaxLayer` (×2) | Desliza las nubes con `Time.deltaTime` y da la vuelta cada 19,2 u |
| `RoadTraffic` | Mueve los vehículos de la ruta con `Time.deltaTime`, saca los que terminaron de pasar y larga los nuevos por carril. El primer frame simula el arranque (`prewarmSeconds`). Ver 3.9 → *Tránsito* |
| Corrutinas | `CustomerSystem.SpawnLoop` (espera `NextSpawnDelaySeconds()`: ritmo base de la jornada × curva de afluencia; sin reloj, `spawnIntervalSeconds`) · `CustomerFeedbackBubble.FeedbackSequenceRoutine` · `SlidingPanel` slide (unscaled) · `MoneyPopup` vuelo |
| `CoalStackCounter` (×60) | **`LateUpdate`**: cuenta el stack del slot; solo toca texto/`SetActive` si el conteo o la visibilidad cambiaron |

### 4.4 Controles

Bindings en `Assets/Input/GameControls.inputactions` (mapa `Gameplay`): cambiar una tecla o un botón es editar el
asset, no código. Gamepad en notación Xbox / PlayStation.

| `GameAction` / puntero | Teclado + mouse | Gamepad | Contexto | Acción |
|---|---|---|---|---|
| Seleccionar | mouse | stick izquierdo / cruceta | Global | Salta al elemento más cercano en esa dirección (3.1 → *Input*); arrastrando, solo entre destinos |
| Cursor libre | mouse | stick derecho | Global | Mueve el puntero libre, para apuntar fino |
| `PointerPrimary` | click izquierdo | A / ✕ | Global | Agarrar / soltar / click (mundo y UI) |
| `PointerSecondary` | click derecho | X / □ | sobre carne en parrilla | `Meat.Flip()` |
| `PointerSecondary` | click derecho | X / □ | sobre una pila de carbón (capa carbón) | `Coal.OnWorldPointerOver` → limpia **todas las cenizas de esa pila** (`Coal.DiscardAshesIn(slot.stackedCoals)`); los encendidos quedan. Ignorado con stock o una pieza en la mano |
| `PointerSecondary` | click derecho | X / □ | sobre la **burbuja de pedido** del cliente (no el cuerpo) | `CustomerView.OnWorldPointerOver` → `GameManager.TryChangeOrderForMissingCut(customer)`: informa el corte faltante y sustituye el pedido por un corte con stock (propina anulada). La burbuja lleva fijo el ícono del click derecho / X / □ (esquina inferior derecha, `CustomerSystem.inputGlyphs`) |
| `Pause` | `Esc` | Menu / Options | Global | Pausa / reanudar vía `GamePause`: congela tiempo, audio e input del mundo y cancela arrastres. Ignorada mientras hay un diálogo con pausa propia (`GamePause.SetDialogPaused`; hoy ninguno) |
| `ToggleStockPanel` | `Q` | LB / L1 | Parrilla | Abre / cierra el **StockPanel**. Abrir pide `TutorialManager.CheckStockPanelOpenAllowed` |
| `ToggleToppingsPanel` | `E` | RB / R1 | Parrilla | Abre / cierra el **ToppingsPanel** |
| `ToggleGrillLayer` | `Space` | Y / △ | Parrilla | Cambia la capa carne ↔ carbón (`TryToggleGrillLayer` → `GrillLayerToggle.Toggle`; funciona también arrastrando una pieza) |
| `CleanAshes` | `R` | RT / R2 | Parrilla | `CleanAshes()` — destruye **todos** los carbones en `Ceniza` de la parrilla (`Coal.DiscardAshesIn(Coal.ActiveCoals)`). Convive con el click derecho por pila |
| `Rotate` | `R` | LT / L2 | mientras se arrastra carne | Rotar footprint del corte (parrilla, StockPanel, bandeja, plato) |
| `ClearPlate` | `C` | LT / L2 | Parrilla, con las manos libres | Limpiar el plato entero: armado + visuales de carne + sides/toppings + salpicaduras. `GameManager` lo ignora con `InputManager.PrimaryHeld` (pieza en la mano): ahí LT es `Rotate` |
| `Back` | `Esc` | B / ○ | Menús | Volver / cerrar. Hoy lo usa solo el menú de opciones (menú principal y pausa). Comparte tecla con `Pause` (Esc: `GameManager` no alterna la pausa si `OptionsMenuPanel.AnyOpen`) |
| Arrastrar carne a `ToBuild` | | | Parrilla | Monta el corte en el plato (uno solo) |
| Arrastrar el plato | | | Parrilla | Entrega por **drag & drop**: soltar sobre un cliente entrega; rechazo → vuelve al plato; soltar sobre la bandeja / un hueco de la grilla → la carne se va ahí |
| Botón RollBack | | | Parrilla | `BuildUndoHistory.UndoLast()` (pan / side / topping / **carne → bandeja**) |
| Pestañas laterales | | | Parrilla | `StockPanelTab.OnWorldPointerDown` → `Toggle()` |

En el teclado `R` sigue haciendo las dos cosas a la vez (limpiar cenizas y rotar), como antes; en el gamepad son dos
botones. En el gamepad LT rota con una pieza en la mano y limpia el plato con las manos libres (también `C` deja de
limpiar mientras se arrastra con el mouse). El panel de toppings va en `E` (antes era una tecla configurable del `GameManager` que `GameScene` y
`TutorialScene` pisaban con `E`).

En pantalla, `ToggleStockPanel`, `ToggleToppingsPanel` y `ToggleGrillLayer` tienen su ícono fijo debajo de la pestaña o
del botón que accionan, con la tecla o el botón del control en uso (`InputPromptBadge`, 3.1 → *Input*).

Ya **no existen**: `W`/`E`, `←`/`→` (cambio de vista), `A`/`D` (selección de cliente), `Space` en Build, `X` (descartar quemados),
`M` / View·Share (`MissingCut`: acción y valor de `GameAction` borrados; ahora es click derecho sobre la burbuja, y el cartel
14 del tutorial apunta a cualquier cliente con corte faltante con ícono de click derecho — el 14b "elegir cliente" ya no sale).

### 4.5 Ciclo de jornada

```
GameScene
   06:30 ──────── DayClock corre 14,5 h (300 s en Historia / 240 s por preset en Contrarreloj) ──────── 21:00
     │  · En Historia: CustomerSystem.StartNight() asegura el checkpoint de la mañana (Día N) en save.dat
     │  · En Contrarreloj: Wallet arranca en $0, stock infinito de los cortes del preset + carbón/salsas, sin click derecho de cambio de corte
     │  CustomerSystem.SpawnLoop: un cliente cada (duración/esperados) ÷ curva de afluencia
     │                                                                            │
     │  [3er strike — Contrarreloj] ──► MarkTimeAttackStrikeDefeat(hora) ──► GameManager.EndNight() inmediato (corte en seco, sin récord)
     │  [3er strike — Historia]     ──► DayClock.CloseEarly ───────────────► DayClock.OnClosingTime ("CERRADO", frena SpawnLoop)
     │                                                                            │
     └──────────── en Historia se sigue atendiendo a los que quedaron adentro ────┘
                                          │
                          [se va el último cliente] TryEndNight()  (marca MarkNightEndedByStrikes si aplica)
                                          ▼
                             CustomerSystem.OnNightEnded
   └─► GameManager.EndNight()
         ├─ DayClock.StopDay()
         ├─ [solo Historia] CoalConsumptionTracker.RegisterDayCompleted(countForVictory: !failedNight)
         │     actualiza DaysPlayed++, evalúa si la noche se jugó con el menú de la última parada desbloqueado
         │     (FinalStopUnlockedNightsCompleted++) y recién después sube UnlockedLocationIndex = LocationIndex
         │     (siempre, también si la noche falló; fallar solo evita que cuente para la victoria)
         └─ LoadSceneByName("EndScene")

   El botón "terminar el día" del menú de pausa llama a GameManager.EndNightFromPlayerMenu() (en Contrarreloj invalida récord; en Historia no suma noche final para victoria).
   EndNight corre una sola vez por jornada (GameManager.IsNightEnding): desde ahí, durante el fundido,
   GameManager ignora el input de la partida (pausa incluida).

EndScene
   ├─ [si GameSession.IsTimeAttack]
   │     TimeAttackEndScreenUI  apaga tienda, StrikeEndPopup y RunDefeatCanvas; deja visible MeatTicket a la izquierda
   │                            y muestra tablero de Contrarreloj (clientes, recaudación, racha, récord en save.dat, Reintentar / Menú)
   ├─ [si GameSession.IsStory]
   │     ├─ RunDefeatScreen     Awake: si la run está perdida (recursos o 3 noches seguidas con el cartel)
   │     │                      apaga ShopCanvas + StrikeEndPopupCanvas y muestra Derrota Total (Menú / Cargar Día / Reintentar Día X)
   │     ├─ StorySaveSystem     si no hubo derrota: evalúa victoria (2ª noche tras comprar la última parada → storyCompleted = true)
   │     │                      y autoguarda inmediatamente pendingShopSnapshot en save.dat
   │     ├─ StoryVictoryPopupUI si recién completó la campaña: modal con MENÚ PRINCIPAL (queda guardado) o MODO INFINITO (sigue en tienda)
   │     ├─ StrikeEndPopup      si la noche cerró por strikes: popup modal sobre la tienda, “Ir a la tienda” lo cierra
   │     ├─ ShopSystem          tabs Coal → Meat → Upgrades → Route → Toppings (cada TryConfirmPurchase autoguarda save.dat)
   │     │     Next / Arrancar: en Toppings paga carrito si hay ítems, convierte tienda en checkpoint Día N+1 en save.dat y carga GameScene
   │     └─ TutorialHints       carteles de la tienda (orden 15, set CartelesTienda): esperan a que cierren popups modales
   ├─ EndScreen        legado (Canvas desactivado)
   └─ ShopRoot         prefab de la capa 2D — presente en la escena pero con m_IsActive = 0

SceneManagementUtils.ReturnToMainMenu()   ← reset total de sesión en memoria (no borra save.dat)
   destruye imediatamente (DestroyImmediate) PlayerWallet, CoalConsumptionTracker, CoolerSystem, ToppingStock (los 4 DDOL)
   + CoolerSystem.PrepareForNewGame() + restauración de desbloqueos base de ruta y mejoras
```

---

## 5. Notas para trabajar sobre el código

| # | Nota |
|---|---|
| 1 | **`MeatCutSO` vive en `Grill/MeatType.cs`**; `GrillSlot` en `Grill/GrillSlots.cs`. Los nombres de archivo no siempre coinciden con la clase. `Grill/GrillSys2.cs` está **vacío**. `ShopGlobalBar2D.cs` declara `ShopHeader2D` |
| 2 | ~~`GameManager` → `MeatTransferBuffer` por `SendMessage`~~: desde 2026-11-03 son llamadas directas (campo tipado `MeatTransferBuffer`) |
| 3 | `MeatHolderDraggableMeat` y `CoolerDraggableMeat` invocan al buffer por **reflexión** (`MethodInfo`). Son legado de la Cooler View: hoy no se instancian |
| 4 | Los visualizadores deprecados hacen `AddComponent(Type resuelto por nombre)` + `SendMessage("SetCut"/...)`. No copiar el patrón |
| 5 | Los `ScriptableObject` **mutan en runtime** (`isUnlocked`, `UpgradeSO.currentLevel`, `CoalSO._maxBurnTime`, `ProductVariantSO.isUnlocked`). Al iniciar partida `GameSession.ApplyModeUnlocks(catalog)` sincroniza todos los flags según el modo activo; al volver al menú `SceneManagementUtils.ReturnToMainMenu` los restaura, y al salir de Play en el Editor `UpgradeStateResetter` resetea rutas (`RutaModoRapido` y `RutaModoHistoria`), mejoras y carbones para no ensuciar Git |
| 6 | Todos los singletons usan el mismo guard en `Awake`: `if (Instance != null && Instance != this) { Destroy(gameObject); return; } Instance = this;`. Mantener esa forma al agregar nuevos (`ToppingsPanelController` destruye solo el componente, no el GO) |
| 7 | Vista `Grill`: el root **no se desactiva** — se apagan renderers/colliders/canvases. Con vista única esto ya no importa en runtime, pero `ViewManager.SetVisualVisibility` no apaga los `MeshRenderer` de TextMeshPro: por eso los paneles hacen `SetActive(false)` sobre `slidingRoot` fuera de Grill |
| 8 | `Shop` tiene **dos capas de UI paralelas**. La activa es **`*UI` (uGUI, en `EndScene` y `ShopTutorial`)**; la capa `*2D` sigue en la escena dentro del prefab `ShopRoot` pero **desactivada** (`m_IsActive: 0`) — al tocar la tienda, editar los `*UI` y el prefab `ShopCanvas` (nota 34) |
| 8b | Desde 2026-11-12 la capa activa **usa el carrito**: la tarjeta agrega (`TryAddToCart`) y "Comprar carrito" paga todo junto (`TryConfirmPurchase`). `TryBuyNow`/`TryBuyToppingNow` siguen vivos pero sin llamadas desde la UI y **no emiten `OnCartChanged`**. El stock ("TENÉS") y los requisitos muestran lo comprado, no lo que está en el carrito |
| 8c | `ShopItemCellUI.pendingQty` es estado **local de la celda** y se resetea a 1 tras comprar o rebindear; no sobrevive a un cambio de tab, porque `ShopGridUI.RebuildAll` rebindea todas las celdas |
| 8d | `ShopTabButtonUI` y `ShopGridUI` tienen `Debug.Log` de diagnóstico (`Awake`, `HandleClick`, `RebuildAll`) — quitarlos antes de release |
| 9 | `ViewType.Shop` está en el enum pero `ViewManager` solo lo usa para `shopRoot.SetActive`; la tienda es una escena aparte. `ViewType.Cooler` y `ViewType.Build` **redirigen a `Grill`**: no hay más vistas que recorrer |
| 10 | Clases sin uso activo: `ShopCart`, `CoalStock`, `MeatTypes` (enum), `GrillSystem.GetCookedMeat/RemoveMeat`, `CookingDeliveryEvaluator.CalculateTip`, `CustomerSystem.BeginDeliverySelection/SelectAdjacentCustomer` (flujo por teclado eliminado), `GrillNotificationManager` (vivo pero nunca dispara). `GridTransformGroup` es `[ExecuteAlways]` solo para layout de editor |
| 11 | Problemas de encoding en literales y comentarios: **Latin‑1 (no UTF‑8)** en `CoalSO.cs` y `Core/TrashZone.cs`; **U+FFFD** en `CoalStockVisualizer.cs`, `CoolerSystem.cs`, `OrderText.cs`, `GrillSystem.cs`, `OrderSystem.cs`, `TutorialStepSO.cs` |
| 12 | El estado de cocción real vive en los `float sideACookTime/sideBCookTime`; `Meat.state` es solo caché visual derivado por `RefreshState()`. `BufferedMeatData` transporta esos floats entre parrilla, plato y bandeja |
| 13 | `GridSlot.Update`, `GrillSystem.UpdateHeatPropagation`, `Meat.Cook` y `PlateDeliveryDraggable.Update` corren **por frame**: no agregar `Debug.Log` ni allocations ahí |
| 14 | **Una bolsa de carbón trae `unitsPerBag` unidades**: el default del código es `1`, pero **`CoalData.asset` lo pisa con `10`** — comprar 1 en la tienda suma 10 al cooler (`Cooler.Add(coal, unitsPerBag × qty)`). La celda lo aclara en el nombre y la descripción (ver `ShopItemCellUI`), y el stock del carbón se muestra en **unidades**, igual que el header (`GetTotalCoalUnits()`). `GetSuggestedCoalBags()` y `CartCoalBags()` razonan en bolsas |
| 15 | **Cooler View y Build View deprecadas.** Scripts que ya no se alcanzan: `CoolerStockVisualizer`, `CoalStockVisualizer`, `CoolerDraggableMeat`, `DraggableCoal`, `MeatHolderDraggableMeat`, `CoalHolderDraggableCoal`; assets `Prefabs/CoolerView.prefab`, `BuildView.prefab`. **`StockPrefab.prefab` NO está deprecado**: es el `visualPrefab` vivo de `MeatTransferBuffer` (override de escena en `GameScene`), o sea el visual de cada corte en la bandeja y en el plato — ver nota 33. La cabecera `DEPRECADO` de `DraggableCoal` avisa que descuenta stock **antes** de validar y **sin rollback**. No borrar sin revisar los overrides de escena |
| 16 | `GrillView` tiene **escala no uniforme `(0.81, 1, 1)`** como override de escena. Cualquier hijo nuevo que deba verse sin deformar necesita contra-escala (`localScale.x = 1/0.81`). Es lo que hacen las instancias de `StockPanel` y del `ToppingsPanel` |
| 17 | **`TutorialScene` es un clon de `GameScene`** con una lista corta de diferencias (sin `DayClock` ni oferta, catálogo del tutorial, cliente y stock del tutorial; tabla en 3.7). Un cambio de layout o de sistemas en `GameScene` hay que replicarlo en `TutorialScene`, y si toca lo que se enseña, revisar el texto del panel del paso correspondiente (`Prefabs/PanelesTutos/`) |
| 18 | **Toda pausa pasa por `GamePause`** (`Core/GamePause.cs`): nadie más escribe `Time.timeScale`. Una animación de UI que deba correr en pausa necesita `Time.unscaledDeltaTime` (`SlidingPanel` ya lo hace); un loop `yield return null` + unscaled **sigue corriendo en pausa** y necesita gate propio. Draggables nuevos: suscribirse a `GamePause.OnPaused` al agarrar, desuscribirse al soltar, y guardar `OnWorldPointerDrag`/`OnWorldPointerUp` con el flag de arrastre porque tras cancelar puede llegar un `OnWorldPointerUp` tardío. Un pick que no use `OnWorldPointerXXX` (como `PlateDeliveryDraggable.Update`) debe chequear `GamePause.IsPaused`: `eventMask` no lo frena |
| 19 | La entrega tiene **una sola entrada y una sola lógica**: `PlateDeliveryDraggable` → `GameManager.TryDeliverToCustomer(Customer)`, cuyas reglas viven en `EvaluateDelivery`. Al tocar validaciones, pagos o mensajes, editar **solo `EvaluateDelivery`** (el preview del hover lo comparte). El `bool` de retorno decide si el plato vuelve a su sitio: un camino de rechazo nuevo tiene que devolver `false` o el plato desaparece del mostrador |
| 20 | `PlateDeliveryDraggable` se agrega **en runtime** desde `MeatTransferBuffer.AdoptVisualIntoPlate`. Es el único lugar que crea visuales de carne en el plato: si aparece otro camino que ponga un corte en la zona del plato, tiene que pasar por ahí o ese plato no se podrá arrastrar |
| 21 | Los clientes se instancian con `customersParent = null` (raíz de escena), así que **no** los alcanza el toggle de `ViewManager` y sus colliders siguen activos. De eso depende el hover de la entrega por arrastre (`Physics2D.OverlapPointNonAlloc`). El único que apaga su collider es `CustomerView.ApplyPickingState` (panel encima / feedback) |
| 22 | **La cámara está en perspectiva** (`orthographic: 0`, FOV `56`, en `z = -10`). Dos consecuencias, y las dos ya mordieron: (a) **nunca** `cam.ScreenToWorldPoint(InputManager.PointerPosition)` a secas — con `z = 0` devuelve la posición de la cámara. Siempre `pos.z = Mathf.Abs(objeto.z - cam.z)` antes de convertir (`Item.GetMouseWorldPosition` es la referencia; lo repiten `Meat.RestoreHoverIfPointerOver`, `ToBuildDraggableMeat`, `StockPanelSlot`, `PlateDeliveryDraggable`; `MoneyPopup.TryGetHudTarget` hace lo mismo para el destino del vuelo). (b) El pick de `WorldPointerDispatcher` (`OnWorldPointerDown` sobre `Collider2D`, misma lógica que el `OnMouseDown` nativo) reparte el click a **un solo** collider, y los visuales del plato quedan apoyados sobre el de la zona `ToBuild` — mismo plano `z = 0` y sin handler de mouse — así que se lo quedaba la zona y la carne del plato dejaba de ser agarrable. Por eso `PlateDeliveryDraggable` resuelve su propio pick en `Update`. Si algún otro objeto apilado sobre un collider "mudo" deja de responder al mouse, es el mismo caso |
| 23 | **Un solo corte por plato** (`BuildFoodDropZone.TryAcceptMeatAt` rechaza el segundo). Si se vuelve a permitir más de uno hay que revisar `Meat.OnWorldPointerUp` (`IsPlateOccupiedAt`), `AdoptVisualIntoPlate` (sorting por índice), el preview de tintes, que ya iteran listas y deberían tolerarlo (la carne no tiene slot: cada corte queda donde se soltó, así que el layout no limita) |
| 27 | **La carne del plato siempre se dibuja sobre sides/toppings.** `plateMeatSortingBase` (400, en `MeatTransferBuffer`) tiene que quedar **por encima** de `BuildFoodDropZone.sideTopSortingOrder` (390) + cantidad de visuales; si se cambia uno, revisar el otro. Los visuales de sides/toppings van a slots fijos desde el centro del plato (ver 3.4): agregar un item nuevo al `ToppingsPanel` no requiere tocar el layout, solo si se quiere un tercer slot |
| 24 | **Paneles encima de clientes.** Los dos `SlidingPanel` se despliegan sobre la fila de clientes y comparten z con ellos. Cualquier objeto nuevo con collider en esa zona tiene que gatearse igual que `CustomerView.ApplyPickingState` (`SlidingPanel.IsAreaCoveredByOpenPanel`) o va a robar clicks a las celdas del panel. Y al revés: un pick que no use `OnWorldPointerXXX` tiene que preguntar `IsPointOverPanel` antes de aceptar el click (`PlateDeliveryDraggable` lo hace) |
| 25 | **La bandeja no tiene tope** (decisión del refactor): apila sin límite en `trayWorldDirection × trayWorldSpacing`. Si se llena, es un problema visual, no lógico |
| 28 | **La derrota total se decide en `Awake`, no en `Start`** (`RunDefeatScreen`): así apaga `ShopCanvas` y `StrikeEndPopupCanvas` antes de que corran sus `Start`, y `StrikeEndPopup` no llega a consumir su flag. Un componente nuevo de `EndScene` que asuma que la tienda está encendida tiene que contemplar este caso |
| 29 | **`SceneManagementUtils.RestartRun` usa `DestroyImmediate`, no `Destroy`**, sobre los cuatro DDOL. Carga `GameScene` en el mismo frame y `GameScene` trae sus propias copias: con destrucción diferida los viejos siguen vivos durante el `Awake` de los nuevos, los nuevos se autodestruyen por el guard de singleton y recién después mueren los viejos → las cuatro `Instance` quedan en `null`. `ReturnToMainMenu` no tiene el problema porque `MainMenuScene` no trae copias |
| 30 | **`Electronic Highway Sign SDF` no tiene acentos ni `—` / `→`** y los dibuja como cuadrado (ya pasa en los labels viejos de `ShopNextButtonUI` y en `CantCarbones`). **`Bungee-Regular SDF` y `Nunito-Regular SDF` sí tienen los acentos**: para texto nuevo de tienda usar esas dos, y evitar igual los signos exóticos (`·`, `—`, `→`). **`BungeeHairline-Regular SDF` no sirve para texto chico**: es de trazo "pelo" y por debajo de ~20 pt se ve cortado. Desde el rediseño la tienda ya no la usa: solo Bungee y Nunito. Para texto de cuerpo, Nunito |
| 31 | **Los TMP del header de la tienda tienen `margin` negativo** (`CantCarbones`: `(-105, 0, -132, -18)`). Clonarlos para texto nuevo arrastra ese margen y el texto se dibuja corrido respecto de su `RectTransform`: poner `margin = Vector4.zero` en el clon |
| 32 | **El fondo de `GameScene` es `FondoCicloDia` y usa los `sortingOrder` -60 a -5** (capas en -60/-55/-50/-45/-40/-30/-20, paisaje en -7; el fundido de sprites de `DayCycleLayer` dibuja en `order + 1`, así que el del paisaje cae en -6). El mostrador (`Mostrador`) va en -4; algo nuevo que vaya detrás de la carne pero delante del fondo va en -4 o más. El tránsito de la ruta (`Transito`) es un `SortingGroup` en -5, debajo del mostrador: lo que tenga que tapar a los vehículos (como el poste del cartel) va dentro del grupo, no subiéndole el order. El tinte del ciclo de día es **solo para esas capas**: parrilla, carne, clientes y HUD no se tiñen, porque leer el punto de cocción depende de sus colores. Ver 3.9 |
| 33 | **El collider de un visual de carne NO se mide con `sprite.bounds`.** Los visuales salen todos del prefab genérico `StockPrefab` — que es **solo `Transform` + `SpriteRenderer` vacío, sin collider** (el 2026-09-23 se le sacó la `BoxCollider2D` de `0.0001 × 0.0001` que arrastraba) — y el sprite del corte se les asigna después; además **todos los cortes se dibujan sobre un lienzo de 100x100 px**, así que `sprite.bounds` devuelve `1x1` para el chorizo (ocupa 84x53 px), el vacío (92x59) y el paty (82x87) por igual. Medir por ahí daba el mismo cuadrado para todos y, en el plato, con el `* 1.2f` de margen que llevaba el agarre, la caja del corte se comía los clicks del plato de alrededor: al querer levantar el plato se levantaba la carne. Se mide con **`SpriteColliderFitter.Fit`** (`Build/SpriteColliderFitter.cs`), que calca el **physics shape** del sprite en un `PolygonCollider2D` (los PNG de cortes se importan con `spriteGenerateFallbackPhysicsShape`, así que Unity genera el contorno por alfa: verificados los 61 sprites de los 10 `MeatCutSO` y los 28 de los `ProductVariantSO`) y cae a una caja ajustada solo si el sprite no trae shape. **El prefab ya no trae collider**: todos los caminos que lo instancian crean el suyo — plato (`PlateDeliveryDraggable.Awake`) y bandeja (`ToBuildDraggableMeat.Awake`/`Setup`) vía el fitter, y los dos draggables legados (`MeatHolderDraggableMeat`, `CoolerDraggableMeat`) con su `GetComponent ?? AddComponent`. La única pila que queda sin collider es la cola `toGrill`, que son visuales pasivos y hoy no tiene llamadores vivos. Lo usan `PlateDeliveryDraggable.RefreshCollider` y `ToBuildDraggableMeat.RefreshCollider`. Dos detalles que hay que respetar en cualquier variante nueva: el `padding` se empuja desde el centro del **contorno** (no del lienzo) y el **`flipX` del `SpriteRenderer` espeja el dibujo pero no el shape**, así que el fitter lo espeja a mano o la cara B queda con el collider de la cara A |
| 26 | El feedback de clientes ocupa el slot 4 s (`IsInFeedback`): `MaxSimultaneousCustomers` los cuenta, `SpawnLoop` no spawnea en su lugar hasta que se van, y `OnNightEnded` espera a que termine el último feedback. `IsCustomerActive`, `SetDeliveryDragHover` y `EvaluateDelivery` los excluyen |
| 35 | **Input: nada de `UnityEngine.Input` ni `OnMouseXXX`.** Todo pasa por `InputManager` (3.1 → *Input*): posición con `InputManager.PointerPosition`, botones con `PrimaryPressed/Held/Released` y `SecondaryPressed`, teclas con `WasPressed(GameAction)`. Un collider del mundo nuevo implementa `OnWorldPointerDown/Drag/Up/Click/Enter/Over/Exit` (mismos contratos que los `OnMouseXXX`); un `OnMouseDown` nuevo **no se dispara con el gamepad** (y con el mouse funcionaría de casualidad, porque *Active Input Handling* está en *Both*). Una acción nueva: agregarla al enum `GameAction` **y** al mapa `Gameplay` del asset con el mismo nombre (si falta, `InputManager` loguea error al arrancar). **Un elemento interactivo nuevo (algo que se agarra, se clickea o donde se suelta) hay que sumarlo a `GamepadNavTargets`** (idle o el `DragKind` que corresponda), o con gamepad no se va a poder seleccionar; los botones de UI entran solos. **Pendientes:** (a) ~~los textos del tutorial nombran teclas~~ resuelto con los tokens `[[Accion]]` (3.11 → `InputPrompts`); quedan los **íconos dibujados** de teclas en algunos paneles (la "Q" de `AbrirInventario2`), que son sprites. Los íconos que dependen del control (carteles e `InputPromptBadge`) ya cambian solos con `InputGlyphSetSO`, pero el arte de joystick (`Sprites/UI/Input/`) es **placeholder**. (b) Menú principal y tienda ya se recorren con los saltos (sus botones son `Selectable`), pero falta adaptarlos: scroll de la grilla de la tienda hasta lo que no se ve, orden de selección pensado y botón B para volver. (c) Cambiar *Active Input Handling* requiere reiniciar el Editor: sin reinicio el Input System no recibe dispositivos nativos |
| 36 | **Opciones del jugador: todo pasa por `GameSettings`** (3.10). Nadie más escribe `init.cfg`, `Screen.SetResolution`, `QualitySettings.vSyncCount` ni `Application.targetFrameRate`. Una opción nueva: campo en `SettingsData` (+ `Equals` y `Defaults`), clave en `EnsureLoaded`/`Save`/`IsKnownKey`, efecto en `Apply`, y fila en el prefab `OptionsPanel` + su `OptionSelectorUI` en `OptionsMenuPanel`. El idioma se aplica con `Loc.SetLanguage` desde `GameSettings.Apply`; la fila lista los idiomas de las tablas (3.11). El prefab `OptionsPanel` está en `MainMenuScene` y anidado en `PauseCanvas`: los cambios de layout se hacen en el prefab. Una pantalla nueva que lo use y escuche Esc/Pause tiene que respetar `OptionsMenuPanel.AnyOpen` como hace `GameManager` |
| 34 | **La tienda es un prefab (`Prefabs/UI/ShopCanvas.prefab`) compartido por `EndScene` y `ShopTutorial`.** Editar el prefab, no la instancia: las escenas solo deben pisar la referencia `shop` (más los valores que Unity maneja solo en el `RectTransform` raíz y en el `Handle` del scrollbar). Referencias de escena que apuntan adentro del canvas: `RunDefeatScreen.shopCanvas` (`EndScene`) y `TutorialManager.canvasParent` (`ShopTutorial`). ~~Chinchulín, Costillita de cerdo, Pechuga de pollo y Matambre no tienen ningún sprite~~: desde 2026-12-04 todos los cortes tienen sus sprites |
| 37 | **Localización: ningún texto visible en literales** (3.11). En código, `Loc.Get("clave")` / `Loc.Format("clave", args)`; en un texto fijo de escena o prefab, el componente `LocalizedText`. La clave nueva va en la tabla que corresponda de `Resources/Localization/` **con todas las columnas llenas**, y después *Tools/Localización/Validar tablas*. Un texto que puede quedar en pantalla mientras cambia el idioma (la pausa tiene Opciones) o el control escucha `Loc.OnTextsChanged`. Para mostrar un ítem: `DisplayName` / `DisplayDescription` del SO, **nunca** `itemName` / `breadName` / `sideName` / `description`. **Cortes y toppings no se traducen**: no llevan `nameKey`. Para nombrar una tecla o botón: token `[[GameAction]]`, nunca la letra escrita. Cambiar un binding en `GameControls.inputactions` actualiza los textos solo; un control físico nuevo necesita su fila `input.*`. `ShopRoot` (tienda 2D deshabilitada, nota 8) y los 6 paneles de tutorial sin uso (`CanvaPanelCoolerInfo`, `DragCarbon`, `DragCarne`, `Panel`, `Pasar a Cooler`, `Volver al Grill`) **no** están traducidos |
| 38 | **La radio es una emisora que no se corta** (3.8 → *Radio*). La música vive en `RadioStation` (DDOL), no en la `Radio` de la escena: no le pongas un `AudioSource` a la radio ni la pares al apagarla, porque al prenderla tiene que seguir por donde iba. Para cambiar las canciones, el array `songs` del componente `Radio` en `GameScene` (cualquier cantidad, incluso ninguna); temas largos con *Load Type = Streaming*. Una mejora o cartel que necesite saber si suena: `RadioStation.IsOn` |
| 39 | **Un topping se compra para rellenar el frasco, no se acumula.** `ToppingStock` (DDOL) guarda la salsa que queda en cada frasco (`GetSauceAmount` / `GetFillRatio` / `IsFull` / `SetSauceAmount` / `Refill`). Un topping que todavía no tiene entrada cuenta como **lleno**: es el frasco con el que arranca la run, así que no hace falta stock inicial en escena. Lo que sobra en el frasco **pasa al día siguiente**. `ToppingDraggable` lee el valor en **`Start`** (no en `Awake`: en la primera escena el `Awake` del `ToppingStock` puede correr después) y lo guarda **una vez por vertida**, en `StopPouring` (soltar, cancelar o frasco vacío) y en `SetSauceAmount` (undo). Nunca por frame. `RefillSauce()` sigue sin llamadores. **El tutorial no gasta salsa**: sus frascos llevan `ignoreStock` (tabla de 3.7). Un frasco nuevo en `GameScene` no necesita nada; en `TutorialScene` hay que marcarle `ignoreStock`. Los clientes **siguen pidiendo salsas aunque el frasco esté vacío**: es una decisión de diseño, no un olvido |
| 40 | **Game feel sin tocar interacción** (3.12). Para animar algo que se agarra o recibe drops: nunca escalar ni mover su transform con el collider adentro. Correr solo el dibujo con `SettleOffset` + compensar `Collider2D.offset` (ver `Coal.ApplyVisualOffset`), o usar un fantasma (`SpriteGhost`), o cambiar color. `ScalePunch` es solo para transforms sin collider. Un efecto nunca demora el resultado: el estado lógico se aplica primero y el dibujo lo alcanza. En `CustomerView` los hijos cuelgan de la raíz `Visual` creada en runtime: un hijo nuevo del prefab también se mueve con ella. |
| 41 | **No serializar referencias a singletons DDOL** (`CoolerSystem`, `PlayerWallet`, `ToppingStock`, `CoalConsumptionTracker`). Viven en `GameScene` y se mudan a DontDestroyOnLoad en `Awake`: en Play, Unity avisa *Cross scene references are not supported*, y desde la segunda noche el campo apunta al duplicado de la escena recargada, que se destruye solo. Leerlos con `.Instance` |
| 42 | **Modos de juego (`Modes/`) y escalado de contenido sin tocar `GameScene`** (ver guía completa en `MODOS_DE_JUEGO.md`). `GameSession` gobierna las diferencias entre **Modo Historia** y **Modo Contrarreloj** leyendo `Resources/GameModeCatalog.asset` (lo que permite darle *Play* directo a `GameScene` o `EndScene` con defaults válidos). Para sumar cortes nuevos basta con registrarlos en `FoodCatalog.asset`, configurar su `defaultOrderWeight` en el `MeatCutSO` y asignarlos a una parada de `Data/Modes/RutaModoHistoria.asset` (y/o a los `TimeAttackPresetSO`): `CustomerSystem.GetUnlockedOrderCuts()` los incluye solo sin editar `GameScene`, y la victoria de Historia (`2ª noche tras comprar la última parada`, `FinalStopUnlockedNightsCompleted >= requiredNightsWithFinalMenu`) escala sola con `route.Count - 1` |
| 43 | **Guardado binario unificado (`save.dat`) y convenciones críticas de UI pixel-art.** (a) Todo el progreso (checkpoints por mañana + tienda de Historia + récords de Contrarreloj) se persiste en `Application.persistentDataPath/save.dat` vía `GameSaveFile` + `BinarySaveCodec` (`BinaryWriter`/`Deflate`/`AES-256-CBC`/`HMAC-SHA256`, referenciando ítems por `asset.name`). **Nunca usar `BinaryFormatter`** (obsoleto e incompatible con IL2CPP) ni guardar JSON editable en disco. Al continuar Historia directo hacia la tienda en `EndScene`, `StorySaveSystem.HydrateRuntimeFromSnapshot` crea dinámicamente los 4 singletons DDOL si aún no existen. (b) El sprite `Boton_Ruta` tiene bordes `9-slice` laterales de **`64 px`** donde el estado seleccionado dibuja las flechas `>` y `<`: todo texto o ícono interno debe respetar **`>= 68–88 px` de margen lateral** para no superponerse. (c) **`ParripolloPixel SDF` NO contiene `¡`, `!`, `¿`, `?`, `∞`, `—`, `→`** (sí tildes y `$` manual): no usarlos en textos con esa fuente |
