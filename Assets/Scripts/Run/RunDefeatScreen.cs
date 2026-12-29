using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Pantalla de Derrota Total de la Run (spec punto 4 y "Pantalla — Derrota Total / Game Over").
///
/// Vive en EndScene y decide en <c>Awake</c>, antes que corra ningún <c>Start</c>, si la run
/// sigue. Si está perdida apaga la tienda y el popup de strikes y se muestra ella: el jugador
/// no llega a entrar a comprar algo que ya no puede pagar.
///
/// Mismo patrón de modal que <see cref="StrikeEndPopup"/>: canvas raíz activo con sorting
/// order alto y un hijo <c>root</c> inactivo con fondo opaco que bloquea los clicks de atrás.
/// </summary>
public class RunDefeatScreen : MonoBehaviour
{
    [Header("Lógica")]
    [SerializeField] private ShopSystem shop;

    [Tooltip("Solo se usa para mostrar los números del requisito. La evaluación la hace ShopSystem.")]
    [SerializeField] private RunDefeatConfigSO runDefeatConfig;

    [Header("Roots")]
    [Tooltip("Panel de la derrota. Arranca inactivo en la escena.")]
    [SerializeField] private GameObject root;

    [Tooltip("ShopCanvas: se apaga si la run está perdida (no se pasa por la tienda).")]
    [SerializeField] private GameObject shopCanvas;

    [Tooltip("StrikeEndPopupCanvas: se apaga si la run está perdida, su aviso ya no aporta.")]
    [SerializeField] private GameObject strikePopupCanvas;

