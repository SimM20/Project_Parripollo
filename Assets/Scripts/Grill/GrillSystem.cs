using System.Collections.Generic;
using UnityEngine;

public class GrillSystem : MonoBehaviour
{
    public List<GridSlot> slots = new List<GridSlot>();

    public GameObject meatPrefab;
    public GameObject coalPrefab;
    [Min(0.05f)] public float slotDropRadius = 0.8f;

    [Header("Coal Stack Counter")]
    [SerializeField] private CoalStackCounterStyle coalStackCounterStyle = new CoalStackCounterStyle();

    [Header("Heat Map")]
    [Tooltip("Resplandor de brasa bajo cada slot de carne según el calor que recibe (totalHeatReceived), para que se vea dónde cocina más rápido.")]
    [SerializeField] private bool showHeatMap = true;
    [Tooltip("Color con poco calor (rojo profundo) → color a calor pleno (naranja/amarillo).")]
    [SerializeField] private Color heatMapLowColor = new Color(0.85f, 0.15f, 0.05f);
    [SerializeField] private Color heatMapHighColor = new Color(1f, 0.7f, 0.2f);
    [Tooltip("Alpha del resplandor con el slot a calor pleno.")]
    [Range(0f, 1f)]
    [SerializeField] private float heatMapMaxAlpha = 0.75f;
    [Tooltip("Calor (totalHeatReceived) al que el resplandor llega a su máximo. AddExternalHeat clampea en 10.")]
    [Min(0.1f)]
    [SerializeField] private float heatMapFullHeat = 6f;
    [Tooltip("Tamaño del resplandor relativo al slot. >1 funde los vecinos en un campo continuo.")]
    [Min(0.1f)]
    [SerializeField] private float heatMapGlowScale = 1.6f;
    [Tooltip("Parpadeo de brasa (0 = quieto).")]
    [Range(0f, 1f)]
    [SerializeField] private float heatMapFlicker = 0.12f;
    [Tooltip("Orden de dibujo. -1 = sobre el fondo 'Parrilla' (-2) y debajo de las barras (0): el calor se ve entre las barras.")]
    [SerializeField] private int heatMapSortingOrder = -1;

