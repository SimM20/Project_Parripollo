using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Una línea del ticket de la tienda: cantidad, corte y lo cobrado. Al pasar el mouse la línea
/// se pone en negrita y se marca apenas el fondo, para leerla sin agregar texto.
/// Solo presentación: los datos los pasa <see cref="ShopTicketUI"/>.
/// </summary>
public class ShopTicketRowUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Text")]
    [SerializeField] private TextMeshProUGUI qtyText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI amountText;

    [Header("Hover")]
    [Tooltip("Fondo de la línea: transparente, se tiñe al pasar el mouse. Es también el blanco del raycast.")]
    [SerializeField] private Image highlight;
    [SerializeField] private Color highlightColor = new Color(0.17f, 0.15f, 0.13f, 0.12f);

    public void Bind(string displayName, int count, float amount)
    {
        if (qtyText != null) qtyText.text = count + "x";
        if (nameText != null) nameText.text = displayName;
        if (amountText != null) amountText.text = $"${amount:N0}";
    }

    public void OnPointerEnter(PointerEventData eventData) => SetHover(true);

    public void OnPointerExit(PointerEventData eventData) => SetHover(false);

    // Una línea reciclada no tiene que volver marcada.
    void OnDisable() => SetHover(false);

    private void SetHover(bool hovered)
    {
        FontStyles style = hovered ? FontStyles.Bold : FontStyles.Normal;
        if (qtyText != null) qtyText.fontStyle = style;
        if (nameText != null) nameText.fontStyle = style;
        if (amountText != null) amountText.fontStyle = style;
        if (highlight != null) highlight.color = hovered ? highlightColor : Color.clear;
    }
}
