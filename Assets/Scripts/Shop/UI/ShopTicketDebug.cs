using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Debug del ticket de la tienda: con P llena <see cref="DayStats"/> con una noche inventada de muchas
/// ventas (cortes de la tab Carnes, cantidades y propinas al azar) y redibuja el ticket.
/// Solo existe en el Editor y en Development Build: en una build final el componente queda vacío.
/// </summary>
public class ShopTicketDebug : MonoBehaviour
{
    // Los campos quedan fuera del #if: si cambian según la build, el prefab no deserializa igual.
    [SerializeField] private ShopGridUI grid;
    [SerializeField] private ShopTicketUI ticket;

    [Tooltip("Entregas inventadas por cada P.")]
    [SerializeField] private int deliveries = 40;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.pKey.wasPressedThisFrame) return;
        FakeNight();
    }

    private void FakeNight()
    {
        ShopSystem shop = grid != null ? grid.Shop : null;
        if (shop == null || ticket == null) return;

        var cuts = new System.Collections.Generic.List<MeatCutSO>();
        foreach (ItemDataSO item in shop.GetItemsForTab(ShopTabType.Meat))
            if (item is MeatCutSO cut) cuts.Add(cut);
        if (cuts.Count == 0) return;

        var single = new MeatCutSO[1];
        var payment = new float[1];
        for (int i = 0; i < deliveries; i++)
        {
            single[0] = cuts[Random.Range(0, cuts.Count)];
            // 1 de cada 10 sale cruda/quemada ($0); 1 de cada 5 a mitad de precio.
            float roll = Random.value;
            // Los que son solo sándwich (Paty) tienen precio de plato en 0.
            float price = single[0].sellPricePlate > 0f ? single[0].sellPricePlate : single[0].sellPriceSandwich;
            payment[0] = roll < 0.1f ? 0f : roll < 0.3f ? Mathf.Floor(price * 0.5f) : price;
            float tip = payment[0] > 0f ? Mathf.Floor(price * Random.Range(0f, 0.3f)) : 0f;

            DayStats.RegisterCutsDelivered(single, payment);
            DayStats.RegisterDelivery(payment[0], tip, payment[0] >= price);
        }

        ticket.Refresh();
        Debug.Log($"[ShopTicketDebug] {deliveries} entregas inventadas cargadas en el ticket.");
    }
#endif
}
