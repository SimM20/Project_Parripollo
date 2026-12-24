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
    private readonly List<Button> spawnedButtons = new List<Button>();
    private ScrollRect scrollRect;
    private FoodCatalogSO activeCatalog;
    private GameObject focusBeforeOpen;
    private GameObject lastScrolledSelection;

    private const float ScrollLookaheadPixels = 140f;
    private const float ConfirmSeconds = 3.5f;

    // Cargar un día pide dos toques: el primero arma la fila y el segundo, antes de que venza, carga.
    private int armedDay;
    private float armedUntil;
    private Action restoreArmedRow;

    private void Awake()
    {
        if (root == null)
            root = gameObject;

        scrollRect = rowsContainer != null
            ? rowsContainer.GetComponentInParent<ScrollRect>(true)
            : GetComponentInChildren<ScrollRect>(true);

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
        {
            Close();
            return;
        }

        if (armedDay != 0 && Time.unscaledTime >= armedUntil)
            DisarmDay();

        UpdateAutoScrollForSelection();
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

        DisarmDay();

        if (root != null)
            root.SetActive(false);
        else
            gameObject.SetActive(false);

        if (focusBeforeOpen != null && focusBeforeOpen.activeInHierarchy)
            InputManager.FocusUI(focusBeforeOpen);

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
            if (backButton != null)
                InputManager.FocusUI(backButton);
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
                rowBtn.onClick.AddListener(() => SelectDay(capturedDay, rowTitle, rowDetail));
                spawnedButtons.Add(rowBtn);
                if (firstRowButton == null)
                    firstRowButton = rowBtn;
            }
        }

        ConfigureVerticalNavigation();

        Canvas.ForceUpdateCanvases();
        if (rowsContainer is RectTransform contentRt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);

        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;

        lastScrolledSelection = firstRowButton != null ? firstRowButton.gameObject : null;
        if (firstRowButton != null)
            InputManager.FocusUI(firstRowButton);
        else if (backButton != null)
            InputManager.FocusUI(backButton);
    }

    private void ConfigureVerticalNavigation()
    {
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            Button btn = spawnedButtons[i];
            Navigation nav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? spawnedButtons[i - 1] : null,
                selectOnDown = i < spawnedButtons.Count - 1 ? spawnedButtons[i + 1] : backButton
            };
            btn.navigation = nav;
        }

        if (backButton != null && spawnedButtons.Count > 0)
        {
            Navigation backNav = backButton.navigation;
            backNav.mode = Navigation.Mode.Explicit;
            backNav.selectOnUp = spawnedButtons[spawnedButtons.Count - 1];
            backNav.selectOnDown = null;
            backButton.navigation = backNav;
        }
    }

    private void UpdateAutoScrollForSelection()
    {
        if (scrollRect == null || scrollRect.viewport == null || scrollRect.content == null || rowsContainer == null)
            return;

        GameObject current = null;
        if (InputManager.HasNavFocus && InputManager.NavFocus.kind == NavTarget.Kind.UI && InputManager.NavFocus.key is Selectable focusedSel)
            current = focusedSel.gameObject;
        else if (EventSystem.current != null)
            current = EventSystem.current.currentSelectedGameObject;

        if (current == lastScrolledSelection)
            return;

        lastScrolledSelection = current;
        if (current == null || !current.transform.IsChildOf(rowsContainer))
            return;

        RectTransform itemRt = current.transform as RectTransform;
        if (itemRt == null)
            return;

        RectTransform viewport = scrollRect.viewport;
        RectTransform content = scrollRect.content;

        Bounds itemBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, itemRt);
        Rect vpRect = viewport.rect;

        float desiredTop = itemBounds.max.y + ScrollLookaheadPixels;
        float desiredBottom = itemBounds.min.y - ScrollLookaheadPixels;
        float deltaY = 0f;

        if (desiredTop > vpRect.yMax)
            deltaY = vpRect.yMax - desiredTop; // bajar contenido (content.y hacia abajo)
        else if (desiredBottom < vpRect.yMin)
            deltaY = vpRect.yMin - desiredBottom; // subir contenido (content.y hacia arriba)

        if (Mathf.Abs(deltaY) < 0.5f)
            return;

        float maxScroll = Mathf.Max(0f, content.rect.height - vpRect.height);
        Vector2 pos = content.anchoredPosition;
        pos.y = Mathf.Clamp(pos.y + deltaY, 0f, maxScroll);
        content.anchoredPosition = pos;

        Canvas.ForceUpdateCanvases();
        if (InputManager.UsingGamepad)
            InputManager.FocusUI(current);
    }

    private void SelectDay(int dayNumber, TMP_Text rowTitle, TMP_Text rowDetail)
    {
        if (armedDay != dayNumber)
        {
            ArmDay(dayNumber, rowTitle, rowDetail);
            return;
        }

        DisarmDay();
        SceneManagementUtils.LoadStoryDayCheckpoint(dayNumber, activeCatalog);
    }

    private void ArmDay(int dayNumber, TMP_Text rowTitle, TMP_Text rowDetail)
    {
        DisarmDay();

        string title = rowTitle != null ? rowTitle.text : null;
        string detail = rowDetail != null ? rowDetail.text : null;
        restoreArmedRow = () =>
        {
            if (rowTitle != null) rowTitle.text = title;
            if (rowDetail != null) rowDetail.text = detail;
        };

        armedDay = dayNumber;
        armedUntil = Time.unscaledTime + ConfirmSeconds;

        if (rowTitle != null)
            rowTitle.text = Loc.Format("story.timeline.confirm", dayNumber);

        // La tienda pendiente es progreso posterior a la última mañana: también se pierde.
        StorySaveSystem.StoryDaySnapshot latest = StorySaveSystem.GetLatestCheckpoint();
        bool losesProgress = StorySaveSystem.HasPendingShop || (latest != null && dayNumber < latest.dayNumber);
        if (rowDetail != null && losesProgress)
            rowDetail.text = Loc.Get("story.timeline.confirm_detail");

        GamepadHaptics.Play(HapticEvent.ActionRefused);
    }

    private void DisarmDay()
    {
        armedDay = 0;
        restoreArmedRow?.Invoke();
        restoreArmedRow = null;
    }

    private void ClearRows()
    {
        armedDay = 0;
        restoreArmedRow = null;
        spawnedButtons.Clear();
        lastScrolledSelection = null;
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
                Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();
    }
}
