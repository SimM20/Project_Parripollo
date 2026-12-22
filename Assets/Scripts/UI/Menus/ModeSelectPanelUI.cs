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
    [SerializeField] private Button storyPlayButton;
    [SerializeField] private TMP_Text storyPlayButtonLabel;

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

    private void Awake()
    {
        if (windowRoot != null)
            UIPopIn.Ensure(windowRoot.transform);

        if (storyPlayButton != null)
            storyPlayButton.onClick.AddListener(StartStoryMode);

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
        Loc.OnTextsChanged -= Refresh;
    }

    private void Update()
    {
        if (InputManager.WasPressed(GameAction.Back) || InputManager.WasPressed(GameAction.Pause))
            Close();
    }

    public void Open()
    {
        TimeAttackRecords.Reload();
        gameObject.SetActive(true);
        Refresh();

        if (storyPlayButton != null && storyPlayButton.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(storyPlayButton.gameObject);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        gameObject.SetActive(false);
        OnClosed?.Invoke();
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
        if (storyPlayButtonLabel != null) storyPlayButtonLabel.text = Loc.Get("mode.story.play");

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
}
