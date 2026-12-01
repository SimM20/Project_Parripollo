using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Ticket de la noche anterior (columna izquierda de <c>ShopCanvas.prefab</c>): una línea por tipo de
/// corte entregado, con la cantidad y lo cobrado, y abajo propinas y total. Lee
/// <see cref="DayStats.CutsToday"/>, que en la tienda todavía tiene la jornada que acaba de terminar.
///
/// Los datos no cambian mientras la tienda está abierta: se arma en Start y al cambiar el idioma.
/// Mismo patrón que el resto de <c>Shop/*UI.cs</c>: OnEnable suscribe, Start marca <c>started</c>
/// y refresca, OnDisable desuscribe.
/// </summary>
public class ShopTicketUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Contenedor de las líneas (VerticalLayoutGroup).")]
    [SerializeField] private Transform rowsParent;
    [SerializeField] private ShopTicketRowUI rowPrefab;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI tipsText;
    [SerializeField] private TextMeshProUGUI totalText;

    [Tooltip("Aviso de noche sin ventas: se prende cuando no hay líneas.")]
    [SerializeField] private GameObject emptyState;

    private readonly List<ShopTicketRowUI> rows = new List<ShopTicketRowUI>();
    private readonly List<DayStats.CutLine> sorted = new List<DayStats.CutLine>(8);
    private bool started;

    void OnEnable()
    {
        Loc.OnTextsChanged += Refresh;
        if (started) Refresh();
    }

    void Start()
    {
        started = true;
        Refresh();
    }

    void OnDisable()
    {
        Loc.OnTextsChanged -= Refresh;
    }

    public void Refresh()
    {
        sorted.Clear();
        IReadOnlyList<DayStats.CutLine> lines = DayStats.CutsToday;
        for (int i = 0; i < lines.Count; i++)
            if (lines[i].Cut != null) sorted.Add(lines[i]);

        // Lo que más dejó, arriba.
        sorted.Sort(CompareByPayment);

        float sales = 0f;
        for (int i = 0; i < sorted.Count; i++)
        {
            DayStats.CutLine line = sorted[i];
            GetRow(i).Bind(ShopItemCellUI.ResolveName(line.Cut), line.Count, line.Payment);
            sales += line.Payment;
        }

        for (int i = sorted.Count; i < rows.Count; i++)
            if (rows[i].gameObject.activeSelf) rows[i].gameObject.SetActive(false);

        bool empty = sorted.Count == 0;
        if (emptyState != null && emptyState.activeSelf != empty) emptyState.SetActive(empty);

        float tips = DayStats.TipsToday;
        if (tipsText != null) tipsText.text = $"${tips:N0}";
        if (totalText != null) totalText.text = $"${sales + tips:N0}";
    }

    private static int CompareByPayment(DayStats.CutLine a, DayStats.CutLine b)
    {
        int byPayment = b.Payment.CompareTo(a.Payment);
        return byPayment != 0 ? byPayment : b.Count.CompareTo(a.Count);
    }

    private ShopTicketRowUI GetRow(int index)
    {
        if (index < rows.Count)
        {
            ShopTicketRowUI row = rows[index];
            if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);
            return row;
        }

        ShopTicketRowUI created = Instantiate(rowPrefab, rowsParent);
        rows.Add(created);
        return created;
    }
}
