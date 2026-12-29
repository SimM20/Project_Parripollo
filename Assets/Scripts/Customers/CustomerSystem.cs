using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System.Collections;
using System;
using UnityEngine.Serialization;


public class CustomerSystem : MonoBehaviour
{
    [Header("Customer Limits")]
    [Min(1)]
    [Tooltip("Base de clientes simultaneos. Las mejoras de la tienda le suman encima.")]
    [SerializeField] private int maxSimultaneousCustomers = 4;

    [Header("Customers Per Night")]
    [Min(1)]
    [Tooltip("Clientes esperados durante la primera jornada. Con reloj no es un cupo: " +
             "reparte el ritmo de llegada entre la apertura y el cierre.")]
    [SerializeField] private int customersFirstNight = 20;

    [Min(0)]
    [Tooltip("Clientes esperados que se agregan por cada nueva jornada. Como el día dura " +
             "siempre lo mismo, sumar clientes es apretar el ritmo de llegada.")]
    [SerializeField] private int customersAddedPerNight = 5;

    [Min(1)]
    [Tooltip("Techo absoluto de clientes esperados en una jornada.")]
    [SerializeField] private int maximumCustomersPerNight = 70;

    [Min(0f)]
    [Tooltip("Noche 1: el primer cliente llega a lo sumo a estos segundos de abrir. Es un rato para " +
             "ubicarse en la pantalla. Sin tope esperaba un intervalo entero (~50 s, hasta las 9:30).")]
    [SerializeField] private float firstCustomerDelayNight1 = 15f;

    [Min(0f)]
    [Tooltip("Desde la noche 2, el primer cliente llega a lo sumo a estos segundos de abrir. " +
             "Sin esto espera un intervalo entero y la barra queda vacía 20-40 s.")]
    [SerializeField] private float firstCustomerDelayFromNight2 = 5f;

    /// <summary>Tope de espera del primer cliente en esta noche (solo con <see cref="DayClock"/>).</summary>
    private float FirstCustomerDelayCap =>
        GameSession.IsTimeAttack && GameSession.ActiveTimeAttackPreset != null
            ? Mathf.Max(0.5f, GameSession.ActiveTimeAttackPreset.firstCustomerDelaySeconds)
            : (currentNight <= 1 ? firstCustomerDelayNight1 : firstCustomerDelayFromNight2);

    /// <summary>
    /// Clientes esperados en la jornada. Con <see cref="DayClock"/> no es un cupo duro:
    /// solo fija el ritmo promedio de llegada (ver <see cref="BaseSpawnIntervalSeconds"/>),
    /// y los que entren de verdad dependen del horario y de los slots libres. Sin reloj
    /// (tutorial) sí es el cupo fijo de siempre.
    /// </summary>
    private int customersTargetTonight;

    // Base del inspector + bonus de las mejoras. Se resuelve una vez en Start.
    private int resolvedMaxSimultaneousCustomers;

    /// <summary>Clientes simultaneos de esta noche, ya con las mejoras compradas aplicadas.</summary>
    public int MaxSimultaneousCustomers =>
        resolvedMaxSimultaneousCustomers > 0
            ? resolvedMaxSimultaneousCustomers
            : Mathf.Max(1, maxSimultaneousCustomers);

    private float resolvedPatienceMultiplier = 1f;

    /// <summary>Multiplicador de paciencia de esta noche, ya con las mejoras compradas aplicadas.</summary>
    public float PatienceMultiplier => Mathf.Max(0.01f, resolvedPatienceMultiplier);

    [Header("Spawning")]
    [Tooltip("Segundos entre clientes cuando NO hay DayClock en la escena (tutorial). " +
             "Con reloj, el intervalo sale de repartir los clientes esperados en la jornada.")]
    [SerializeField] private float spawnIntervalSeconds = 6f;

    [Tooltip("Arrancar la jornada sola al cargar la escena.")]
    [SerializeField] private bool autoStartNight = true;

    [Tooltip("Cómo se reparte la llegada de clientes a lo largo de la jornada: 0 = apertura, " +
             "1 = cierre. Es un multiplicador del ritmo (2 = entra el doble que el promedio, " +
             "0.5 = la mitad). Se normaliza sola, así que el total del día lo sigue mandando " +
             "la cantidad de clientes esperados. Una curva plana en 1 = llegada pareja.")]
    [SerializeField] private AnimationCurve affluenceCurve = DefaultAffluenceCurve();

    /// <summary>Se dispara cuando se fue el último cliente del día. Solo una vez por jornada.</summary>
    public Action OnNightEnded;

    [Header("Slots (optional)")]
    [SerializeField] private List<Transform> slots = new List<Transform>();
    [Tooltip("Centro de la fila de clientes. Los slots se reparten parejos a los dos lados " +
             "según los clientes simultáneos de la noche (base + mejoras): con 3 queda uno en " +
             "el centro y uno a cada lado, y cada mesa extra vuelve a centrar la fila.")]
    [FormerlySerializedAs("autoFirstSlotPos")]
    [SerializeField] private Vector3 autoSlotRowCenter = new Vector3(0f, 3.2f, 0f);
    [SerializeField] private float autoSlotSpacing = 2.6f;
    [SerializeField] private Transform customersParent;

    [System.Serializable]
    public class CustomerPrefabEntry
    {
        public CustomerType type;
        public GameObject prefab;
        [Range(0f, 10f)] public float spawnWeight = 1f;
        [Range(0.2f, 3f)] public float patienceMultiplier = 1f;
    }

    [Header("Customer Prefabs")]
    [SerializeField] private List<CustomerPrefabEntry> customerPrefabs = new List<CustomerPrefabEntry>();

    [Header("Customer Skins")]
    [Tooltip("Pool de imagenes de cliente. La pinta no depende del tipo: al spawnear cada cliente " +
             "saca una al azar de acá, asi que puede haber un apurado y un camionero con el mismo " +
             "dibujo. Vacio = cada prefab se queda con la imagen que ya tiene.")]
    [SerializeField] private List<Sprite> customerSkins = new List<Sprite>();

    [Tooltip("Evita que dos clientes en pantalla al mismo tiempo compartan imagen. Si hay mas " +
             "clientes simultaneos que imagenes en el pool, se repite igual.")]
    [SerializeField] private bool avoidRepeatedSkinsOnScreen = true;

    [Tooltip("Respiración de cada imagen (incluida la del cliente especial). Se busca por la imagen " +
             "base; una imagen sin entrada acá se queda quieta.")]
    [SerializeField] private List<CustomerIdleAnimationSO> skinIdles = new List<CustomerIdleAnimationSO>();

    [Header("Cliente especial")]
    [Tooltip("Imagen del cliente que viene cada tanto, como evento (el enano bostero). No va en " +
             "Customer Skins: aparece a lo sumo una vez por día y solo los días que sale el sorteo.")]
    [SerializeField] private Sprite specialSkin;

