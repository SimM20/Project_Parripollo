using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Modal selector de días del Modo Historia (estilo Papers, Please).
/// Muestra la lista scrolleable de checkpoints de mañanas (<c>Día N .. Día 1</c>) con parada, plata
/// y cortes disponibles, permitiendo rebobinar cualquier jornada anterior desde MainMenuScene o desde
/// la pantalla de derrota en EndScene.
/// </summary>
public class StoryTimelineModalUI : MonoBehaviour
{
    [Header("Ventana")]
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject windowRoot;
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private TMP_Text headerShadowText;
    [SerializeField] private TMP_Text subtitleText;

    [Header("Lista de Días")]
    [SerializeField] private Transform rowsContainer;
    [SerializeField] private GameObject rowTemplate;
    [SerializeField] private TMP_Text emptyStateText;

    [Header("Pie")]
    [SerializeField] private Button backButton;
    [SerializeField] private TMP_Text backButtonLabel;

    public event Action OnClosed;

    public bool IsOpen => root != null ? root.activeSelf : gameObject.activeSelf;

    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    private FoodCatalogSO activeCatalog;
    private GameObject focusBeforeOpen;

    private void Awake()
    {
        if (root == null)
            root = gameObject;

        if (windowRoot != null)
            UIPopIn.Ensure(windowRoot.transform);

        if (rowTemplate != null)
            rowTemplate.SetActive(false);

        if (backButton != null)
            backButton.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        Loc.OnTextsChanged += Refresh;
    }

    private void OnDisable()
    {
        Loc.OnTextsChanged -= Refresh;
    }

    private void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(Close);
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        if (InputManager.WasPressed(GameAction.Back) || InputManager.WasPressed(GameAction.Pause))
            Close();
    }

    public void Open(FoodCatalogSO catalog = null)
    {
        activeCatalog = catalog;
        focusBeforeOpen = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        StorySaveSystem.Reload();
        if (root != null)
            root.SetActive(true);
        else
            gameObject.SetActive(true);

        Refresh();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        if (root != null)
            root.SetActive(false);
        else
            gameObject.SetActive(false);

        if (focusBeforeOpen != null && focusBeforeOpen.activeInHierarchy && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(focusBeforeOpen);

        OnClosed?.Invoke();
    }

    public void Refresh()
    {
        string title = Loc.Get("story.timeline.title");
        if (headerText != null) headerText.text = title;
        if (headerShadowText != null) headerShadowText.text = title;
        if (subtitleText != null) subtitleText.text = Loc.Get("story.timeline.subtitle");
        if (backButtonLabel != null) backButtonLabel.text = Loc.Get("options.back");

        ClearRows();

        IReadOnlyList<StorySaveSystem.StoryDaySnapshot> checkpoints = StorySaveSystem.Checkpoints;
        int count = checkpoints != null ? checkpoints.Count : 0;

        if (emptyStateText != null)
        {
            emptyStateText.gameObject.SetActive(count == 0);
            if (count == 0)
                emptyStateText.text = Loc.Get("story.timeline.empty");
        }

        if (count == 0 || rowTemplate == null || rowsContainer == null)
        {
            if (backButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            return;
        }

        Button firstRowButton = null;
        int latestDay = checkpoints[count - 1].dayNumber;

        // Orden descendente (Día N -> Día 1) para tener el día actual y el anterior arriba del todo
        for (int i = count - 1; i >= 0; i--)
        {
            StorySaveSystem.StoryDaySnapshot snap = checkpoints[i];
            if (snap == null)
                continue;

            GameObject rowGo = Instantiate(rowTemplate, rowsContainer);
            rowGo.name = "DayRow_" + snap.dayNumber;
            rowGo.SetActive(true);
            spawnedRows.Add(rowGo);

            TMP_Text rowTitle = rowGo.transform.Find("TitleLabel")?.GetComponent<TMP_Text>();
            TMP_Text rowDetail = rowGo.transform.Find("DetailLabel")?.GetComponent<TMP_Text>();
            Button rowBtn = rowGo.GetComponent<Button>();

            string stopName = StorySaveSystem.ResolveStopDisplayName(snap.locationIndex, activeCatalog);
            if (string.IsNullOrEmpty(stopName))
                stopName = "RUTA 40";

            bool isLatest = snap.dayNumber == latestDay;
            if (rowTitle != null)
            {
                rowTitle.text = isLatest
                    ? Loc.Format("story.timeline.row_latest", snap.dayNumber, stopName.ToUpperInvariant())
                    : Loc.Format("story.timeline.row_title", snap.dayNumber, stopName.ToUpperInvariant());
            }

            if (rowDetail != null)
            {
                int meatCount = StorySaveSystem.CountMeatInSnapshot(snap, activeCatalog);
                rowDetail.text = Loc.Format("story.timeline.row_detail", snap.money, meatCount);
            }

            if (rowBtn != null)
            {
                int capturedDay = snap.dayNumber;
                rowBtn.onClick.AddListener(() => SelectDay(capturedDay));
                if (firstRowButton == null)
                    firstRowButton = rowBtn;
            }
        }

        if (firstRowButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstRowButton.gameObject);
    }

    private void SelectDay(int dayNumber)
    {
        SceneManagementUtils.LoadStoryDayCheckpoint(dayNumber, activeCatalog);
    }

    private void ClearRows()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
                Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();
    }
}
