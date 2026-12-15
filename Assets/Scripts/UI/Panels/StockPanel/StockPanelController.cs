using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Panel deslizante de stock dentro de GrillView. Construye una celda por variedad
/// (con contador numérico); un click en una celda pone su ítem en la mano
/// (<see cref="StockPlacementMode"/>) y otro click en la parrilla lo coloca.
/// Vive dentro del prefab de GrillView: el singleton destruye el componente duplicado,
/// nunca el GameObject.
///
/// El deslizamiento, el gateo por vista y la cancelación de drop sobre el panel viven
/// en <see cref="SlidingPanel"/>; acá queda solo la lógica de stock y celdas.
/// </summary>
public class StockPanelController : SlidingPanel
{
    [Header("Slots")]
    [SerializeField] private Transform slotsParent;
    [SerializeField] private StockPanelSlot slotPrefab;

    [Header("Data")]
    [SerializeField] private FoodCatalogSO catalog;
    [SerializeField] private CoalSO coalData;

    [Header("Systems")]
    [SerializeField] private GrillSystem grillSystem;
    [SerializeField] private MeatTransferBuffer meatTransferBuffer;
    [SerializeField] private CoalTransferBuffer coalTransferBuffer;
    [Tooltip("Stock en la mano (click en una celda). Vacío = se busca o se agrega en este mismo GameObject.")]
    [SerializeField] private StockPlacementMode placement;

    [Header("Grid Layout")]
    [SerializeField] [Min(1)] private int columns = 4;
    [SerializeField] private Vector2 cellSpacing = new Vector2(1.2f, 1.4f);
    [SerializeField] private Vector2 firstCellLocalOffset = Vector2.zero;
    [SerializeField] private int slotSortingOrder = 100;

    [Header("Overflow (más filas que las del fondo)")]
    [Tooltip("Filas que entran en el tamaño base del fondo. Cada fila extra lo agranda hacia abajo un cellSpacing.y.")]
    [SerializeField] [Min(1)] private int baseRows = 2;
    [Tooltip("Tacho que queda tapado por las filas extra. Vacío = no se mueve.")]
    [SerializeField] private Transform trash;
    [Tooltip("localPosition.x del tacho mientras el panel está abierto con filas extra.")]
    [SerializeField] private float trashOverflowLocalX = -4.75f;

    /// <summary>Instancia activa del panel de stock.</summary>
    public static StockPanelController Instance { get; private set; }

    /// <summary>Parrilla destino de los drops. Puede ser null si no se cableó.</summary>
    public GrillSystem Grill => grillSystem;

    /// <summary>Buffer de carne usado solo para el preview de hover sobre la grilla.</summary>
    public MeatTransferBuffer MeatBuffer => meatTransferBuffer;

    /// <summary>Buffer de carbón usado solo para el preview de hover sobre la grilla.</summary>
    public CoalTransferBuffer CoalBuffer => coalTransferBuffer;

    /// <summary>Modo "stock en la mano" de las celdas (carbón o una unidad de carne).</summary>
    public StockPlacementMode Placement => placement;

    private readonly List<StockPanelSlot> pooledSlots = new List<StockPanelSlot>();
    private readonly List<ItemDataSO> orderedItems = new List<ItemDataSO>();
    private readonly List<MeatCutSO> extraCuts = new List<MeatCutSO>();

    private CoolerSystem coolerSystem;
    private bool startCompleted;

    private Vector2 baseBackgroundSize;
    private float baseBackgroundLocalY;
    private float trashBaseLocalX;
    private int extraRows;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        if (placement == null && !TryGetComponent(out placement))
            placement = gameObject.AddComponent<StockPlacementMode>();
        placement.Bind(this);

        if (panelBackground != null)
        {
            baseBackgroundSize = panelBackground.size;
            baseBackgroundLocalY = panelBackground.transform.localPosition.y;
        }