    [Tooltip("Probabilidad de que el cliente especial venga en una jornada.")]
    [Range(0f, 1f)]
    [SerializeField] private float specialSkinDayChance = 0.3f;

    [Tooltip("Tramo de la jornada (0 apertura, 1 cierre) en el que se sortea su llegada. Entra el " +
             "primer cliente que llegue después del momento sorteado.")]
    [SerializeField] private Vector2 specialSkinArrivalWindow = new Vector2(0.1f, 0.8f);

    // Momento de la jornada (Normalized01) desde el que el próximo cliente es el especial.
    // Negativo = hoy no viene, o ya vino.
    private float specialSkinArrivalPoint = -1f;

    // El cliente que entró hoy con la imagen especial; null si todavía no vino (o no viene).
    private Customer specialCustomer;

    /// <summary>
    /// True si ese cliente es el especial de hoy (el enano bostero). Se marca al spawnear, no
    /// por el sprite que tiene puesto: así no depende de animaciones ni del pool de imágenes.
    /// </summary>
    public bool IsSpecialCustomer(Customer customer) =>
        customer != null && customer == specialCustomer;

    // Buffer reusable del sorteo de imagen, para no generar basura en cada spawn.
    private readonly List<Sprite> skinCandidates = new List<Sprite>();

    // El aviso de pool vacio se da una sola vez por noche y no en cada cliente.
    private bool warnedEmptySkinPool;

    [Header("Order Cuts")]
    [SerializeField]
    private List<WeightedOrderCut> availableOrderCuts =
    new List<WeightedOrderCut>();
    [SerializeField] private FoodAvailabilityService availabilityService;

    [Header("Order Toppings")]
    [Tooltip("Probabilidad de que un pedido al plato lleve toppings. Los pedidos con pan nunca llevan: el pan bloquea cualquier topping.")]
    [SerializeField] [Range(0f, 1f)] private float toppingOrderChance = 0.4f;
    [Tooltip("Máximo de toppings distintos por pedido. El pool sale de FoodCatalog.availableToppings.")]
    [SerializeField] [Min(1)] private int maxToppingsPerOrder = 2;

    [Header("Order Sides")]
    [Tooltip("Probabilidad de que un pedido al plato lleve guarniciones. Se tira aparte de los toppings. Los pedidos con pan nunca llevan.")]
    [SerializeField] [Range(0f, 1f)] private float sideOrderChance = 0.4f;
    [Tooltip("Máximo de guarniciones distintas por pedido. El pool sale de FoodCatalog.availableSides.")]
    [SerializeField] [Min(1)] private int maxSidesPerOrder = 1;

    [Header("Patience")]
    [SerializeField] private float basePatienceSeconds = 30f;

    [Header("Primeras noches (aprendizaje)")]
    [Tooltip("Paciencia extra en la noche 1 (0.25 = +25%). Baja en línea recta noche a noche y desaparece " +
             "después de 'Patience Bonus Nights', así la noche 2 no es un salto. Solo con DayClock (jornada real).")]
    [Min(0f)]
    [SerializeField] private float firstNightPatienceBonus = 0f;

    [Tooltip("Cuántas noches dura el bonus de paciencia: 1 = solo la noche 1; 2 = la noche 2 lleva la mitad.")]
    [Min(1)]
    [SerializeField] private int patienceBonusNights = 1;

    [Tooltip("Los primeros N clientes de la noche 1 piden algo simple para aprender: el corte que más rápido " +
             "se cocina, sin toppings ni guarniciones (el pan sigue pudiendo salir). 0 = desactivado.")]
    [Min(0)]
    [SerializeField] private int simpleOpeningOrdersFirstNight = 0;

    [Header("Presión por noche")]
    [Tooltip("Paciencia que se pierde por noche desde que termina el bonus de las primeras noches (0.015 = −1,5% " +
             "por noche). Es la presión que crece de una noche a otra: sumar clientes no la da, porque los lugares " +
             "ya están siempre llenos. Solo con DayClock.")]
    [Range(0f, 0.1f)]
    [SerializeField] private float patienceLossPerNight = 0f;

    [Tooltip("Piso de esa pérdida: la paciencia de la noche nunca baja de este factor (0.85 = −15% como máximo). " +
             "Las mejoras de paciencia (Radio) se aplican aparte y la compensan.")]
    [Range(0.5f, 1f)]
    [SerializeField] private float minPatienceFactor = 0.85f;

    // Noche de esta escena, resuelta en Start.
    private int currentNight = 1;

    [Header("Delivery Feedback")]
    [SerializeField] private CustomerFeedbackConfigSO feedbackConfig;

    [Header("Order Bubble")]
    [Tooltip("Íconos de controles (Data/TutorialHints/InputGlyphs). La burbuja de pedido dibuja con esto el " +
             "click derecho / X / □ que cambia el pedido por faltante. Sin asignar, la burbuja va sin ícono.")]
    [SerializeField] private InputGlyphSetSO inputGlyphs;

    public InputGlyphSetSO InputGlyphs => inputGlyphs;

    public FoodCatalogSO Catalog => availabilityService != null ? availabilityService.Catalog : null;

    public Customer currentCustomer;

    public Customer SelectedCustomer { get; private set; }

    public bool IsDeliverySelectionActive { get; private set; }

    private OrderSystem orderSystem;
    private readonly List<Customer> activeCustomers = new List<Customer>();
    public IReadOnlyList<Customer> ActiveCustomers => activeCustomers;
    private CustomerView[] slotViews;
    private CustomerView dragHoverView;

    private int spawnedTonight;
    private int servedToday;
    private bool nightEnded;
    private float affluenceAverage = 1f;
    private Coroutine spawnRoutine;

    /// <summary>
    /// True mientras todavía puede entrar gente: con reloj, hasta la hora de cierre;
    /// sin reloj, hasta cubrir el cupo de la noche.
    /// </summary>
    private bool DoorsOpen
    {
        get
        {
            // Al llegar al límite de strikes ya no entra nadie: con reloj además se lo
            // fuerza al cierre (HandleStrikeLimit), sin reloj alcanza con este gate.
            if (StrikeSystem.IsSpawnBlocked)
                return false;

            DayClock clock = DayClock.Instance;

            return clock != null
                ? !clock.HasClosed
                : spawnedTonight < customersTargetTonight;
        }
    }

    /// <summary>
    /// Ritmo promedio de llegada: reparte los clientes esperados a lo largo de toda la
    /// jornada. Sin reloj cae al intervalo fijo del inspector.
    /// </summary>
    private float BaseSpawnIntervalSeconds
    {
        get
        {
            DayClock clock = DayClock.Instance;

            if (clock == null)
                return Mathf.Max(0.1f, spawnIntervalSeconds);

            return Mathf.Max(
                0.1f,
                clock.DayDurationSeconds / Mathf.Max(1, customersTargetTonight)
            );
        }
    }

    public bool IsReadyForSpawning =>
    orderSystem != null &&
    slotViews != null &&
    customersTargetTonight > 0;

