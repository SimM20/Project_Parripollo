using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Modal de Victoria del Modo Historia en EndScene.
/// Se abre automáticamente al completar la segunda noche tras comprar la última parada de la ruta
/// (cuando los cortes finales ya se desbloquearon y jugaron). La partida ya queda autoguardada en disco
/// con <c>storyCompleted = true</c>, permitiendo seguir en Modo Infinito ahora o volver al Menú Principal
/// y retomar el Modo Infinito más adelante desde "Continuar".
/// </summary>
public class StoryVictoryPopupUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject panelWindow;
    [SerializeField] private ShopSystem shop;

    [Header("Textos")]
    [SerializeField] private TMP_Text badgeHeaderLabel;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text savedBadgeLabel;
    [SerializeField] private TMP_Text bodyLabel;

    [Header("Botones")]
    [SerializeField] private Button infiniteModeButton;
    [SerializeField] private TMP_Text infiniteModeButtonLabel;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private TMP_Text mainMenuButtonLabel;

    // Derrota por plata que espera a que se cierre este cartel (ver RunDefeatScreen.IsWaitingForVictory).
    private RunDefeatScreen pendingDefeat;

    public bool IsOpen => root != null && root.activeInHierarchy;

    private void Awake()
    {
        if (root == null)
            root = gameObject;

        if (GameSession.IsTimeAttack)
        {
            root.SetActive(false);
            return;
        }

        if (panelWindow != null)
            UIPopIn.Ensure(panelWindow.transform);

        if (infiniteModeButton != null)
            infiniteModeButton.onClick.AddListener(ContinueInfiniteMode);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    private void Start()
    {
        if (GameSession.IsTimeAttack)
        {
            root.SetActive(false);
            return;
        }

        RunDefeatScreen defeat = FindFirstObjectByType<RunDefeatScreen>(FindObjectsInactive.Include);
        bool defeated = defeat != null && defeat.Reason != RunDefeatReason.None;
        if (defeated)
        {
            if (defeat.IsWaitingForVictory && GameSession.ConsumePendingStoryVictoryPopup())
            {
                pendingDefeat = defeat;
                Open();
            }
            else
                root.SetActive(false);
            return;
        }

        // Si la noche cerró por strikes (o está abierto su popup), no pisar la pantalla con el festejo de victoria.
        StrikeEndPopup strikePopup = FindFirstObjectByType<StrikeEndPopup>(FindObjectsInactive.Include);
        bool strikeClosing = StrikeSystem.LastNightEndedByStrikes || (strikePopup != null && strikePopup.IsOpen);
        if (strikeClosing)
        {
            root.SetActive(false);
            return;
        }

        // Evaluación idempotente: evita depender del orden de ejecución de Start entre ShopSystem y este popup
        StorySaveSystem.EvaluateVictoryAndSaveShopOnEntry(shop != null ? shop.Catalog : null);

        if (GameSession.ConsumePendingStoryVictoryPopup())
            Open();
        else
            root.SetActive(false);
    }

    private void OnEnable()
    {
        Loc.OnTextsChanged += RefreshTexts;
    }

    private void OnDisable()
    {
        Loc.OnTextsChanged -= RefreshTexts;
    }

    private void OnDestroy()
    {
        if (infiniteModeButton != null)
            infiniteModeButton.onClick.RemoveListener(ContinueInfiniteMode);
        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(GoToMainMenu);
    }

    public void Open()
    {
        RefreshTexts();
        root.SetActive(true);

        if (infiniteModeButton != null && infiniteModeButton.IsInteractable())
            InputManager.FocusUI(infiniteModeButton);
    }

    public void ContinueInfiniteMode()
    {
        root.SetActive(false);
        if (pendingDefeat != null)
            pendingDefeat.ShowAfterVictory();
    }

    public void GoToMainMenu()
    {
        root.SetActive(false);
        SceneManagementUtils.ReturnToMainMenu();
    }

    private void RefreshTexts()
    {
        if (badgeHeaderLabel != null) badgeHeaderLabel.text = Loc.Get("victory.badge_header");
        if (titleLabel != null) titleLabel.text = Loc.Get("victory.title");
        if (savedBadgeLabel != null) savedBadgeLabel.text = Loc.Get("victory.saved_badge");
        if (bodyLabel != null) bodyLabel.text = Loc.Get("victory.body");
        if (infiniteModeButtonLabel != null) infiniteModeButtonLabel.text = Loc.Get(pendingDefeat != null ? "story.continue" : "victory.continue_infinite");
        if (mainMenuButtonLabel != null) mainMenuButtonLabel.text = Loc.Get("victory.main_menu");
    }

    [ContextMenu("QA/Mostrar Victoria Modo Historia")]
    private void DebugShowVictory()
    {
        Open();
    }
}
