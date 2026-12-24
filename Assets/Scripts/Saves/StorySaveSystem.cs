using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Sistema de autoguardado y línea de tiempo por días (estilo Papers, Please) del Modo Historia.
/// Persiste dentro del archivo único binario cifrado y firmado (<c>Application.persistentDataPath/save.dat</c>)
/// vía <see cref="GameSaveFile"/> y <see cref="BinarySaveCodec"/> usando nombres estables de assets (<c>asset.name</c>) y mantiene:
/// - <see cref="StorySaveData.dayCheckpoints"/>: foto inmutable al inicio de cada mañana (Día 1..N) para reintentar o rebobinar.
/// - <see cref="StorySaveData.pendingShopSnapshot"/>: foto dentro de la tienda post-jornada para retomar compras sin perder la noche jugada.
/// - <see cref="StorySaveData.storyCompleted"/>: bandera permanente que habilita el Modo Infinito una vez superada la campaña.
/// </summary>
public static class StorySaveSystem
{
    private const int BinarySchemaVersion = 2;
    private const int MaxCollectionEntries = 2048;
    private static bool loggedDirectPlaySuppression;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticFlags()
    {
        loggedDirectPlaySuppression = false;
    }

    private static bool ShouldSuppressWrite()
    {
        if (!GameSession.ShouldSuppressEditorDirectPlaySave)
            return false;

        if (!loggedDirectPlaySuppression)
        {
            loggedDirectPlaySuppression = true;
            Debug.Log("[StorySave] Play directo de escena en Editor: se preserva save.dat existente.");
        }
        return true;
    }

    [Serializable]
    public struct StoryStockEntry
    {
        public string itemId;
        public int count;
    }

    [Serializable]
    public struct StorySauceEntry
    {
        public string toppingId;
        public float amount;
    }

    [Serializable]
    public struct StoryUpgradeEntry
    {
        public string upgradeId;
        public int level;
    }

    [Serializable]
    public struct StoryTicketLineEntry
    {
        public string cutId;
        public int count;
        public float payment;
    }

    [Serializable]
    public class StoryDaySnapshot
    {
        public int dayNumber = 1;
        public int daysPlayed = 0;
        public float money = 1000f;
        public int locationIndex = 0;
        public int unlockedLocationIndex = 0;
        public int finalStopUnlockedNights = 0;
        public int consecutiveStrikeNights = 0;
        public int totalCoalConsumed = 0;
        public float lastNightTips = 0f;
        public List<StoryStockEntry> coolerStock = new List<StoryStockEntry>();
        public List<StorySauceEntry> sauceAmounts = new List<StorySauceEntry>();
        public List<StoryUpgradeEntry> upgradeLevels = new List<StoryUpgradeEntry>();
        public List<StoryTicketLineEntry> lastNightTicket = new List<StoryTicketLineEntry>();
        public List<string> deliveredCutIds = new List<string>();

        public StoryDaySnapshot Clone()
        {
            return new StoryDaySnapshot
            {
                dayNumber = dayNumber,
                daysPlayed = daysPlayed,
                money = money,
                locationIndex = locationIndex,
                unlockedLocationIndex = unlockedLocationIndex,
                finalStopUnlockedNights = finalStopUnlockedNights,
                consecutiveStrikeNights = consecutiveStrikeNights,
                totalCoalConsumed = totalCoalConsumed,
                lastNightTips = lastNightTips,
                coolerStock = new List<StoryStockEntry>(coolerStock),
                sauceAmounts = new List<StorySauceEntry>(sauceAmounts),
                upgradeLevels = new List<StoryUpgradeEntry>(upgradeLevels),
                lastNightTicket = new List<StoryTicketLineEntry>(lastNightTicket),
                deliveredCutIds = new List<string>(deliveredCutIds)
            };
        }
    }

    [Serializable]
    public class StorySaveData
    {
        public int version = 1;
        public bool storyCompleted = false;
        public bool hasPendingShop = false;
        public StoryDaySnapshot pendingShopSnapshot = new StoryDaySnapshot();
        public List<StoryDaySnapshot> dayCheckpoints = new List<StoryDaySnapshot>();
    }

    private static StorySaveData Store => GameSaveFile.Data.story;

    public static string FilePath => GameSaveFile.FilePath;

