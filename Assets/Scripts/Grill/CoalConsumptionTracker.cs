using System.Collections.Generic;
using UnityEngine;

public class CoalConsumptionTracker : MonoBehaviour
{
    public static CoalConsumptionTracker Instance { get; private set; }

    [Header("Progresión")]
    [Tooltip("Catálogo con la ruta de paradas. Con esto el tracker deja los desbloqueos al día " +
             "apenas nace, antes de que cualquier sistema de la escena los lea.")]
    [SerializeField] private FoodCatalogSO catalog;

    /// <summary>Catálogo de la run (y con él, la ruta de paradas). Lo lee <see cref="LocationEnvironment"/>.</summary>
    public FoodCatalogSO Catalog => catalog;

    public int TotalCoalConsumed { get; private set; } = 0;
    public int DaysPlayed { get; private set; } = 0;

    /// <summary>
    /// La primera noche corresponde a DaysPlayed = 0.
    /// </summary>
    public int CurrentNight => DaysPlayed + 1;

    /// <summary>
    /// Parada de la ruta alcanzada en esta run (0 = la inicial). Vive acá porque este objeto es
    /// el progreso de la partida: al destruirse (reintentar, volver al menú) la ruta vuelve a 0.
    /// Se lee y se mueve por <see cref="LocationProgression"/>.
    /// </summary>
    public int LocationIndex { get; private set; } = 0;

    /// <summary>
    /// Última parada cuyo contenido (cortes, variantes, mejoras) ya está habilitado. Va un paso
    /// atrás de <see cref="LocationIndex"/>: lo que trae una parada recién comprada se ve en la
    /// tienda como nuevo, pero se vende y se pide recién después de la jornada siguiente
    /// (<see cref="RegisterDayCompleted"/> lo pone al día).
    /// </summary>
    public int UnlockedLocationIndex { get; private set; } = 0;

    /// <summary>
    /// Cantidad de jornadas completadas jugando ya con el menú de la última parada desbloqueado.
    /// Comprar la última parada requiere 1 jornada para habilitar sus cortes y una 2ª jornada jugándolos.
    /// </summary>
    public int FinalStopUnlockedNightsCompleted { get; private set; } = 0;

    /// <summary>
    /// Promedio de unidades consumidas por día.
    /// </summary>
    public float AverageCoalPerDay =>
        DaysPlayed > 0
            ? (float)TotalCoalConsumed / DaysPlayed
            : 0f;

    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.Log(
                "[NightProgression] Se encontró otro CoalConsumptionTracker. " +
                "Se mantiene el existente. Noche actual: " +
                Instance.CurrentNight
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        if (catalog == null)
        {
            GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
            if (modeCatalog != null)
                catalog = modeCatalog.foodCatalog;
        }

        // Este tracker nace una sola vez por run (después sobrevive como DDOL y las copias de
        // la escena se destruyen arriba): es el arranque de una run nueva, venga del menú, de
        // la derrota o de donde sea. Las mejoras viven en assets y una run anterior pudo
        // haberlas subido: vuelven a 0 acá. El baseline se toma solo la primera vez, cuando
        // todavía están en su valor original.
        RunStateReset.CaptureBaseline(catalog);
        RunStateReset.ResetRunState(catalog);

        GameSession.ApplyModeUnlocks(catalog);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Suma unidades al consumo total de carbón.
    /// </summary>
    public void ReportConsumption(int units)
    {
        if (units <= 0)
            return;

        TotalCoalConsumed += units;
    }

    /// <summary>
    /// Se llama al finalizar una noche. Lo de la parada comprada se habilita siempre;
    /// <paramref name="countForVictory"/> en false (noche fallida) solo evita que cuente para ganar.
    /// </summary>
    public void RegisterDayCompleted(bool countForVictory = true)
    {
        int completedNight = CurrentNight;

        LocationRouteSO route = catalog != null ? catalog.LocationRoute : null;
        bool playedWithFinalMenuUnlocked =
            route != null && route.Count > 0 && UnlockedLocationIndex >= route.Count - 1;

        DaysPlayed++;

        // Lo de las paradas compradas antes de esta jornada se habilita aunque la noche haya
        // fallado: frenarlo castigaba de más al que ya venía complicado.
        if (UnlockedLocationIndex != LocationIndex)
        {
            UnlockedLocationIndex = LocationIndex;
            LocationProgression.ApplyUnlocks(catalog);
            Debug.Log("[Progresión] Se habilita lo de la parada " + (UnlockedLocationIndex + 1));
        }

        if (countForVictory && playedWithFinalMenuUnlocked)
        {
            FinalStopUnlockedNightsCompleted++;
            Debug.Log("[Progresión] Noches jugadas con el menú final desbloqueado: " + FinalStopUnlockedNightsCompleted);
        }

        Debug.Log(
            "[NightProgression] Terminó la noche " + completedNight +
            ". Noches completadas: " + DaysPlayed +
            " | Próxima noche: " + CurrentNight
        );
    }

    public void BindCatalogIfMissing(FoodCatalogSO fallbackCatalog)
    {
        if (catalog == null && fallbackCatalog != null)
        {
            catalog = fallbackCatalog;
            RunStateReset.CaptureBaseline(catalog);
            GameSession.ApplyModeUnlocks(catalog);
        }
    }

    public void RestoreState(
        FoodCatalogSO fallbackCatalog,
        int daysPlayed,
        int locationIndex,
        int unlockedLocationIndex,
        int finalStopUnlockedNights,
        int totalCoalConsumed)
    {
        if (catalog == null && fallbackCatalog != null)
            catalog = fallbackCatalog;

        DaysPlayed = Mathf.Max(0, daysPlayed);
        LocationIndex = Mathf.Max(0, locationIndex);
        UnlockedLocationIndex = Mathf.Clamp(unlockedLocationIndex, 0, LocationIndex);
        FinalStopUnlockedNightsCompleted = Mathf.Max(0, finalStopUnlockedNights);
        TotalCoalConsumed = Mathf.Max(0, totalCoalConsumed);

        GameSession.ApplyModeUnlocks(catalog);
    }

    /// <summary>Mueve la parada alcanzada. Solo lo llama <see cref="LocationProgression"/>.</summary>
    public void SetLocationIndex(int index)
    {
        LocationIndex = Mathf.Max(0, index);
    }

    /// <summary>
    /// Reinicia el progreso de una partida.
    /// Todavía debe llamarse desde el botón Nueva Partida.
    /// </summary>
    public void ResetProgress()
    {
        TotalCoalConsumed = 0;
        DaysPlayed = 0;
        LocationIndex = 0;
        UnlockedLocationIndex = 0;
        FinalStopUnlockedNightsCompleted = 0;

        LocationProgression.ApplyUnlocks(catalog);

        Debug.Log(
            "[NightProgression] Progreso reiniciado. " +
            "Noche actual: " + CurrentNight
        );
    }
}