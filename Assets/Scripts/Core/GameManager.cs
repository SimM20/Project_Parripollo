using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private CustomerSystem customerSystem;
    [SerializeField] private GrillSystem grillSystem;
    [SerializeField] private MeatTransferBuffer meatTransferBuffer;
    [SerializeField] private BuildStationSystem buildStationSystem;
    [SerializeField] private FoodCatalogSO catalog;
    [SerializeField] private FoodAvailabilityService foodAvailabilityService;
    [SerializeField] private ShopSystem shopSystem;
    [SerializeField] private GrillLayerToggle grillLayerToggle;

    [Header("Delivery Preview Tints")]
    [Tooltip("Tinte de cada corte del plato mientras se arrastra sobre un cliente, según su desfase con el punto pedido.")]
    [SerializeField] private Color previewExactTint = new Color(0.65f, 1f, 0.7f);
    [SerializeField] private Color previewOffByOneTint = new Color(1f, 0.95f, 0.55f);
    [SerializeField] private Color previewOffByTwoTint = new Color(1f, 0.75f, 0.45f);
    [SerializeField] private Color previewBlockedTint = new Color(1f, 0.45f, 0.45f);

    public CustomerSystem Customers => customerSystem;

    /// <summary>
    /// La jornada ya se cerró y se está yendo a EndScene (dura el fundido a negro). Desde acá no
    /// se acepta otro cierre ni ningún input de la partida.
    /// </summary>
    public bool IsNightEnding { get; private set; }

    /// <summary>
    /// Una entrega aceptada y cobrada (las crudas o quemadas no cuentan: esas suman strike).
    /// Lo escuchan sistemas que no son de la partida, como los logros (<see cref="AchievementService"/>):
    /// el GameManager no sabe quién escucha.
    /// </summary>
    public static event System.Action<DeliveryReport> DeliveryCompleted;

    /// <summary>
    /// Terminó la jornada, justo antes de cargar EndScene. Sale del único embudo de fin de día
    /// (<see cref="EndNight(bool)"/>), con la racha de strikes ya actualizada.
    /// </summary>
    public static event System.Action<NightReport> NightFinished;

    // Con "Enter Play Mode" sin domain reload los estáticos sobreviven entre sesiones de play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticEvents()
    {
        DeliveryCompleted = null;
        NightFinished = null;
    }

    /// <summary>Foto de una entrega cobrada, para <see cref="DeliveryCompleted"/>.</summary>
    public readonly struct DeliveryReport
    {
        /// <summary>Corte principal que pidió el cliente (el que se le entregó).</summary>
        public readonly MeatCutSO Cut;
        public readonly bool IsSandwich;
        public readonly float Payment;
        public readonly float Tip;
        public readonly TipTier TipTier;
        /// <summary>Entrega perfecta: mismo criterio que la racha de <see cref="DayStats"/>.</summary>
        public readonly bool Perfect;
        /// <summary>Racha de entregas perfectas después de contar esta.</summary>
        public readonly int PerfectStreak;
        /// <summary>Se le entregó al cliente especial del día (el enano bostero).</summary>
        public readonly bool SpecialCustomer;

        public DeliveryReport(MeatCutSO cut, bool isSandwich, float payment, float tip, TipTier tipTier, bool perfect,
                              int perfectStreak, bool specialCustomer)
        {
            SpecialCustomer = specialCustomer;
            Cut = cut;
            IsSandwich = isSandwich;
            Payment = payment;
            Tip = tip;
            TipTier = tipTier;
            Perfect = perfect;
            PerfectStreak = perfectStreak;
        }
    }

    /// <summary>Resumen de la jornada que terminó, para <see cref="NightFinished"/>.</summary>
    public readonly struct NightReport
    {
        /// <summary>Número de la noche que se acaba de jugar (1 = la primera de la run).</summary>
        public readonly int Night;
        /// <summary>Noches cerradas en esta run, contando esta.</summary>
        public readonly int NightsPlayedInRun;
        /// <summary>El jugador la cortó a mano desde el menú de pausa.</summary>
        public readonly bool EndedEarlyByPlayer;
        /// <summary>Se cerró por el límite de strikes (te clavaron el cartel).</summary>
        public readonly bool EndedByStrikes;
        public readonly int Strikes;
        /// <summary>Noches seguidas cerradas por strikes ANTES de esta (la racha que venía).</summary>
        public readonly int PreviousStrikeNightStreak;
        public readonly float Sales;
        public readonly float Tips;
        public readonly int BestStreak;

        public NightReport(int night, int nightsPlayedInRun, bool endedEarlyByPlayer, bool endedByStrikes, int strikes,
                           int previousStrikeNightStreak, float sales, float tips, int bestStreak)
        {
            Night = night;
            NightsPlayedInRun = nightsPlayedInRun;
            EndedEarlyByPlayer = endedEarlyByPlayer;
            EndedByStrikes = endedByStrikes;
            Strikes = strikes;
            PreviousStrikeNightStreak = previousStrikeNightStreak;
            Sales = sales;
            Tips = tips;
            BestStreak = bestStreak;
        }

        /// <summary>La noche cuenta como fallida para la racha de la run.</summary>
        public bool Failed => EndedEarlyByPlayer || EndedByStrikes;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        // Vista única: la parrilla siempre está a la vista y siempre cocinando.
        if (grillSystem != null)
            grillSystem.SetMeatVisualsVisible(true);

        customerSystem.OnNightEnded += EndNight;

        CoalConsumptionTracker tracker = CoalConsumptionTracker.Instance;

        if (tracker == null)
        {
            Debug.LogError(
                "[GameManager] No se encontró CoalConsumptionTracker al comenzar la partida."
            );

            UIManager.Instance?.SetActualDay(1);
        }
        else
        {
            UIManager.Instance?.SetActualDay(tracker.CurrentNight);
        }
    }

    /// <summary>
    /// Traduce las acciones de <see cref="InputManager"/> a comandos de la partida. Acá no hay
    /// teclas ni botones: los bindings (teclado y gamepad) viven en GameControls.inputactions.
    /// </summary>
    private void Update()
    {
        // Día terminado: durante el fundido no se abre la pausa ni se toca nada de la partida.
        if (IsNightEnding)
            return;

        // Un diálogo con pausa propia (GamePause.SetDialogPaused) manda: mientras está abierto, la pausa no abre el menú.
        // Con Opciones abierto (dentro de la pausa), Esc es Back: cierra las opciones y no despausa.
        if (InputManager.WasPressed(GameAction.Pause) && !GamePause.IsDialogPaused && !OptionsMenuPanel.AnyOpen)
        {
            if (UIManager.Instance != null)
            {
                if (UIManager.Instance.IsPaused)
                    UIManager.Instance.UnPauseGame();
                else
                    UIManager.Instance.PauseGame();
            }
        }

        if (GamePause.IsPaused)
            return;

        // ── Paneles laterales ──
        if (InputManager.WasPressed(GameAction.ToggleStockPanel) && StockPanelController.Instance != null)
        {
            StockPanelController.Instance.Toggle();
        }

        if (InputManager.WasPressed(GameAction.ToggleToppingsPanel) && ToppingsPanelController.Instance != null)
            ToppingsPanelController.Instance.Toggle();

        // ── Parrilla ──
        if (InputManager.WasPressed(GameAction.ToggleGrillLayer))
            TryToggleGrillLayer();

        if (InputManager.WasPressed(GameAction.CleanAshes))
            CleanAshes();

        // ── Armado y entrega (todo dentro de la vista Parrilla) ──
        // LT es también Rotate: con una pieza en la mano (botón principal apretado) gira la pieza y no toca el plato.
        if (InputManager.WasPressed(GameAction.ClearPlate) && !InputManager.PrimaryHeld)
        {
            if (!buildStationSystem.IsEmpty)
                GamepadHaptics.Play(HapticEvent.PlateCleared);

            ClearBuildAssembly();
            if (meatTransferBuffer != null) meatTransferBuffer.ClearPlateMeatVisuals();
            BuildFoodDropZone.ClearActivePlateVisuals();
            ToppingDraggable.ClearAllSplatters();
            Debug.Log("[Plato] Plato limpiado.");
            TutorialSignals.Raise(TutorialSignal.PlateCleared);
        }
    }

    /// <summary>
    /// Informa que el corte pedido por <paramref name="targetCustomer"/> falta y le cambia el pedido
    /// por otro corte con stock (propina anulada). Lo dispara el click derecho (X / □) sobre la
    /// burbuja del cliente (<see cref="CustomerView"/>). False si el cliente no admite el cambio.
    /// </summary>
    public bool TryChangeOrderForMissingCut(Customer targetCustomer)
    {
        if (!GameSession.AllowMissingCutOrderChange || GamePause.IsPaused) return false;

        Order order = targetCustomer?.order;
        if (targetCustomer == null || targetCustomer.IsInFeedback || order?.PrimaryCut == null)
            return false;

        MeatCutSO missingCut = order.PrimaryCut;

        if (foodAvailabilityService != null)
            foodAvailabilityService.InformMissingCut(missingCut);
        else
            CoolerSystem.Instance?.InformMissingItem(missingCut);

        Debug.Log("[Plato] Corte faltante informado: " + missingCut.cutName);

        MeatCutSO substituteCut = FindSubstituteCut(missingCut);

        if (substituteCut != null)
        {
            customerSystem.TriggerMissingCutChange(targetCustomer, substituteCut);
            DeliveryFeedbackText.Instance?.Show(Loc.Format("delivery.missing_cut.changed", substituteCut.cutName));
            GamepadHaptics.Play(HapticEvent.OrderChanged);
        }
        else
        {
            DeliveryFeedbackText.Instance?.Show(Loc.Get("delivery.missing_cut.none"));
            GamepadHaptics.Play(HapticEvent.ActionRefused);
        }

        TutorialSignals.Raise(TutorialSignal.MissingCutUsed, cut: missingCut);
        return true;
    }

    /// <summary>
    /// Corte que se le puede ofrecer al cliente en lugar de <paramref name="missingCut"/>. Primero lo que
    /// el jugador ya tiene a mano: carne en la parrilla y después en el plato (sin quemar, que no se
    /// puede entregar). Recién después, lo que queda en la heladera. Null si no hay nada.
    /// </summary>
    private MeatCutSO FindSubstituteCut(MeatCutSO missingCut)
    {
        if (grillSystem != null && grillSystem.slots != null)
        {
            for (int i = 0; i < grillSystem.slots.Count; i++)
            {
                GridSlot slot = grillSystem.slots[i];
                Meat meat = slot != null ? slot.currentMeat : null;
                if (meat != null && meat.cut != null && meat.cut != missingCut && !meat.IsAnySideBurned)
                    return meat.cut;
            }
        }

        if (buildStationSystem != null)
        {
            var cuts = buildStationSystem.AssembledCuts;
            var sides = buildStationSystem.AssembledCutSideStates;
            for (int i = 0; i < cuts.Count; i++)
            {
                bool burned = i < sides.Count && sides[i].IsBurned;
                if (cuts[i] != null && cuts[i] != missingCut && !burned)
                    return cuts[i];
            }
        }

        if (foodAvailabilityService != null)
        {
            var available = foodAvailabilityService.GetAvailableCuts();
            for (int i = 0; i < available.Count; i++)
            {
                if (available[i] != missingCut)
                    return available[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Cambia la capa de la parrilla (carne ↔ carbón) por teclado o gamepad.
    /// Espejo exacto del botón de la escena: delega en el mismo GrillLayerToggle.Toggle(),
    /// así que sprite del botón y la señal GrillLayerChanged del tutorial se mantienen sincronizados.
    /// Funciona también con una pieza en la mano (carbón o carne): si se agarró en la capa
    /// equivocada, se cambia sin soltarla. Los drags no cachean la capa: el preview de hover se
    /// recalcula cada frame y GridSlot.CanPlaceItem la consulta recién al soltar.
    /// </summary>
    private void TryToggleGrillLayer()
    {
        if (grillLayerToggle == null)
        {
            Debug.LogWarning("[GameManager] No hay GrillLayerToggle asignado: no se puede cambiar de capa con la acción ToggleGrillLayer.");
            return;
        }

        grillLayerToggle.Toggle();
    }

    private void ClearBuildAssembly() => buildStationSystem.ClearAssembly();

    // R: toda la parrilla. El click derecho sobre una pila limpia solo esa (Coal.OnWorldPointerOver).
    // Destroy es diferido: ActiveCoals no cambia mientras se recorre.
    private void CleanAshes() => Coal.NotifyAshesCleaned(Coal.DiscardAshesIn(Coal.ActiveCoals));

    /// <summary>
    /// Resultado de evaluar el plato armado contra un cliente. Lo produce
    /// <see cref="EvaluateDelivery"/> sin tocar nada: sirve tanto para el preview de la burbuja
    /// mientras se arrastra el plato como para la entrega real.
    /// </summary>
    public struct DeliveryEvaluation
    {
        public bool accepted;
        /// <summary>Mensaje para el jugador cuando <c>accepted == false</c>.</summary>
        public string rejectReason;
        /// <summary>Versión corta de <c>rejectReason</c> para la burbuja de hover.</summary>
        public string rejectShort;
        /// <summary>
        /// El rechazo lo decide el cliente (corte equivocado o plato que no le sirve), no el
        /// estado del mostrador: dispara su reacción (sacudón, tinte y sonido).
        /// </summary>
        public bool rejectedByCustomer;

        /// <summary>
        /// La entrega tiene cortes Crudos o Quemados: se acepta igual (<c>accepted == true</c>),
        /// pero no paga nada, suma un strike y el cliente se va enojado, exactamente como el
        /// que se va sin ser atendido. <c>validation</c> trae los índices afectados.
        /// </summary>
        public bool causesStrike;
        /// <summary>
        /// Detalle de los cortes mal cocidos. No se muestra en pantalla: lo que ve el jugador
        /// es la reacción del cliente en su burbuja. Va al log de la consola.
        /// </summary>
        public string strikeReason;
        /// <summary>Versión corta de <c>strikeReason</c> para la burbuja de hover.</summary>
        public string strikeShort;
        public CookingDeliveryEvaluator.DeliveryValidation validation;

        public float payment;
        public float tip;
        /// <summary>Peor desfase de toda la entrega: cocción de cada corte y extras (toppings/guarniciones/pan).</summary>
        public int worstOffset;
        public CustomerFeedbackState feedbackState;

        /// <summary>
        /// Toppings y guarniciones faltantes/sobrantes y pan de más, medidos en la misma escala de desfase
        /// que la cocción. <c>extrasNote</c> lo resume para el jugador; null si no hay errores.
        /// </summary>
        public CookingDeliveryEvaluator.ExtrasResult extras;
        public string extrasNote;

        /// <summary>Por qué la propina salió reducida o con bonus de racha; null si no hay nada que contar.</summary>
        public string tipNote;
        /// <summary>Nivel de la propina, para el popup y el sonido.</summary>
        public TipTier tipTier;

        /// <summary>
        /// Desfase por corte del plato, alineado con <c>BuildStationSystem.AssembledCuts</c>:
        /// 0 exacto, 1 aceptable, >=2 mitad de precio; <see cref="CutBlocked"/> si ese corte
        /// arruina la entrega (crudo/quemado) o si el corte es el equivocado. Null cuando la
        /// evaluación no llegó a mirar los cortes (cliente inválido, plato vacío, falta pan...).
        /// </summary>
        public int[] cutOffsets;

        /// <summary>
        /// Lo que cobra cada corte del plato (sin propina), alineado con <c>cutOffsets</c>. Suma
        /// <c>payment</c>; los crudos/quemados van en 0. Lo usa el ticket de la tienda (<see cref="DayStats"/>).
        /// </summary>
        public float[] cutPayments;

        /// <summary>Corte que no sirve: el equivocado, o uno crudo/quemado que cuesta el strike.</summary>
        public const int CutBlocked = -1;
    }

    /// <summary>
    /// Evalúa la entrega del plato armado al cliente sin efectos secundarios (no muestra
    /// mensajes, no cobra, no limpia el plato). Aplica exactamente las mismas reglas que
    /// <see cref="TryDeliverToCustomer"/>, que es su único consumidor con efectos.
    /// </summary>
    public DeliveryEvaluation EvaluateDelivery(Customer customer)
    {
        var result = new DeliveryEvaluation();

        if (customer == null || customer.IsInFeedback)
        {
            result.rejectReason = Loc.Get("delivery.reject.no_customer");
            result.rejectShort = Loc.Get("delivery.reject.no_customer.short");
            return result;
        }

        if (buildStationSystem == null || !buildStationSystem.HasAnyCut)
        {
            result.rejectReason = Loc.Get("delivery.reject.empty");
            result.rejectShort = Loc.Get("delivery.reject.empty.short");
            return result;
        }

        MeatCutSO assembled = buildStationSystem.AssembledCuts[0];

        if (assembled != customer.order.PrimaryCut)
        {
            result.rejectReason = Loc.Format("delivery.reject.wrong_cut",
                customer.order.PrimaryCut != null ? customer.order.PrimaryCut.cutName : Loc.Get("delivery.reject.other_cut"));
            result.rejectShort = Loc.Get("delivery.reject.wrong_cut.short");
            result.rejectedByCustomer = true;

            // Todos los cortes en rojo: ninguno le sirve a este cliente.
            result.cutOffsets = new int[buildStationSystem.AssembledCuts.Count];
            for (int i = 0; i < result.cutOffsets.Length; i++)
                result.cutOffsets[i] = DeliveryEvaluation.CutBlocked;
            return result;
        }

        string reason;

        bool valid = customer.order.IsSandwich
            ? buildStationSystem.TryBuildSandwich(out reason) != null
            : buildStationSystem.TryBuildPlatedDish(out reason) != null;

        if (!valid)
        {
            result.rejectReason = reason;
            result.rejectShort = reason;
            result.rejectedByCustomer = true;
            return result;
        }

        // ── Validación de cocción: Crudo/Quemado no impiden entregar, pero cuestan un strike ──
        var cuts = buildStationSystem.AssembledCuts;
        var sideStates = buildStationSystem.AssembledCutSideStates;
        result.validation = CookingDeliveryEvaluator.Validate(sideStates);

        // ── Evaluación económica por corte: peor desfase de ambas caras ──
        // Se calcula aunque la entrega vaya a costar un strike: el preview del arrastre tiñe
        // cada corte por su desfase, y los crudos/quemados van en rojo.
        bool isSandwich = customer.order.IsSandwich;
        result.cutOffsets = new int[cuts.Count];
        result.cutPayments = new float[cuts.Count];

        // Parte del pago que todavía cobra precio completo: es la única que los extras pueden
        // recortar. Lo que ya se recortó por cocción (desfase >= 2) no se vuelve a partir.
        float unreducedPayment = 0f;

        for (int i = 0; i < cuts.Count; i++)
        {
            MeatCutSO cut = cuts[i];
            if (cut == null) continue;

            if (result.validation.rawIndices.Contains(i) || result.validation.burnedIndices.Contains(i))
            {
                result.cutOffsets[i] = DeliveryEvaluation.CutBlocked;
                continue;
            }

            float basePrice = isSandwich ? cut.sellPriceSandwich : cut.sellPricePlate;
            MeatStates requested = customer.order.GetRequestedState(i < customer.order.requestedStates.Count ? i : 0);

            var cutResult = CookingDeliveryEvaluator.EvaluateCut(sideStates[i].sideA, sideStates[i].sideB, requested, basePrice);
            result.cutOffsets[i] = cutResult.worstOffset;
            result.cutPayments[i] = cutResult.price;
            result.payment += cutResult.price;
            if (cutResult.worstOffset < 2)
                unreducedPayment += cutResult.price;
            if (cutResult.worstOffset > result.worstOffset)
                result.worstOffset = cutResult.worstOffset;
        }

        // ── Extras: toppings/guarniciones faltantes o sobrantes y pan de más, misma escala que la cocción ──
        // Cada error suma 1 de desfase: uno solo cuesta la propina, dos o más parten el precio.
        result.extras = CookingDeliveryEvaluator.EvaluateExtras(
            customer.order.toppings,
            buildStationSystem.AssembledToppings,
            customer.order.sides,
            buildStationSystem.AssembledSides,
            isSandwich,
            buildStationSystem.HasBread);
        result.extrasNote = CookingDeliveryEvaluator.BuildExtrasMessage(result.extras);

        if (result.extras.offset > result.worstOffset)
            result.worstOffset = result.extras.offset;

        if (result.extras.offset >= 2)
        {
            float reduced = CookingDeliveryEvaluator.ApplyReducedPrice(unreducedPayment);
            result.payment = (result.payment - unreducedPayment) + reduced;

            // El recorte se reparte entre los cortes que cobraban completo, en proporción.
            if (unreducedPayment > 0f)
            {
                float factor = reduced / unreducedPayment;
                for (int i = 0; i < result.cutOffsets.Length; i++)
                    if (result.cutOffsets[i] >= 0 && result.cutOffsets[i] < 2)
                        result.cutPayments[i] *= factor;
            }
        }

        // ── Crudo/Quemado: la entrega se concreta, pero no paga y cuesta un strike ──
        // El plato se consume igual y el cliente se retira enojado, como el que no fue atendido.
        if (result.validation.CausesStrike)
        {
            result.causesStrike = true;
            result.strikeReason = BuildBadCookingMessageWithCuts(result.validation, cuts);
            result.strikeShort = result.validation.burnedCount > 0
                ? Loc.Get(result.validation.rawCount > 0 ? "delivery.strike.raw_and_burnt" : "cooking.burnt")
                : Loc.Get("cooking.raw");
            result.payment = 0f;
            System.Array.Clear(result.cutPayments, 0, result.cutPayments.Length);
            result.tip = 0f;
            result.worstOffset = 0;
            result.extrasNote = null;
            result.feedbackState = CustomerFeedbackState.EntregaCrudaOQuemada;
            result.accepted = true;
            return result;
        }

        // Propina y estado de satisfacción: reglas en TipRulesSO.
        float primaryBasePrice = cuts.Count > 0 && cuts[0] != null
            ? (isSandwich ? cuts[0].sellPriceSandwich : cuts[0].sellPricePlate)
            : result.payment;

        float tipMultiplier = catalog != null ? catalog.GetTipMultiplier() : 1f;

        var feedbackEval = CookingDeliveryEvaluator.EvaluateDeliveryFeedback(
            customer, primaryBasePrice, result.worstOffset, tipMultiplier, DayStats.PerfectStreak);

        result.tip = feedbackEval.tipAmount;
        result.tipNote = CookingDeliveryEvaluator.BuildTipMessage(feedbackEval, result.worstOffset, customer.IsTipAnulada);
        result.tipTier = feedbackEval.tier;
        result.feedbackState = feedbackEval.state;
        result.accepted = true;
        return result;
    }

    /// <summary>
    /// Tiñe los cortes del plato según <c>eval.cutOffsets</c> mientras el plato está sobre
    /// un cliente. Sin offsets (rechazo que no mira los cortes) no tiñe nada.
    /// </summary>
    public void ShowDeliveryPreviewOnPlate(DeliveryEvaluation eval)
    {
        if (eval.cutOffsets == null || eval.cutOffsets.Length == 0)
        {
            ClearDeliveryPreviewOnPlate();
            return;
        }

        var tints = new System.Collections.Generic.List<Color>(eval.cutOffsets.Length);
        for (int i = 0; i < eval.cutOffsets.Length; i++)
        {
            int offset = eval.cutOffsets[i];
            Color tint = offset == DeliveryEvaluation.CutBlocked ? previewBlockedTint
                       : offset == 0 ? previewExactTint
                       : offset == 1 ? previewOffByOneTint
                       : previewOffByTwoTint;
            tints.Add(tint);
        }

        if (meatTransferBuffer != null) meatTransferBuffer.SetPlateMeatTints(tints);
    }

    public void ClearDeliveryPreviewOnPlate()
    {
        if (meatTransferBuffer != null) meatTransferBuffer.ClearPlateMeatTints();
    }

    /// <summary>
    /// Detalle del strike por cocción con el nombre de los cortes afectados, para el log.
    /// En pantalla no aparece nada: el jugador se entera por la reacción del cliente.
    /// </summary>
    private string BuildBadCookingMessageWithCuts(
        CookingDeliveryEvaluator.DeliveryValidation validation,
        System.Collections.Generic.IReadOnlyList<MeatCutSO> cuts)
    {
        string message = CookingDeliveryEvaluator.BuildBadCookingMessage(validation.rawCount, validation.burnedCount);

        var sb = new System.Text.StringBuilder();
        AppendCutNames(sb, "Crudo", validation.rawIndices, cuts);
        AppendCutNames(sb, "Quemado", validation.burnedIndices, cuts);

        if (sb.Length > 0)
            message = sb.ToString() + "\n" + message;

        return message;
    }

    private static void AppendCutNames(
        System.Text.StringBuilder sb,
        string label,
        System.Collections.Generic.List<int> indices,
        System.Collections.Generic.IReadOnlyList<MeatCutSO> cuts)
    {
        if (indices == null || cuts == null) return;

        for (int i = 0; i < indices.Count; i++)
        {
            int index = indices[i];
            if (index < 0 || index >= cuts.Count || cuts[index] == null) continue;

            if (sb.Length > 0) sb.Append("  |  ");
            sb.Append(cuts[index].cutName).Append(": ").Append(label);
        }
    }

    /// <summary>
    /// Entrega el plato armado al cliente indicado. Es el único punto donde vive la lógica
    /// de entrega; la única entrada es el arrastre del plato con el mouse (PlateDeliveryDraggable).
    /// Devuelve true solo si la entrega se concretó y el plato quedó consumido; en cualquier
    /// rechazo devuelve false (el que arrastra usa eso para devolver el plato a su sitio).
    /// Ojo: una entrega con cortes crudos o quemados también devuelve true (el plato se consume),
    /// pero no cobra nada: suma un strike y el cliente se va enojado.
    /// </summary>
    public bool TryDeliverToCustomer(Customer customer)
    {
        // El resultado del día ya se cerró: durante el fundido el plato vuelve al mostrador.
        if (IsNightEnding) return false;

        DeliveryEvaluation eval = EvaluateDelivery(customer);

        if (!eval.accepted)
        {
            DeliveryFeedbackText.Instance?.Show(eval.rejectReason);
            Debug.Log("❌ " + eval.rejectReason.Replace('\n', ' '));

            if (eval.rejectedByCustomer)
            {
                customerSystem.GetViewForCustomer(customer)?.PlayRejectReaction();
                AudioManager.Instance?.PlayDeliveryRejected();
                GamepadHaptics.Play(HapticEvent.DeliveryRejected);
                TutorialSignals.Raise(TutorialSignal.DeliveryRejected);
            }
            return false;
        }

        // La entrega se acepta igual, pero el jugador tiene que saber por qué cobró menos
        // (o por qué la propina vino con bonus de racha).
        string note = string.IsNullOrEmpty(eval.extrasNote) ? eval.tipNote
                    : string.IsNullOrEmpty(eval.tipNote) ? eval.extrasNote
                    : eval.extrasNote + "\n" + eval.tipNote;
        if (!eval.causesStrike && !string.IsNullOrEmpty(note))
            DeliveryFeedbackText.Instance?.Show(note);

        // Ticket de la tienda: cada corte entregado, cobrado o no (crudo/quemado en $0).
        // Antes de limpiar el armado, que es de donde salen los cortes.
        DayStats.RegisterCutsDelivered(buildStationSystem.AssembledCuts, eval.cutPayments);

        ClearBuildAssembly();
        if (meatTransferBuffer != null) meatTransferBuffer.ClearPlateMeatVisuals();
        BuildFoodDropZone.ClearActivePlateVisuals();
        ToppingDraggable.ClearAllSplatters();

        // ── Crudo/Quemado: el plato se consume, no se cobra nada y el cliente se va asqueado
        // por el mismo camino que el que se queda sin paciencia (suma strike y SFX).
        // A propósito no hay mensaje en pantalla: quien avisa es la burbuja del cliente.
        if (eval.causesStrike)
        {
            Debug.Log("❌ Entrega cruda/quemada: +1 strike. " + eval.strikeReason.Replace('\n', ' '));

            customerSystem.TriggerBadCookingLeaveFeedback(
                customer, eval.validation.burnedCount > 0);
            GamepadHaptics.Play(HapticEvent.BadCookingDelivered);
            return true;
        }

        // Los popups se crean ANTES de sumar: así HudManager sabe que hay plata "en vuelo" y
        // recién actualiza el contador cuando aterriza. La propina va aparte, un instante después.
        CustomerView paidView = customerSystem.GetViewForCustomer(customer);
        if (paidView != null)
        {
            MoneyPopup.Spawn(paidView.transform.position, eval.payment);
            MoneyPopup.SpawnTip(paidView.transform.position, eval.tip, eval.tipTier);
        }

        PlayerWallet.Instance?.Add(eval.payment + eval.tip);
        bool perfect = eval.worstOffset == 0 && !customer.IsTipAnulada;
        DayStats.RegisterDelivery(eval.payment, eval.tip, perfect);

        DeliveryCompleted?.Invoke(new DeliveryReport(
            customer.order.PrimaryCut, customer.order.IsSandwich, eval.payment, eval.tip, eval.tipTier,
            perfect, DayStats.PerfectStreak, customerSystem.IsSpecialCustomer(customer)));

        // Un toque al entregar; la vibración fuerte llega con la plata al contador (HudManager).
        GamepadHaptics.Play(HapticEvent.DeliveryAccepted);

        // Iniciar feedback de entrega (4 segundos con slot ocupado)
        customerSystem.TriggerDeliveryFeedback(customer, eval.payment, eval.tip, eval.feedbackState);

        TutorialSignals.Raise(TutorialSignal.ProductDelivered);
        return true;
    }

    /// <summary>
    /// Cierra la jornada y pasa a la pantalla de resumen. Lo dispara
    /// <see cref="CustomerSystem.OnNightEnded"/> cuando se va el último cliente, o el botón
    /// de terminar el día del menú de pausa.
    /// </summary>
    public void EndNight() => EndNight(false);

    /// <summary>
    /// Cierre manual desde el menú de pausa. Cuenta como noche fallida para la racha de la
    /// run: terminar a mano es abandonar la jornada, no cerrarla bien.
    /// </summary>
    public void EndNightEarly() => EndNight(true);

    private void EndNight(bool endedEarlyByPlayer)
    {
        // Una sola vez por jornada: un segundo cierre (doble input en "Terminar día" durante el
        // fundido, o el último cliente yéndose justo ahí) sumaba otro día y otra noche a la racha.
        if (IsNightEnding)
            return;

        IsNightEnding = true;
        customerSystem.OnNightEnded -= EndNight;

        string closingHourLabel = DayClock.Instance != null ? DayClock.Instance.TimeLabel : string.Empty;
        DayClock.Instance?.StopDay();

        Debug.Log("[GameManager] Terminando la jornada.");

        if (GameSession.IsTimeAttack)
        {
            if (endedEarlyByPlayer)
                GameSession.MarkTimeAttackEndedEarly(closingHourLabel);

            bool endedByStrikesTa = StrikeSystem.LastNightEndedByStrikes || GameSession.TimeAttackFailedByStrikes;

            GameSession.RecordTimeAttackResultIfEligible(
                DayStats.ServedToday,
                DayStats.TotalIncomeToday,
                DayStats.BestStreak
            );

            NightFinished?.Invoke(new NightReport(
                1,
                1,
                endedEarlyByPlayer,
                endedByStrikesTa,
                StrikeSystem.Instance != null ? StrikeSystem.Instance.CurrentStrikes : 0,
                0,
                DayStats.SalesToday,
                DayStats.TipsToday,
                DayStats.BestStreak));

            SceneManagementUtils.LoadSceneByName("EndScene");
            return;
        }

        // Racha de la run: leer (sin consumir) el flag que dejó CustomerSystem.TryEndNight.
        // El flag lo sigue consumiendo StrikeEndPopup ya en EndScene.
        // Cerrar a mano desde la pausa o caer por strikes no cuenta para la victoria (la parada nueva se habilita igual).
        bool endedByStrikes = StrikeSystem.LastNightEndedByStrikes;
        bool failedNight = endedEarlyByPlayer || endedByStrikes;

        CoalConsumptionTracker tracker = CoalConsumptionTracker.Instance;

        if (tracker == null)
        {
            tracker = FindFirstObjectByType<CoalConsumptionTracker>();
        }

        if (tracker == null)
        {
            Debug.LogError(
                "[GameManager] No existe ningún CoalConsumptionTracker. " +
                "La jornada terminó, pero no se pudo registrar el progreso."
            );
        }
        else
        {
            int nightBefore = tracker.CurrentNight;

            tracker.RegisterDayCompleted(!failedNight);

            Debug.Log(
                "[GameManager] Día " + nightBefore +
                (failedNight ? " cerrado con fallo. " : " completado correctamente. ") +
                "Próximo día: " + tracker.CurrentNight
            );
        }

        int previousStrikeNightStreak = StrikeSystem.ConsecutiveStrikeNights;
        StrikeSystem.RegisterNightResult(failedNight);

        NightFinished?.Invoke(new NightReport(
            tracker != null ? tracker.CurrentNight - 1 : 1,
            tracker != null ? tracker.DaysPlayed : 1,
            endedEarlyByPlayer,
            endedByStrikes,
            StrikeSystem.Instance != null ? StrikeSystem.Instance.CurrentStrikes : 0,
            previousStrikeNightStreak,
            DayStats.SalesToday,
            DayStats.TipsToday,
            DayStats.BestStreak));

        SceneManagementUtils.LoadSceneByName("EndScene");
    }

    private void OnDestroy() => customerSystem.OnNightEnded -= EndNight;
}