    void Start()
    {
        float resolvedToppingChance = toppingOrderChance;
        float resolvedSideChance = sideOrderChance;

        if (GameSession.IsTimeAttack && GameSession.ActiveTimeAttackPreset != null)
        {
            TimeAttackPresetSO preset = GameSession.ActiveTimeAttackPreset;
            currentNight = 1;
            GameSession.ResetTimeAttackDayFlags();
            GameSession.ApplyModeUnlocks(Catalog);

            customersTargetTonight = Mathf.Max(1, preset.expectedCustomers);
            resolvedMaxSimultaneousCustomers = Mathf.Max(1, preset.maxSimultaneousCustomers);
            basePatienceSeconds = Mathf.Max(5f, preset.basePatienceSeconds);
            resolvedPatienceMultiplier = 1f;
            resolvedToppingChance = Mathf.Clamp01(preset.toppingOrderChance);
            resolvedSideChance = Mathf.Clamp01(preset.sideOrderChance);
        }
        else
        {
            currentNight =
                CoalConsumptionTracker.Instance != null
                    ? CoalConsumptionTracker.Instance.CurrentNight
                    : 1;

            customersTargetTonight =
                CalculateCustomersForNight(currentNight);

            resolvedMaxSimultaneousCustomers =
                CalculateMaxSimultaneousCustomers();

            resolvedPatienceMultiplier =
                CalculatePatienceMultiplier();

            // Qué cortes y variantes se pueden pedir lo define la parada alcanzada en la ruta.
            // El tracker ya lo aplicó al nacer; se repite acá (es idempotente) para no depender de él.
            LocationProgression.ApplyUnlocks(Catalog);
        }

        List<WeightedOrderCut> cuts =
            GetUnlockedOrderCuts();

        if (cuts.Count == 0)
        {
            Debug.LogError(
                "[CustomerSystem] No hay cortes desbloqueados " +
                "con peso mayor que cero."
            );
        }

        IReadOnlyList<ToppingSO> orderToppings =
            Catalog != null ? Catalog.GetAvailableToppings() : null;

        if (orderToppings == null || orderToppings.Count == 0)
        {
            Debug.LogWarning(
                "[CustomerSystem] El catálogo no tiene toppings: " +
                "ningún pedido llevará toppings."
            );
        }

        IReadOnlyList<SideSO> orderSides =
            Catalog != null ? Catalog.GetAvailableSides() : null;

        if (orderSides == null || orderSides.Count == 0)
        {
            Debug.LogWarning(
                "[CustomerSystem] El catálogo no tiene guarniciones: " +
                "ningún pedido llevará guarniciones."
            );
        }

        orderSystem = new OrderSystem(
            cuts,
            orderToppings,
            resolvedToppingChance,
            maxToppingsPerOrder,
            orderSides,
            resolvedSideChance,
            maxSidesPerOrder
        );

        slotViews = new CustomerView[
            resolvedMaxSimultaneousCustomers
        ];

        DayStats.ResetDay();
        UIManager.Instance?.SetServedCustomers(0);
        UIManager.Instance?.SetArrivedCustomers(0);

        if (autoStartNight)
            StartNight();
    }
    private int CalculateCustomersForNight(int nightNumber)
    {
        int safeNight = Mathf.Max(1, nightNumber);
        int safeBase = Mathf.Max(1, customersFirstNight);
        int safeIncrement = Mathf.Max(0, customersAddedPerNight);
        int safeMaximum = Mathf.Max(safeBase, maximumCustomersPerNight);

        int calculated =
            safeBase + ((safeNight - 1) * safeIncrement);

        return Mathf.Min(calculated, safeMaximum);
    }

    /// <summary>
    /// Clientes simultaneos = base del inspector + los que sumaron las mejoras compradas
    /// en la tienda (`UpgradeSO` con `effectType == MaxSimultaneousCustomers`). El nivel de
    /// cada mejora vive en su propio SO, asi que el bonus sobrevive al cambio de escena.
    /// </summary>
    private int CalculateMaxSimultaneousCustomers()
    {
        int baseValue = Mathf.Max(1, maxSimultaneousCustomers);

        FoodCatalogSO catalog = Catalog;

        if (catalog == null)
        {
            Debug.LogWarning(
                "[CustomerSystem] Sin catálogo: no se aplican las mejoras de " +
                "clientes simultáneos."
            );

            return baseValue;
        }

        return baseValue + catalog.GetMaxSimultaneousCustomersBonus();
    }

    /// <summary>
    /// Multiplicador de paciencia de esta noche. Se resuelve una sola vez en `Start` porque la
    /// tienda es post-noche: una mejora comprada impacta recien al volver a la GameScene.
    /// </summary>
    private float CalculatePatienceMultiplier()
    {
        FoodCatalogSO catalog = Catalog;

        if (catalog == null)
        {
            Debug.LogWarning(
                "[CustomerSystem] Sin catálogo: no se aplican las mejoras de " +
                "paciencia."
            );

            return 1f;
        }

        return Mathf.Max(0.01f, catalog.GetPatienceMultiplier()) *
               EarlyNightPatienceFactor(currentNight) *
               NightPressureFactor(currentNight);
    }

    /// <summary>
    /// Presión que crece por noche: desde la noche siguiente al fin del bonus de las primeras noches,
    /// patienceLossPerNight menos de paciencia por noche, con piso en minPatienceFactor.
    /// </summary>
    private float NightPressureFactor(int night)
    {
        if (DayClock.Instance == null || patienceLossPerNight <= 0f)
            return 1f;

        int nightsAfterBonus = Mathf.Max(0, Mathf.Max(1, night) - (Mathf.Max(1, patienceBonusNights) + 1));

        return Mathf.Max(Mathf.Min(1f, minPatienceFactor), 1f - patienceLossPerNight * nightsAfterBonus);
    }

    /// <summary>
    /// Bonus de paciencia de las primeras noches: completo en la noche 1 y baja en línea recta hasta
    /// 0 en la noche patienceBonusNights + 1. Sin DayClock (no es una jornada real) no aplica.
    /// </summary>
    private float EarlyNightPatienceFactor(int night)
    {
        if (DayClock.Instance == null || firstNightPatienceBonus <= 0f)
            return 1f;

        int nights = Mathf.Max(1, patienceBonusNights);
        float fade = Mathf.Clamp01((nights - (Mathf.Max(1, night) - 1)) / (float)nights);

        return 1f + firstNightPatienceBonus * fade;
    }

    /// <summary>True si el próximo cliente tiene que pedir algo simple (arranque de la noche 1 en Historia).</summary>
    private bool NextOrderIsSimple =>
        !GameSession.IsTimeAttack &&
        currentNight == 1 &&
        DayClock.Instance != null &&
        spawnedTonight < simpleOpeningOrdersFirstNight;

