using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Solo editor: devuelve las mejoras de tienda a nivel 0 al salir del Play Mode.
/// `UpgradeSO.currentLevel` se serializa en el asset, asi que una compra hecha jugando en el Editor
/// queda comprada para siempre. Esto la limpia sola, sin tocar el inspector a mano.
///
/// Tambien restaura `CoalSO.maxBurnTime`: la mejora `CoalBurnTime` escribe un valor absoluto en el
/// carbon, y poner `currentLevel` en 0 no lo desharia. El valor previo al Play se guarda en
/// `SessionState` porque entrar a Play descarga el dominio y un campo estatico se perderia.
///
/// Vive en una carpeta `Editor`: no entra en las builds.
/// </summary>
[InitializeOnLoad]
internal static class UpgradeStateResetter
{
    const string SnapshotKey = "Parripollo.CoalBurnTimeSnapshot";

    [Serializable]
    struct CoalEntry
    {
        public string guid;
        public float maxBurnTime;
    }

    [Serializable]
    struct UnlockEntry
    {
        public string guid;
        public bool isUnlocked;
    }

    [Serializable]
    struct Snapshot
    {
        public List<CoalEntry> coals;
        public List<UnlockEntry> cuts;
        public List<UnlockEntry> variants;
        public List<UnlockEntry> upgrades;
    }

