using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Devuelve al estado inicial los ScriptableObject que mutan durante una run.
///
/// Los DDOL (<see cref="PlayerWallet"/>, <see cref="CoolerSystem"/>,
/// <see cref="CoalConsumptionTracker"/>, <see cref="ToppingStock"/>) se destruyen y se
/// recrean solos, pero las mejoras viven en assets: sin esto, "Nueva partida" arrancaría el
/// Día 1 con todas las mejoras ya compradas (ver nota 5 de ARQUITECTURA_PROYECTO.md).
///
/// Los <c>isUnlocked</c> de cortes, variantes y mejoras NO se tocan acá a propósito: los fija
/// <see cref="LocationProgression"/> según la parada alcanzada, que vive en
/// <see cref="CoalConsumptionTracker"/>. Con el tracker destruido la ruta vuelve a la parada
/// inicial y el tracker nuevo los corrige en su Awake.
///
/// Es el equivalente en runtime de <c>Scripts/Editor/UpgradeStateResetter.cs</c>, que solo
/// corre al salir del Play Mode.
/// </summary>
public static class RunStateReset
{
    // El efecto CoalBurnTime escribe un valor ABSOLUTO en CoalSO._maxBurnTime, así que bajar
    // currentLevel a 0 no lo desharía: hace falta el valor original. Mismo razonamiento que
    // el snapshot en SessionState de UpgradeStateResetter.
    private static readonly Dictionary<CoalSO, float> coalBaseline = new Dictionary<CoalSO, float>();
    private static readonly Dictionary<MeatCutSO, bool> cutUnlockBaseline = new Dictionary<MeatCutSO, bool>();
    private static readonly Dictionary<ProductVariantSO, bool> variantUnlockBaseline = new Dictionary<ProductVariantSO, bool>();
    private static readonly Dictionary<UpgradeSO, bool> upgradeUnlockBaseline = new Dictionary<UpgradeSO, bool>();

    private static bool captured;

    /// <summary>
    /// Guarda el <c>maxBurnTime</c> original de cada carbón y el <c>isUnlocked</c> base de cortes,
    /// variantes y mejoras. Solo la primera llamada cuenta: después el modo activo o las compras
    /// ya pueden haber mutado los assets en memoria.
    /// </summary>
    public static void CaptureBaseline(FoodCatalogSO catalog)
    {
        if (captured || catalog == null) return;

        captured = true;
        coalBaseline.Clear();
        cutUnlockBaseline.Clear();
        variantUnlockBaseline.Clear();
        upgradeUnlockBaseline.Clear();

        var cuts = catalog.GetAllCuts();
        for (int i = 0; i < cuts.Count; i++)
        {
            if (cuts[i] != null)
                cutUnlockBaseline[cuts[i]] = cuts[i].isUnlocked;
        }

        var variants = catalog.GetAllVariants();
        for (int i = 0; i < variants.Count; i++)
        {
            if (variants[i] != null)
                variantUnlockBaseline[variants[i]] = variants[i].isUnlocked;
        }

        var upgrades = catalog.GetAllUpgrades();
        for (int i = 0; i < upgrades.Count; i++)
        {
            UpgradeSO upgrade = upgrades[i];
            if (upgrade == null) continue;

            upgradeUnlockBaseline[upgrade] = upgrade.isUnlocked;
            if (upgrade.targetCoal != null)
                coalBaseline[upgrade.targetCoal] = upgrade.targetCoal.maxBurnTime;
        }
    }

    /// <summary>
    /// Mejoras a nivel 0, carbones a su combustión original y flags <c>isUnlocked</c> a su línea base.
    /// Se llama al reiniciar la run o antes de aplicar los desbloqueos del modo activo.
    /// </summary>
    public static void ResetRunState(FoodCatalogSO catalog)
    {
        foreach (var entry in coalBaseline)
        {
            if (entry.Key != null)
                entry.Key.SetMaxBurnTime(entry.Value);
        }

        foreach (var entry in cutUnlockBaseline)
        {
            if (entry.Key != null)
                entry.Key.isUnlocked = entry.Value;
        }

        foreach (var entry in variantUnlockBaseline)
        {
            if (entry.Key != null)
                entry.Key.isUnlocked = entry.Value;
        }

        foreach (var entry in upgradeUnlockBaseline)
        {
            if (entry.Key != null)
                entry.Key.isUnlocked = entry.Value;
        }

        if (catalog == null)
        {
            Debug.LogWarning(
                "[RunStateReset] Sin FoodCatalogSO: no se pudieron reiniciar los niveles de mejora."
            );
            return;
        }

        var upgrades = catalog.GetAllUpgrades();
        for (int i = 0; i < upgrades.Count; i++)
        {
            if (upgrades[i] != null)
                upgrades[i].currentLevel = 0;
        }

        Debug.Log("[RunStateReset] Mejoras, carbones y desbloqueos devueltos a su estado inicial.");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        // El Editor puede entrar a Play sin domain reload: el snapshot de la sesión anterior
        // no sirve para esta.
        coalBaseline.Clear();
        cutUnlockBaseline.Clear();
        variantUnlockBaseline.Clear();
        upgradeUnlockBaseline.Clear();
        captured = false;
    }
}