    public static void SetCustomFilePathForTesting(string path)
    {
        GameSaveFile.SetCustomFilePathForTesting(path);
    }

    public static bool HasSave
    {
        get
        {
            StorySaveData data = Store;
            return data.hasPendingShop || (data.dayCheckpoints != null && data.dayCheckpoints.Count > 0);
        }
    }

    public static bool IsStoryCompleted => HasSave && Store.storyCompleted;

    public static bool HasPendingShop => HasSave && Store.hasPendingShop && Store.pendingShopSnapshot != null;

    public static IReadOnlyList<StoryDaySnapshot> Checkpoints => Store.dayCheckpoints;

    public static int CheckpointCount => Store.dayCheckpoints != null ? Store.dayCheckpoints.Count : 0;

    public static StoryDaySnapshot GetLatestCheckpoint()
    {
        StorySaveData data = Store;
        if (data.dayCheckpoints == null || data.dayCheckpoints.Count == 0)
            return null;

        return data.dayCheckpoints[data.dayCheckpoints.Count - 1];
    }

    public static StoryDaySnapshot GetCheckpoint(int dayNumber)
    {
        StorySaveData data = Store;
        if (data.dayCheckpoints == null)
            return null;

        for (int i = 0; i < data.dayCheckpoints.Count; i++)
        {
            if (data.dayCheckpoints[i] != null && data.dayCheckpoints[i].dayNumber == dayNumber)
                return data.dayCheckpoints[i];
        }

        return null;
    }

    /// <summary>Snapshot activo para mostrar en "Continuar" (tienda pendiente o última mañana registrada).</summary>
    public static StoryDaySnapshot GetResumeSnapshot(out bool resumesInShop)
    {
        StorySaveData data = Store;
        if (data.hasPendingShop && data.pendingShopSnapshot != null)
        {
            resumesInShop = true;
            return data.pendingShopSnapshot;
        }

        resumesInShop = false;
        return GetLatestCheckpoint();
    }

    public static void Reload()
    {
        GameSaveFile.Reload();
    }

    public static void ResetForNewStory()
    {
        GameSaveFile.ResolveBlockedLoad();
        GameSaveFile.Data.story = new StorySaveData();
        GameSaveFile.Save();
    }

    /// <summary>
    /// Captura el checkpoint inmutable de la mañana actual (Día N) al iniciar la jornada en GameScene.
    /// Recorta cualquier día posterior si se vino desde un rebobinado.
    /// </summary>
    public static void RecordCurrentMorningCheckpoint(FoodCatalogSO fallbackCatalog = null)
    {
        if (!GameSession.IsStory || ShouldSuppressWrite())
            return;

        StorySaveData data = Store;
        FoodCatalogSO catalog = ResolveCatalog(fallbackCatalog);
        StoryDaySnapshot snap = CaptureRuntimeSnapshot(catalog);

        data.storyCompleted |= GameSession.StoryCompleted;
        data.hasPendingShop = false;

        // Eliminar checkpoints del mismo día o posteriores para mantener la línea de tiempo ordenada 1..N
        for (int i = data.dayCheckpoints.Count - 1; i >= 0; i--)
        {
            if (data.dayCheckpoints[i] == null || data.dayCheckpoints[i].dayNumber >= snap.dayNumber)
                data.dayCheckpoints.RemoveAt(i);
        }

        data.dayCheckpoints.Add(snap);
        data.dayCheckpoints.Sort((a, b) => a.dayNumber.CompareTo(b.dayNumber));
        GameSaveFile.Save();

        Debug.Log($"[StorySave] Checkpoint mañana Día {snap.dayNumber} guardado (${snap.money:N0}, parada {snap.locationIndex + 1}).");
    }

    /// <summary>
    /// Guarda el estado actual dentro de la tienda (al entrar a EndScene sin derrota y tras cada compra).
    /// </summary>
    public static void SavePendingShopState(FoodCatalogSO fallbackCatalog = null)
    {
        if (!GameSession.IsStory || ShouldSuppressWrite())
            return;

        StorySaveData data = Store;
        FoodCatalogSO catalog = ResolveCatalog(fallbackCatalog);
        StoryDaySnapshot snap = CaptureRuntimeSnapshot(catalog);

        data.storyCompleted |= GameSession.StoryCompleted;
        data.hasPendingShop = true;
        data.pendingShopSnapshot = snap;
        GameSaveFile.Save();

        Debug.Log($"[StorySave] Estado de tienda guardado (próximo Día {snap.dayNumber}, ${snap.money:N0}, victoria={data.storyCompleted}).");
    }

