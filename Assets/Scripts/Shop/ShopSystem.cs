using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ShopConfigSO config;
    [SerializeField] private FoodCatalogSO catalog;

    [Header("Derrota total de la run")]
    [Tooltip("Mínimos de recursos para arrancar el próximo día. Sin asignar, no se gatea nada.")]
    [SerializeField] private RunDefeatConfigSO runDefeatConfig;

    [Tooltip("Apagado, la tienda no exige los mínimos de la run.")]
    [SerializeField] private bool enforceRunMinimums = true;
    
    // Carrito paralelo para toppings
    private readonly Dictionary<ToppingSO, int> toppingCart = new Dictionary<ToppingSO, int>();

    public ToppingStock Toppings => ToppingStock.Instance;
    public ShopConfigSO Config => config;
    public FoodCatalogSO Catalog => catalog;
    public PlayerWallet Wallet => PlayerWallet.Instance;
    public CoolerSystem Cooler => CoolerSystem.Instance;
    public RunDefeatConfigSO RunDefeatConfig => runDefeatConfig;

    /// <summary>Si esta tienda aplica los mínimos del próximo día (display, gating y derrota).</summary>
    public bool EnforceRunMinimums => enforceRunMinimums && runDefeatConfig != null;

    private readonly Dictionary<ItemDataSO, int> cart = new Dictionary<ItemDataSO, int>();

    public ShopTabType CurrentTab { get; private set; } = ShopTabType.Coal;

    public event Action OnCartChanged;
    public event Action OnTabChanged;

    /// <summary>
    /// Cambió qué se vende (se compró una parada: hay cortes y mejoras nuevos, y la próxima
    /// parada es otra). La grilla tiene que rearmarse, no alcanza con refrescar las tarjetas.
    /// </summary>
    public event Action OnCatalogChanged;
    public event Action<bool, string> OnPurchaseResult;

    // ── Tabs ────────────────────────────────────────────────────────────
    public void SetTab(ShopTabType tab)
    {
        if (CurrentTab == tab) return;
        CurrentTab = tab;
        OnTabChanged?.Invoke();
    }

    private const string ShopSceneName = "EndScene";

    /// <summary>
    /// GameScene tiene su propio ShopSystem. Solo el de la tienda puede guardar "tienda pendiente": si lo hace
    /// el otro, Continuar vuelve a la tienda en vez de a la mañana que ya arrancó.
    /// </summary>
    private bool IsShopScene => gameObject.scene.name == ShopSceneName;

    private void Start()
    {
        RunDefeatScreen defeatScreen = FindFirstObjectByType<RunDefeatScreen>(FindObjectsInactive.Include);

        // Todas las compras (y sus rechazos) pasan por este evento: la vibración se engancha una sola vez.
        OnPurchaseResult += (ok, _) =>
        {
            GamepadHaptics.Play(ok ? HapticEvent.PurchaseDone : HapticEvent.ActionRefused);
            if (ok && IsShopScene && GameSession.IsStory && (defeatScreen == null || defeatScreen.Reason == RunDefeatReason.None))
                StorySaveSystem.SavePendingShopState(catalog);
        };

        // Primera llamada gana: guarda la combustión original de los carbones antes de que
        // cualquier mejora la pise. Lo consume el reinicio de run desde la pantalla de derrota.
        RunStateReset.CaptureBaseline(catalog);

        // Desbloqueos al día con la parada alcanzada antes de listar nada.
        LocationProgression.ApplyUnlocks(catalog);

        // Autoguardado de tienda y evaluación de victoria del Modo Historia (2 noches tras comprar la última parada).
        if (IsShopScene && GameSession.IsStory && (defeatScreen == null || defeatScreen.Reason == RunDefeatReason.None))
        {
            StorySaveSystem.EvaluateVictoryAndSaveShopOnEntry(catalog);
        }

        int currentNight =
            CoalConsumptionTracker.Instance != null
                ? CoalConsumptionTracker.Instance.CurrentNight
                : 1;

        if (catalog == null)
        {
            Debug.LogError("[Shop] No hay FoodCatalogSO asignado.");
            return;
        }

        var cuts = catalog.GetAllCuts();

        for (int i = 0; i < cuts.Count; i++)
        {
            MeatCutSO cut = cuts[i];

            if (cut == null)
                continue;
        }
    }

    // ── Items visibles según tab ────────────────────────────────────────
    public IReadOnlyList<ItemDataSO> GetItemsForCurrentTab()
        => GetItemsForTab(CurrentTab);

    public IReadOnlyList<ItemDataSO> GetItemsForTab(ShopTabType tab)
    {
        var list = new List<ItemDataSO>();

        switch (tab)
        {
            case ShopTabType.Coal:
                if (config != null && config.coal != null) list.Add(config.coal);
                break;

            case ShopTabType.Meat:
                if (catalog != null)
                {
                    var cuts = catalog.GetAllCuts();
                    for (int i = 0; i < cuts.Count; i++)
                        if (cuts[i] != null) list.Add(cuts[i]);
                }
                break;

            case ShopTabType.Upgrades:
                if (catalog != null)
                {
                    var upgrades = catalog.GetAllUpgrades();
                    for (int i = 0; i < upgrades.Count; i++)
                        if (upgrades[i] != null) list.Add(upgrades[i]);
                }
                break;

            case ShopTabType.Route:
                // La ruta entera, en orden: las paradas ya alcanzadas, la próxima (la única que
                // se vende) y las que vienen después.
                LocationRouteSO route = catalog != null ? catalog.LocationRoute : null;
                for (int i = 0; route != null && i < route.Count; i++)
                    if (route.GetStop(i) != null) list.Add(route.GetStop(i));
                break;
        }

        if (tab == ShopTabType.Meat || tab == ShopTabType.Upgrades)
            SortByUnlockStop(list);

        return list;
    }

    /// <summary>
    /// Ordena cortes y mejoras por la parada que los desbloquea, así lo que ya se puede comprar
    /// queda antes que lo bloqueado. Dentro de una parada sigue el orden de su lista
    /// (<see cref="LocationSO.unlockedCuts"/> / <see cref="LocationSO.unlockedUpgrades"/>). Lo que
    /// ninguna parada menciona va al principio, en el orden del catálogo.
    /// </summary>
    private void SortByUnlockStop(List<ItemDataSO> list)
    {
        LocationRouteSO route = catalog != null ? catalog.LocationRoute : null;
        if (route == null || list.Count < 2) return;

        const int PerStop = 1000;
        var keys = new int[list.Count];
        for (int i = 0; i < list.Count; i++)
        {
            LocationSO stop = null;
            int position = -1;
            if (list[i] is MeatCutSO cut)
            {
                stop = route.FindStopUnlocking(cut);
                if (stop != null) position = stop.unlockedCuts.IndexOf(cut);
            }
            else if (list[i] is UpgradeSO upgrade)
            {
                stop = route.FindStopUnlocking(upgrade);
                if (stop != null) position = stop.unlockedUpgrades.IndexOf(upgrade);
            }

            keys[i] = stop != null ? Mathf.Max(0, route.IndexOf(stop)) * PerStop + position + 1 : 0;
        }

        // Inserción: estable y las listas son cortas.
        for (int i = 1; i < list.Count; i++)
        {
            ItemDataSO item = list[i];
            int key = keys[i];
            int j = i - 1;
            while (j >= 0 && keys[j] > key)
            {
                list[j + 1] = list[j];
                keys[j + 1] = keys[j];
                j--;
            }
            list[j + 1] = item;
            keys[j + 1] = key;
        }
    }

    /// <summary>Hay una ruta con algo para comprar: la tienda muestra la pestaña de la ruta.</summary>
    public bool HasRouteTab => catalog != null && catalog.LocationRoute != null && catalog.LocationRoute.Count > 1;

    /// <summary>La pestaña que sigue a la actual en el botón "Siguiente".</summary>
    public ShopTabType GetNextTab() => ShopTabs.Next(CurrentTab, HasRouteTab);

    /// <summary>La run ya pasó por esa parada (o está en ella): no se vende, pero no está bloqueada.</summary>
    public bool IsStopOwned(LocationSO stop) => LocationProgression.IsReached(catalog, stop);

    public IReadOnlyList<ToppingSO> GetToppings()
    {
        if (catalog == null) return Array.Empty<ToppingSO>();
        return catalog.GetAvailableToppings();
    }

    public bool IsPurchasable(ItemDataSO item)
    {
        if (item == null) return false;
        if (item is CoalSO) return true;
        if (item is MeatCutSO cut) return cut.isUnlocked;
        if (item is UpgradeSO up)
            return up.isUnlocked && !up.IsMaxed && GetStopLockingNextLevel(up) == null && up.MeetsNextLevelRequirement;
        if (item is LocationSO stop) return LocationProgression.IsNext(catalog, stop);
        return false;
    }

    /// <summary>
    /// Parada todavía no habilitada desde la que se compra el próximo nivel de la mejora
    /// (<see cref="LocationSO.unlockedUpgradeLevels"/>); null si la ruta no lo frena. Una parada
    /// recién comprada todavía frena (<see cref="LocationProgression.IsPending"/>).
    /// </summary>
    public LocationSO GetStopLockingNextLevel(UpgradeSO up)
    {
        LocationRouteSO route = catalog != null ? catalog.LocationRoute : null;
        if (route == null || up == null || up.IsMaxed) return null;

        LocationSO stop = route.FindStopUnlockingLevel(up, up.CurrentLevel + 1);
        return stop != null && !LocationProgression.IsUnlocked(catalog, stop) ? stop : null;
    }

    /// <summary>
    /// Parada recién comprada que trae este corte o mejora (o el próximo nivel de la mejora) y
    /// todavía no lo habilitó; null si no es lo nuevo de la ruta. La tarjeta lo marca como nuevo.
    /// </summary>
    public LocationSO GetPendingStop(ItemDataSO item)
    {
        LocationRouteSO route = catalog != null ? catalog.LocationRoute : null;
        if (route == null || item == null) return null;

        LocationSO stop = null;
        if (item is MeatCutSO cut && !cut.isUnlocked)
            stop = route.FindStopUnlocking(cut);
        else if (item is UpgradeSO up)
            stop = up.isUnlocked ? GetStopLockingNextLevel(up) : route.FindStopUnlocking(up);

        return stop != null && LocationProgression.IsPending(catalog, stop) ? stop : null;
    }

    /// <summary>La compra rellena el frasco: con el frasco lleno no hay nada que comprar.</summary>
    public bool IsToppingPurchasable(ToppingSO topping)
    {
        return topping != null && Toppings != null && !Toppings.IsFull(topping);
    }

    // ── Sugerencia de carbón ────────────────────────────────────────────
    /// <summary>
    /// Unidades sugeridas de carbón = max(0, consumoPromedio - stockActual).
    /// </summary>
    public int GetSuggestedCoalUnits()
    {
        if (config == null || config.coal == null || Cooler == null) return 0;

        var tracker = CoalConsumptionTracker.Instance;
        float avgPerDay = tracker != null && tracker.DaysPlayed > 0
            ? tracker.AverageCoalPerDay
            : config.estimatedCoalConsumption;   // fallback al valor del GD si no hay datos

        int stock = Cooler.GetCount(config.coal);
        int needed = Mathf.CeilToInt(avgPerDay) - stock;
        return Mathf.Max(0, needed);
    }

    /// <summary>
    /// Convierte las unidades sugeridas a bolsas (redondeando hacia arriba).
    /// </summary>
    public int GetSuggestedCoalBags()
    {
        if (config == null || config.coal == null) return 0;
        int units = GetSuggestedCoalUnits();
        if (units == 0) return 0;
        int perBag = Mathf.Max(1, config.coal.unitsPerBag);
        return Mathf.CeilToInt((float)units / perBag);
    }

    /// <summary>Valor centinela: el item no tiene tope de cantidad.</summary>
    public const int UnlimitedQty = int.MaxValue;

    /// <summary>
    /// Maximo comprable de un item en una sola operacion. Las mejoras se compran de a un nivel
    /// y las paradas de a una.
    /// Fuente de verdad unica: la usan el carrito, la compra directa y los steppers de las celdas.
    /// </summary>
    public int GetMaxPurchaseQty(ItemDataSO item)
    {
        if (item is UpgradeSO || item is LocationSO) return 1;
        return UnlimitedQty;
    }

    /// <summary>Un topping es un relleno del frasco hasta el tope: comprar dos no suma nada.</summary>
    public int GetMaxPurchaseQty(ToppingSO topping) => 1;

    // ── Estado del carrito ──────────────────────────────────────────────
    public int GetCartQty(ItemDataSO item)
    {
        if (item == null) return 0;
        return cart.TryGetValue(item, out int qty) ? qty : 0;
    }

    public IEnumerable<KeyValuePair<ItemDataSO, int>> EnumerateCart() => cart;

    public void SetQty(ItemDataSO item, int qty)
    {
        if (!IsPurchasable(item)) return;

        qty = Mathf.Max(0, qty);
        qty = Mathf.Min(qty, GetMaxPurchaseQty(item));
        if (qty == 0) cart.Remove(item);
        else cart[item] = qty;

        OnCartChanged?.Invoke();
    }

    public void IncrementQty(ItemDataSO item, int delta = 1)
        => SetQty(item, GetCartQty(item) + delta);

    public int GetToppingCartQty(ToppingSO topping)
    {
        if (topping == null) return 0;
        return toppingCart.TryGetValue(topping, out int qty) ? qty : 0;
    }

    public void SetToppingQty(ToppingSO topping, int qty)
    {
        if (!IsToppingPurchasable(topping)) return;

        qty = Mathf.Clamp(qty, 0, GetMaxPurchaseQty(topping));
        if (qty == 0) toppingCart.Remove(topping);
        else toppingCart[topping] = qty;

        OnCartChanged?.Invoke();
    }

    public void IncrementToppingQty(ToppingSO topping, int delta = 1)
        => SetToppingQty(topping, GetToppingCartQty(topping) + delta);

    public IEnumerable<KeyValuePair<ToppingSO, int>> EnumerateToppingCart() => toppingCart;

    /// <summary>Hay algo en el carrito (items o toppings).</summary>
    public bool HasCartItems => cart.Count > 0 || toppingCart.Count > 0;

    // ── Agregar / quitar del carrito (capa uGUI) ────────────────────────
    /// <summary>
    /// Se pueden sumar <paramref name="qty"/> unidades al carrito: el item se vende y no pasa el tope.
    /// La plata y los mínimos no frenan el agregar: se miden al pagar el carrito entero
    /// (<see cref="CartOverBudget"/>, <see cref="CartMissingMinimums"/>, <see cref="CanConfirmCart"/>).
    /// <paramref name="blockedByMinimums"/> queda siempre en false.
    /// </summary>
    public bool CanAddToCart(ItemDataSO item, int qty, out bool blockedByMinimums)
    {
        blockedByMinimums = false;
        if (!IsPurchasable(item) || qty <= 0) return false;
        return qty <= GetMaxPurchaseQty(item) - GetCartQty(item);
    }

    /// <summary>El carrito cuesta más que la plata que hay: el botón de pagar lo avisa en rojo.</summary>
    public bool CartOverBudget => HasCartItems && (Wallet == null || !Wallet.CanAfford(CartTotal()));

    /// <summary>
    /// Pagando el carrito, el stock no llega a los mínimos del próximo día (carne o carbón).
    /// Solo avisa (cartel de ayuda): se puede pagar igual y comprar lo que falta después.
    /// </summary>
    public bool CartMissingMinimums
    {
        get
        {
            if (!EnforceRunMinimums || !HasCartItems) return false;
            CountCartSupplies(out int meat, out int coal);
            return !BuildRunStatus(CartTotal(), meat, coal).MeetsMinimums;
        }
    }

    /// <summary>Hay una parada en el carrito: su compra puede saltearse el freno de los mínimos.</summary>
    private bool CartHasStop
    {
        get
        {
            foreach (var kv in cart)
                if (kv.Key is LocationSO) return true;
            return false;
        }
    }

    /// <summary>
    /// El carrito lleva una parada y, pagándolo, los mínimos del próximo día quedan fuera de
    /// alcance: la run se pierde apenas se paga. La UI tiene que avisarlo y pedir confirmación.
    /// </summary>
    public bool CartRisksRun => EnforceRunMinimums && CartHasStop && !CartKeepsRunAlive(0f, 0, 0);

    /// <summary>Comprar esa parada (o pagarla, si ya está en el carrito) deja la run sin los mínimos.</summary>
    public bool StopRisksRun(LocationSO stop)
    {
        if (!EnforceRunMinimums || stop == null) return false;

        float extra = GetCartQty(stop) > 0 ? 0f : stop.basePrice;
        return !CartKeepsRunAlive(extra, 0, 0);
    }

    /// <summary>Igual que la sobrecarga de <see cref="ItemDataSO"/>: un topping nunca aporta al mínimo.</summary>
    public bool CanAddToCart(ToppingSO topping, int qty, out bool blockedByMinimums)
    {
        blockedByMinimums = false;
        if (!IsToppingPurchasable(topping) || qty <= 0) return false;
        return qty <= GetMaxPurchaseQty(topping) - GetToppingCartQty(topping);
    }

    public bool TryAddToCart(ItemDataSO item, int qty)
    {
        if (!CanAddToCart(item, qty, out _)) return false;

        SetQty(item, GetCartQty(item) + qty);
        TutorialSignals.Raise(TutorialSignal.ShopCartAdded);
        return true;
    }

    public bool TryAddToCart(ToppingSO topping, int qty)
    {
        if (!CanAddToCart(topping, qty, out _)) return false;

        SetToppingQty(topping, GetToppingCartQty(topping) + qty);
        TutorialSignals.Raise(TutorialSignal.ShopCartAdded);
        return true;
    }

    /// <summary>Saca la línea entera. No pasa por <see cref="IsPurchasable"/>: lo que está en el carrito siempre se puede sacar.</summary>
    public void RemoveFromCart(ItemDataSO item)
    {
        if (item != null && cart.Remove(item)) OnCartChanged?.Invoke();
    }

    public void RemoveFromCart(ToppingSO topping)
    {
        if (topping != null && toppingCart.Remove(topping)) OnCartChanged?.Invoke();
    }

    /// <summary>
    /// El carrito se puede pagar: tiene algo, alcanza la plata y no rompe los mínimos del próximo
    /// día. Con una parada adentro se puede pagar aunque los rompa (ver <see cref="CartRisksRun"/>).
    /// </summary>
    public bool CanConfirmCart()
    {
        if (!HasCartItems || Wallet == null) return false;
        return Wallet.CanAfford(CartTotal()) && (CartKeepsRunAlive(0f, 0, 0) || CartHasStop);
    }

    /// <summary>Los mínimos siguen alcanzables pagando el carrito actual más un extra hipotético.</summary>
    private bool CartKeepsRunAlive(float extraCost, int extraMeat, int extraCoal)
    {
        if (!EnforceRunMinimums) return true;

        CountCartSupplies(out int meat, out int coal);
        return BuildRunStatus(CartTotal() + extraCost, meat + extraMeat, coal + extraCoal).CanContinue;
    }

    /// <summary>Cortes y unidades de carbón que suma el carrito al pagarlo.</summary>
    private void CountCartSupplies(out int meat, out int coal)
    {
        meat = 0;
        coal = 0;
        foreach (var kv in cart)
        {
            if (kv.Key is MeatCutSO) meat += kv.Value;
            else if (kv.Key is CoalSO coalItem) coal += Mathf.Max(1, coalItem.unitsPerBag) * kv.Value;
        }
    }

    public void ClearCart()
    {
        bool hadItems = cart.Count > 0 || toppingCart.Count > 0;
        cart.Clear();
        toppingCart.Clear();
        if (hadItems) OnCartChanged?.Invoke();
    }

    // ── Cálculos derivados ──────────────────────────────────────────────
    public float CartTotal()
    {
        float total = 0f;
        foreach (var kv in cart)
            if (kv.Key != null) total += kv.Key.basePrice * kv.Value;

        foreach (var kv in toppingCart)
            if (kv.Key != null) total += kv.Key.purchasePrice * kv.Value;

        return total;
    }
    public float MoneyAfterPurchase()
        => Wallet != null ? Wallet.Money - CartTotal() : -CartTotal();

    public int CartCoalBags()
    {
        int bags = 0;
        foreach (var kv in cart)
            if (kv.Key is CoalSO) bags += kv.Value;
        return bags;
    }

    // ── Avisos de stock bajo ────────────────────────────────────────────
    public List<MeatCutSO> GetLowStockCuts()
    {
        var result = new List<MeatCutSO>();
        if (catalog == null || Cooler == null || config == null) return result;

        var cuts = catalog.GetUnlockedCuts();
        for (int i = 0; i < cuts.Count; i++)
        {
            if (Cooler.GetCount(cuts[i]) <= config.lowStockThreshold)
                result.Add(cuts[i]);
        }
        return result;
    }

    // ── Transacción ─────────────────────────────────────────────────────
    public bool TryConfirmPurchase(out string message)
    {
        if (config == null || Wallet == null || Cooler == null)
        {
            message = Loc.Get("shop.buy.not_configured");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (cart.Count == 0 && toppingCart.Count == 0)
        {
            message = Loc.Get("shop.buy.empty_cart");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        float total = CartTotal();
        if (!Wallet.CanAfford(total))
        {
            message = Loc.Format("shop.buy.not_enough_money", total.ToString("F0"));
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        // Sacar una línea puede dejar el resto del carrito fuera de los mínimos (p. ej. queda la
        // mejora y se fue el carbón): el guard se repite acá con el carrito entero.
        // Con una parada en el carrito el jugador ya fue avisado y confirmó: se paga igual.
        if (!CartKeepsRunAlive(0f, 0, 0) && !CartHasStop)
        {
            message = Loc.Get("shop.buy.below_minimum");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (!Wallet.TrySpend(total))
        {
            message = Loc.Get("shop.buy.payment_failed");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        // Items normales (cooler), mejoras y paradas
        bool catalogChanged = false;
        foreach (var kv in cart)
        {
            ItemDataSO item = kv.Key;
            int qty = kv.Value;
            if (item == null || qty <= 0) continue;

            catalogChanged |= Deliver(item, qty);
        }

        // Toppings (stock separado): cada compra rellena el frasco
        if (Toppings != null)
        {
            foreach (var kv in toppingCart)
            {
                if (kv.Key != null && kv.Value > 0)
                    Toppings.Refill(kv.Key);
            }
        }

        cart.Clear();
        toppingCart.Clear();
        if (catalogChanged) OnCatalogChanged?.Invoke();
        OnCartChanged?.Invoke();

        message = Loc.Format("shop.buy.done", total.ToString("F0"));
        OnPurchaseResult?.Invoke(true, message);
        TutorialSignals.Raise(TutorialSignal.ShopPurchased);
        return true;
    }

    /// <summary>
    /// Entrega una compra ya pagada: stock al cooler, nivel de mejora o avance de parada.
    /// Devuelve true si cambió qué se vende en la tienda (se compró una parada).
    /// </summary>
    private bool Deliver(ItemDataSO item, int qty)
    {
        if (item is CoalSO coal)
            Cooler.Add(coal, coal.unitsPerBag * qty);
        else if (item is UpgradeSO up)
            up.Purchase();
        else if (item is LocationSO stop)
            return LocationProgression.TryAdvanceTo(catalog, stop);
        else
            Cooler.Add(item, qty);

        return false;
    }

    public bool TryBuyNow(ItemDataSO item, int qty, out string message)
    {
        if (config == null || Wallet == null || Cooler == null)
        {
            message = Loc.Get("shop.buy.not_configured");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (!IsPurchasable(item))
        {
            message = Loc.Get("shop.buy.item_unavailable");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        qty = Mathf.Clamp(qty, 1, GetMaxPurchaseQty(item));

        float total = item.basePrice * qty;
        if (!Wallet.CanAfford(total))
        {
            message = Loc.Format("shop.buy.not_enough_money", total.ToString("F0"));
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (!IsPurchaseAllowedByRunMinimums(item, qty))
        {
            message = Loc.Get("shop.buy.below_minimum");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (!Wallet.TrySpend(total))
        {
            message = Loc.Get("shop.buy.payment_failed");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (Deliver(item, qty)) OnCatalogChanged?.Invoke();

        message = Loc.Format("shop.buy.done", total.ToString("F0"));
        OnPurchaseResult?.Invoke(true, message);
        TutorialSignals.Raise(TutorialSignal.ShopPurchased);
        return true;
    }
    
    /// <summary>
    /// Suma todas las unidades de carbón en el cooler, sin importar el tipo.
    /// </summary>
    public int GetTotalCoalUnits()
    {
        if (Cooler == null || catalog == null) return 0;

        int total = 0;
        foreach (var entry in Cooler.EnumerateStock())
        {
            if (entry.Key is CoalSO)
                total += entry.Value;
        }
        return total;
    }

    public bool TryBuyToppingNow(ToppingSO topping, int qty, out string message)
    {
        if (Wallet == null || Toppings == null)
        {
            message = Loc.Get("shop.buy.not_configured");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (!IsToppingPurchasable(topping))
        {
            message = Loc.Get("shop.buy.topping_unavailable");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        qty = Mathf.Clamp(qty, 1, GetMaxPurchaseQty(topping));
        float total = topping.purchasePrice * qty;
        if (!Wallet.CanAfford(total))
        {
            message = Loc.Format("shop.buy.not_enough_money", total.ToString("F0"));
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (!IsPurchaseAllowedByRunMinimums(topping, qty))
        {
            message = Loc.Get("shop.buy.below_minimum");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        if (!Wallet.TrySpend(total))
        {
            message = Loc.Get("shop.buy.payment_failed");
            OnPurchaseResult?.Invoke(false, message);
            return false;
        }

        Toppings.Refill(topping);
        message = Loc.Format("shop.buy.done", total.ToString("F0"));
        OnPurchaseResult?.Invoke(true, message);
        TutorialSignals.Raise(TutorialSignal.ShopPurchased);
        return true;
    }

    // ── Mínimos del próximo día / derrota total de la run ────────────────

    /// <summary>
    /// Suma todos los cortes del cooler, sin importar el tipo ni si están desbloqueados.
    /// El mínimo se compone con cualquier combinación: no hay mínimo individual por corte.
    /// Espejo de <see cref="GetTotalCoalUnits"/>.
    /// </summary>
    public int GetTotalMeatCuts()
    {
        if (Cooler == null) return 0;

        int total = 0;
        foreach (var entry in Cooler.EnumerateStock())
        {
            if (entry.Key is MeatCutSO)
                total += entry.Value;
        }
        return total;
    }

    /// <summary>
    /// Precio del corte comprable más barato: es el costo por unidad de carne que usa el
    /// evaluador para saber si el jugador todavía puede llegar al mínimo.
    /// </summary>
    public float GetCheapestPurchasableCutPrice(out bool anyAvailable)
    {
        anyAvailable = false;
        float cheapest = 0f;

        if (catalog == null) return 0f;

        var cuts = catalog.GetAllCuts();
        for (int i = 0; i < cuts.Count; i++)
        {
            MeatCutSO cut = cuts[i];
            if (cut == null || !IsPurchasable(cut)) continue;

            if (!anyAvailable || cut.basePrice < cheapest)
            {
                cheapest = cut.basePrice;
                anyAvailable = true;
            }
        }

        return cheapest;
    }

    /// <summary>Situación económica frente a los mínimos del próximo día, tal cual está ahora.</summary>
    public RunEconomyStatus GetRunStatus() => BuildRunStatus(0f, 0, 0);

    /// <summary>
    /// Arma la foto económica aplicando un delta hipotético. Con deltas en cero es el estado
    /// real; con los deltas de una compra sirve para saber si esa compra brickea la run.
    /// </summary>
    private RunEconomyStatus BuildRunStatus(float moneySpent, int meatGained, int coalGained)
    {
        // En EndScene el tracker ya sumó la jornada que terminó, así que CurrentNight es el
        // día que se intenta comenzar: exactamente la N de las fórmulas del spec.
        int day = CoalConsumptionTracker.Instance != null
            ? CoalConsumptionTracker.Instance.CurrentNight
            : 1;

        float money = (Wallet != null ? Wallet.Money : 0f) - moneySpent;

        int meatStock = GetTotalMeatCuts() + meatGained;

        int coalStock = GetTotalCoalUnits() + coalGained;

        float cheapestCut = GetCheapestPurchasableCutPrice(out bool anyCut);

        bool anyCoal = config != null && config.coal != null;
        float coalBagPrice = anyCoal ? config.coal.basePrice : 0f;
        int coalUnitsPerBag = anyCoal ? config.coal.unitsPerBag : 1;

        return RunEconomyEvaluator.Evaluate(
            day, runDefeatConfig, meatStock, coalStock, money,
            cheapestCut, anyCut, anyCoal, coalBagPrice, coalUnitsPerBag
        );
    }

    /// <summary>
    /// False si comprar esto dejaría los mínimos del próximo día fuera de alcance. Comprar
    /// carne o carbón siempre acerca al mínimo, así que en la práctica solo bloquea mejoras
    /// y toppings (y compras de más de lo necesario).
    /// </summary>
    public bool IsPurchaseAllowedByRunMinimums(ItemDataSO item, int qty)
    {
        if (!EnforceRunMinimums || item == null) return true;

        qty = Mathf.Clamp(qty, 1, GetMaxPurchaseQty(item));
        float cost = item.basePrice * qty;

        int meatGained = 0;
        int coalGained = 0;

        if (item is CoalSO coal) coalGained = Mathf.Max(1, coal.unitsPerBag) * qty;
        else if (item is MeatCutSO) meatGained = qty;

        return BuildRunStatus(cost, meatGained, coalGained).CanContinue;
    }

    /// <summary>Igual que la sobrecarga de <see cref="ItemDataSO"/>: un topping nunca aporta al mínimo.</summary>
    public bool IsPurchaseAllowedByRunMinimums(ToppingSO topping, int qty)
    {
        if (!EnforceRunMinimums || topping == null) return true;

        return BuildRunStatus(topping.purchasePrice * Mathf.Max(1, qty), 0, 0).CanContinue;
    }
}
