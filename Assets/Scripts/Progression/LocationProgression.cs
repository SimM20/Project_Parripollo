using UnityEngine;

/// <summary>
/// Progreso de la run por la ruta de paradas. Lógica sin estado propio: la parada alcanzada vive
/// en <see cref="CoalConsumptionTracker"/> (el DDOL que ya es la fuente de verdad del progreso de
/// la partida), así que se reinicia sola cuando ese objeto se destruye al reintentar o al volver
/// al menú. La ruta sale de <see cref="FoodCatalogSO.LocationRoute"/>.
///
/// Sin tracker o sin ruta todo se comporta como "parada inicial, nada para comprar".
/// </summary>
public static class LocationProgression
{
    /// <summary>Índice de la parada alcanzada en esta run. 0 = la inicial.</summary>
    public static int CurrentIndex =>
        CoalConsumptionTracker.Instance != null ? CoalConsumptionTracker.Instance.LocationIndex : 0;

    /// <summary>
    /// Índice de la última parada cuyo contenido ya está habilitado (se vende y se pide). Va un
    /// paso atrás de <see cref="CurrentIndex"/> desde que se compra una parada hasta que termina la
    /// jornada siguiente: mientras tanto lo suyo se ve en la tienda como nuevo, sin venderse.
    /// </summary>
    public static int UnlockedIndex =>
        CoalConsumptionTracker.Instance != null
            ? Mathf.Min(CoalConsumptionTracker.Instance.UnlockedLocationIndex, CurrentIndex)
            : 0;

    /// <summary>True si lo que trae esa parada ya está habilitado.</summary>
    public static bool IsUnlocked(FoodCatalogSO catalog, LocationSO location)
    {
        LocationRouteSO route = RouteOf(catalog);
        int index = route != null ? route.IndexOf(location) : -1;
        return index >= 0 && index <= UnlockedIndex;
    }

    /// <summary>
    /// True si la parada ya se compró pero lo suyo todavía no se habilitó: la tienda lo muestra
    /// como nuevo, "se desbloquea en la próxima compra".
    /// </summary>
    public static bool IsPending(FoodCatalogSO catalog, LocationSO location)
    {
        LocationRouteSO route = RouteOf(catalog);
        int index = route != null ? route.IndexOf(location) : -1;
        return index > UnlockedIndex && index <= CurrentIndex;
    }

    /// <summary>La parada en la que está el puesto, o null sin ruta.</summary>
    public static LocationSO GetCurrent(FoodCatalogSO catalog)
    {
        LocationRouteSO route = RouteOf(catalog);
        return route != null ? route.GetStop(Mathf.Min(CurrentIndex, route.Count - 1)) : null;
    }

    /// <summary>La próxima parada que se puede comprar, o null si no hay ruta o ya se llegó al final.</summary>
    public static LocationSO GetNext(FoodCatalogSO catalog)
    {
        LocationRouteSO route = RouteOf(catalog);
        return route != null ? route.GetStop(CurrentIndex + 1) : null;
    }

    /// <summary>True si esa parada es exactamente la próxima de la ruta: es la única que se vende.</summary>
    public static bool IsNext(FoodCatalogSO catalog, LocationSO location) =>
        location != null && GetNext(catalog) == location;

    /// <summary>True si la run ya pasó por esa parada (o está en ella).</summary>
    public static bool IsReached(FoodCatalogSO catalog, LocationSO location)
    {
        LocationRouteSO route = RouteOf(catalog);
        int index = route != null ? route.IndexOf(location) : -1;
        return index >= 0 && index <= CurrentIndex;
    }

    /// <summary>
    /// Deja los desbloqueos de la ruta al día con la parada habilitada (<see cref="UnlockedIndex"/>,
    /// no la comprada). Lo llaman el tracker al nacer y al terminar cada jornada, y cada escena al
    /// arrancar (GameScene antes de sortear pedidos, la tienda antes de listar): es idempotente, y
    /// así ninguna escena depende de cómo quedaron los assets.
    /// </summary>
    public static void ApplyUnlocks(FoodCatalogSO catalog)
    {
        if (Application.isPlaying && GameSession.IsTimeAttack)
        {
            GameSession.ApplyModeUnlocks(catalog);
            return;
        }

        LocationRouteSO route = RouteOf(catalog);
        if (route != null)
            route.ApplyUnlocks(UnlockedIndex);
    }

    /// <summary>
    /// Avanza a esa parada si es la próxima. No cobra (el precio lo maneja la tienda) y **no
    /// habilita** lo que trae: eso pasa al terminar la jornada siguiente
    /// (<see cref="CoalConsumptionTracker.RegisterDayCompleted"/>). Devuelve false si no era la próxima.
    /// </summary>
    public static bool TryAdvanceTo(FoodCatalogSO catalog, LocationSO location)
    {
        if (!IsNext(catalog, location) || CoalConsumptionTracker.Instance == null)
            return false;

        CoalConsumptionTracker.Instance.SetLocationIndex(CurrentIndex + 1);
        ApplyUnlocks(catalog);

        Debug.Log("[Progresión] Parada comprada: " + location.itemName +
                  " (" + (CurrentIndex + 1) + "/" + RouteOf(catalog).Count + ")");
        return true;
    }

    private static LocationRouteSO RouteOf(FoodCatalogSO catalog) =>
        catalog != null ? catalog.LocationRoute : null;
}