    /// <summary>
    /// Si el jugador pierde la partida (o compra una parada sin plata para el mínimo), se limpia la tienda
    /// pendiente conservando intactos todos los checkpoints de mañanas anteriores para reintentar/rebobinar.
    /// </summary>
    public static void ClearPendingShopOnDefeat()
    {
        if (!GameSession.IsStory || ShouldSuppressWrite())
            return;

        StorySaveData data = Store;
        if (!data.hasPendingShop)
            return;

        data.hasPendingShop = false;
        GameSaveFile.Save();
    }

    /// <summary>
    /// Se llama al tocar "Arrancar el día" en la tienda: convierte el estado post-compras en el checkpoint
    /// de la mañana siguiente (Día N+1) y limpia el flag de tienda pendiente.
    /// </summary>
    public static void CommitShopToNextMorningCheckpoint(FoodCatalogSO fallbackCatalog = null)
    {
        if (!GameSession.IsStory)
            return;

        RecordCurrentMorningCheckpoint(fallbackCatalog);
        GameSession.SuppressNextMorningAutoRecord = true;
    }

    /// <summary>
    /// Rebobina la campaña a la mañana del <paramref name="dayNumber"/> elegido, recortando días futuros
    /// e hidratando todos los singletons DDOL y mejoras.
    /// </summary>
    public static bool RewindAndHydrateDay(int dayNumber, FoodCatalogSO fallbackCatalog = null)
    {
        StorySaveData data = Store;
        StoryDaySnapshot target = GetCheckpoint(dayNumber);
        if (target == null)
        {
            Debug.LogWarning("[StorySave] No existe checkpoint para el Día " + dayNumber);
            return false;
        }

        StoryDaySnapshot workingCopy = target.Clone();
        bool isLatestDay = target == GetLatestCheckpoint();

        for (int i = data.dayCheckpoints.Count - 1; i >= 0; i--)
        {
            if (data.dayCheckpoints[i] == null || data.dayCheckpoints[i].dayNumber > dayNumber)
                data.dayCheckpoints.RemoveAt(i);
        }

        // Si se rebobina a un día anterior a haber completado la campaña, se restablece storyCompleted
        // para no rotular Río Gallegos como Modo Infinito ni anular el futuro popup de victoria.
        // Repetir la última mañana no la quita: es lo único que puede hacer quien ganó sin plata para seguir.
        StoryModeConfigSO storyCfg = GameSession.StoryConfig;
        int requiredFinalNights = storyCfg != null ? Mathf.Max(1, storyCfg.requiredNightsWithFinalMenu) : 1;
        data.storyCompleted = (data.storyCompleted && isLatestDay) ||
                              workingCopy.finalStopUnlockedNights >= requiredFinalNights;

        data.hasPendingShop = false;
        GameSaveFile.Save();

        GameSession.ConfigureStorySession(data.storyCompleted);
        GameSession.SuppressNextMorningAutoRecord = true;
        HydrateRuntimeFromSnapshot(workingCopy, ResolveCatalog(fallbackCatalog));

        Debug.Log($"[StorySave] Rebobinado aplicado al Día {dayNumber} (${workingCopy.money:N0}).");
        return true;
    }

    /// <summary>
    /// Hidrata el estado para "Continuar": si quedó en la tienda abre EndScene; si no, la última mañana en GameScene.
    /// </summary>
    public static bool PrepareContinueSession(out string targetSceneName, FoodCatalogSO fallbackCatalog = null)
    {
        StorySaveData data = Store;
        targetSceneName = "GameScene";

        StoryDaySnapshot snap = GetResumeSnapshot(out bool inShop);
        if (snap == null)
            return false;

        GameSession.ConfigureStorySession(data.storyCompleted);
        HydrateRuntimeFromSnapshot(snap.Clone(), ResolveCatalog(fallbackCatalog));

        if (inShop)
        {
            targetSceneName = "EndScene";
        }
        else
        {
            GameSession.SuppressNextMorningAutoRecord = true;
            targetSceneName = "GameScene";
        }

        return true;
    }

