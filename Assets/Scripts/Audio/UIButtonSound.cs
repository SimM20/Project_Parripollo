using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Sonido de un botón de UI: hover al pasar el puntero y press (o back) al clickearlo.
/// Un botón deshabilitado no suena. Los clips, el volumen y la variación de pitch están en
/// Resources/UISfxPlayer.prefab.
/// </summary>
[RequireComponent(typeof(Button))]
public sealed class UIButtonSound : MonoBehaviour, IPointerEnterHandler
{
    [Tooltip("Back para los botones de salir / volver.")]
    [SerializeField] private UIClickSound clickSound = UIClickSound.Press;
    [Tooltip("Apagado en las flechas de opciones y los +/- de la tienda: solo suenan al clickear.")]
    [SerializeField] private bool playHover = true;

    [Header("Pitch ascendente")]
    [Tooltip("Cada click seguido suena un semitono más agudo que el anterior. Reemplaza a la variación al azar.")]
    [SerializeField] private bool risingPitch;
    [Tooltip("Tope de la subida, en semitonos sobre el pitch normal.")]
    [SerializeField] [Range(1, 12)] private int maxSemitones = 5;
    [Tooltip("Segundos máximos entre dos clicks para seguir subiendo. Pasado ese tiempo vuelve al pitch normal.")]
    [SerializeField] [Min(0f)] private float risingWindow = 2f;

    [Header("Más agudo que el último click")]
    [Tooltip("Semitonos por encima del último Press que sonó (nunca por debajo del pitch normal). 0 = apagado.")]
    [SerializeField] [Range(0, 12)] private int semitonesAboveLastPress;

    private Button button;
    private int semitones;
    private float lastClickTime = float.NegativeInfinity;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(PlayClick);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(PlayClick);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (playHover && button.IsInteractable()) UISfxPlayer.PlayHover();
    }

    private void PlayClick()
    {
        if (semitonesAboveLastPress > 0)
        {
            UISfxPlayer.PlayClickAboveLastPress(clickSound, semitonesAboveLastPress);
            return;
        }

        if (!risingPitch)
        {
            UISfxPlayer.PlayClick(clickSound);
            return;
        }

        bool chained = Time.unscaledTime - lastClickTime <= risingWindow;
        semitones = chained ? Mathf.Min(semitones + 1, maxSemitones) : 0;
        lastClickTime = Time.unscaledTime;
        UISfxPlayer.PlayClick(clickSound, semitones);
    }
}