    void Update()
    {
        // Tick paciencia + expulsión
        for (int i = activeCustomers.Count - 1; i >= 0; i--)
        {
            var c = activeCustomers[i];
            if (c.IsInFeedback && !c.PatienceRunsDuringFeedback) continue;

            c.UpdatePatience(Time.deltaTime);

            // Si se le acaba durante la reacción al cambio de pedido, se va apenas termina la burbuja.
            if (c.IsAngry && !c.IsInFeedback)
            {
                TriggerAngryLeaveFeedback(c);
            }
        }
    }

    /// <summary>
    /// Abre el local: arranca el reloj de la jornada y la llegada de clientes.
    /// Sin <see cref="DayClock"/> en la escena (tutorial) mantiene el modo viejo de cupo fijo.
    /// </summary>
    public void StartNight()
    {
        ClearAllCustomers();

        spawnedTonight = 0;
        servedToday = 0;
        nightEnded = false;
        warnedEmptySkinPool = false;
        specialCustomer = null;
        RollSpecialSkinVisit();

        DayStats.ResetDay();
        UIManager.Instance?.SetServedCustomers(0);
        UIManager.Instance?.SetArrivedCustomers(0);

        // Los strikes pertenecen sólo a esta noche: contador en 0, spawn habilitado, HUD reiniciado.
        StrikeSystem.Instance?.ResetForNewNight();

        if (GameSession.IsStory)
        {
            if (GameSession.SuppressNextMorningAutoRecord)
            {
                GameSession.SuppressNextMorningAutoRecord = false;
            }
            else if (StorySaveSystem.GetCheckpoint(currentNight) == null)
            {
                StorySaveSystem.RecordCurrentMorningCheckpoint(Catalog);
            }
        }

        CacheAffluenceAverage();

        if (spawnRoutine != null)
            StopCoroutine(spawnRoutine);

        StrikeSystem strikes = StrikeSystem.Instance;

        if (strikes != null)
        {
            strikes.OnLimitReached -= HandleStrikeLimit;
            strikes.OnLimitReached += HandleStrikeLimit;
        }

        DayClock clock = DayClock.Instance;

        if (clock != null)
        {
            clock.OnClosingTime -= HandleClosingTime;
            clock.OnClosingTime += HandleClosingTime;
            clock.StartDay();
        }
        else
        {
            Debug.Log(
                "[CustomerSystem] Jornada iniciada sin reloj (cupo fijo). Objetivo: " +
                customersTargetTonight + " clientes."
            );
        }

        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    IEnumerator SpawnLoop()
    {
        bool first = true;

        while (DoorsOpen)
        {
            float delay = NextSpawnDelaySeconds();
            if (first && DayClock.Instance != null)
                delay = Mathf.Min(delay, FirstCustomerDelayCap);
            first = false;

            yield return new WaitForSeconds(delay);

            // El local pudo cerrar mientras esperábamos (hora de cierre o límite de
            // strikes): nadie entra después. El spawn pendiente queda invalidado acá.
            if (!DoorsOpen)
                break;

            if (activeCustomers.Count >= resolvedMaxSimultaneousCustomers)
                continue;

            SpawnCustomer();
        }

        spawnRoutine = null;

        TryEndNight();
    }

    /// <summary>
    /// Cuánto falta para el próximo cliente. La curva de afluencia aprieta o afloja el
    /// ritmo según la hora (mediodía y noche son los picos), sin mover el total del día:
    /// la curva se divide por su propio promedio.
    /// </summary>
    private float NextSpawnDelaySeconds()
    {
        float interval = BaseSpawnIntervalSeconds;

        DayClock clock = DayClock.Instance;

        if (clock == null || affluenceCurve == null || affluenceCurve.length == 0)
            return interval;

        float multiplier = Mathf.Max(
            0.05f,
            affluenceCurve.Evaluate(clock.Normalized01) / affluenceAverage
        );

        return interval / multiplier;
    }

    /// <summary>
    /// Promedio de la curva de afluencia sobre la jornada. Dividir por él deja la curva
    /// como puro reparto: cambia CUÁNDO entra la gente, no cuánta.
    /// </summary>
    private void CacheAffluenceAverage()
    {
        affluenceAverage = 1f;

        if (affluenceCurve == null || affluenceCurve.length == 0)
            return;

        const int samples = 64;
        float sum = 0f;

        for (int i = 0; i < samples; i++)
            sum += Mathf.Max(0f, affluenceCurve.Evaluate((i + 0.5f) / samples));

        float average = sum / samples;

        if (average <= 0.01f)
        {
            Debug.LogWarning(
                "[CustomerSystem] La curva de afluencia es casi cero en toda la jornada: " +
                "no entraría nadie. Se ignora y la llegada queda pareja."
            );

            return;
        }

        affluenceAverage = average;
    }

    /// <summary>
    /// Cerró el local: no entra nadie más. Si adentro ya no quedaba nadie el día termina
    /// acá; si queda gente, sigue hasta que se vaya el último.
    /// </summary>
    private void HandleClosingTime()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        Debug.Log(
            "[CustomerSystem] Cerró el local con " + activeCustomers.Count +
            " cliente(s) adentro."
        );

        TryEndNight();
    }

    /// <summary>
    /// Tercer strike: no tiene sentido que el reloj siga corriendo sin que entre nadie,
    /// así que el local cierra ya mismo. Con reloj se lo fuerza a la hora de cierre y el
    /// resto lo hace <see cref="HandleClosingTime"/>; sin reloj (tutorial) se corta el
    /// spawn a mano. Los clientes que ya están adentro se siguen atendiendo (spec).
    /// </summary>
    private void HandleStrikeLimit()
    {
        DayClock clock = DayClock.Instance;

        // En Contrarreloj, llegar al 3er strike pierde la partida en el acto (corte inmediato, sin récord).
        if (GameSession.IsTimeAttack)
        {
            // IsNightEnding: cortada a mano, un strike durante el fundido no la convierte en derrota.
            if (nightEnded || (GameManager.Instance != null && GameManager.Instance.IsNightEnding))
                return;

            nightEnded = true;

            if (spawnRoutine != null)
            {
                StopCoroutine(spawnRoutine);
                spawnRoutine = null;
            }

            string failHour = clock != null ? clock.TimeLabel : string.Empty;
            clock?.StopDay();
            StrikeSystem.Instance?.MarkNightEndedByStrikes();
            GameSession.MarkTimeAttackStrikeDefeat(failHour);

            Debug.Log("[CustomerSystem] Contrarreloj perdido al 3er strike (" + failHour + ").");

            if (GameManager.Instance != null)
                GameManager.Instance.EndNight();
            else
                OnNightEnded?.Invoke();

            return;
        }

        if (clock != null && !clock.HasClosed)
        {
            clock.CloseEarly("límite de strikes");
            return;
        }

        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        TryEndNight();
    }