    /// <summary>
    /// Evalúa de forma idempotente al entrar a EndScene (sin derrota) si se cumplió la condición de
    /// victoria del Modo Historia (jugar la cantidad requerida de jornadas con el menú final habilitado)
    /// y autoguarda de inmediato la tienda pendiente para que el Modo Infinito quede persistido en disco.
    /// </summary>
    public static void EvaluateVictoryAndSaveShopOnEntry(FoodCatalogSO fallbackCatalog = null)
    {
        if (!GameSession.IsStory)
            return;

        TryCompleteStory();

        // Solo autoguardar tienda pendiente si hay una partida activa (evita crear saves vacíos al abrir EndScene suelta en Editor)
        if (!ShouldSuppressWrite() &&
            (CoalConsumptionTracker.Instance != null || PlayerWallet.Instance != null || HasSave))
            SavePendingShopState(fallbackCatalog);
    }

    /// <summary>
    /// Victoria con la run perdida por plata: la noche cumplió la condición pero no alcanza para el
    /// mínimo del día siguiente. Guarda la victoria sin dejar tienda pendiente (Continuar repite la
    /// última mañana, ya en Modo Infinito). Devuelve true si la campaña se ganó recién.
    /// </summary>
    public static bool RegisterVictoryOnDefeat()
    {
        if (!GameSession.IsStory || !TryCompleteStory())
            return false;

        if (!ShouldSuppressWrite())
        {
            Store.hasPendingShop = false;
            GameSaveFile.Save();
        }

        return true;
    }

    /// <summary>Marca la campaña como ganada si se cumplió la condición. No escribe a disco. True solo la primera vez.</summary>
    private static bool TryCompleteStory()
    {
        bool suppressWrite = ShouldSuppressWrite();
        StorySaveData data = Store;

        if (!suppressWrite && data.storyCompleted)
            GameSession.StoryCompleted = true;

        CoalConsumptionTracker tracker = CoalConsumptionTracker.Instance;
        StoryModeConfigSO storyCfg = GameSession.StoryConfig;
        int requiredFinalNights = storyCfg != null ? Mathf.Max(1, storyCfg.requiredNightsWithFinalMenu) : 1;

        if (GameSession.StoryCompleted ||
            tracker == null ||
            tracker.FinalStopUnlockedNightsCompleted < requiredFinalNights)
            return false;

        GameSession.StoryCompleted = true;
        GameSession.PendingStoryVictoryPopup = true;
        if (!suppressWrite)
        {
            data.storyCompleted = true;
            Debug.Log("[StoryMode] Historia completada. Modo Infinito desbloqueado.");
        }

        return true;
    }

    public static string ResolveStopDisplayName(int locationIndex, FoodCatalogSO fallbackCatalog = null)
    {
        FoodCatalogSO catalog = ResolveCatalog(fallbackCatalog);
        StoryModeConfigSO storyCfg = GameSession.StoryConfig;
        LocationRouteSO route = storyCfg != null && storyCfg.route != null
            ? storyCfg.route
            : (catalog != null ? catalog.SerializedLocationRoute : null);

        if (route == null || route.Count == 0)
            return string.Empty;

        LocationSO stop = route.GetStop(Mathf.Clamp(locationIndex, 0, route.Count - 1));
        return stop != null ? stop.DisplayName : string.Empty;
    }

    public static int CountMeatInSnapshot(StoryDaySnapshot snapshot, FoodCatalogSO fallbackCatalog = null)
    {
        if (snapshot == null || snapshot.coolerStock == null)
            return 0;

        FoodCatalogSO catalog = ResolveCatalog(fallbackCatalog);
        int total = 0;
        for (int i = 0; i < snapshot.coolerStock.Count; i++)
        {
            StoryStockEntry entry = snapshot.coolerStock[i];
            if (entry.count <= 0 || string.IsNullOrEmpty(entry.itemId))
                continue;

            ItemDataSO item = FindCoolerItemById(entry.itemId, catalog);
            if (item is MeatCutSO)
                total += entry.count;
        }
        return total;
    }

    // ── Captura e Hidratación de Runtime ────────────────────────────────────

