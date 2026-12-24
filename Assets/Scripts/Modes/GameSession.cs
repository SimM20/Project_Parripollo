using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Contexto estático de la sesión actual (Modo Historia vs. Modo Contrarreloj).
/// Resuelve las reglas diferenciales de gameplay y aplica los desbloqueos sobre los ScriptableObject
/// al iniciar cada sesión para que un modo nunca contamine al otro.
/// </summary>
public static class GameSession
{
    public const int InfiniteStockVisualCount = 99;

    public static GameModeType ActiveMode { get; private set; } = GameModeType.Story;
    public static TimeAttackPresetSO ActiveTimeAttackPreset { get; private set; }

    public static bool IsTimeAttack =>
        ActiveMode == GameModeType.TimeAttack && ActiveTimeAttackPreset != null;

    public static bool IsStory => !IsTimeAttack;

    /// <summary>En Contrarreloj el stock de cortes habilitados, carbón y salsas es infinito.</summary>
    public static bool HasInfiniteStock => IsTimeAttack;

    /// <summary>En Contrarreloj no existe el cambio de corte con click derecho (al haber stock infinito).</summary>
    public static bool AllowMissingCutOrderChange => !IsTimeAttack;

    // ── Resultado de la última jornada de Contrarreloj ──────────────────────

    public static bool TimeAttackFailedByStrikes { get; private set; }
    public static bool TimeAttackEndedEarlyByPlayer { get; private set; }
    public static string TimeAttackEndHourLabel { get; private set; } = string.Empty;
    public static bool LastTimeAttackWasNewRecord { get; private set; }

    // ── Estado de Modo Historia (autoguardado y Modo Infinito) ──────────────

    public static bool StoryCompleted { get; set; }
    public static bool PendingStoryVictoryPopup { get; set; }

    /// <summary>
    /// Evita sobrescribir el checkpoint de la mañana cuando GameScene se abrió cargando o rebobinando
    /// un checkpoint ya existente (o recién confirmado desde la tienda).
    /// </summary>
    public static bool SuppressNextMorningAutoRecord { get; set; }

    /// <summary>
    /// True cuando la sesión arrancó por un flujo explícito (Menú Principal, Continuar, Cargar Día o Reintentar).
    /// False si en el Editor se dio Play directo sobre GameScene o EndScene.
    /// </summary>
    public static bool StartedFromExplicitFlow { get; private set; }

    /// <summary>
    /// En Editor, si se dio Play directo a una escena con una campaña real ya guardada en disco,
    /// evita pisar o recortar save.dat accidentalmente.
    /// </summary>
    public static bool ShouldSuppressEditorDirectPlaySave =>
        Application.isEditor && !StartedFromExplicitFlow && !GameSaveFile.HasCustomFilePathOverride && StorySaveSystem.HasSave;