    [Header("Text")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text reasonText;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text meatLineText;
    [SerializeField] private TMP_Text coalLineText;
    [SerializeField] private TMP_Text deficitText;

    [Header("Buttons")]
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private TMP_Text retryButtonLabel;
    [SerializeField] private Button rewindButton;
    [SerializeField] private TMP_Text rewindButtonLabel;
    [SerializeField] private StoryTimelineModalUI timelineModal;

    // Textos: claves defeat.* de las tablas de Loc.

    /// <summary>Motivo resuelto en Awake. <c>None</c> = la run sigue y esta pantalla no se mostró.</summary>
    public RunDefeatReason Reason { get; private set; }

    /// <summary>
    /// La campaña se ganó en esta misma noche: primero va el cartel de victoria y la derrota espera
    /// a que se cierre (<see cref="ShowAfterVictory"/>).
    /// </summary>
    public bool IsWaitingForVictory { get; private set; }

    private RunEconomyStatus lastStatus;

    private void Awake()
    {
        if (root == null) root = gameObject;

        if (GameSession.IsTimeAttack)
        {
            Reason = RunDefeatReason.None;
            root.SetActive(false);
            return;
        }

        // Presentación: la ventana entra con un pop. Los botones traen RetroMenuButton en la escena
        // (cartel de ruta, igual que pausa y menú principal); no sumar MenuButtonHover: los dos tocan la escala.
        UIPopIn.Ensure(root.transform.Find("Panel"));

        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
        if (retryButton != null) retryButton.onClick.AddListener(RestartRun);
        if (rewindButton != null) rewindButton.onClick.AddListener(OpenTimeline);

        // Red de seguridad: si ninguna tienda llegó a abrirse todavía, este es el último
        // momento en que las mejoras siguen en su valor original.
        if (shop != null) RunStateReset.CaptureBaseline(shop.Catalog);

        RunEconomyStatus status;
        Reason = ResolveReason(out status);

        // La run también se puede perder adentro de la tienda: comprar una parada sin que
        // alcance para los mínimos (la tienda lo avisa y pide confirmar antes).
        if (shop != null) shop.OnPurchaseResult += HandlePurchaseResult;

        if (Reason == RunDefeatReason.None)
        {
            root.SetActive(false);
            return;
        }

        // Ganar vale aunque no alcance para el día siguiente: se guarda y se festeja antes que la derrota.
        if (Reason == RunDefeatReason.InsufficientResources &&
            StorySaveSystem.RegisterVictoryOnDefeat() &&
            FindFirstObjectByType<StoryVictoryPopupUI>(FindObjectsInactive.Include) != null)
        {
            IsWaitingForVictory = true;
            lastStatus = status;
            root.SetActive(false);
            HideShop();
            return;
        }

        Show(status);
    }

    /// <summary>Lo llama <see cref="StoryVictoryPopupUI"/> al cerrarse, si la derrota estaba esperando.</summary>
    public void ShowAfterVictory()
    {
        if (!IsWaitingForVictory) return;

        IsWaitingForVictory = false;
        Show(lastStatus);
    }

    private void HideShop()
    {
        if (shopCanvas != null) shopCanvas.SetActive(false);
        if (strikePopupCanvas != null) strikePopupCanvas.SetActive(false);
    }

    private void HandlePurchaseResult(bool success, string _)
    {
        if (!success || Reason != RunDefeatReason.None || !CanEvaluateEconomy()) return;

        RunEconomyStatus status = shop.GetRunStatus();
        if (status.CanContinue) return;

        Reason = RunDefeatReason.InsufficientResources;
        Show(status);
    }

    private void OnEnable()
    {
        Loc.OnTextsChanged += HandleTextsChanged;
    }

    private void OnDisable()
    {
        Loc.OnTextsChanged -= HandleTextsChanged;
    }

    private void HandleTextsChanged()
    {
        if (root != null && root.activeInHierarchy && Reason != RunDefeatReason.None)
            Paint(lastStatus);
    }

    private void OnDestroy()
    {
        if (shop != null) shop.OnPurchaseResult -= HandlePurchaseResult;
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(GoToMainMenu);
        if (retryButton != null) retryButton.onClick.RemoveListener(RestartRun);
        if (rewindButton != null) rewindButton.onClick.RemoveListener(OpenTimeline);
    }

    private RunDefeatReason ResolveReason(out RunEconomyStatus status)
    {
        status = default;

        // La racha manda: si se perdió por el cartel, ese es el motivo aunque la plata alcance.
        if (StrikeSystem.IsStrikeStreakDefeat)
        {
            if (CanEvaluateEconomy()) status = shop.GetRunStatus();
            return RunDefeatReason.StrikeStreak;
        }

        if (!CanEvaluateEconomy()) return RunDefeatReason.None;

        status = shop.GetRunStatus();

        return status.CanContinue ? RunDefeatReason.None : RunDefeatReason.InsufficientResources;
    }

    /// <summary>
    /// Sin tienda, sin mínimos activos o sin los DDOL de stock y plata no hay con qué juzgar.
    /// Pasa al abrir EndScene sola en el Editor: ahí no se muestra derrota.
    /// </summary>
    private bool CanEvaluateEconomy()
        => shop != null && shop.EnforceRunMinimums && shop.Cooler != null && shop.Wallet != null;

    private void Show(RunEconomyStatus status)
    {
        lastStatus = status;

        if (GameSession.IsStory)
            StorySaveSystem.ClearPendingShopOnDefeat();

        HideShop();

        root.SetActive(true);

        Paint(status);

        Button initialFocus = retryButton != null && retryButton.gameObject.activeInHierarchy && retryButton.IsInteractable()
            ? retryButton
            : mainMenuButton;
        if (initialFocus != null)
            InputManager.FocusUI(initialFocus);

        Debug.Log("[RunDefeat] Run terminada. Motivo: " + Reason);
    }

    private void Paint(RunEconomyStatus status)
    {
        if (titleText != null) titleText.text = Loc.Get("defeat.title");

        if (reasonText != null)
        {
            reasonText.text = Reason == RunDefeatReason.StrikeStreak
                ? Loc.Format("defeat.reason.strike_streak", StrikeSystem.ConsecutiveStrikeNights)
                : Loc.Get("defeat.reason.resources");
        }

        // Día alcanzado = jornadas completadas. CurrentNight ya apunta a la que no se va a jugar.
        int daysPlayed = CoalConsumptionTracker.Instance != null
            ? CoalConsumptionTracker.Instance.DaysPlayed
            : 0;

        if (dayText != null) dayText.text = Loc.Format("defeat.day", daysPlayed);

        float money = shop != null && shop.Wallet != null ? shop.Wallet.Money : status.money;
        if (moneyText != null) moneyText.text = Loc.Format("defeat.money", money);

        if (meatLineText != null)
            meatLineText.text = Loc.Format("defeat.meat", status.meatStock, status.meatRequired, status.meatDeficit);

        if (coalLineText != null)
            coalLineText.text = Loc.Format("defeat.coal", status.coalStock, status.coalRequired, status.coalDeficit);

        if (deficitText != null)
        {
            // Si se perdió por la racha y la plata alcanzaba para completar lo que faltaba, hablar de
            // plata faltante confunde el motivo real (y decía "te faltaban $0").
            bool economyIsFine = Reason == RunDefeatReason.StrikeStreak && status.CanContinue;

            deficitText.gameObject.SetActive(!economyIsFine);

            if (!economyIsFine)
            {
                deficitText.text = status.HasBlockingGap
                    ? Loc.Get("defeat.unreachable")
                    : Loc.Format("defeat.deficit", Mathf.Max(0f, status.totalCost - status.money));
            }
        }

        bool hasCheckpoints = GameSession.IsStory && StorySaveSystem.CheckpointCount > 0;
        int retryDay = ResolveRetryDay(daysPlayed);

        if (retryButtonLabel != null)
        {
            retryButtonLabel.text = hasCheckpoints
                ? Loc.Format("defeat.retry_day", retryDay)
                : Loc.Get("defeat.retry");
        }

        if (rewindButton != null)
        {
            rewindButton.gameObject.SetActive(hasCheckpoints);
            rewindButton.interactable = hasCheckpoints;
        }

        if (rewindButtonLabel != null)
            rewindButtonLabel.text = Loc.Get("story.load_day");
    }

    private static int ResolveRetryDay(int fallbackDaysPlayed)
    {
        StorySaveSystem.StoryDaySnapshot latest = StorySaveSystem.GetLatestCheckpoint();
        if (latest != null)
            return Mathf.Max(1, latest.dayNumber);

        return Mathf.Max(1, fallbackDaysPlayed);
    }

    public void GoToMainMenu() => SceneManagementUtils.ReturnToMainMenu();

    public void RestartRun()
    {
        FoodCatalogSO catalog = shop != null ? shop.Catalog : null;
        if (GameSession.IsStory && StorySaveSystem.CheckpointCount > 0)
        {
            int daysPlayed = CoalConsumptionTracker.Instance != null ? CoalConsumptionTracker.Instance.DaysPlayed : 1;
            SceneManagementUtils.LoadStoryDayCheckpoint(ResolveRetryDay(daysPlayed), catalog);
            return;
        }

        SceneManagementUtils.RestartRun(catalog);
    }

    public void OpenTimeline()
    {
        if (timelineModal != null)
            timelineModal.Open(shop != null ? shop.Catalog : null);
    }

    // ---- QA: forzar cada pantalla desde el inspector en Play Mode ----

    [ContextMenu("QA/Forzar derrota por recursos")]
    private void DebugForceResourceDefeat()
    {
        Reason = RunDefeatReason.InsufficientResources;
        Show(shop != null ? shop.GetRunStatus() : default);
    }

    [ContextMenu("QA/Forzar derrota por racha de strikes")]
    private void DebugForceStrikeDefeat()
    {
        Reason = RunDefeatReason.StrikeStreak;
        Show(shop != null ? shop.GetRunStatus() : default);
    }
}