    private static StoryDaySnapshot CaptureRuntimeSnapshot(FoodCatalogSO catalog)
    {
        CoalConsumptionTracker tracker = CoalConsumptionTracker.Instance;
        PlayerWallet wallet = PlayerWallet.Instance;
        CoolerSystem cooler = CoolerSystem.Instance;
        ToppingStock toppings = ToppingStock.Instance;

        var snap = new StoryDaySnapshot
        {
            dayNumber = tracker != null ? tracker.CurrentNight : 1,
            daysPlayed = tracker != null ? tracker.DaysPlayed : 0,
            money = wallet != null ? wallet.Money : (GameSession.StoryConfig != null ? GameSession.StoryConfig.startingMoney : 1000f),
            locationIndex = tracker != null ? tracker.LocationIndex : 0,
            unlockedLocationIndex = tracker != null ? tracker.UnlockedLocationIndex : 0,
            finalStopUnlockedNights = tracker != null ? tracker.FinalStopUnlockedNightsCompleted : 0,
            consecutiveStrikeNights = StrikeSystem.ConsecutiveStrikeNights,
            totalCoalConsumed = tracker != null ? tracker.TotalCoalConsumed : 0,
            lastNightTips = DayStats.TipsToday
        };

        IReadOnlyList<DayStats.CutLine> ticketLines = DayStats.CutsToday;
        if (ticketLines != null)
        {
            for (int i = 0; i < ticketLines.Count; i++)
            {
                DayStats.CutLine line = ticketLines[i];
                if (line.Cut == null || line.Count <= 0)
                    continue;

                snap.lastNightTicket.Add(new StoryTicketLineEntry
                {
                    cutId = line.Cut.name,
                    count = line.Count,
                    payment = line.Payment
                });
            }
        }

        AchievementService.CopyDeliveredCutIdsForRun(snap.deliveredCutIds);

        if (cooler != null)
        {
            foreach (KeyValuePair<ItemDataSO, int> kv in cooler.EnumerateStock())
            {
                if (kv.Key == null || kv.Value <= 0)
                    continue;

                snap.coolerStock.Add(new StoryStockEntry
                {
                    itemId = kv.Key.name,
                    count = kv.Value
                });
            }
        }

        if (catalog != null)
        {
            IReadOnlyList<ToppingSO> allToppings = catalog.GetAvailableToppings();
            for (int i = 0; i < allToppings.Count; i++)
            {
                ToppingSO top = allToppings[i];
                if (top == null)
                    continue;

                float amount = toppings != null ? toppings.GetSauceAmount(top) : top.maxSauceAmount;
                snap.sauceAmounts.Add(new StorySauceEntry
                {
                    toppingId = top.name,
                    amount = amount
                });
            }

            IReadOnlyList<UpgradeSO> allUpgrades = catalog.GetAllUpgrades();
            for (int i = 0; i < allUpgrades.Count; i++)
            {
                UpgradeSO up = allUpgrades[i];
                if (up == null || up.CurrentLevel <= 0)
                    continue;

                snap.upgradeLevels.Add(new StoryUpgradeEntry
                {
                    upgradeId = up.name,
                    level = up.CurrentLevel
                });
            }
        }

        return snap;
    }

