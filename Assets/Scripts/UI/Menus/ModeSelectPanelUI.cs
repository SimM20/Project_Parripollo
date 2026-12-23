using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Panel selector de modo en MainMenuScene: permite elegir entre Modo Historia (Ruta 40) y
/// Modo Contrarreloj (Fácil / Medio / Difícil), mostrando los cortes y el récord personal de cada dificultad.
/// Se cierra con Volver, Esc o B / ○ (<see cref="GameAction.Back"/>).
/// </summary>
public class ModeSelectPanelUI : MonoBehaviour
{
    [Serializable]
    public class TimeAttackOptionBinding
    {
        public TimeAttackDifficulty difficulty;
        public Button button;
        public Image iconImage;
        public TMP_Text titleLabel;
        public TMP_Text descLabel;
        public TMP_Text recordLabel;
    }

    [Header("Ventana")]
    [SerializeField] private GameObject windowRoot;
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private TMP_Text headerShadowText;

    [Header("Columna Modo Historia")]
    [SerializeField] private Image storyIconImage;
    [SerializeField] private TMP_Text storyTitleLabel;
    [SerializeField] private TMP_Text storySubtitleLabel;
    [SerializeField] private TMP_Text storyDescLabel;
    [SerializeField] private GameObject storyBannerObject;
    [SerializeField] private GameObject storySaveBoxObject;
    [SerializeField] private TMP_Text storySaveStateLabel;
    [SerializeField] private TMP_Text storySaveDetailLabel;
    [SerializeField] private Button storyContinueButton;
    [SerializeField] private TMP_Text storyContinueButtonLabel;
    [SerializeField] private Button storyLoadDayButton;
    [SerializeField] private TMP_Text storyLoadDayButtonLabel;
    [SerializeField] private Button storyPlayButton;
    [SerializeField] private TMP_Text storyPlayButtonLabel;
    [SerializeField] private StoryTimelineModalUI timelineModal;

    [Header("Columna Modo Contrarreloj")]
    [SerializeField] private TMP_Text timeAttackTitleLabel;
    [SerializeField] private TMP_Text timeAttackSubtitleLabel;
    [SerializeField] private TMP_Text timeAttackDescLabel;
    [SerializeField] private TimeAttackOptionBinding[] timeAttackOptions;

    [Header("Pie")]
    [SerializeField] private Button backButton;
    [SerializeField] private TMP_Text backButtonLabel;

    public event Action OnClosed;

    public bool IsOpen => gameObject.activeSelf;

    private bool confirmOverwriteArmed;
    private float confirmOverwriteExpireAt;

    private void Awake()
    {
        if (windowRoot != null)
            UIPopIn.Ensure(windowRoot.transform);

        if (storyContinueButton != null)
            storyContinueButton.onClick.AddListener(ContinueStoryMode);

        if (storyLoadDayButton != null)
            storyLoadDayButton.onClick.AddListener(OpenStoryTimeline);

        if (storyPlayButton != null)
            storyPlayButton.onClick.AddListener(OnNewStoryClicked);

        if (timeAttackOptions != null)
        {
            for (int i = 0; i < timeAttackOptions.Length; i++)
            {
                TimeAttackOptionBinding binding = timeAttackOptions[i];
                if (binding == null || binding.button == null)
                    continue;

                TimeAttackDifficulty capturedDifficulty = binding.difficulty;
                binding.button.onClick.AddListener(() => StartTimeAttack(capturedDifficulty));
            }
        }

        if (backButton != null)
            backButton.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        Loc.OnTextsChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        confirmOverwriteArmed = false;
        Loc.OnTextsChanged -= Refresh;
    }

    private void Update()
    {
        if (confirmOverwriteArmed && Time.unscaledTime >= confirmOverwriteExpireAt)
        {
            confirmOverwriteArmed = false;
            RefreshStoryControls();
        }

        if (timelineModal != null && timelineModal.IsOpen)
            return;

        if (InputManager.WasPressed(GameAction.Back) || InputManager.WasPressed(GameAction.Pause))
            Close();
    }

