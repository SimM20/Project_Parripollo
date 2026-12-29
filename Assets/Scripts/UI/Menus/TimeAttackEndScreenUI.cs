using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pantalla de resultado del Modo Contrarreloj en EndScene.
/// Cuando <see cref="GameSession.IsTimeAttack"/> está activo, apaga los bloques de compra de la tienda y los
/// modales de Historia, dejando visible a la izquierda el ticket desglosado (<see cref="ShopTicketUI"/>)
/// junto al tablero de estadísticas, récords personales y botones de Reintentar / Menú Principal.
/// </summary>
public class TimeAttackEndScreenUI : MonoBehaviour
{
    [Header("Activación y visibilidad")]
    [Tooltip("Panel raíz del resumen de Contrarreloj (dentro de ShopContent). Arranca inactivo en escena.")]
    [SerializeField] private GameObject panelRoot;

    [Tooltip("Objetos de la tienda/modales de Historia que se apagan durante Contrarreloj (conservando MeatTicket).")]
    [SerializeField] private GameObject[] hideInTimeAttack;

    [Header("Chapa y estado visual")]
    [SerializeField] private Image panelBackgroundImage;
    [SerializeField] private Sprite completedPanelSprite;
    [SerializeField] private Sprite failedPanelSprite;
    [SerializeField] private GameObject closedStampRoot;
    [SerializeField] private TMP_Text closedStampLabel;
    [SerializeField] private GameObject failedIllustrationRoot;
    [SerializeField] private GameObject newRecordBadgeRoot;
    [SerializeField] private TMP_Text newRecordBadgeLabel;

    [Header("Encabezado")]
    [SerializeField] private TMP_Text headerLabel;
    [SerializeField] private TMP_Text outcomeTitleLabel;
    [SerializeField] private TMP_Text outcomeSubtitleLabel;
    [SerializeField] private Image[] cutIconSlots;

    [Header("Tarjetas de estadísticas")]
    [SerializeField] private TMP_Text servedTitleLabel;
    [SerializeField] private TMP_Text servedValueLabel;
    [SerializeField] private TMP_Text servedDetailLabel;

    [SerializeField] private TMP_Text incomeTitleLabel;
    [SerializeField] private TMP_Text incomeValueLabel;
    [SerializeField] private TMP_Text incomeDetailLabel;

    [SerializeField] private TMP_Text streakTitleLabel;
    [SerializeField] private TMP_Text streakValueLabel;
    [SerializeField] private TMP_Text streakDetailLabel;

    [SerializeField] private TMP_Text recordTitleLabel;
    [SerializeField] private TMP_Text recordValueLabel;
    [SerializeField] private TMP_Text recordDetailLabel;

    [Header("Botones")]
    [SerializeField] private Button retryButton;
    [SerializeField] private TMP_Text retryButtonLabel;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private TMP_Text mainMenuButtonLabel;

    private bool activeForSession;

    private void Awake()
    {
        if (!GameSession.IsTimeAttack)
        {
            activeForSession = false;
            if (panelRoot != null)
                panelRoot.SetActive(false);
            return;
        }

        ActivateTimeAttackView();
    }

    private void OnEnable()
    {
        Loc.OnTextsChanged += HandleTextsChanged;
    }

    private void OnDisable()
    {
        Loc.OnTextsChanged -= HandleTextsChanged;
    }

    private void OnDestroy()
    {
        if (retryButton != null)
            retryButton.onClick.RemoveListener(RetryTimeAttack);
        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(GoToMainMenu);
    }