    private static void HydrateRuntimeFromSnapshot(StoryDaySnapshot snap, FoodCatalogSO catalog)
    {
        if (snap == null)
            return;

        // 1) Reiniciar mejoras y carbones a su línea base y reaplicar niveles guardados
        RunStateReset.CaptureBaseline(catalog);
        RunStateReset.ResetRunState(catalog);

        if (catalog != null && snap.upgradeLevels != null)
        {
            IReadOnlyList<UpgradeSO> allUpgrades = catalog.GetAllUpgrades();
            for (int i = 0; i < snap.upgradeLevels.Count; i++)
            {
                StoryUpgradeEntry entry = snap.upgradeLevels[i];
                UpgradeSO upgrade = FindByName(allUpgrades, entry.upgradeId);
                if (upgrade == null)
                    continue;

                upgrade.currentLevel = Mathf.Clamp(entry.level, 0, upgrade.MaxLevel);
                if (upgrade.CurrentLevel > 0)
                    upgrade.ApplyEffect();
            }
        }

        // 2) Asegurar existencia de los 4 singletons DDOL (necesario también al retomar directo en EndScene)
        PlayerWallet wallet = EnsureWallet();
        CoalConsumptionTracker tracker = EnsureTracker(catalog);
        CoolerSystem cooler = EnsureCooler();
        ToppingStock toppings = EnsureToppingStock();

        // 3) Restaurar tracker + desbloqueos de ruta + niveles de mejoras que pudiera haber reseteado Tracker.Awake
        tracker.RestoreState(
            catalog,
            snap.daysPlayed,
            snap.locationIndex,
            snap.unlockedLocationIndex,
            snap.finalStopUnlockedNights,
            snap.totalCoalConsumed
        );

        // Si Tracker acaba de nacer en EnsureTracker, su Awake llamó ResetRunState: reaplicamos niveles encima.
        if (catalog != null && snap.upgradeLevels != null)
        {
            IReadOnlyList<UpgradeSO> allUpgrades = catalog.GetAllUpgrades();
            for (int i = 0; i < snap.upgradeLevels.Count; i++)
            {
                StoryUpgradeEntry entry = snap.upgradeLevels[i];
                UpgradeSO upgrade = FindByName(allUpgrades, entry.upgradeId);
                if (upgrade == null)
                    continue;

                upgrade.currentLevel = Mathf.Clamp(entry.level, 0, upgrade.MaxLevel);
                if (upgrade.CurrentLevel > 0)
                    upgrade.ApplyEffect();
            }
        }

        // 4) Plata
        wallet.SetMoneyDirectly(snap.money);

        // 5) Stock de heladera (cortes y carbón)
        var restoredStock = new List<KeyValuePair<ItemDataSO, int>>();
        if (snap.coolerStock != null)
        {
            for (int i = 0; i < snap.coolerStock.Count; i++)
            {
                StoryStockEntry entry = snap.coolerStock[i];
                if (entry.count <= 0 || string.IsNullOrEmpty(entry.itemId))
                    continue;

                ItemDataSO item = FindCoolerItemById(entry.itemId, catalog);
                if (item != null)
                    restoredStock.Add(new KeyValuePair<ItemDataSO, int>(item, entry.count));
            }
        }
        cooler.ReplaceAllStock(restoredStock);

        // 6) Salsas
        var restoredSauces = new List<KeyValuePair<ToppingSO, float>>();
        if (catalog != null && snap.sauceAmounts != null)
        {
            IReadOnlyList<ToppingSO> allToppings = catalog.GetAvailableToppings();
            for (int i = 0; i < snap.sauceAmounts.Count; i++)
            {
                StorySauceEntry entry = snap.sauceAmounts[i];
                ToppingSO topping = FindByName(allToppings, entry.toppingId);
                if (topping != null)
                    restoredSauces.Add(new KeyValuePair<ToppingSO, float>(topping, entry.amount));
            }
        }
        toppings.ReplaceAllSauces(restoredSauces);

        // 7) Racha de strikes, progreso de logro Carta completa y ticket de última noche
        StrikeSystem.RestoreStreak(snap.consecutiveStrikeNights);
        AchievementService.RestoreDeliveredCutIdsForRun(snap.deliveredCutIds, catalog);

        if (snap.lastNightTicket != null && (snap.lastNightTicket.Count > 0 || snap.lastNightTips > 0f))
        {
            var restoredTicket = new List<DayStats.CutLine>(snap.lastNightTicket.Count);
            if (catalog != null)
            {
                IReadOnlyList<MeatCutSO> allCuts = catalog.GetAllCuts();
                for (int i = 0; i < snap.lastNightTicket.Count; i++)
                {
                    StoryTicketLineEntry entry = snap.lastNightTicket[i];
                    MeatCutSO cut = FindByName(allCuts, entry.cutId);
                    if (cut != null && entry.count > 0)
                        restoredTicket.Add(new DayStats.CutLine(cut, entry.count, entry.payment));
                }
            }
            DayStats.RestoreTicket(restoredTicket, snap.lastNightTips);
        }
        else
        {
            DayStats.ResetDay();
        }
    }

    private static PlayerWallet EnsureWallet()
    {
        if (PlayerWallet.Instance != null)
            return PlayerWallet.Instance;

        var go = new GameObject("playerWallet");
        return go.AddComponent<PlayerWallet>();
    }

    private static CoalConsumptionTracker EnsureTracker(FoodCatalogSO catalog)
    {
        if (CoalConsumptionTracker.Instance != null)
            return CoalConsumptionTracker.Instance;

        var go = new GameObject("CoalConsumptionTracker");
        var tracker = go.AddComponent<CoalConsumptionTracker>();
        tracker.BindCatalogIfMissing(catalog);
        return tracker;
    }

