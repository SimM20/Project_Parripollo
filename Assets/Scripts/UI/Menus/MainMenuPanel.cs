using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Menú principal: botones (Jugar / Opciones / Salir) y número de versión.
/// La entrada del menú al cargar la escena la hace <see cref="MainMenuIntro"/>; la salida al
/// apretar Salir, <see cref="MainMenuOutro"/>.
/// </summary>
public class MainMenuPanel : MonoBehaviour
{
    [Header("Salida")]
    [Tooltip("Animación de salida antes de cerrar el juego. Vacío = cierra en el acto.")]
    [SerializeField] private MainMenuOutro outro;

    [Header("Versión")]
    [Tooltip("Muestra Application.version (Player Settings → Version). Vacío = no se toca.")]
    [SerializeField] private TMP_Text versionText;

    [Header("Opciones")]
    [SerializeField] private OptionsMenuPanel optionsPanel;
    [Tooltip("Lo que se oculta mientras un subpanel del menú está abierto (botones, subtítulo...).")]
    [SerializeField] private GameObject[] hideWhileOptionsOpen;

    [Header("Selector de Modo")]
    [SerializeField] private ModeSelectPanelUI modeSelectPanel;

    private GameObject focusBeforeSubPanel;

    private void Start()
    {
        if (versionText != null)
            versionText.text = "v" + Application.version;

        if (optionsPanel != null)
        {
            optionsPanel.OnClosed += HandleSubPanelClosed;
            optionsPanel.gameObject.SetActive(false);
        }

        if (modeSelectPanel != null)
        {
            modeSelectPanel.OnClosed += HandleSubPanelClosed;
            modeSelectPanel.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (optionsPanel != null)
            optionsPanel.OnClosed -= HandleSubPanelClosed;

        if (modeSelectPanel != null)
            modeSelectPanel.OnClosed -= HandleSubPanelClosed;
    }

    public void StartNewGame()
    {
        if (modeSelectPanel != null)
        {
            OpenModeSelect();
            return;
        }

        SceneManagementUtils.StartNewStoryRun();
    }

    public void OpenModeSelect()
    {
        if (modeSelectPanel == null) return;

        focusBeforeSubPanel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        SetMenuVisible(false);
        modeSelectPanel.Open();
    }

    public void OpenOptions()
    {
        if (optionsPanel == null) return;

        focusBeforeSubPanel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        SetMenuVisible(false);
        optionsPanel.Open();
    }

    private void HandleSubPanelClosed()
    {
        SetMenuVisible(true);

        // El cursor vuelve al botón desde el que se entró (Jugar u Opciones), no al primero del menú.
        if (focusBeforeSubPanel != null && focusBeforeSubPanel.activeInHierarchy && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(focusBeforeSubPanel);
    }

    private void SetMenuVisible(bool visible)
    {
        if (hideWhileOptionsOpen == null) return;
        foreach (GameObject go in hideWhileOptionsOpen)
            if (go != null) go.SetActive(visible);
    }

    public void ExitGame()
    {
        if (outro != null)
            outro.Play(Quit);
        else
            Quit();
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