    /// <summary>
    /// Termina el día cuando ya no puede entrar nadie y se fue el último cliente.
    /// Único lugar que dispara <see cref="OnNightEnded"/>, y lo hace una sola vez.
    /// </summary>
    private void TryEndNight()
    {
        if (nightEnded || activeCustomers.Count > 0 || DoorsOpen)
            return;

        nightEnded = true;

        // Cierre anticipado por strikes: se marca antes de EndNight para que el popup
        // explicativo de EndScene sepa que debe mostrarse.
        if (StrikeSystem.IsSpawnBlocked)
        {
            StrikeSystem.Instance.MarkNightEndedByStrikes();
            Debug.Log("[CustomerSystem] Noche terminada anticipadamente por strikes.");
        }

        Debug.Log(
            "[CustomerSystem] Se fue el último cliente: termina la noche. " +
            "Atendidos: " + servedToday + "/" + spawnedTonight + "."
        );

        OnNightEnded?.Invoke();
    }

    /// <summary>
    /// Curva por defecto: mañana floja, pico del mediodía, bajón de la siesta y pico de la
    /// noche. En una jornada de 06:30 a 21:00, t = 0.4 cae cerca de las 12:30 y t = 0.93,
    /// de las 20:00.
    /// </summary>
    private static AnimationCurve DefaultAffluenceCurve()
    {
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(0.20f, 0.7f),
            new Keyframe(0.40f, 2f),
            new Keyframe(0.50f, 1.8f),
            new Keyframe(0.62f, 0.8f),
            new Keyframe(0.80f, 0.9f),
            new Keyframe(0.93f, 2f),
            new Keyframe(1f, 1.5f)
        );

        for (int i = 0; i < curve.length; i++)
            curve.SmoothTangents(i, 0f);

