using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class CoolerSystem : MonoBehaviour
{
    [Header("Initial Stock")]
    [SerializeField] private List<InventoryStockEntry> initialStock = new List<InventoryStockEntry>();

    public event Action OnInventoryChanged;

    public event Action<ItemDataSO> OnMissingItemRequested;

    public static CoolerSystem Instance { get; private set; }

    // Static backup survives DDOL destruction; cleared explicitly on ReturnToMainMenu
    private static Dictionary<ItemDataSO, int> stockBackup = null;
    private static bool clearBackupOnNextInit = false;

    private readonly Dictionary<ItemDataSO, int> stockByItem = new Dictionary<ItemDataSO, int>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        BuildInitialStockRuntime();
    }

    // Call before destroying CoolerSystem on ReturnToMainMenu so the next
    // new-game start gets a clean initialStock instead of the old run's data.
    public static void PrepareForNewGame()
    {
        clearBackupOnNextInit = true;
        stockBackup = null;
    }

    private void BuildInitialStockRuntime()
    {
        if (GameSession.HasInfiniteStock)
        {
            clearBackupOnNextInit = false;
            stockBackup = null;
            stockByItem.Clear();

            TimeAttackPresetSO preset = GameSession.ActiveTimeAttackPreset;
            if (preset != null && preset.enabledCuts != null)
            {
                for (int i = 0; i < preset.enabledCuts.Count; i++)
                {
                    MeatCutSO cut = preset.enabledCuts[i];
                    if (cut != null)
                        stockByItem[cut] = GameSession.InfiniteStockVisualCount;
                }
            }

            GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
            if (modeCatalog != null && modeCatalog.defaultCoal != null)
                stockByItem[modeCatalog.defaultCoal] = GameSession.InfiniteStockVisualCount;

            for (int i = 0; i < initialStock.Count; i++)
            {
                InventoryStockEntry entry = initialStock[i];
                if (entry != null && entry.item is CoalSO coal)
                    stockByItem[coal] = GameSession.InfiniteStockVisualCount;
            }

            return;
        }

        if (stockBackup != null && !clearBackupOnNextInit)
        {
            // DDOL was destroyed unexpectedly — restore saved stock instead of resetting
            stockByItem.Clear();
            foreach (var kv in stockBackup)
                stockByItem[kv.Key] = kv.Value;
            stockBackup = null;
            Debug.Log("[CoolerSystem] Stock restaurado desde backup.");
            return;
        }

        clearBackupOnNextInit = false;
        stockBackup = null;

        stockByItem.Clear();

        List<InventoryStockEntry> sourceEntries = initialStock;
        StoryModeConfigSO storyConfig = GameSession.StoryConfig;
        if (GameSession.IsStory && storyConfig != null && storyConfig.initialStock != null && storyConfig.initialStock.Count > 0)
            sourceEntries = storyConfig.initialStock;

        for (int i = 0; i < sourceEntries.Count; i++)
        {
            InventoryStockEntry entry = sourceEntries[i];
            if (entry == null || entry.item == null || entry.amount <= 0)
                continue;

            if (!stockByItem.ContainsKey(entry.item))
                stockByItem[entry.item] = 0;

            stockByItem[entry.item] += entry.amount;
        }
    }

    public int GetCount(ItemDataSO item)
    {
        if (item == null)
            return 0;

        if (GameSession.HasInfiniteStock)
        {
            if (item is CoalSO)
                return GameSession.InfiniteStockVisualCount;

            if (item is MeatCutSO cut && GameSession.ActiveTimeAttackPreset != null && GameSession.ActiveTimeAttackPreset.IsCutEnabled(cut))
                return GameSession.InfiniteStockVisualCount;

            return 0;
        }

        return stockByItem.TryGetValue(item, out int count) ? count : 0;
    }

    public IEnumerable<KeyValuePair<ItemDataSO, int>> EnumerateStock()
    {
        return stockByItem;
    }

    public void Add(ItemDataSO item, int amount = 1)
    {
        if (item == null || amount <= 0) return;

        if (!stockByItem.ContainsKey(item))
            stockByItem[item] = 0;

        stockByItem[item] += amount;
        OnInventoryChanged?.Invoke();
    }

    public void SetStockDirectly(ItemDataSO item, int count)
    {
        if (item == null) return;
        stockByItem[item] = Mathf.Max(0, count);
        OnInventoryChanged?.Invoke();
    }

    public void ReplaceAllStock(IEnumerable<KeyValuePair<ItemDataSO, int>> entries)
    {
        clearBackupOnNextInit = false;
        stockBackup = null;
        stockByItem.Clear();

        if (entries != null)
        {
            foreach (KeyValuePair<ItemDataSO, int> kv in entries)
            {
                if (kv.Key != null && kv.Value > 0)
                    stockByItem[kv.Key] = kv.Value;
            }
        }

        OnInventoryChanged?.Invoke();
    }

    public bool TryTake(ItemDataSO item, int amount = 1)
    {
        if (item == null)
            return false;

        if (amount <= 0) return true;

        int current = GetCount(item);
        if (current < amount)
            return false;

        if (GameSession.HasInfiniteStock)
            return true;

        stockByItem[item] = current - amount;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public void InformMissingItem(ItemDataSO item)
    {
        if (item == null) return;
        Debug.Log("�tem no disponible: " + item.itemName);
        OnMissingItemRequested?.Invoke(item);
    }

    public string GetDebugStockString()
    {
        StringBuilder sb = new StringBuilder("Inventario -> ");
        bool first = true;

        foreach (var kvp in stockByItem)
        {
            if (!first)
                sb.Append(", ");

            string name = kvp.Key != null ? kvp.Key.itemName : "Sin �tem";
            sb.Append(name);
            sb.Append(": ");
            sb.Append(kvp.Value);
            first = false;
        }

        return sb.ToString();
    }
    
    void OnDestroy()
    {
        if (Instance == this)
        {
            if (!clearBackupOnNextInit)
                stockBackup = new Dictionary<ItemDataSO, int>(stockByItem);
            clearBackupOnNextInit = false;
            Instance = null;
        }
    }
}

[Serializable]
public class InventoryStockEntry
{
    public ItemDataSO item;
    [Min(0)] public int amount = 0;
}