    static UpgradeStateResetter()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) CaptureBaseline();
        else if (state == PlayModeStateChange.EnteredEditMode) RestoreUpgrades();
    }

    /// <summary>Guarda maxBurnTime de cada carbón e isUnlocked de todos los cortes, variantes y mejoras antes de Play.</summary>
    static void CaptureBaseline()
    {
        var snapshot = new Snapshot
        {
            coals = new List<CoalEntry>(),
            cuts = new List<UnlockEntry>(),
            variants = new List<UnlockEntry>(),
            upgrades = new List<UnlockEntry>()
        };

        foreach (string guid in AssetDatabase.FindAssets("t:CoalSO"))
        {
            var coal = AssetDatabase.LoadAssetAtPath<CoalSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (coal != null)
                snapshot.coals.Add(new CoalEntry { guid = guid, maxBurnTime = coal.maxBurnTime });
        }

        foreach (string guid in AssetDatabase.FindAssets("t:MeatCutSO"))
        {
            var cut = AssetDatabase.LoadAssetAtPath<MeatCutSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (cut != null)
                snapshot.cuts.Add(new UnlockEntry { guid = guid, isUnlocked = cut.isUnlocked });
        }

        foreach (string guid in AssetDatabase.FindAssets("t:ProductVariantSO"))
        {
            var variant = AssetDatabase.LoadAssetAtPath<ProductVariantSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (variant != null)
                snapshot.variants.Add(new UnlockEntry { guid = guid, isUnlocked = variant.isUnlocked });
        }

        foreach (string guid in AssetDatabase.FindAssets("t:UpgradeSO"))
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (upgrade != null)
                snapshot.upgrades.Add(new UnlockEntry { guid = guid, isUnlocked = upgrade.isUnlocked });
        }

        SessionState.SetString(SnapshotKey, JsonUtility.ToJson(snapshot));
    }

    /// <summary>Niveles a 0, carbones e isUnlocked restaurados al valor exacto que tenían antes de entrar a Play.</summary>
    static void RestoreUpgrades()
    {
        int resetLevels = 0;
        int restoredCoals = 0;
        int relocked = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:UpgradeSO"))
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (upgrade == null || upgrade.currentLevel == 0) continue;

            upgrade.currentLevel = 0;
            EditorUtility.SetDirty(upgrade);
            resetLevels++;
        }

        bool restoredFromSnapshot = false;
        string json = SessionState.GetString(SnapshotKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            var snapshot = JsonUtility.FromJson<Snapshot>(json);
            if (snapshot.coals != null)
            {
                for (int i = 0; i < snapshot.coals.Count; i++)
                {
                    CoalEntry entry = snapshot.coals[i];
                    var coal = AssetDatabase.LoadAssetAtPath<CoalSO>(AssetDatabase.GUIDToAssetPath(entry.guid));
                    if (coal == null || Mathf.Approximately(coal.maxBurnTime, entry.maxBurnTime)) continue;

                    coal.SetMaxBurnTime(entry.maxBurnTime);
                    EditorUtility.SetDirty(coal);
                    restoredCoals++;
                }
            }

            if (snapshot.cuts != null)
            {
                for (int i = 0; i < snapshot.cuts.Count; i++)
                {
                    UnlockEntry entry = snapshot.cuts[i];
                    var cut = AssetDatabase.LoadAssetAtPath<MeatCutSO>(AssetDatabase.GUIDToAssetPath(entry.guid));
                    if (cut == null || cut.isUnlocked == entry.isUnlocked) continue;

                    cut.isUnlocked = entry.isUnlocked;
                    EditorUtility.SetDirty(cut);
                    relocked++;
                }
            }

            if (snapshot.variants != null)
            {
                for (int i = 0; i < snapshot.variants.Count; i++)
                {
                    UnlockEntry entry = snapshot.variants[i];
                    var variant = AssetDatabase.LoadAssetAtPath<ProductVariantSO>(AssetDatabase.GUIDToAssetPath(entry.guid));
                    if (variant == null || variant.isUnlocked == entry.isUnlocked) continue;

                    variant.isUnlocked = entry.isUnlocked;
                    EditorUtility.SetDirty(variant);
                    relocked++;
                }
            }

            if (snapshot.upgrades != null)
            {
                for (int i = 0; i < snapshot.upgrades.Count; i++)
                {
                    UnlockEntry entry = snapshot.upgrades[i];
                    var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeSO>(AssetDatabase.GUIDToAssetPath(entry.guid));
                    if (upgrade == null || upgrade.isUnlocked == entry.isUnlocked) continue;

                    upgrade.isUnlocked = entry.isUnlocked;
                    EditorUtility.SetDirty(upgrade);
                    relocked++;
                }
            }

            restoredFromSnapshot = snapshot.cuts != null || snapshot.variants != null || snapshot.upgrades != null;
            SessionState.EraseString(SnapshotKey);
        }

        if (!restoredFromSnapshot)
            relocked = RestoreRouteUnlocks();

        if (resetLevels == 0 && restoredCoals == 0 && relocked == 0) return;

        AssetDatabase.SaveAssets();
        Debug.Log("[UpgradeStateResetter] Mejoras reseteadas: " + resetLevels
                + " nivel(es) a 0, " + restoredCoals + " carbon(es) restaurado(s), "
                + relocked + " desbloqueo(s) restaurado(s) al estado previo a Play.");
    }

    /// <summary>
    /// Fallback si no había snapshot en SessionState: restaura usando la ruta del catálogo de modos.
    /// </summary>
    static int RestoreRouteUnlocks()
    {
        int changed = 0;
        GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
        LocationRouteSO route = modeCatalog != null && modeCatalog.storyConfig != null && modeCatalog.storyConfig.route != null
            ? modeCatalog.storyConfig.route
            : (modeCatalog != null && modeCatalog.foodCatalog != null ? modeCatalog.foodCatalog.SerializedLocationRoute : null);

        if (route == null) return 0;

        for (int i = 0; i < route.Count; i++)
        {
            LocationSO stop = route.GetStop(i);
            if (stop == null) continue;

            bool reached = i == 0;

            foreach (MeatCutSO cut in stop.unlockedCuts)
            {
                if (cut == null || cut.isUnlocked == reached) continue;
                cut.isUnlocked = reached;
                EditorUtility.SetDirty(cut);
                changed++;
            }

            foreach (ProductVariantSO variant in stop.unlockedVariants)
            {
                if (variant == null || variant.isUnlocked == reached) continue;
                variant.isUnlocked = reached;
                EditorUtility.SetDirty(variant);
                changed++;
            }

            foreach (UpgradeSO upgrade in stop.unlockedUpgrades)
            {
                if (upgrade == null || upgrade.isUnlocked == reached) continue;
                upgrade.isUnlocked = reached;
                EditorUtility.SetDirty(upgrade);
                changed++;
            }
        }

        return changed;
    }
}