        return curve;
    }

    public void SpawnCustomer(bool ignoreNightLimit = false)
    {
        if (!IsReadyForSpawning)
        {
            Debug.LogWarning(
                "[CustomerSystem] No se puede generar un cliente todavía: " +
                "CustomerSystem no terminó de inicializarse."
            );

            return;
        }

        // Estado de cierre por strikes: la prohibición afecta sólo a la llegada de
        // clientes nuevos (también los forzados del tutorial); los que ya están se
        // atienden normalmente.
        if (StrikeSystem.IsSpawnBlocked)
            return;

        // Los spawns normales respetan el horario del local (o el cupo, sin reloj).
        // El tutorial puede ignorarlo.
        if (!ignoreNightLimit && !DoorsOpen)
            return;

        int slotIndex = GetNextFreeSlotIndex();

        if (slotIndex < 0)
            return;

        CustomerPrefabEntry entry = PickCustomerEntry();

        if (entry == null || entry.prefab == null)
        {
            Debug.LogWarning(
                "[CustomerSystem] Falta configurar Customer Prefabs."
            );

            return;
        }

        Order order = NextOrderIsSimple
            ? orderSystem.GenerateSimpleOrder()
            : orderSystem.GenerateOrder();

        if (order == null || order.PrimaryCut == null)
        {
            Debug.LogWarning(
                "[CustomerSystem] No hay cortes disponibles para generar pedidos."
            );

            return;
        }

        Customer customer = new Customer();

        float patience =
            basePatienceSeconds *
            Mathf.Max(0.01f, entry.patienceMultiplier) *
            PatienceMultiplier;

        customer.Init(
            entry.type,
            order,
            patience,
            slotIndex
        );

        Vector3 position = GetSlotPosition(slotIndex);

        GameObject customerObject = Instantiate(
            entry.prefab,
            position,
            Quaternion.identity,
            customersParent
        );

        CustomerView view =
            customerObject.GetComponent<CustomerView>();

        if (view == null)
        {
            Debug.LogWarning(
                "[CustomerSystem] El prefab no tiene CustomerView: " +
                entry.prefab.name
            );

            Destroy(customerObject);
            return;
        }

        Sprite skin = PickCustomerSkin();
        if (skin != null && skin == specialSkin)
            specialCustomer = customer;

        view.ApplySkin(skin, FindIdleFor(skin));
        view.Init(customer, this);

        slotViews[slotIndex] = view;
        activeCustomers.Add(customer);

        spawnedTonight++;

        if (SelectedCustomer == null)
            SelectCustomer(customer);

        AudioManager.Instance?.PlayNewClientBell();
        GamepadHaptics.Play(HapticEvent.CustomerArrived);

        DayStats.SetCustomersToday(spawnedTonight);

        UIManager.Instance?.SetArrivedCustomers(
            spawnedTonight
        );
    }

    public void SelectCustomer(Customer customer)
    {
        if (customer == null || customer.IsInFeedback) return;

        SelectedCustomer = customer;
        currentCustomer = customer; // compat con GameManager

        RefreshSelectionVisuals();
    }

    /// <summary>Entra al modo de selección de cliente para entregar. Arranca en el primer cliente disponible.</summary>
    public bool BeginDeliverySelection()
    {
        var first = GetFirstActiveCustomer();
        if (first == null) return false;

        IsDeliverySelectionActive = true;
        SelectCustomer(first);
        TutorialSignals.Raise(TutorialSignal.DeliverySelectionBegun);
        return true;
    }

    public void EndDeliverySelection()
    {
        IsDeliverySelectionActive = false;
        RefreshSelectionVisuals();
        CollapseAllOrderBubbles();
    }

    /// <summary>Navega al cliente ocupado siguiente (+1) o anterior (-1) por orden de slot, con wrap.</summary>
    public void SelectAdjacentCustomer(int direction)
    {
        if (SelectedCustomer == null)
        {
            var first = GetFirstActiveCustomer();
            if (first != null) SelectCustomer(first);
            return;
        }

        int n = slotViews.Length;
        int start = SelectedCustomer.slotIndex;

        for (int step = 1; step < n; step++)
        {
            int idx = ((start + direction * step) % n + n) % n;
            if (slotViews[idx] != null)
            {
                SelectCustomer(slotViews[idx].Customer);
                return;
            }
        }
    }

    /// <summary>True si el cliente sigue esperando (no se fue enojado ni fue atendido).</summary>
    public bool IsCustomerActive(Customer customer)
    {
        return customer != null && activeCustomers.Contains(customer) && !customer.IsInFeedback;
    }

    /// <summary>
    /// Resalta al cliente que está bajo el mouse mientras se arrastra el plato,
    /// con el mismo recuadro y burbuja que el modo de selección por teclado.
    /// Pasar null limpia el resaltado y restaura el estado del modo por teclado.
    /// </summary>
    public void SetDeliveryDragHover(CustomerView view)
    {
        if (dragHoverView == view) return;

        // El cliente que se deja de apuntar cierra su burbuja antes de abrir la del nuevo.
        if (dragHoverView != null)
            dragHoverView.SetOrderBubbleExpanded(false);

        dragHoverView = view;

        if (view != null && view.Customer != null && !view.Customer.IsInFeedback)
        {
            CustomerSelectionFrame.Instance?.ShowOver(view);

            if (view.Customer.order != null)
            {
                // Mientras se arrastra el plato, la misma evaluación que usa la entrega real
                // alimenta dos previews: la línea de pago en la burbuja y el tinte por corte
                // sobre el plato (verde exacto / amarillo desfase 1 / naranja mitad / rojo bloquea).
                string preview = null;

                if (GameManager.Instance != null)
                {
                    GameManager.DeliveryEvaluation eval = GameManager.Instance.EvaluateDelivery(view.Customer);
                    preview = BuildDeliveryPreviewLine(eval);
                    GameManager.Instance.ShowDeliveryPreviewOnPlate(eval);
                }

                view.SetOrderBubbleExpanded(true, preview);
            }

            return;
        }

        GameManager.Instance?.ClearDeliveryPreviewOnPlate();
        RefreshSelectionVisuals();

        if (!IsDeliverySelectionActive)
            CollapseAllOrderBubbles();
    }

    /// <summary>
    /// Deja todas las burbujas de pedido en su tamaño base. No las oculta: la base
    /// está siempre a la vista sobre el pecho del cliente.
    /// </summary>
    private void CollapseAllOrderBubbles()
    {
        if (slotViews == null) return;

        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] != null)
                slotViews[i].SetOrderBubbleExpanded(false);
        }
    }

    /// <summary>
    /// Línea de preview económico para la burbuja de arrastre.
    /// Colores: la paleta de montos de <see cref="WorldBubbleStyle"/>, la misma del cartel de
    /// resultado (CustomerFeedbackBubble). Va sobre el panel crema: tonos oscuros.
    /// </summary>
    private static string BuildDeliveryPreviewLine(GameManager.DeliveryEvaluation eval)
    {
        if (!eval.accepted)
            return "<color=" + WorldBubbleStyle.MoneyBadHex + ">" + eval.rejectShort + "</color>";

        // Se entrega igual, pero con crudo/quemado el cliente se va sin pagar y cuesta un strike.
        if (eval.causesStrike)
            return "<color=" + WorldBubbleStyle.MoneyBadHex + ">" + Loc.Format("delivery.preview.strike", eval.strikeShort) + "</color>";

        string payment = "$" + (int)eval.payment;
        string line;

        if (eval.tip > 0f)
            line = "<color=" + WorldBubbleStyle.MoneyGoodHex + ">" + Loc.Format("delivery.preview.tip", payment, "$" + (int)eval.tip) + "</color>";
        else if (eval.worstOffset >= 2)
            line = "<color=" + WorldBubbleStyle.MoneyHalfHex + ">" + Loc.Format("delivery.preview.half", payment) + "</color>";
        else
            line = "<color=" + WorldBubbleStyle.MoneyWarnHex + ">" + Loc.Format("delivery.preview.no_tip", payment) + "</color>";

        // Toppings/pan mal entregados: se acepta igual, pero se avisa qué falló.
        if (!string.IsNullOrEmpty(eval.extrasNote))
            line += "\n<color=" + WorldBubbleStyle.MoneyWarnHex + ">" + eval.extrasNote + "</color>";

        return line;
    }

    private void RefreshSelectionVisuals()
    {
        if (slotViews == null) return;

        CustomerView selectedView = null;

        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] == null) continue;

            bool isSelected = IsDeliverySelectionActive && slotViews[i].Customer == SelectedCustomer;
            slotViews[i].RefreshSelection(isSelected);

            if (isSelected)
                selectedView = slotViews[i];
        }

        if (selectedView != null)
        {
            CustomerSelectionFrame.Instance?.ShowOver(selectedView);
            ShowSelectedOrderBubble();
        }
        else
        {
            CustomerSelectionFrame.Instance?.Hide();
        }
    }

    /// <summary>
    /// Muestra la burbuja de pedido sobre el cliente seleccionado si el modo de
    /// selección de entrega está activo; si no, la oculta. También la usa
    /// CustomerView al salir el mouse del hover para restaurar la burbuja.
    /// </summary>
    public void ShowSelectedOrderBubble()
    {
        if (slotViews == null) return;

        var selected = IsDeliverySelectionActive ? GetSelectedView() : null;

        for (int i = 0; i < slotViews.Length; i++)
        {
            CustomerView view = slotViews[i];
            if (view == null) continue;

            // El seleccionado se queda expandido; el resto vuelve a la base salvo que lo
            // esté apuntando el arrastre del plato, que manda sobre la selección.
            if (view == selected && view.Customer?.order != null)
                view.SetOrderBubbleExpanded(true);
            else if (view != dragHoverView)
                view.SetOrderBubbleExpanded(false);
        }
    }

    private CustomerView GetSelectedView()
    {
        if (slotViews == null || SelectedCustomer == null) return null;

        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] != null && slotViews[i].Customer == SelectedCustomer)
                return slotViews[i];
        }

        return null;
    }

    public void CompleteCustomer(Customer customer)
    {
        TriggerDeliveryFeedback(customer, 0f, 0f, CustomerFeedbackState.EntregaExcelente);
    }

    /// <summary>
    /// Inicia el feedback de entrega (4 segundos). El cliente permanece en su slot
    /// durante todo el feedback sin pausar el gameplay ni liberar el slot antes de tiempo.
    /// Al cumplirse los 4 segundos, el cliente se retira y se libera su posición.
    /// </summary>
    public void TriggerDeliveryFeedback(
        Customer customer,
        float payment,
        float tip,
        CustomerFeedbackState state)
    {
        if (customer == null) return;

        servedToday++;
        UIManager.Instance?.SetServedCustomers(servedToday);

        customer.StartFeedback();

        // Limpiar selecciones previas
        if (dragHoverView != null && dragHoverView.Customer == customer)
        {
            dragHoverView = null;
            CustomerSelectionFrame.Instance?.Hide();
            CollapseAllOrderBubbles();
        }

        if (SelectedCustomer == customer)
        {
            SelectedCustomer = null;
            currentCustomer = null;

            var next = GetFirstActiveCustomer();
            if (next != null)
                SelectCustomer(next);
            else if (IsDeliverySelectionActive)
                EndDeliverySelection();
        }

        CustomerView view = GetViewForCustomer(customer);
        if (view != null)
        {
            view.ShowFeedback(
                state,
                payment,
                tip,
                false,
                () => RemoveCustomer(customer, "Pedido entregado"),
                feedbackConfig
            );
        }
        else
        {
            RemoveCustomer(customer, "Pedido entregado");
        }
    }

    /// <summary>
    /// Abandono por paciencia 0 (Estado 6: No paga / se va) y strike.
    /// </summary>
    public void TriggerAngryLeaveFeedback(Customer customer)
    {
        if (customer != null && !customer.IsInFeedback)
            GamepadHaptics.Play(HapticEvent.CustomerLeftAngry);

        TriggerLeaveWithStrike(
            customer,
            CustomerFeedbackState.NoPagaSeVa,
            false,
            "Se fue enojado");
    }

    /// <summary>
    /// Le entregaron un corte con una cara Cruda o Quemada (Estado 7: Entrega cruda o quemada).
    /// Mismo desenlace que la paciencia en 0 —no paga, suma strike y se va— pero con su propia
    /// reacción en la burbuja. Lo llama <see cref="GameManager.TryDeliverToCustomer"/>;
    /// <paramref name="burned"/> elige entre quejarse de carne cruda o de un carbón.
    /// </summary>
    public void TriggerBadCookingLeaveFeedback(Customer customer, bool burned)
    {
        TriggerLeaveWithStrike(
            customer,
            CustomerFeedbackState.EntregaCrudaOQuemada,
            burned,
            burned ? "Entrega quemada" : "Entrega cruda");
    }

    /// <summary>
    /// Núcleo de las dos retiradas que cuestan strike. El cliente permanece 4 segundos en su
    /// slot con Pedido: $0 y Propina: $0 y después se va; <paramref name="leaveReason"/> solo
    /// va al log.
    /// </summary>
    private void TriggerLeaveWithStrike(
        Customer customer,
        CustomerFeedbackState state,
        bool burnedVariant,
        string leaveReason)
    {
        if (customer == null || customer.IsInFeedback) return;

        customer.StartFeedback();
        DayStats.BreakStreak();

        // El guard de IsInFeedback de arriba garantiza una sola suma por cliente. Con el
        // contador saturado el cliente se retira igual, pero no suma. El SFX es distinto
        // del de retirada normal (spec).
        if (StrikeSystem.Instance != null &&
            StrikeSystem.Instance.RegisterStrike())
        {
            AudioManager.Instance?.PlayStrike();
        }

        if (dragHoverView != null && dragHoverView.Customer == customer)
        {
            dragHoverView = null;
            CustomerSelectionFrame.Instance?.Hide();
            CollapseAllOrderBubbles();
        }

        if (SelectedCustomer == customer)
        {
            SelectedCustomer = null;
            currentCustomer = null;

            var next = GetFirstActiveCustomer();
            if (next != null)
                SelectCustomer(next);
            else if (IsDeliverySelectionActive)
                EndDeliverySelection();
        }

        CustomerView view = GetViewForCustomer(customer);
        if (view != null)
        {
            view.ShowFeedback(
                state,
                0f,
                0f,
                false,
                () => RemoveCustomer(customer, leaveReason),
                feedbackConfig,
                burnedVariant
            );
        }
        else
        {
            RemoveCustomer(customer, leaveReason);
        }
    }

    /// <summary>
    /// Feedback de aceptación de cambio por faltante (Estado 5).
    /// Muestra Pedido: pendiente y Propina: anulada durante 4 segundos.
    /// Al finalizar, el cliente continúa en la escena con el nuevo pedido.
    /// </summary>
    public void TriggerMissingCutChange(Customer customer, MeatCutSO newCut)
    {
        if (customer == null || newCut == null) return;

        Order order = customer.order;
        order.SetSingleCut(newCut, order.GetRequestedState(0));

        // El sustituto puede cambiar el modo de servicio: lleva pan solo si el corte lo admite
        // (y el pan que ese corte exige), y con pan no queda ningún topping ni guarnición.
        bool wantsSandwich =
            newCut.servingMode == ServingMode.SandwichOnly ||
            (newCut.servingMode == ServingMode.Both && order.IsSandwich);

        order.bread = wantsSandwich ? newCut.requiredBread : null;

        if (order.IsSandwich)
        {
            order.toppings.Clear();
            order.sides.Clear();
        }

        customer.IsTipAnulada = true;

        CustomerView view = GetViewForCustomer(customer);
        if (view != null)
        {
            view.ShowFeedback(
                CustomerFeedbackState.CambioPorFaltante,
                0f,
                0f,
                true,
                () =>
                {
                    RefreshSelectionVisuals();
                },
                feedbackConfig
            );
        }
    }

    public CustomerView GetViewForCustomer(Customer customer)
    {
        if (slotViews == null || customer == null) return null;

        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] != null && slotViews[i].Customer == customer)
                return slotViews[i];
        }

        return null;
    }

    private void RemoveCustomer(Customer customer, string reason)
    {
        if (customer == null) return;

        // El cliente resaltado por el arrastre se va: soltar el recuadro antes de destruir la view.
        if (dragHoverView != null && dragHoverView.Customer == customer)
        {
            dragHoverView = null;
            CustomerSelectionFrame.Instance?.Hide();
            CollapseAllOrderBubbles();
        }

        // destruir view
        int slotIndex = customer.slotIndex;
        if (slotIndex >= 0 && slotIndex < slotViews.Length && slotViews[slotIndex] != null)
        {
            // Solo visual: un fantasma del cuerpo se va; el lugar se libera igual que siempre.
            slotViews[slotIndex].PlayLeave();
            Destroy(slotViews[slotIndex].gameObject);
            slotViews[slotIndex] = null;
        }

        activeCustomers.Remove(customer);

        // si era el seleccionado, seleccionar otro (primero que exista)
        if (SelectedCustomer == customer)
        {
            SelectedCustomer = null;
            currentCustomer = null;

            var next = GetFirstActiveCustomer();
            if (next != null)
                SelectCustomer(next);
            else if (IsDeliverySelectionActive)
                EndDeliverySelection();
        }

        // opcional: compactar slots (corrés a la izquierda para no dejar huecos)
        CompactSlots();

        TryEndNight();
    }

    private void OnDestroy()
    {
        if (DayClock.Instance != null)
            DayClock.Instance.OnClosingTime -= HandleClosingTime;

        if (StrikeSystem.Instance != null)
            StrikeSystem.Instance.OnLimitReached -= HandleStrikeLimit;
    }

    private void CompactSlots()
    {
        // mueve views hacia el primer slot libre
        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] != null) continue;

            int j = i + 1;
            while (j < slotViews.Length && slotViews[j] == null) j++;

            if (j >= slotViews.Length) break;

            // mover j -> i
            var view = slotViews[j];
            slotViews[i] = view;
            slotViews[j] = null;

            // actualizar customer.slotIndex + mover transform
            view.Customer.slotIndex = i;
            view.MoveToSlot(GetSlotPosition(i));   // lugar real al instante, el dibujo camina

            // El slot nuevo puede quedar debajo (o fuera) de un panel desplegado.
            view.RefreshPickingState();
        }
    }

    private Customer GetFirstActiveCustomer()
    {
        if (activeCustomers.Count == 0) return null;

        // intentar respetar el orden de slots (0..n)
        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] != null && slotViews[i].Customer != null && !slotViews[i].Customer.IsInFeedback)
                return slotViews[i].Customer;
        }

        for (int i = 0; i < activeCustomers.Count; i++)
        {
            if (!activeCustomers[i].IsInFeedback)
                return activeCustomers[i];
        }

        return null;
    }

    private int GetNextFreeSlotIndex()
    {
        for (int i = 0; i < slotViews.Length; i++)
            if (slotViews[i] == null)
                return i;

        return -1;
    }

    private Vector3 GetSlotPosition(int slotIndex)
    {
        if (slots != null && slotIndex >= 0 && slotIndex < slots.Count && slots[slotIndex] != null)
            return slots[slotIndex].position;

        // La fila se centra sobre la capacidad de la noche y no sobre los clientes presentes:
        // los slots quedan fijos toda la jornada y cada mejora de capacidad la vuelve a centrar.
        int slotCount = slotViews != null ? slotViews.Length : MaxSimultaneousCustomers;
        float offset = (slotIndex - (slotCount - 1) * 0.5f) * autoSlotSpacing;

        return autoSlotRowCenter + Vector3.right * offset;
    }

    private CustomerPrefabEntry PickCustomerEntry()
    {
        if (customerPrefabs == null || customerPrefabs.Count == 0)
            return null;

        float total = 0f;
        for (int i = 0; i < customerPrefabs.Count; i++)
            total += Mathf.Max(0f, customerPrefabs[i].spawnWeight);

        if (total <= 0.0001f)
            return customerPrefabs[UnityEngine.Random.Range(0, customerPrefabs.Count)];

        float r = UnityEngine.Random.value * total;
        float acc = 0f;

        for (int i = 0; i < customerPrefabs.Count; i++)
        {
            acc += Mathf.Max(0f, customerPrefabs[i].spawnWeight);
            if (r <= acc)
                return customerPrefabs[i];
        }

        return customerPrefabs[customerPrefabs.Count - 1];
    }

    /// <summary>
    /// Sortea la imagen del cliente que entra. Es independiente del tipo a propósito: el prefab
    /// define el comportamiento (paciencia, peso de spawn) y el pool define la pinta. Devuelve
    /// null si no hay pool configurado, y en ese caso el prefab se queda con su propia imagen.
    /// </summary>
    private Sprite PickCustomerSkin()
    {
        if (IsSpecialSkinDue())
        {
            specialSkinArrivalPoint = -1f;
            return specialSkin;
        }

        skinCandidates.Clear();

        if (customerSkins != null)
        {
            for (int i = 0; i < customerSkins.Count; i++)
            {
                Sprite skin = customerSkins[i];

                if (skin == null)
                    continue;

                if (avoidRepeatedSkinsOnScreen && IsSkinOnScreen(skin))
                    continue;

                skinCandidates.Add(skin);
            }
        }

        // Todas las imagenes estan en uso (hay mas clientes simultaneos que dibujos):
        // se repite antes que dejar al cliente con la imagen del prefab.
        if (skinCandidates.Count == 0 && customerSkins != null)
        {
            for (int i = 0; i < customerSkins.Count; i++)
            {
                if (customerSkins[i] != null)
                    skinCandidates.Add(customerSkins[i]);
            }
        }

        if (skinCandidates.Count == 0)
        {
            if (!warnedEmptySkinPool)
            {
                warnedEmptySkinPool = true;

                Debug.LogWarning(
                    "[CustomerSystem] Customer Skins está vacío: los clientes se quedan con la " +
                    "imagen que traiga cada prefab."
                );
            }

            return null;
        }

        return skinCandidates[UnityEngine.Random.Range(0, skinCandidates.Count)];
    }

    /// <summary>
    /// Sortea, al abrir, si hoy viene el cliente especial y en qué momento de la jornada. Sin
    /// <see cref="DayClock"/> (tutorial) no viene nunca.
    /// </summary>
    private void RollSpecialSkinVisit()
    {
        specialSkinArrivalPoint = -1f;

        if (specialSkin == null || DayClock.Instance == null)
            return;

        if (UnityEngine.Random.value >= specialSkinDayChance)
            return;

        float from = Mathf.Clamp01(Mathf.Min(specialSkinArrivalWindow.x, specialSkinArrivalWindow.y));
        float to = Mathf.Clamp01(Mathf.Max(specialSkinArrivalWindow.x, specialSkinArrivalWindow.y));
        specialSkinArrivalPoint = UnityEngine.Random.Range(from, to);
    }

    /// <summary>True si el cliente que entra ahora tiene que ser el especial.</summary>
    private bool IsSpecialSkinDue()
    {
        if (specialSkin == null || specialSkinArrivalPoint < 0f)
            return false;

        DayClock clock = DayClock.Instance;
        return clock != null && clock.Normalized01 >= specialSkinArrivalPoint;
    }

    /// <summary>Respiración configurada para esa imagen, o null si no tiene.</summary>
    private CustomerIdleAnimationSO FindIdleFor(Sprite skin)
    {
        if (skin == null) return null;

        for (int i = 0; i < skinIdles.Count; i++)
        {
            if (skinIdles[i] != null && skinIdles[i].BaseSkin == skin)
                return skinIdles[i];
        }

        return null;
    }

    /// <summary>True si alguno de los clientes que están en pantalla ya tiene puesta esa imagen.</summary>
    private bool IsSkinOnScreen(Sprite skin)
    {
        if (slotViews == null) return false;

        for (int i = 0; i < slotViews.Length; i++)
        {
            if (slotViews[i] != null && slotViews[i].CurrentSkin == skin)
                return true;
        }

        return false;
    }

    private void ClearAllCustomers()
    {
        // destruir views
        if (slotViews != null)
        {
            for (int i = 0; i < slotViews.Length; i++)
            {
                if (slotViews[i] != null)
                    Destroy(slotViews[i].gameObject);
                slotViews[i] = null;
            }
        }

        activeCustomers.Clear();
        SelectedCustomer = null;
        currentCustomer = null;
        dragHoverView = null;
        IsDeliverySelectionActive = false;
        CustomerSelectionFrame.Instance?.Hide();
        CollapseAllOrderBubbles();
    }
  
    private List<WeightedOrderCut> GetUnlockedOrderCuts()
    {
        var result = new List<WeightedOrderCut>();
        var seen = new HashSet<MeatCutSO>();

        for (int i = 0; i < availableOrderCuts.Count; i++)
        {
            WeightedOrderCut entry = availableOrderCuts[i];

            if (entry == null)
            {
                Debug.LogWarning(
                    "[CustomerSystem] Element " + i +
                    " de Available Order Cuts está vacío."
                );

                continue;
            }

            MeatCutSO cut = entry.cut;

            if (cut == null)
            {
                Debug.LogWarning(
                    "[CustomerSystem] Element " + i +
                    " no tiene un corte asignado."
                );

                continue;
            }

            seen.Add(cut);

            if (!cut.isUnlocked)
                continue;

            if (entry.weight <= 0f)
                continue;

            result.Add(entry);
        }

        // Escalabilidad: cualquier corte nuevo desbloqueado en el catálogo se suma solo con su peso
        // por defecto sin obligar a abrir y editar GameScene.
        if (Catalog != null)
        {
            IReadOnlyList<MeatCutSO> catalogUnlocked = Catalog.GetUnlockedCuts();
            for (int i = 0; i < catalogUnlocked.Count; i++)
            {
                MeatCutSO cut = catalogUnlocked[i];
                if (cut == null || !seen.Add(cut) || cut.defaultOrderWeight <= 0f)
                    continue;

                result.Add(new WeightedOrderCut
                {
                    cut = cut,
                    weight = cut.defaultOrderWeight
                });
            }
        }

        return result;
    }
}