    public static StoryModeConfigSO StoryConfig
    {
        get
        {
            GameModeCatalogSO catalog = GameModeCatalogSO.Load();
            return catalog != null ? catalog.storyConfig : null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        ActiveMode = GameModeType.Story;
        ActiveTimeAttackPreset = null;
        ResetTimeAttackDayFlags();
        StoryCompleted = false;
        PendingStoryVictoryPopup = false;
        SuppressNextMorningAutoRecord = false;
        StartedFromExplicitFlow = false;
    }

    public static void ConfigureStorySession(bool storyCompleted = false, bool explicitFlow = true)
    {
        ActiveMode = GameModeType.Story;
        ActiveTimeAttackPreset = null;
        ResetTimeAttackDayFlags();
        StoryCompleted = storyCompleted;
        PendingStoryVictoryPopup = false;
        SuppressNextMorningAutoRecord = false;
        StartedFromExplicitFlow = explicitFlow;
    }

    public static bool ConsumePendingStoryVictoryPopup()
    {
        bool pending = PendingStoryVictoryPopup;
        PendingStoryVictoryPopup = false;
        return pending;
    }

    public static void ConfigureTimeAttackSession(TimeAttackPresetSO preset)
    {
        if (preset == null)
        {
            GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
            preset = modeCatalog != null ? modeCatalog.GetPreset(TimeAttackDifficulty.Easy) : null;
        }

        ActiveMode = GameModeType.TimeAttack;
        ActiveTimeAttackPreset = preset;
        ResetTimeAttackDayFlags();
        PendingStoryVictoryPopup = false;
        StartedFromExplicitFlow = true;
    }

    public static void ConfigureTimeAttackSession(TimeAttackDifficulty difficulty)
    {
        GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
        TimeAttackPresetSO preset = modeCatalog != null ? modeCatalog.GetPreset(difficulty) : null;
        ConfigureTimeAttackSession(preset);
    }

    public static void ResetTimeAttackDayFlags()
    {
        TimeAttackFailedByStrikes = false;
        TimeAttackEndedEarlyByPlayer = false;
        TimeAttackEndHourLabel = string.Empty;
        LastTimeAttackWasNewRecord = false;
    }

    public static void MarkTimeAttackStrikeDefeat(string hourLabel)
    {
        TimeAttackFailedByStrikes = true;
        TimeAttackEndHourLabel = hourLabel ?? string.Empty;
    }

    public static void MarkTimeAttackEndedEarly(string hourLabel)
    {
        TimeAttackEndedEarlyByPlayer = true;
        if (string.IsNullOrEmpty(TimeAttackEndHourLabel))
            TimeAttackEndHourLabel = hourLabel ?? string.Empty;
    }

    /// <summary>
    /// Registra el resultado de Contrarreloj en récords personales únicamente si la jornada se completó
    /// de principio a fin (sin derrota por strikes ni abandono manual desde pausa).
    /// </summary>
    public static void RecordTimeAttackResultIfEligible(int served, float totalIncome, int bestPerfectStreak)
    {
        LastTimeAttackWasNewRecord = false;

        if (!IsTimeAttack || ActiveTimeAttackPreset == null)
            return;

        if (TimeAttackFailedByStrikes || TimeAttackEndedEarlyByPlayer)
            return;

        LastTimeAttackWasNewRecord = TimeAttackRecords.RegisterCompletedRun(
            ActiveTimeAttackPreset.difficulty,
            served,
            totalIncome,
            bestPerfectStreak
        );
    }

    /// <summary>
    /// Ruta activa: nula en Contrarreloj (no hay progresión de paradas) y la de StoryModeConfigSO en Historia
    /// (con fallback a la ruta serializada en FoodCatalogSO si aún no existe StoryModeConfigSO).
    /// </summary>
    public static LocationRouteSO ResolveRoute(FoodCatalogSO fallbackCatalog)
    {
        if (IsTimeAttack)
            return null;

        StoryModeConfigSO story = StoryConfig;
        if (story != null && story.route != null)
            return story.route;

        return fallbackCatalog != null ? fallbackCatalog.SerializedLocationRoute : null;
    }

    /// <summary>
    /// Sincroniza el estado de <c>isUnlocked</c>, niveles de mejoras y combustión de carbón
    /// según el modo activo para evitar cualquier contaminación entre Contrarreloj e Historia.
    /// </summary>
    public static void ApplyModeUnlocks(FoodCatalogSO fallbackCatalog)
    {
        GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
        FoodCatalogSO catalog = fallbackCatalog != null
            ? fallbackCatalog
            : (modeCatalog != null ? modeCatalog.foodCatalog : null);

        if (catalog == null)
            return;

        if (IsTimeAttack)
        {
            RunStateReset.CaptureBaseline(catalog);
            RunStateReset.ResetRunState(catalog);

            TimeAttackPresetSO preset = ActiveTimeAttackPreset;
            CoalSO coal = modeCatalog != null ? modeCatalog.defaultCoal : null;
            if (coal != null && preset != null && preset.coalMaxBurnTime > 0f)
                coal.SetMaxBurnTime(preset.coalMaxBurnTime);

            IReadOnlyList<MeatCutSO> allCuts = catalog.GetAllCuts();
            for (int i = 0; i < allCuts.Count; i++)
            {
                MeatCutSO cut = allCuts[i];
                if (cut != null)
                    cut.isUnlocked = preset != null && preset.IsCutEnabled(cut);
            }

            IReadOnlyList<ProductVariantSO> allVariants = catalog.GetAllVariants();
            for (int i = 0; i < allVariants.Count; i++)
            {
                ProductVariantSO variant = allVariants[i];
                if (variant != null)
                    variant.isUnlocked = preset != null && variant.cut != null && preset.IsCutEnabled(variant.cut);
            }

            IReadOnlyList<UpgradeSO> allUpgrades = catalog.GetAllUpgrades();
            for (int i = 0; i < allUpgrades.Count; i++)
            {
                UpgradeSO upgrade = allUpgrades[i];
                if (upgrade != null)
                {
                    upgrade.isUnlocked = false;
                    upgrade.currentLevel = 0;
                }
            }

            return;
        }

        LocationRouteSO route = ResolveRoute(catalog);
        if (route != null)
            route.ApplyUnlocks(LocationProgression.UnlockedIndex);
    }
}