    private void ActivateTimeAttackView()
    {
        activeForSession = true;

        if (hideInTimeAttack != null)
        {
            for (int i = 0; i < hideInTimeAttack.Length; i++)
            {
                if (hideInTimeAttack[i] != null)
                    hideInTimeAttack[i].SetActive(false);
            }
        }

        StoryVictoryPopupUI victoryPopup = FindFirstObjectByType<StoryVictoryPopupUI>(FindObjectsInactive.Include);
        if (victoryPopup != null && victoryPopup.IsOpen)
            victoryPopup.ContinueInfiniteMode();

        if (panelRoot != null)
        {
            UIPopIn.Ensure(panelRoot.transform);
            panelRoot.SetActive(true);
        }

        if (retryButton != null)
        {
            retryButton.onClick.RemoveListener(RetryTimeAttack);
            retryButton.onClick.AddListener(RetryTimeAttack);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(GoToMainMenu);
            mainMenuButton.onClick.AddListener(GoToMainMenu);
        }

        Refresh();

        if (retryButton != null && retryButton.IsInteractable())
            InputManager.FocusUI(retryButton);
    }

    private void HandleTextsChanged()
    {
        if (activeForSession || (panelRoot != null && panelRoot.activeInHierarchy))
            Refresh();
    }

    public void Refresh()
    {
        TimeAttackPresetSO preset = GameSession.ActiveTimeAttackPreset;
        if (preset == null)
        {
            GameModeCatalogSO catalog = GameModeCatalogSO.Load();
            preset = catalog != null ? catalog.GetPreset(TimeAttackDifficulty.Easy) : null;
        }

        TimeAttackDifficulty difficulty = preset != null ? preset.difficulty : TimeAttackDifficulty.Easy;
        string diffName = preset != null ? Loc.Get(preset.nameKey) : difficulty.ToString().ToUpperInvariant();

        if (headerLabel != null)
            headerLabel.text = Loc.Format("timeattack.end.header", diffName);

        bool failedByStrikes = GameSession.TimeAttackFailedByStrikes;
        bool abandoned = !failedByStrikes && GameSession.TimeAttackEndedEarlyByPlayer;
        bool completed = !failedByStrikes && !abandoned;
        string endHour = string.IsNullOrEmpty(GameSession.TimeAttackEndHourLabel)
            ? "--:--"
            : GameSession.TimeAttackEndHourLabel;

        if (panelBackgroundImage != null)
        {
            Sprite targetSprite = completed ? completedPanelSprite : failedPanelSprite;
            if (targetSprite != null)
                panelBackgroundImage.sprite = targetSprite;
        }

        if (closedStampRoot != null)
            closedStampRoot.SetActive(!completed);
        if (closedStampLabel != null)
            closedStampLabel.text = Loc.Get("defeat.closed");

        if (failedIllustrationRoot != null)
            failedIllustrationRoot.SetActive(failedByStrikes);

        bool showNewRecord = completed && GameSession.LastTimeAttackWasNewRecord;
        if (newRecordBadgeRoot != null)
            newRecordBadgeRoot.SetActive(showNewRecord);
        if (newRecordBadgeLabel != null)
            newRecordBadgeLabel.text = Loc.Get("timeattack.end.new_record");

        if (outcomeTitleLabel != null)
        {
            outcomeTitleLabel.text = failedByStrikes
                ? Loc.Get("timeattack.end.failed_strikes.title")
                : abandoned
                    ? Loc.Get("timeattack.end.abandoned.title")
                    : Loc.Get("timeattack.end.completed.title");
        }

        if (outcomeSubtitleLabel != null)
        {
            outcomeSubtitleLabel.text = failedByStrikes
                ? Loc.Format("timeattack.end.failed_strikes.subtitle", endHour)
                : abandoned
                    ? Loc.Format("timeattack.end.abandoned.subtitle", endHour)
                    : CompletedSubtitle();
        }

        PopulateCutIcons(preset != null ? preset.enabledCuts : null);

        // Estadísticas de la jornada
        if (servedTitleLabel != null)
            servedTitleLabel.text = Loc.Get("timeattack.end.stat.served");
        if (servedValueLabel != null)
            servedValueLabel.text = DayStats.ServedToday.ToString();
        if (servedDetailLabel != null)
            servedDetailLabel.text = Loc.Format("timeattack.end.stat.served_value", DayStats.ServedToday, DayStats.CustomersToday);

        if (incomeTitleLabel != null)
            incomeTitleLabel.text = Loc.Get("timeattack.end.stat.income");
        if (incomeValueLabel != null)
            incomeValueLabel.text = $"${DayStats.TotalIncomeToday:N0}";
        if (incomeDetailLabel != null)
            incomeDetailLabel.text = Loc.Format("timeattack.end.stat.income_detail", DayStats.SalesToday, DayStats.TipsToday);

        if (streakTitleLabel != null)
            streakTitleLabel.text = Loc.Get("timeattack.end.stat.streak");
        if (streakValueLabel != null)
            streakValueLabel.text = DayStats.BestStreak.ToString();
        if (streakDetailLabel != null)
            streakDetailLabel.text = Loc.Format("timeattack.end.stat.streak_value", DayStats.BestStreak, DayStats.PerfectDeliveriesToday);

        if (recordTitleLabel != null)
            recordTitleLabel.text = Loc.Format("timeattack.end.stat.record", diffName);

        TimeAttackRecords.RecordEntry rec = TimeAttackRecords.GetRecord(difficulty);
        if (recordValueLabel != null)
        {
            recordValueLabel.text = rec.HasRecord
                ? Loc.Format("timeattack.end.stat.record_primary", rec.bestServed, rec.bestIncome)
                : Loc.Get("timeattack.end.stat.no_record_primary");
        }

        if (recordDetailLabel != null)
        {
            recordDetailLabel.text = rec.HasRecord
                ? Loc.Format("timeattack.end.stat.record_value", rec.bestPerfectStreak)
                : Loc.Get("timeattack.end.stat.no_record");
        }

        if (retryButtonLabel != null)
            retryButtonLabel.text = Loc.Get("timeattack.end.retry");
        if (mainMenuButtonLabel != null)
            mainMenuButtonLabel.text = Loc.Get("timeattack.end.main_menu");
    }