    public void Open()
    {
        confirmOverwriteArmed = false;
        TimeAttackRecords.Reload();
        StorySaveSystem.Reload();
        gameObject.SetActive(true);
        Refresh();

        Button initialFocus = StorySaveSystem.HasSave && storyContinueButton != null && storyContinueButton.gameObject.activeInHierarchy
            ? storyContinueButton
            : storyPlayButton;

        if (initialFocus != null && initialFocus.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(initialFocus.gameObject);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        if (timelineModal != null && timelineModal.IsOpen)
            timelineModal.Close();

        confirmOverwriteArmed = false;
        gameObject.SetActive(false);
        OnClosed?.Invoke();
    }

    public void ContinueStoryMode()
    {
        confirmOverwriteArmed = false;
        SceneManagementUtils.ContinueStoryRun();
    }

    public void OpenStoryTimeline()
    {
        confirmOverwriteArmed = false;
        RefreshStoryControls();
        if (timelineModal != null)
            timelineModal.Open();
    }

    private void OnNewStoryClicked()
    {
        if (StorySaveSystem.HasSave && !confirmOverwriteArmed)
        {
            confirmOverwriteArmed = true;
            confirmOverwriteExpireAt = Time.unscaledTime + 3.5f;
            GamepadHaptics.Play(HapticEvent.ActionRefused);
            RefreshStoryControls();
            return;
        }

        confirmOverwriteArmed = false;
        StartStoryMode();
    }

    public void StartStoryMode()
    {
        SceneManagementUtils.StartNewStoryRun();
    }

    public void StartTimeAttack(TimeAttackDifficulty difficulty)
    {
        GameModeCatalogSO catalog = GameModeCatalogSO.Load();
        TimeAttackPresetSO preset = catalog != null ? catalog.GetPreset(difficulty) : null;
        SceneManagementUtils.StartTimeAttack(preset);
    }

    public void Refresh()
    {
        string header = Loc.Get("mode.select.title");
        if (headerText != null) headerText.text = header;
        if (headerShadowText != null) headerShadowText.text = header;

        GameModeCatalogSO modeCatalog = GameModeCatalogSO.Load();
        StoryModeConfigSO storyConfig = modeCatalog != null ? modeCatalog.storyConfig : null;

        if (storyIconImage != null && storyConfig != null && storyConfig.modeIcon != null)
            storyIconImage.sprite = storyConfig.modeIcon;

        if (storyTitleLabel != null) storyTitleLabel.text = Loc.Get("mode.story.title");
        if (storySubtitleLabel != null) storySubtitleLabel.text = Loc.Get("mode.story.subtitle");
        if (storyDescLabel != null) storyDescLabel.text = Loc.Get("mode.story.desc");
        RefreshStoryControls();

        if (timeAttackTitleLabel != null) timeAttackTitleLabel.text = Loc.Get("mode.timeattack.title");
        if (timeAttackSubtitleLabel != null) timeAttackSubtitleLabel.text = Loc.Get("mode.timeattack.subtitle");
        if (timeAttackDescLabel != null) timeAttackDescLabel.text = Loc.Get("mode.timeattack.desc");

        if (timeAttackOptions != null)
        {
            for (int i = 0; i < timeAttackOptions.Length; i++)
            {
                TimeAttackOptionBinding opt = timeAttackOptions[i];
                if (opt == null)
                    continue;

                TimeAttackPresetSO preset = modeCatalog != null ? modeCatalog.GetPreset(opt.difficulty) : null;
                int cutCount = preset != null && preset.enabledCuts != null ? preset.enabledCuts.Count : 0;

                if (opt.iconImage != null && preset != null && preset.icon != null)
                    opt.iconImage.sprite = preset.icon;

                string diffName = preset != null
                    ? Loc.Get(preset.nameKey)
                    : opt.difficulty.ToString().ToUpperInvariant();

                if (opt.titleLabel != null)
                {
                    opt.titleLabel.text = cutCount > 0
                        ? diffName + " - " + Loc.Format("mode.timeattack.cuts", cutCount)
                        : diffName;
                }

                if (opt.descLabel != null)
                {
                    opt.descLabel.text = preset != null && !string.IsNullOrEmpty(preset.descriptionKey)
                        ? Loc.Get(preset.descriptionKey)
                        : string.Empty;
                }

                if (opt.recordLabel != null)
                {
                    TimeAttackRecords.RecordEntry record = TimeAttackRecords.GetRecord(opt.difficulty);
                    opt.recordLabel.text = record.HasRecord
                        ? Loc.Format("mode.timeattack.record", record.bestServed, record.bestIncome)
                        : Loc.Get("mode.timeattack.no_record");
                }
            }
        }

        if (backButtonLabel != null)
            backButtonLabel.text = Loc.Get("options.back");
    }

    private void RefreshStoryControls()
    {
        bool hasSave = StorySaveSystem.HasSave;

        if (storyBannerObject != null)
            storyBannerObject.SetActive(!hasSave);

        if (storyDescLabel != null)
            storyDescLabel.gameObject.SetActive(!hasSave);

        if (storySaveBoxObject != null)
            storySaveBoxObject.SetActive(hasSave);

        if (storyContinueButton != null)
            storyContinueButton.gameObject.SetActive(hasSave);

        if (storyLoadDayButton != null)
        {
            storyLoadDayButton.gameObject.SetActive(hasSave);
            storyLoadDayButton.interactable = StorySaveSystem.CheckpointCount > 0;
        }

        if (hasSave)
        {
            StorySaveSystem.StoryDaySnapshot snap = StorySaveSystem.GetResumeSnapshot(out bool inShop);
            if (storySaveStateLabel != null)
            {
                storySaveStateLabel.text = StorySaveSystem.IsStoryCompleted
                    ? Loc.Get("story.save.state_infinite")
                    : Loc.Get("story.save.state_active");
            }

            if (storySaveDetailLabel != null && snap != null)
            {
                string stopName = StorySaveSystem.ResolveStopDisplayName(snap.locationIndex);
                if (string.IsNullOrEmpty(stopName))
                    stopName = "RUTA 40";

                storySaveDetailLabel.text = inShop
                    ? Loc.Format("story.save.detail_shop", snap.dayNumber, stopName.ToUpperInvariant(), snap.money)
                    : Loc.Format("story.save.detail_day", snap.dayNumber, stopName.ToUpperInvariant(), snap.money);
            }

            if (storyContinueButtonLabel != null)
                storyContinueButtonLabel.text = Loc.Get("story.continue");

            if (storyLoadDayButtonLabel != null)
                storyLoadDayButtonLabel.text = Loc.Get("story.load_day");

            if (storyPlayButtonLabel != null)
            {
                storyPlayButtonLabel.text = Loc.Get(
                    confirmOverwriteArmed ? "story.new_confirm" : "story.new_run");
            }
        }
        else
        {
            if (storyPlayButtonLabel != null)
                storyPlayButtonLabel.text = Loc.Get("mode.story.play");
        }
    }
}
