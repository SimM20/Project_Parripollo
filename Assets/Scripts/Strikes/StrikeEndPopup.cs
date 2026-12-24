using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup explicativo de cierre anticipado ("Se terminó el día antes de tiempo"). Vive en
/// EndScene, en un canvas por encima de la tienda. Si la última noche terminó por strikes
/// (<see cref="StrikeSystem.ConsumeNightEndedByStrikes"/>) se muestra apenas carga la
/// escena y bloquea la tienda hasta que el jugador presiona "Ir a la tienda"; si no, se
/// desactiva solo.
///
/// Flujo actual (sin pantalla de resumen): Gameplay → EndScene (tienda) → este popup.
/// Si más adelante hay pantalla de estadísticas, este objeto se mueve ahí sin cambios.
/// </summary>
public class StrikeEndPopup : MonoBehaviour
{
    [Tooltip("Root del popup (fondo bloqueante + panel). Vacío = este mismo GameObject.")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Button continueButton;
    [Tooltip("Ilustración (cliente enojado + cartel). Arte TBD: puede quedar vacía.")]
    [SerializeField] private Image illustration;

    // Textos (spec v0.1): claves strike.popup.* de las tablas de Loc.

    /// <summary>El popup está a la vista y tapa la tienda.</summary>
    public bool IsOpen => root != null && root.activeInHierarchy;

    private void Awake()
    {
        if (root == null) root = gameObject;

        // Presentación: la ventana entra con un pop y el botón responde como los del resto de los menús.
        UIPopIn.Ensure(root.transform.Find("Panel"));
        MenuButtonHover.Ensure(continueButton);

        ApplyTexts(false);

        if (illustration != null && illustration.sprite == null)
            illustration.enabled = false;

        if (continueButton != null)
            continueButton.onClick.AddListener(Close);
    }

    private void Start()
    {
        if (GameSession.IsTimeAttack)
        {
            StrikeSystem.ConsumeNightEndedByStrikes();
            root.SetActive(false);
            return;
        }

        // Se lee antes de consumir: Consume limpia los dos flags.
        bool afterClosing = StrikeSystem.LastNightLimitAfterClosing;

        if (StrikeSystem.ConsumeNightEndedByStrikes())
        {
            ApplyTexts(afterClosing);
            Open();
        }
        else
            root.SetActive(false);
    }

    /// <summary>
    /// Dos versiones: el límite llegó con el local abierto (se cortó el día antes de tiempo) o
    /// después del cierre (el día se jugó entero, pero se fueron enojados los que esperaban).
    /// </summary>
    private void ApplyTexts(bool afterClosing)
    {
        string suffix = afterClosing ? ".after_close" : "";
        if (titleText != null) titleText.text = Loc.Get("strike.popup.title" + suffix);
        if (bodyText != null) bodyText.text = Loc.Get("strike.popup.body" + suffix);
    }

    private void OnDestroy()
    {
        if (continueButton != null)
            continueButton.onClick.RemoveListener(Close);
    }

    /// <summary>Muestra el popup y bloquea la tienda que quedó cargada detrás.</summary>
    public void Open()
    {
        root.SetActive(true);
        if (continueButton != null)
            InputManager.FocusUI(continueButton);
    }

    /// <summary>"Ir a la tienda": cierra el popup y deja la tienda habilitada normalmente.</summary>
    public void Close() => root.SetActive(false);
}