    /// <summary>
    /// Completar la jornada no es atender a todos: con 1 o 2 strikes también se llega al cierre.
    /// </summary>
    private static string CompletedSubtitle()
    {
        int missed = Mathf.Max(0, DayStats.CustomersToday - DayStats.ServedToday);
        if (missed == 0) return Loc.Get("timeattack.end.completed.subtitle");

        return Loc.Format(missed == 1
            ? "timeattack.end.completed.subtitle_missed.one"
            : "timeattack.end.completed.subtitle_missed", missed);
    }

    private void PopulateCutIcons(List<MeatCutSO> cuts)
    {
        if (cutIconSlots == null)
            return;

        int count = cuts != null ? cuts.Count : 0;
        for (int i = 0; i < cutIconSlots.Length; i++)
        {
            Image img = cutIconSlots[i];
            if (img == null)
                continue;

            MeatCutSO cut = i < count ? cuts[i] : null;
            Sprite sprite = cut != null ? cut.GetDefaultSprite() : null;

            img.gameObject.SetActive(sprite != null);
            if (sprite != null)
                img.sprite = sprite;
        }
    }

    public void RetryTimeAttack() => SceneManagementUtils.RestartTimeAttack();

    public void GoToMainMenu() => SceneManagementUtils.ReturnToMainMenu();

    [ContextMenu("QA/Previsualizar Victoria Contrarreloj")]
    private void DebugPreviewVictory()
    {
        GameSession.ConfigureTimeAttackSession(TimeAttackDifficulty.Medium);
        ActivateTimeAttackView();
    }

    [ContextMenu("QA/Previsualizar Derrota 3 Strikes")]
    private void DebugPreviewStrikeDefeat()
    {
        GameSession.ConfigureTimeAttackSession(TimeAttackDifficulty.Hard);
        GameSession.MarkTimeAttackStrikeDefeat("15:40");
        ActivateTimeAttackView();
    }
}