    [Header("Placement Preview")]
    [Tooltip("Recuadro de los slots donde caería la pieza que se arrastra y se puede soltar.")]
    [SerializeField] private Color previewValidColor = new Color(0.9f, 1f, 0.6f, 0.85f);
    [Tooltip("Mismo recuadro cuando no se puede soltar: lugar ocupado o capa equivocada (carne en modo carbón y al revés).")]
    [SerializeField] private Color previewInvalidColor = new Color(1f, 0.36f, 0.2f, 0.9f);
    [Tooltip("Tamaño del recuadro relativo a la celda. <1 deja aire entre celdas vecinas.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float previewInset = 0.88f;
    [Tooltip("Segundos del fundido al aparecer o irse (0 = sin fundido).")]
    [Min(0f)]
    [SerializeField] private float previewFadeTime = 0.08f;
    [Tooltip("Respiración del alpha mientras está activo (0 = quieto).")]
    [Range(0f, 1f)]
    [SerializeField] private float previewPulse = 0.12f;
    [Tooltip("Orden de dibujo. 0 = sobre el mapa de calor (-1) y debajo de carne y carbón (2).")]
    [SerializeField] private int previewSortingOrder = 0;

    private readonly List<CoalStackCounter> coalStackCounters = new List<CoalStackCounter>();

    void Update() => UpdateHeatPropagation();

    private void Awake()
    {
        GridSlot.AssignGridCoordinates(slots);
        PushHeatMapConfig();
        PushPlacementPreviewConfig();
    }

    private void PushHeatMapConfig()
    {
        GridSlot.ConfigureHeatGlow(
            showHeatMap, heatMapLowColor, heatMapHighColor, heatMapMaxAlpha,
            heatMapFullHeat, heatMapGlowScale, heatMapFlicker, heatMapSortingOrder);
    }

    private void PushPlacementPreviewConfig()
    {
        GridSlot.ConfigurePlacementPreview(
            previewValidColor, previewInvalidColor, previewInset,
            previewFadeTime, previewPulse, previewSortingOrder);
    }

#if UNITY_EDITOR
    // Permite ajustar el mapa de calor y el preview de colocación en Play sin reiniciar.
    private void OnValidate()
    {
        if (!Application.isPlaying) return;

        PushHeatMapConfig();
        PushPlacementPreviewConfig();
    }
#endif

    // Los contadores se crean en Start: TextMeshPro no admite asignar la fuente hasta que su Awake corrio.
    private void Start() => SetupCoalStackCounters();

    private void SetupCoalStackCounters()
    {
        coalStackCounters.Clear();

        foreach (var slot in slots)
        {
            if (slot == null || slot.acceptsType != ItemType.Coal) continue;

            CoalStackCounter counter = CoalStackCounter.Attach(slot, coalStackCounterStyle);
            if (counter != null) coalStackCounters.Add(counter);
        }
    }

    private void UpdateHeatPropagation()
    {
        if (slots == null) return;

        for (int i = 0; i < slots.Count; i++)
        {
            GridSlot slot = slots[i];
            if (slot != null)
                slot.ResetReceivedHeat();
        }

        for (int i = 0; i < slots.Count; i++)
        {
            GridSlot source = slots[i];
            if (source == null || source.internalHeat <= 0) continue;

            for (int j = 0; j < slots.Count; j++)
            {
                GridSlot target = slots[j];
                if (target == null || source == target) continue;

                int diffX = Mathf.Abs(source.gridX - target.gridX);
                int diffY = Mathf.Abs(source.gridY - target.gridY);

                if (diffX <= 1 && diffY <= 1)
                {
                    float factor = (diffX == 0 || diffY == 0) ? 0.35f : 0.20f;
                    target.AddExternalHeat(source.internalHeat * factor);
                }
                else if (diffX <= 1 && source.gridY > target.gridY && diffY <= 3)
                {
                    float verticalFactor = 0.4f / diffY;
                    target.AddExternalHeat(source.internalHeat * verticalFactor);
                }
            }
        }
    }

    public bool SpawnMeat(MeatCutSO cut, bool rotateFootprint = false)
    {
        Vector3 spawnPoint = GetDefaultSpawnPoint();
        return TrySpawnMeatAtPoint(cut, spawnPoint, rotateFootprint);
    }

    public bool TrySpawnMeatAtPoint(MeatCutSO cut, Vector3 worldPoint, bool rotateFootprint = false)
    {
        Meat unused;
        return TrySpawnMeatAtPoint(cut, worldPoint, out unused, rotateFootprint);
    }

    public bool TrySpawnCoalAtPoint(CoalSO coalData, Vector3 worldPoint, out Coal spawnedCoal)
    {
        spawnedCoal = null;

        GameObject prefabToUse = (coalData != null && coalData.coalPrefab != null) ? coalData.coalPrefab : coalPrefab;

        if (coalData == null || prefabToUse == null)
        {
            Debug.LogWarning("Faltan datos de carb�n o prefab para spawnear.");
            return false;
        }

        GameObject obj = Instantiate(prefabToUse);
        Coal coal = obj.GetComponent<Coal>();

        if (coal == null) { Destroy(obj); return false; }

        coal.coalData = coalData;

        Vector2Int requiredSize = Vector2Int.one;

        if (!GridSlot.TryFindContiguousPlacement(slots, requiredSize, worldPoint, ItemType.Coal, coal.gameObject, out List<GridSlot> placementSlots))
        {
            Debug.Log("No hay espacio para el carb�n en esta posici�n de la grilla.");
            Destroy(obj);
            return false;
        }

        foreach (var slot in placementSlots)
        {
            slot.PlaceItem(coal.gameObject);
            coal.RegisterOccupiedSlot(slot);
        }

        Vector3 offset = (coalData != null) ? coalData.visualOffset : Vector3.zero;
        coal.transform.position = GetCenter(placementSlots) + offset;

        spawnedCoal = coal;
        CoalConsumptionTracker.Instance?.ReportConsumption(1);
        return true;
    }

    public bool TrySpawnMeatAtPoint(MeatCutSO cut, Vector3 worldPoint, out Meat spawnedMeat, bool rotateFootprint = false)
    {
        spawnedMeat = null;

        if (cut == null || meatPrefab == null)
        {
            Debug.LogWarning("Falta cut o meatPrefab");
            return false;
        }

        GameObject obj = Instantiate(meatPrefab);
        Meat meat = obj.GetComponent<Meat>();
        if (meat == null)
        {
            Destroy(obj);
            return false;
        }

        meat.SetCut(cut);
        meat.SetGridRotation(rotateFootprint);

        Vector2Int requiredSize = cut.GrillSpace;
        if (rotateFootprint)
            requiredSize = new Vector2Int(requiredSize.y, requiredSize.x);

        if (!GridSlot.TryFindContiguousPlacement(slots, requiredSize, worldPoint, ItemType.Meat, meat.gameObject, out List<GridSlot> placementSlots))
        {
            Destroy(obj);
            return false;
        }

        for (int i = 0; i < placementSlots.Count; i++)
            placementSlots[i].PlaceMeat(meat);

        Vector3 rotatedOffset = meat.transform.rotation * cut.visualOffset;
        meat.transform.position = GetCenter(placementSlots) + rotatedOffset;

        spawnedMeat = meat;
        return true;
    }

    public Meat GetCookedMeat(MeatCutSO cut)
    {
        if (cut == null) return null;

        foreach (var slot in slots)
        {
            if (slot.IsOccupied)
            {
                var meat = slot.currentMeat;
                if (meat == null) continue;

                if (meat.cut == cut && (meat.state == MeatStates.Hecho || meat.state == MeatStates.Muy_Hecho))
                {
                    meat.ReleaseOccupiedSlots();
                    return meat;
                }
            }
        }
        return null;
    }

    public void SetMeatVisualsVisible(bool isVisible)
    {
        for (int i = 0; i < coalStackCounters.Count; i++)
        {
            if (coalStackCounters[i] != null) coalStackCounters[i].SetViewVisible(isVisible);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            GridSlot slot = slots[i];
            if (slot == null) continue;

            if (slot.currentItem != null)
            {
                if (slot.currentItem.TryGetComponent<Item>(out Item genericItem))
                    SetItemVisible(genericItem, isVisible);
            }

            if (slot.stackedCoals != null)
            {
                foreach (var coal in slot.stackedCoals)
                {
                    if (coal != null)
                        SetItemVisible(coal, isVisible);
                }
            }
        }
    }

    private static void SetItemVisible(Item item, bool isVisible)
    {
        if (item == null) return;

        SpriteRenderer[] renderers = item.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = isVisible;

        Collider2D[] colliders = item.GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = isVisible;
    }

    public void RemoveMeat(Meat meat)
    {
        if (meat == null) return;
        meat.ReleaseOccupiedSlots();
        Destroy(meat.gameObject);
    }

    private Vector3 GetDefaultSpawnPoint()
    {
        if (slots.Count > 0 && slots[0] != null)
            return slots[0].transform.position;

        return transform.position;
    }

    private static Vector3 GetCenter(List<GridSlot> placementSlots)
    {
        if (placementSlots == null || placementSlots.Count == 0) return Vector3.zero;

        Vector3 sum = Vector3.zero;
        for (int i = 0; i < placementSlots.Count; i++)
            sum += placementSlots[i].transform.position;

        return sum / placementSlots.Count;
    }
}