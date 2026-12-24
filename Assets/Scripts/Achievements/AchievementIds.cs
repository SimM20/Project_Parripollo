/// <summary>
/// Nombres de API de los logros y stats. Tienen que coincidir letra por letra con los que se
/// cargan en el panel de Steamworks (Stats &amp; Achievements). Nombre visible y descripción en
/// español e inglés: Resources/Localization/Achievements.csv. Lista completa en STEAMWORKS.md.
/// Cada logro se gana en un solo modo: ver <see cref="Story"/> y <see cref="TimeAttack"/>.
/// ⚠️ Un nombre de API publicado no se cambia más: Steam lo usa para saber quién tiene qué.
/// </summary>
public static class AchievementIds
{
    // ── Parrilla y calor ──
    public const string FirstFire = "ACH_FIRST_FIRE";
    public const string FirstBurn = "ACH_FIRST_BURN";

    // ── Entregas, cortes y punto ──
    public const string FirstDelivery = "ACH_FIRST_DELIVERY";
    public const string PerfectStreak5 = "ACH_PERFECT_STREAK_5";
    public const string PerfectStreak15 = "ACH_PERFECT_STREAK_15";
    public const string FullMenu = "ACH_FULL_MENU";
    public const string Deliveries100 = "ACH_DELIVERIES_100";
    public const string Deliveries1000 = "ACH_DELIVERIES_1000";

    // ── Propinas ──
    public const string GreatTip = "ACH_GREAT_TIP";
    public const string Tips5000 = "ACH_TIPS_5000";

    // ── Jornadas ──
    public const string FirstNight = "ACH_FIRST_NIGHT";
    public const string CleanNight = "ACH_CLEAN_NIGHT";
    public const string Week = "ACH_NIGHTS_7";

    // ── Paradas de la ruta ──
    public const string FirstStop = "ACH_FIRST_STOP";
    public const string RouteEnd = "ACH_ROUTE_END";

    // ── Mejoras ──
    public const string FirstUpgrade = "ACH_FIRST_UPGRADE";
    public const string AllUpgrades = "ACH_ALL_UPGRADES";

    // ── Strikes ──
    public const string StrikeLimit = "ACH_STRIKE_LIMIT";
    public const string Comeback = "ACH_COMEBACK";

    // ── Clientes ──
    /// <summary>Entregarle al cliente especial (el enano bostero), que viene a lo sumo una vez por día.</summary>
    public const string SpecialCustomer = "ACH_SPECIAL_CUSTOMER";

    // ── Contrarreloj ── ("terminar" = llegar al cierre sin 3 strikes ni cortar desde la pausa)
    public const string TimeAttackFirst = "ACH_TA_FIRST";
    public const string TimeAttackAll = "ACH_TA_ALL";
    public const string TimeAttackRecord = "ACH_TA_RECORD";
    public const string TimeAttackServed20 = "ACH_TA_SERVED_20";
    public const string TimeAttackEveryone = "ACH_TA_EVERYONE";
    public const string TimeAttackIncome4000 = "ACH_TA_INCOME_4000";
    public const string TimeAttackLastCall = "ACH_TA_LAST_CALL";
    public const string TimeAttackEdge = "ACH_TA_EDGE";

    /// <summary>Solo Modo Historia (incluye el tutorial).</summary>
    public static readonly string[] Story =
    {
        FirstFire, FirstBurn,
        FirstDelivery, FullMenu, Deliveries100, Deliveries1000,
        GreatTip, Tips5000,
        FirstNight, CleanNight, Week,
        FirstStop, RouteEnd,
        FirstUpgrade, AllUpgrades,
        StrikeLimit, Comeback,
        SpecialCustomer,
    };

    /// <summary>Solo Contrarreloj.</summary>
    public static readonly string[] TimeAttack =
    {
        PerfectStreak5, PerfectStreak15,
        TimeAttackFirst, TimeAttackAll, TimeAttackRecord,
        TimeAttackServed20, TimeAttackEveryone, TimeAttackIncome4000,
        TimeAttackLastCall, TimeAttackEdge,
    };

    /// <summary>True si el logro se puede ganar en ese modo.</summary>
    public static bool BelongsTo(string achievementId, GameModeType mode) =>
        System.Array.IndexOf(mode == GameModeType.TimeAttack ? TimeAttack : Story, achievementId) >= 0;
}

/// <summary>
/// Stats de Steam (todas INT). Igual que los logros: el nombre de API no se cambia. Cuentan solo en
/// Modo Historia, salvo <see cref="BestStreak"/>, que es de Contrarreloj.
/// </summary>
public static class StatIds
{
    /// <summary>Entregas cobradas en total (todas las runs). Progreso de los logros de entregas.</summary>
    public const string Deliveries = "STAT_DELIVERIES";

    /// <summary>Propinas cobradas en total, en pesos del juego. Progreso de <see cref="AchievementIds.Tips5000"/>.</summary>
    public const string TipsTotal = "STAT_TIPS_TOTAL";

    /// <summary>Jornadas terminadas (no cortadas a mano desde la pausa).</summary>
    public const string NightsCompleted = "STAT_NIGHTS_COMPLETED";

    /// <summary>Cortes que se quemaron en la parrilla.</summary>
    public const string CutsBurned = "STAT_CUTS_BURNED";

    /// <summary>Mejor racha de entregas perfectas en Contrarreloj. Solo sube.</summary>
    public const string BestStreak = "STAT_BEST_STREAK";

    public static readonly string[] All = { Deliveries, TipsTotal, NightsCompleted, CutsBurned, BestStreak };
}

/// <summary>Umbrales de los logros con progreso. Si se cambian, cambiarlos también en Steamworks.</summary>
public static class AchievementThresholds
{
    public const int PerfectStreakShort = 5;
    public const int PerfectStreakLong = 15;
    public const int DeliveriesFew = 100;
    public const int DeliveriesMany = 1000;
    public const int TipsTotal = 5000;
    public const int NightsInRun = 7;

    /// <summary>Clientes atendidos en una partida de Difícil (llegan 26 como máximo).</summary>
    public const int TimeAttackServed = 20;
    /// <summary>Ventas + propinas de una partida de Contrarreloj.</summary>
    public const int TimeAttackIncome = 4000;
    public const int TimeAttackEdgeStrikes = 2;
}
