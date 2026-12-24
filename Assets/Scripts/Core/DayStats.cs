using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Contadores de la jornada que tienen que sobrevivir al cambio de escena
/// (GameScene -> EndScene, donde ya no existe el <see cref="UIManager"/>).
/// Los escribe <see cref="CustomerSystem"/> / <see cref="GameManager"/> y los lee la pantalla de resumen.
/// </summary>
public static class DayStats
{
    /// <summary>Clientes que aparecieron en la jornada. Arranca en 0 y solo sube.</summary>
    public static int CustomersToday { get; private set; }

    /// <summary>Clientes efectivamente atendidos y cobrados en la jornada.</summary>
    public static int ServedToday { get; private set; }

    /// <summary>Cantidad total de entregas perfectas logradas en la jornada.</summary>
    public static int PerfectDeliveriesToday { get; private set; }

    /// <summary>Lo cobrado por la comida en la jornada, sin propinas.</summary>
    public static float SalesToday { get; private set; }

    /// <summary>Propinas cobradas en la jornada.</summary>
    public static float TipsToday { get; private set; }

    /// <summary>Total recaudado en la jornada (ventas + propinas).</summary>
    public static float TotalIncomeToday => SalesToday + TipsToday;

    /// <summary>Entregas perfectas seguidas en curso. La usa la propina (bonus de racha).</summary>
    public static int PerfectStreak { get; private set; }

    /// <summary>Racha más larga de la jornada, para el resumen.</summary>
    public static int BestStreak { get; private set; }

    /// <summary>Cortes entregados en la jornada, uno por tipo (en el orden en que salió el primero).</summary>
    public readonly struct CutLine
    {
        public readonly MeatCutSO Cut;
        /// <summary>Cuántos se entregaron, cobrados o no (los crudos/quemados van en $0).</summary>
        public readonly int Count;
        /// <summary>Lo cobrado por esos cortes, sin propinas.</summary>
        public readonly float Payment;

        public CutLine(MeatCutSO cut, int count, float payment)
        {
            Cut = cut;
            Count = count;
            Payment = payment;
        }
    }

    // Pocos tipos de corte por jornada: la búsqueda lineal alcanza y mantiene el orden de llegada.
    private static readonly List<CutLine> cutsToday = new List<CutLine>(8);

    /// <summary>Desglose por corte de la jornada, para el ticket de la tienda.</summary>
    public static IReadOnlyList<CutLine> CutsToday => cutsToday;

    /// <summary>Arranca una jornada nueva: todo vuelve a cero.</summary>
    public static void ResetDay()
    {
        CustomersToday = 0;
        ServedToday = 0;
        PerfectDeliveriesToday = 0;
        SalesToday = 0f;
        TipsToday = 0f;
        PerfectStreak = 0;
        BestStreak = 0;
        cutsToday.Clear();
    }

    /// <summary>
    /// Restaura el ticket de la última noche (líneas por corte y propinas) al retomar una
    /// partida guardada dentro de la tienda en EndScene.
    /// </summary>
    public static void RestoreTicket(IEnumerable<CutLine> lines, float tips)
    {
        ResetDay();

        float sales = 0f;
        if (lines != null)
        {
            foreach (CutLine line in lines)
            {
                if (line.Cut == null || line.Count <= 0)
                    continue;

                float payment = Mathf.Max(0f, line.Payment);
                cutsToday.Add(new CutLine(line.Cut, line.Count, payment));
                sales += payment;
            }
        }

        SalesToday = sales;
        TipsToday = Mathf.Max(0f, tips);
    }

    /// <summary>
    /// Suma al desglose los cortes de un plato entregado. <paramref name="payments"/> va alineado
    /// con <paramref name="cuts"/> (lo cobrado por cada uno); si falta, el corte cuenta en $0.
    /// </summary>
    public static void RegisterCutsDelivered(IReadOnlyList<MeatCutSO> cuts, float[] payments)
    {
        if (cuts == null) return;

        for (int i = 0; i < cuts.Count; i++)
        {
            MeatCutSO cut = cuts[i];
            if (cut == null) continue;

            float payment = payments != null && i < payments.Length ? Mathf.Max(0f, payments[i]) : 0f;
            int index = IndexOfCut(cut);
            if (index < 0)
                cutsToday.Add(new CutLine(cut, 1, payment));
            else
                cutsToday[index] = new CutLine(cut, cutsToday[index].Count + 1, cutsToday[index].Payment + payment);
        }
    }

    private static int IndexOfCut(MeatCutSO cut)
    {
        for (int i = 0; i < cutsToday.Count; i++)
            if (cutsToday[i].Cut == cut) return i;
        return -1;
    }

    /// <summary>Guarda cuántos clientes aparecieron hasta ahora en la jornada.</summary>
    public static void SetCustomersToday(int customers)
    {
        CustomersToday = Mathf.Max(0, customers);
    }

    /// <summary>Registra un cobro. Una entrega perfecta estira la racha; cualquier otra la corta.</summary>
    public static void RegisterDelivery(float payment, float tip, bool perfect)
    {
        ServedToday++;
        SalesToday += Mathf.Max(0f, payment);
        TipsToday += Mathf.Max(0f, tip);

        if (!perfect)
        {
            BreakStreak();
            return;
        }

        PerfectDeliveriesToday++;
        PerfectStreak++;
        if (PerfectStreak > BestStreak) BestStreak = PerfectStreak;
    }

    /// <summary>Un cliente que se va enojado o un plato crudo/quemado cortan la racha.</summary>
    public static void BreakStreak() => PerfectStreak = 0;
}
