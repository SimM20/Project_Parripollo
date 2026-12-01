using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItemCellUI : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Image lockedOverlay;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private TextMeshProUGUI qtyText;
    [SerializeField] private TextMeshProUGUI subtotalText;

    [Tooltip("Cuánto tiene ya el jugador de este item (o el nivel, si es una mejora).")]
    [SerializeField] private TextMeshProUGUI stockText;

    // Textos: claves shop.cell.* de las tablas de Loc. Stock y nivel van en mayúsculas porque
    // la tienda los dibuja en Bungee (titulares); la bolsa de carbón va en Nunito (cuerpo).

    [Header("Buttons")]
    [Tooltip("Contenedor de −/cantidad/+. Se oculta en los items que se compran de a uno (mejoras).")]
    [SerializeField] private GameObject stepperRoot;
    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button buyButton;

    [Tooltip("Texto del botón: \"Agregar\", o \"En el carrito\" cuando ya está el máximo (mejoras, toppings).")]
    [SerializeField] private LocalizedText buyLabel;

    [Header("Colors")]
    [SerializeField] private Color normalIconColor = Color.white;
    [SerializeField] private Color lockedIconColor = new Color(1f, 1f, 1f, 0.35f);

    [Tooltip("Color del aviso de la parada que deja la run sin los mínimos del próximo día.")]
    [SerializeField] private Color riskTextColor = new Color(1f, 0.42f, 0.35f, 1f);
    [Tooltip("Color del cartel \"Se desbloquea en X\" que va encima de la tarjeta bloqueada.")]
    [SerializeField] private Color lockedLabelColor = new Color(1f, 0.82f, 0.29f, 1f);
    [Tooltip("Fondo del sello \"¡Nuevo!\" de lo que trae la parada recién comprada.")]
    [SerializeField] private Color newBadgeColor = new Color(0.86f, 0.25f, 0.2f, 1f);
    [Tooltip("Texto del sello \"¡Nuevo!\".")]
    [SerializeField] private Color newBadgeTextColor = new Color(1f, 0.95f, 0.84f, 1f);

    private ItemDataSO item;
    private ToppingSO toppingItem;

    // Cartel sobre el velo de la tarjeta bloqueada. Se crea solo la primera vez que hace falta,
    // clonando el texto del nombre (misma fuente): no hay que tocar el prefab.
    private TextMeshProUGUI lockedLabel;

    // Sello "¡Nuevo!" en la esquina de lo que trae la parada recién comprada: chapa de color con
    // sombra y el texto clonado del nombre. Mismo criterio: se crea solo, sin tocar el prefab.
    private GameObject newBadge;
    private TextMeshProUGUI newBadgeText;
    private ShopSystem shop;
    private int pendingQty = 1;

    private int MaxQty
    {
        get
        {
            if (shop == null) return ShopSystem.UnlimitedQty;
            if (toppingItem != null) return shop.GetMaxPurchaseQty(toppingItem);
            return item != null ? shop.GetMaxPurchaseQty(item) : ShopSystem.UnlimitedQty;
        }
    }

    public Button BuyButton => buyButton;

    /// <summary>El Agregar está habilitado: el carrito con esto se puede pagar y no rompe los mínimos del próximo día.</summary>
    public bool CanBuy { get; private set; }

    /// <summary>Se puede pagar, pero sumarlo al carrito dejaría los mínimos del próximo día fuera de alcance.</summary>
    public bool BlockedByMinimums { get; private set; }

    void Awake()
    {
        if (minusButton != null) minusButton.onClick.AddListener(OnMinus);
        if (plusButton != null) plusButton.onClick.AddListener(OnPlus);
        if (buyButton != null) buyButton.onClick.AddListener(OnAdd);
    }

    void OnDestroy()
    {
        if (minusButton != null) minusButton.onClick.RemoveListener(OnMinus);
        if (plusButton != null) plusButton.onClick.RemoveListener(OnPlus);
        if (buyButton != null) buyButton.onClick.RemoveListener(OnAdd);
    }

    public void Bind(ItemDataSO data, ShopSystem shop)
    {
        this.item = data;
        this.toppingItem = null;
        this.shop = shop;
        pendingQty = 1;
        RefreshVisuals();
    }

    public void Bind(ToppingSO topping, ShopSystem shop)
    {
        this.item = null;
        this.toppingItem = topping;
        this.shop = shop;
        pendingQty = 1;
        RefreshVisuals();
    }

    public void RefreshVisuals()
    {
        if (shop == null) return;

        pendingQty = Mathf.Clamp(pendingQty, 1, MaxQty);

        bool purchasable;
        Sprite icon;
        string name;
        string description = "";
        string stock;
        float price;

        if (toppingItem != null)
        {
            purchasable = shop.IsToppingPurchasable(toppingItem);
            icon = toppingItem.toppingSprite;
            name = toppingItem.toppingName;
            price = toppingItem.purchasePrice;
            // Floor y no Round: un frasco al 99,6% no puede decir 100% con el Comprar habilitado.
            int fillPercent = shop.Toppings != null ? Mathf.FloorToInt(shop.Toppings.GetFillRatio(toppingItem) * 100f) : 0;
            stock = Loc.Format("shop.cell.sauce_fill", fillPercent);
        }
        else if (item != null)
        {
            purchasable = shop.IsPurchasable(item);
            icon = ResolveIcon(item);
            name = ResolveName(item);
            description = ResolveDescription(item);
            price = item.basePrice;
            stock = ResolveStock(item);
        }
        else return;

        // Una parada ya alcanzada no se vende, pero tampoco está bloqueada: va sin velo.
        bool owned = item is LocationSO ownedStop && shop.IsStopOwned(ownedStop);
        bool locked = !purchasable && !owned;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.color = locked ? lockedIconColor : normalIconColor;
            // Sin sprite, un Image dibuja un cuadrado blanco: mejor no mostrar nada.
            iconImage.enabled = icon != null;
        }
        if (lockedOverlay != null) lockedOverlay.enabled = locked;

        // Lo bloqueado por la ruta no tiene nada para accionar: en el lugar del −/+ y del Agregar
        // va el cartel que dice dónde se desbloquea.
        string lockedMessage = locked && item != null ? ResolveLockedUntil(item) : null;
        bool showActions = lockedMessage == null;
        ShowLockedLabel(lockedMessage);
        ShowNewBadge(item != null && shop.GetPendingStop(item) != null);
        if (buyButton != null && buyButton.gameObject.activeSelf != showActions)
            buyButton.gameObject.SetActive(showActions);
        if (nameText != null) nameText.text = name;
        if (descriptionText != null) descriptionText.text = description;
        if (stockText != null) stockText.text = stock;
        if (priceText != null) priceText.text = owned ? "" : $"${price:N0}";
        if (qtyText != null) qtyText.text = pendingQty.ToString();
        if (subtotalText != null) subtotalText.text = pendingQty > 1 ? Loc.Format("shop.cell.subtotal", price * pendingQty) : "";
        if (stepperRoot != null) stepperRoot.SetActive(MaxQty > 1 && showActions);

        // Plata y mínimos ya no frenan el agregar: se miden contra el carrito entero al pagarlo
        // (botón grande en rojo si no alcanza, cartel de ayuda si falta lo mínimo).
        bool blockedByMinimums;
        CanBuy = toppingItem != null
            ? shop.CanAddToCart(toppingItem, pendingQty, out blockedByMinimums)
            : shop.CanAddToCart(item, pendingQty, out blockedByMinimums);
        BlockedByMinimums = blockedByMinimums;

        int inCart = toppingItem != null ? shop.GetToppingCartQty(toppingItem) : shop.GetCartQty(item);
        if (buyLabel != null)
        {
            string key = owned ? "shop.cell.stop_owned" : inCart >= MaxQty ? "shop.cell.in_cart" : "shop.cell.add";
            if (buyLabel.Key != key) buyLabel.Key = key;
        }

        SetInteractable(minusButton, purchasable && pendingQty > 1);
        SetInteractable(plusButton, purchasable && pendingQty < MaxQty);
        SetInteractable(buyButton, CanBuy);
    }

    // El ColorTint del Button solo oscurece la chapa: el texto también se apaga, así un botón
    // deshabilitado no se confunde con uno que tiene el mouse encima.
    private static void SetInteractable(Button button, bool interactable)
    {
        if (button == null) return;
        button.interactable = interactable;

        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.alpha = interactable ? 1f : 0.45f;
    }

    private void OnMinus()
    {
        int before = pendingQty;
        pendingQty = Mathf.Max(1, pendingQty - 1);
        RefreshVisuals();
        PunchIfChanged(qtyText, before != pendingQty, 0.18f);
    }

    private void OnPlus()
    {
        int before = pendingQty;
        pendingQty = Mathf.Min(pendingQty + 1, MaxQty);
        RefreshVisuals();
        PunchIfChanged(qtyText, before != pendingQty, 0.18f);
    }

    private void OnAdd()
    {
        if (shop == null) return;

        bool added = false;
        if (toppingItem != null)
            added = shop.TryAddToCart(toppingItem, pendingQty);
        else if (item != null)
            added = shop.TryAddToCart(item, pendingQty);

        pendingQty = 1;
        RefreshVisuals();

        // Solo si entró al carrito: el ícono salta (el stock cambia recién al pagar el carrito).
        PunchIfChanged(iconImage, added, 0.16f);
    }

    /// <summary>Golpe de escala de presentación (tiempo sin escalar). Textos e íconos sin raycast propio.</summary>
    private static void PunchIfChanged(Component target, bool changed, float amount)
    {
        if (changed && target != null)
            ScalePunch.Punch(target.transform, amount, 0.2f, true);
    }

    /// <summary>Icono de la tarjeta. Lo reusa la línea del carrito.</summary>
    public static Sprite ResolveIcon(ItemDataSO item)
    {
        if (item is CoalSO coal) return coal.coalSprite;
        if (item is MeatCutSO cut) return cut.GetDefaultSprite();
        if (item is UpgradeSO up) return up.icon;
        if (item is LocationSO stop) return stop.icon;
        return null;
    }

    /// <summary>Nombre de la tarjeta (el carbón con el tamaño de bolsa). Lo reusa la línea del carrito.</summary>
    public static string ResolveName(ItemDataSO item)
    {
        if (item == null) return "";
        if (item is MeatCutSO cut) return cut.cutName;
        if (item is CoalSO coal && coal.unitsPerBag > 1)
            return Loc.Format("shop.cell.coal_name", coal.DisplayName, coal.unitsPerBag);
        if (item is LocationSO)
            return Loc.Format("shop.cell.stop_name", item.DisplayName);
        return item.DisplayName;
    }

    private string ResolveDescription(ItemDataSO item)
    {
        // Una compra de carbón suma unitsPerBag unidades al cooler, no una.
        if (item is CoalSO coal)
            return coal.unitsPerBag > 1 ? Loc.Format("shop.cell.coal_bag", coal.unitsPerBag) : "";

        if (item is LocationSO stop)
        {
            // Se puede comprar igual, pero avisando: con esta parada no se llega a los mínimos.
            if (shop.IsPurchasable(stop) && shop.StopRisksRun(stop))
                return "<color=#" + ColorUtility.ToHtmlStringRGB(riskTextColor) + ">"
                     + Loc.Get("shop.cell.stop_risk") + "</color>";

            return Loc.Format("shop.cell.stop_unlocks", stop.DescribeUnlocks());
        }

        if (item is UpgradeSO up)
        {
            string text = up.DisplayDescription ?? "";

            // Las mejoras de varios niveles muestran en que nivel van. Si la celda tiene
            // línea de stock, el nivel va ahí (ResolveStock) y no se repite acá.
            if (stockText == null && up.MaxLevel > 1)
            {
                string level = FormatUpgradeLevel(up);
                text = string.IsNullOrEmpty(text) ? level : text + System.Environment.NewLine + level;
            }

            return text;
        }
        return "";
    }

    /// <summary>
    /// Muestra (o esconde, con null) el cartel de dónde se desbloquea. Va encima del velo oscuro
    /// (debajo casi no se lee) y abajo de la tarjeta, donde estarían el −/+ y el Agregar: el
    /// ícono y la descripción quedan limpios.
    /// </summary>
    private void ShowLockedLabel(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            if (lockedLabel != null) lockedLabel.gameObject.SetActive(false);
            return;
        }

        if (lockedLabel == null)
        {
            if (lockedOverlay == null || nameText == null) return;

            lockedLabel = Instantiate(nameText, lockedOverlay.transform);
            lockedLabel.name = "LockedLabel";

            // Franja de abajo de la tarjeta, en el lugar de los botones.
            RectTransform rt = lockedLabel.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 26f);
            rt.sizeDelta = new Vector2(-28f, 112f);

            lockedLabel.alignment = TextAlignmentOptions.Center;
            lockedLabel.enableWordWrapping = true;
            lockedLabel.overflowMode = TextOverflowModes.Overflow;
            lockedLabel.enableAutoSizing = true;
            lockedLabel.fontSizeMin = 12f;
            lockedLabel.fontSizeMax = 26f;
            lockedLabel.richText = true;
            lockedLabel.raycastTarget = false;
            lockedLabel.color = lockedLabelColor;
        }

        lockedLabel.text = message;
        lockedLabel.gameObject.SetActive(true);
    }

    /// <summary>
    /// Prende (o apaga) el sello "¡Nuevo!" en la esquina de arriba a la derecha, encima del velo.
    /// </summary>
    private void ShowNewBadge(bool show)
    {
        if (!show)
        {
            if (newBadge != null) newBadge.SetActive(false);
            return;
        }

        if (newBadge == null)
        {
            if (nameText == null) return;

            newBadge = new GameObject("NewBadge", typeof(RectTransform));
            newBadge.transform.SetParent(transform, false);

            // Que ningún layout del root lo acomode: va suelto en la esquina.
            newBadge.AddComponent<LayoutElement>().ignoreLayout = true;

            RectTransform rt = (RectTransform)newBadge.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-72f, -36f);
            rt.sizeDelta = new Vector2(116f, 38f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -10f);

            // Sombra corrida (como la del ticket) y la chapa encima.
            CreateBadgeImage("Shadow", rt, new Color(0f, 0f, 0f, 0.45f), new Vector2(4f, -4f));
            CreateBadgeImage("Plate", rt, newBadgeColor, Vector2.zero);

            newBadgeText = Instantiate(nameText, rt);
            newBadgeText.name = "Label";
            RectTransform textRt = newBadgeText.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.offsetMin = new Vector2(6f, 3f);
            textRt.offsetMax = new Vector2(-6f, -3f);
            textRt.localRotation = Quaternion.identity;
            textRt.localScale = Vector3.one;

            newBadgeText.alignment = TextAlignmentOptions.Center;
            newBadgeText.enableWordWrapping = false;
            newBadgeText.overflowMode = TextOverflowModes.Overflow;
            newBadgeText.enableAutoSizing = true;
            newBadgeText.fontSizeMin = 12f;
            newBadgeText.fontSizeMax = 24f;
            newBadgeText.raycastTarget = false;
            newBadgeText.color = newBadgeTextColor;
        }

        newBadgeText.text = Loc.Get("shop.cell.new");
        newBadge.transform.SetAsLastSibling();
        newBadge.SetActive(true);
    }

    /// <summary>Rectángulo lleno del sello (sin sprite: un color plano), corrido <paramref name="offset"/>.</summary>
    private static void CreateBadgeImage(string name, RectTransform parent, Color color, Vector2 offset)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offset;
        rt.offsetMax = offset;

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    /// <summary>
    /// "Se desbloquea en la próxima compra" para lo que trae la parada recién comprada, "Se
    /// desbloquea en X" para un corte o mejora (o el próximo nivel de una mejora) bloqueado por la
    /// ruta, "Requiere X Nv N" para una mejora que pide otra, o "Primero: X" para una parada que
    /// todavía no es la próxima; null si no aplica.
    /// </summary>
    private string ResolveLockedUntil(ItemDataSO item)
    {
        if (shop.GetPendingStop(item) != null)
            return FormatLockedMessage("shop.cell.pending_title", Loc.Get("shop.cell.pending_subject"));

        if (item is UpgradeSO needs && needs.isUnlocked && !needs.IsMaxed &&
            shop.GetStopLockingNextLevel(needs) == null && !needs.MeetsNextLevelRequirement)
            return FormatLockedMessage("shop.cell.upgrade_needs", Loc.Format("shop.cell.upgrade_level",
                needs.requiredUpgrade.DisplayName, needs.NextLevelRequiredUpgradeLevel));

        LocationRouteSO route = shop.Catalog != null ? shop.Catalog.LocationRoute : null;
        if (route == null) return null;

        if (item is LocationSO later)
        {
            LocationSO previous = route.GetStop(route.IndexOf(later) - 1);
            return previous != null ? FormatLockedMessage("shop.cell.stop_needs", previous) : null;
        }

        LocationSO stop = null;
        if (item is MeatCutSO cut && !cut.isUnlocked) stop = route.FindStopUnlocking(cut);
        else if (item is UpgradeSO up)
            stop = up.isUnlocked ? shop.GetStopLockingNextLevel(up) : route.FindStopUnlocking(up);

        return stop != null ? FormatLockedMessage("shop.cell.locked_until", stop) : null;
    }

    /// <summary>Dos renglones: la frase en chico y el nombre de la parada en grande.</summary>
    private static string FormatLockedMessage(string titleKey, LocationSO stop) =>
        FormatLockedMessage(titleKey, stop.DisplayName);

    private static string FormatLockedMessage(string titleKey, string subject) =>
        "<size=60%>" + Loc.Get(titleKey).ToUpper() + "</size>\n" + subject.ToUpper();

    private string ResolveStock(ItemDataSO item)
    {
        // Una parada no se acumula: lo que importa es por cuál va de la ruta.
        if (item is LocationSO stop)
        {
            LocationRouteSO route = shop.Catalog != null ? shop.Catalog.LocationRoute : null;
            if (route == null) return "";

            if (shop.IsStopOwned(stop))
                return Loc.Get(LocationProgression.GetCurrent(shop.Catalog) == stop
                    ? "shop.cell.stop_here" : "shop.cell.stop_visited");

            return Loc.Format("shop.cell.stop_progress", route.IndexOf(stop) + 1, route.Count);
        }

        // Una mejora no se acumula en el cooler: lo que "se tiene" es su nivel.
        if (item is UpgradeSO up) return FormatUpgradeLevel(up);

        int count = shop.Cooler != null ? shop.Cooler.GetCount(item) : 0;
        return Loc.Format(item is CoalSO ? "shop.cell.coal_stock" : "shop.cell.stock", count);
    }

    private string FormatUpgradeLevel(UpgradeSO up)
        => Loc.Format("shop.cell.level", up.CurrentLevel, up.MaxLevel);
}