    private static CoolerSystem EnsureCooler()
    {
        if (CoolerSystem.Instance != null)
            return CoolerSystem.Instance;

        CoolerSystem.PrepareForNewGame();
        var go = new GameObject("CoolerSystem");
        return go.AddComponent<CoolerSystem>();
    }

    private static ToppingStock EnsureToppingStock()
    {
        if (ToppingStock.Instance != null)
            return ToppingStock.Instance;

        var go = new GameObject("ToppingStock");
        return go.AddComponent<ToppingStock>();
    }

    private static FoodCatalogSO ResolveCatalog(FoodCatalogSO fallback)
    {
        if (fallback != null)
            return fallback;

        if (CoalConsumptionTracker.Instance != null && CoalConsumptionTracker.Instance.Catalog != null)
            return CoalConsumptionTracker.Instance.Catalog;

        GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
        return modeCatalog != null ? modeCatalog.foodCatalog : null;
    }

    private static ItemDataSO FindCoolerItemById(string itemId, FoodCatalogSO catalog)
    {
        if (string.IsNullOrEmpty(itemId))
            return null;

        GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
        if (modeCatalog != null && modeCatalog.defaultCoal != null && modeCatalog.defaultCoal.name == itemId)
            return modeCatalog.defaultCoal;

        if (catalog != null)
        {
            MeatCutSO cut = FindByName(catalog.GetAllCuts(), itemId);
            if (cut != null)
                return cut;
        }

        return null;
    }

    private static T FindByName<T>(IReadOnlyList<T> list, string assetName) where T : UnityEngine.Object
    {
        if (list == null || string.IsNullOrEmpty(assetName))
            return null;

        for (int i = 0; i < list.Count; i++)
        {
            T item = list[i];
            if (item != null && item.name == assetName)
                return item;
        }

        return null;
    }

    internal static void WriteBinary(BinaryWriter writer, StorySaveData data) =>
        WriteSaveData(writer, data ?? new StorySaveData());

    internal static StorySaveData ReadBinary(BinaryReader reader) =>
        ReadSaveData(reader);

    private static void WriteSaveData(BinaryWriter writer, StorySaveData data)
    {
        writer.Write(BinarySchemaVersion);
        writer.Write(data.storyCompleted);
        writer.Write(data.hasPendingShop);
        WriteSnapshot(writer, data.pendingShopSnapshot ?? new StoryDaySnapshot());

        int count = data.dayCheckpoints != null ? data.dayCheckpoints.Count : 0;
        writer.Write(count);
        for (int i = 0; i < count; i++)
            WriteSnapshot(writer, data.dayCheckpoints[i] ?? new StoryDaySnapshot());
    }

    private static StorySaveData ReadSaveData(BinaryReader reader)
    {
        int schemaVersion = reader.ReadInt32();
        if (schemaVersion < 1 || schemaVersion > BinarySchemaVersion)
            throw new InvalidDataException("Versión de datos desconocida: " + schemaVersion);

        var data = new StorySaveData
        {
            version = schemaVersion,
            storyCompleted = reader.ReadBoolean(),
            hasPendingShop = reader.ReadBoolean(),
            pendingShopSnapshot = ReadSnapshot(reader, schemaVersion),
            dayCheckpoints = new List<StoryDaySnapshot>()
        };

        int count = Mathf.Clamp(reader.ReadInt32(), 0, MaxCollectionEntries);
        for (int i = 0; i < count; i++)
            data.dayCheckpoints.Add(ReadSnapshot(reader, schemaVersion));

        return data;
    }