        if (trash != null)
            trashBaseLocalX = trash.localPosition.x;
    }

    void OnEnable() => BindCoolerSystem();

    protected override void OnDisable()
    {
        if (coolerSystem != null)
            coolerSystem.OnInventoryChanged -= RefreshSlots;

        base.OnDisable();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ── Hooks de SlidingPanel ───────────────────────────────────────────────

    protected override void OnPanelStarted()
    {
        BindCoolerSystem();
        startCompleted = true;
        RefreshSlots();
    }


    protected override void OnPanelClosing()
    {
        if (placement != null)
            placement.Disarm(true);

        // Close() llama este hook antes de bajar IsOpen: se pasa el estado final.
        UpdateTrashPosition(false);
    }

    protected override void OnPanelOpened()
    {
        UpdateTrashPosition(true);
        TutorialSignals.Raise(TutorialSignal.StockPanelOpened);
    }

    protected override void ValidateReferences()
    {
        base.ValidateReferences();

        if (slotsParent == null)
            Debug.LogWarning("[StockPanelController] Falta la referencia 'slotsParent'. No se pueden crear celdas.");

        if (slotPrefab == null)
            Debug.LogWarning("[StockPanelController] Falta la referencia 'slotPrefab'. No se pueden crear celdas.");

        if (catalog == null)
            Debug.LogWarning("[StockPanelController] Falta la referencia 'catalog'. Solo se mostrarán cortes sueltos del stock.");

        if (coalData == null)
            Debug.LogWarning("[StockPanelController] Falta la referencia 'coalData'. No se mostrará la celda de carbón.");

        if (grillSystem == null)
            Debug.LogWarning("[StockPanelController] Falta la referencia 'grillSystem'. Los drops no podrán spawnear en la parrilla.");

        if (meatTransferBuffer == null)
            Debug.LogWarning("[StockPanelController] Falta la referencia 'meatTransferBuffer'. No habrá preview de hover para carne.");

        if (coalTransferBuffer == null)
            Debug.LogWarning("[StockPanelController] Falta la referencia 'coalTransferBuffer'. No habrá preview de hover para carbón.");
    }

    // ── Referencias externas ────────────────────────────────────────────────

    private void BindCoolerSystem()
    {
        if (coolerSystem == null || coolerSystem != CoolerSystem.Instance)
        {
            if (coolerSystem != null)
                coolerSystem.OnInventoryChanged -= RefreshSlots;

            coolerSystem = CoolerSystem.Instance;
        }

        if (coolerSystem != null)
        {
            coolerSystem.OnInventoryChanged -= RefreshSlots;
            coolerSystem.OnInventoryChanged += RefreshSlots;
        }
    }

    // ── Construcción de celdas ──────────────────────────────────────────────

    /// <summary>
    /// Reconstruye el contenido de las celdas desde el stock actual. Si la celda de lo que está
    /// en la mano pasa a mostrar otro ítem, <see cref="StockPlacementMode"/> lo suelta solo.
    /// </summary>
    public void RefreshSlots()
    {
        if (!startCompleted)
            return;

        if (slotsParent == null || slotPrefab == null)
            return;

        BuildOrderedItems();
        EnsureSlotCount(orderedItems.Count);

        for (int i = 0; i < pooledSlots.Count; i++)
        {
            StockPanelSlot slot = pooledSlots[i];
            if (slot == null)
                continue;

            if (i >= orderedItems.Count)
            {
                slot.gameObject.SetActive(false);
                continue;
            }

            ItemDataSO item = orderedItems[i];
            int count = coolerSystem != null ? coolerSystem.GetCount(item) : 0;

            slot.gameObject.SetActive(true);
            slot.SetSortingOrder(slotSortingOrder);
            slot.Bind(item, count, this);
            LayoutSlot(i, slot.transform);
        }

        UpdateOverflowLayout(orderedItems.Count);
    }

    // ── Overflow: fila extra + tacho ────────────────────────────────────────

    /// <summary>
    /// Agranda el fondo hacia abajo una fila por cada fila que no entra en <see cref="baseRows"/>
    /// (el borde de arriba queda fijo) y corre el tacho si el panel lo tapa.
    /// </summary>
    private void UpdateOverflowLayout(int itemCount)
    {
        int rows = Mathf.CeilToInt(itemCount / (float)Mathf.Max(1, columns));
        extraRows = Mathf.Max(0, rows - baseRows);

        if (panelBackground != null)
        {
            float extraHeight = extraRows * cellSpacing.y;
            panelBackground.size = new Vector2(baseBackgroundSize.x, baseBackgroundSize.y + extraHeight);

            Vector3 bgPos = panelBackground.transform.localPosition;
            bgPos.y = baseBackgroundLocalY - extraHeight * 0.5f;
            panelBackground.transform.localPosition = bgPos;
        }

        UpdateTrashPosition(IsOpen);
    }

    private void UpdateTrashPosition(bool panelOpen)
    {
        if (trash == null)
            return;

        Vector3 pos = trash.localPosition;
        pos.x = panelOpen && extraRows > 0 ? trashOverflowLocalX : trashBaseLocalX;
        trash.localPosition = pos;
    }

    private void BuildOrderedItems()
    {
        orderedItems.Clear();

        // 1) Cortes del catálogo con stock, en el orden del catálogo.
        if (catalog != null)
        {
            IReadOnlyList<MeatCutSO> cuts = catalog.GetAllCuts();
            for (int i = 0; i < cuts.Count; i++)
            {
                MeatCutSO cut = cuts[i];
                if (cut == null)
                    continue;

                if (coolerSystem == null || coolerSystem.GetCount(cut) <= 0)
                    continue;

                if (orderedItems.Contains(cut))
                    continue;

                orderedItems.Add(cut);
            }
        }

        // 2) Cortes con stock que no están en el catálogo (ej: ChorizoTutorial),
        //    ordenados por itemName para que el orden sea determinístico.
        extraCuts.Clear();

        if (coolerSystem != null)
        {
            foreach (KeyValuePair<ItemDataSO, int> entry in coolerSystem.EnumerateStock())
            {
                if (entry.Value <= 0)
                    continue;

                MeatCutSO cut = entry.Key as MeatCutSO;
                if (cut == null)
                    continue;

                if (orderedItems.Contains(cut) || extraCuts.Contains(cut))
                    continue;

                extraCuts.Add(cut);
            }

            extraCuts.Sort(CompareByItemName);

            for (int i = 0; i < extraCuts.Count; i++)
                orderedItems.Add(extraCuts[i]);
        }

        // 3) El carbón va siempre último y siempre presente, incluso en 0.
        if (coalData != null)
            orderedItems.Add(coalData);
    }

    private static int CompareByItemName(MeatCutSO a, MeatCutSO b)
    {
        string nameA = a != null && a.itemName != null ? a.itemName : string.Empty;
        string nameB = b != null && b.itemName != null ? b.itemName : string.Empty;
        return string.Compare(nameA, nameB, StringComparison.Ordinal);
    }

    private void EnsureSlotCount(int target)
    {
        while (pooledSlots.Count < target)
        {
            StockPanelSlot slot = Instantiate(slotPrefab, slotsParent);
            slot.gameObject.SetActive(false);
            pooledSlots.Add(slot);
        }
    }

    private void LayoutSlot(int index, Transform slotTransform)
    {
        if (slotTransform == null)
            return;

        int safeColumns = Mathf.Max(1, columns);
        int row = index / safeColumns;
        int col = index % safeColumns;

        slotTransform.localPosition = new Vector3(
            firstCellLocalOffset.x + col * cellSpacing.x,
            firstCellLocalOffset.y - row * cellSpacing.y,
            0f);
        slotTransform.localRotation = Quaternion.identity;
    }
}