    private static void WriteSnapshot(BinaryWriter writer, StoryDaySnapshot snap)
    {
        writer.Write(snap.dayNumber);
        writer.Write(snap.daysPlayed);
        writer.Write(snap.money);
        writer.Write(snap.locationIndex);
        writer.Write(snap.unlockedLocationIndex);
        writer.Write(snap.finalStopUnlockedNights);
        writer.Write(snap.consecutiveStrikeNights);
        writer.Write(snap.totalCoalConsumed);

        int stockCount = snap.coolerStock != null ? snap.coolerStock.Count : 0;
        writer.Write(stockCount);
        for (int i = 0; i < stockCount; i++)
        {
            writer.Write(snap.coolerStock[i].itemId ?? string.Empty);
            writer.Write(snap.coolerStock[i].count);
        }

        int sauceCount = snap.sauceAmounts != null ? snap.sauceAmounts.Count : 0;
        writer.Write(sauceCount);
        for (int i = 0; i < sauceCount; i++)
        {
            writer.Write(snap.sauceAmounts[i].toppingId ?? string.Empty);
            writer.Write(snap.sauceAmounts[i].amount);
        }

        int upgradeCount = snap.upgradeLevels != null ? snap.upgradeLevels.Count : 0;
        writer.Write(upgradeCount);
        for (int i = 0; i < upgradeCount; i++)
        {
            writer.Write(snap.upgradeLevels[i].upgradeId ?? string.Empty);
            writer.Write(snap.upgradeLevels[i].level);
        }

        // Schema v2: ticket de la última noche y cortes entregados en la campaña (logro Carta completa)
        writer.Write(snap.lastNightTips);
        int ticketCount = snap.lastNightTicket != null ? snap.lastNightTicket.Count : 0;
        writer.Write(ticketCount);
        for (int i = 0; i < ticketCount; i++)
        {
            writer.Write(snap.lastNightTicket[i].cutId ?? string.Empty);
            writer.Write(snap.lastNightTicket[i].count);
            writer.Write(snap.lastNightTicket[i].payment);
        }

        int deliveredCount = snap.deliveredCutIds != null ? snap.deliveredCutIds.Count : 0;
        writer.Write(deliveredCount);
        for (int i = 0; i < deliveredCount; i++)
            writer.Write(snap.deliveredCutIds[i] ?? string.Empty);
    }

    private static StoryDaySnapshot ReadSnapshot(BinaryReader reader, int schemaVersion)
    {
        var snap = new StoryDaySnapshot
        {
            dayNumber = reader.ReadInt32(),
            daysPlayed = reader.ReadInt32(),
            money = reader.ReadSingle(),
            locationIndex = reader.ReadInt32(),
            unlockedLocationIndex = reader.ReadInt32(),
            finalStopUnlockedNights = reader.ReadInt32(),
            consecutiveStrikeNights = reader.ReadInt32(),
            totalCoalConsumed = reader.ReadInt32(),
            coolerStock = new List<StoryStockEntry>(),
            sauceAmounts = new List<StorySauceEntry>(),
            upgradeLevels = new List<StoryUpgradeEntry>(),
            lastNightTicket = new List<StoryTicketLineEntry>(),
            deliveredCutIds = new List<string>()
        };

        int stockCount = Mathf.Clamp(reader.ReadInt32(), 0, MaxCollectionEntries);
        for (int i = 0; i < stockCount; i++)
        {
            snap.coolerStock.Add(new StoryStockEntry
            {
                itemId = reader.ReadString(),
                count = reader.ReadInt32()
            });
        }

        int sauceCount = Mathf.Clamp(reader.ReadInt32(), 0, MaxCollectionEntries);
        for (int i = 0; i < sauceCount; i++)
        {
            snap.sauceAmounts.Add(new StorySauceEntry
            {
                toppingId = reader.ReadString(),
                amount = reader.ReadSingle()
            });
        }

        int upgradeCount = Mathf.Clamp(reader.ReadInt32(), 0, MaxCollectionEntries);
        for (int i = 0; i < upgradeCount; i++)
        {
            snap.upgradeLevels.Add(new StoryUpgradeEntry
            {
                upgradeId = reader.ReadString(),
                level = reader.ReadInt32()
            });
        }

        if (schemaVersion >= 2)
        {
            snap.lastNightTips = reader.ReadSingle();

            int ticketCount = Mathf.Clamp(reader.ReadInt32(), 0, MaxCollectionEntries);
            for (int i = 0; i < ticketCount; i++)
            {
                snap.lastNightTicket.Add(new StoryTicketLineEntry
                {
                    cutId = reader.ReadString(),
                    count = reader.ReadInt32(),
                    payment = reader.ReadSingle()
                });
            }

            int deliveredCount = Mathf.Clamp(reader.ReadInt32(), 0, MaxCollectionEntries);
            for (int i = 0; i < deliveredCount; i++)
                snap.deliveredCutIds.Add(reader.ReadString());
        }

        return snap;
    }
}
