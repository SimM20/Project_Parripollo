using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Patitos que flotan en el lago del fondo de Bariloche. En reposo recorren su secuencia de idle (flotan,
/// parpadean, se acicalan). Manteniendo el click sobre uno se lo agarra: sale del agua aleteando y sigue
/// al puntero. Al soltarlo, en cualquier parte de la pantalla, vuelve volando a su lugar en el agua; en
/// el camino se lo puede volver a agarrar. Solo es un juguete del fondo: soltarlo sobre la parrilla o un
/// cliente no hace nada.
///
/// Va como hijo de la capa <c>Paisaje</c>, igual que <see cref="PenguinWalkers"/>: las posiciones están en
/// píxeles del dibujo del artista (lienzo 480x270, origen arriba a la izquierda) y se convierten a
/// unidades locales del padre, que tiene el pivote abajo al centro. Toma el tinte (hora del día) y el
/// material del SpriteRenderer del padre.
///
/// No tienen collider a propósito: el juego tiene prioridad y solo reciben el click si no le toca a nada
/// más (<see cref="CanGrab"/>). Fuera del agua se dibujan en <see cref="airSortingLayer"/>, por delante del
/// juego y detrás de la UI.
///
/// Corre con Time.deltaTime: la pausa (<see cref="GamePause"/>) los frena, y si había uno en la mano lo
/// suelta. Corre antes que los modos de colocación, para verlos todavía activos en el frame del click que
/// los cierra.
/// </summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public class LakeDucks : MonoBehaviour
{
    [System.Serializable]
    private class DuckArt
    {
        public string name;
        [Tooltip("Centro del cuerpo flotando, en píxeles del lienzo. La línea de agua queda 3 filas más abajo.")]
        public Vector2 home;
        [Tooltip("En el agua mira a la izquierda (el dibujo mira a la derecha).")]
        public bool facesLeft;
        [Tooltip("Secuencia completa del reposo, en orden. Repite sprites a propósito.")]
        public Sprite[] idleFrames;
        [Tooltip("Aleteo con las patas colgando: agarrado y al aterrizar.")]
        public Sprite[] heldFrames;
        [Tooltip("Aleteo con el cuello estirado: volviendo al lago.")]
        public Sprite[] flyFrames;
    }

    [Header("Arte (Pato_Sheet.png)")]
    [SerializeField] private DuckArt[] ducks;
    [Tooltip("Salpicado al salir del agua y al volver a entrar.")]
    [SerializeField] private Sprite[] splashFrames;
    [Tooltip("Duración de cada cuadro, en segundos.")]
    [Min(0.02f)] [SerializeField] private float idleFrameDuration = 0.13f;
    [Min(0.02f)] [SerializeField] private float heldFrameDuration = 0.065f;
    [Min(0.02f)] [SerializeField] private float flyFrameDuration = 0.085f;
    [Min(0.02f)] [SerializeField] private float splashFrameDuration = 0.11f;

    [Header("Agarrar")]
    [Tooltip("Media zona de click alrededor del centro del cuerpo, en píxeles del lienzo.")]
    [SerializeField] private Vector2 grabHalfSize = new Vector2(10f, 9f);
    [Tooltip("Qué tan pegado sigue al puntero: más alto = menos retraso.")]
    [SerializeField] private float followSharpness = 18f;

    [Header("Vuelta al lago")]
    [Tooltip("Velocidad media de vuelo, en píxeles por segundo.")]
    [Min(1f)] [SerializeField] private float flySpeed = 95f;
    [Tooltip("Duración del vuelo, en segundos (mín, máx).")]
    [SerializeField] private Vector2 flyTime = new Vector2(0.45f, 3f);
    [Tooltip("Altura máxima del arco de vuelo, en píxeles.")]
    [SerializeField] private float maxLift = 26f;

    [Header("Orden de dibujo")]
    [Tooltip("En el agua: orden respecto del paisaje (0 = delante del lago, detrás del tránsito).")]
    [SerializeField] private int waterSortingOffset = 0;
    [Tooltip("Capa en el aire: por delante de todo el juego.")]
    [SerializeField] private string airSortingLayer = "MeatBubbleOverlay";
    [SerializeField] private int airSortingOrder = 200;

    private const float CanvasWidth = 480f;
    private const float CanvasHeight = 270f;
    private const float CanvasMargin = 8f;
    private const float LandingStart = 0.85f;      // último tramo del vuelo: baja las patas
    private const float TurnPixels = 1.5f;         // movimiento del puntero que lo da vuelta

    private enum State { Water, Held, Fly }

    private class Duck
    {
        public DuckArt art;
        public SpriteRenderer renderer;
        public SpriteRenderer splash;
        public State state;
        public Vector2 position;                   // centro del cuerpo, en píxeles del lienzo
        public bool left;
        public float timer;
        public float splashTimer = float.MaxValue;
        public Vector2 flyFrom;
        public float flyDuration;
        public float flyLift;
    }

    private Duck[] flock;
    private Duck held;
    private Vector2 grabOffset;
    private float turnAnchorX;
    private float idleClock;
    private float pixelsPerUnit = 25f;
    private int airSortingLayerId;
    private SpriteRenderer tintSource;

    private void Awake()
    {
        tintSource = transform.parent != null ? transform.parent.GetComponent<SpriteRenderer>() : null;
        if (tintSource == null || !HasArt())
        {
            Debug.LogWarning("[LakeDucks] '" + name + "' no tiene cuadros asignados o no es hijo del Paisaje.", this);
            enabled = false;
            return;
        }
        pixelsPerUnit = ducks[0].idleFrames[0].pixelsPerUnit;
        airSortingLayerId = SortingLayer.NameToID(airSortingLayer);

        flock = new Duck[ducks.Length];
        for (int i = 0; i < ducks.Length; i++)
        {
            DuckArt art = ducks[i];
            var duck = new Duck
            {
                art = art,
                renderer = CreateRenderer(art.name, waterSortingOffset),
                splash = CreateRenderer(art.name + " Salpicado", waterSortingOffset + 1),
                position = art.home,
                left = art.facesLeft,
            };
            duck.splash.transform.localPosition = ToLocal(art.home);
            duck.splash.enabled = false;
            flock[i] = duck;
            Apply(duck);
        }
    }

    private void OnEnable() => GamePause.OnPaused += Release;

    private void OnDisable()
    {
        GamePause.OnPaused -= Release;
        Release();
    }

    private bool HasArt()
    {
        if (ducks == null || ducks.Length == 0 || !HasFrames(splashFrames))
            return false;
        foreach (DuckArt art in ducks)
        {
            if (!HasFrames(art.idleFrames) || !HasFrames(art.heldFrames) || !HasFrames(art.flyFrames))
                return false;
        }
        return true;
    }

    private static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0;

    private SpriteRenderer CreateRenderer(string objectName, int sortingOffset)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = tintSource.sharedMaterial;
        sr.sortingLayerID = tintSource.sortingLayerID;
        sr.sortingOrder = tintSource.sortingOrder + sortingOffset;
        return sr;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        if (held != null && !InputManager.PrimaryHeld)
            Release();
        else if (held == null && InputManager.PrimaryPressed && CanGrab() && TryGetPointer(out Vector2 point))
            TryGrab(point);

        idleClock = Mathf.Repeat(idleClock + dt, idleFrameDuration * ducks[0].idleFrames.Length);

        foreach (Duck duck in flock)
        {
            duck.timer += dt;
            duck.splashTimer += dt;

            if (duck.state == State.Held)
                FollowPointer(duck, dt);
            else if (duck.state == State.Fly)
                FlyHome(duck);
        }
    }

    // LateUpdate: el DayCycleBackground ya tiñó el paisaje en este mismo cuadro.
    private void LateUpdate()
    {
        foreach (Duck duck in flock)
            Apply(duck);
    }

    // ── Agarrar y soltar ──

    /// <summary>El juego tiene prioridad: nada de UI, colliders ni modos de colocación bajo el puntero.</summary>
    private static bool CanGrab()
    {
        return !GamePause.IsPaused
            && !StockPlacementMode.IsActive
            && InputManager.HoveredObject == null
            && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
    }

    /// <summary>Puntero en píxeles del lienzo (y hacia abajo).</summary>
    private bool TryGetPointer(out Vector2 canvasPoint)
    {
        canvasPoint = default;
        if (!MouseCursorView.TryGetPointerOnPlane(transform.position.z, out Vector3 world))
            return false;

        Vector3 local = transform.InverseTransformPoint(world);
        canvasPoint = new Vector2(local.x * pixelsPerUnit + CanvasWidth * 0.5f, CanvasHeight - local.y * pixelsPerUnit);
        return true;
    }

    /// <summary>Agarra el pato más cercano bajo el punto, esté en el agua o volando.</summary>
    private void TryGrab(Vector2 point)
    {
        Duck best = null;
        float bestDistance = float.MaxValue;
        foreach (Duck duck in flock)
        {
            float dx = Mathf.Abs(point.x - duck.position.x);
            float dy = Mathf.Abs(point.y - duck.position.y);
            if (dx > grabHalfSize.x || dy > grabHalfSize.y || dx + dy >= bestDistance)
                continue;
            best = duck;
            bestDistance = dx + dy;
        }
        if (best == null)
            return;

        if (best.state == State.Water)
            best.splashTimer = 0f;
        held = best;
        grabOffset = best.position - point;
        turnAnchorX = point.x;
        SetState(best, State.Held);
    }

    private void FollowPointer(Duck duck, float dt)
    {
        if (!TryGetPointer(out Vector2 point))
            return;

        if (Mathf.Abs(point.x - turnAnchorX) > TurnPixels)
        {
            duck.left = point.x < turnAnchorX;
            turnAnchorX = point.x;
        }

        Vector2 target = point + grabOffset;
        target.x = Mathf.Clamp(target.x, CanvasMargin, CanvasWidth - CanvasMargin);
        target.y = Mathf.Clamp(target.y, CanvasMargin, CanvasHeight - CanvasMargin);
        duck.position = Vector2.Lerp(duck.position, target, 1f - Mathf.Exp(-followSharpness * dt));
    }

    /// <summary>Suelta el pato que está en la mano (si hay): sale volando a su lugar.</summary>
    private void Release()
    {
        if (held == null)
            return;

        Duck duck = held;
        held = null;

        float distance = Vector2.Distance(duck.position, duck.art.home);
        duck.flyFrom = duck.position;
        duck.flyDuration = Mathf.Clamp(distance / flySpeed, Mathf.Max(0.05f, flyTime.x), flyTime.y);
        duck.flyLift = Mathf.Min(maxLift, 6f + distance * 0.14f);
        if (Mathf.Abs(duck.art.home.x - duck.position.x) > 3f)
            duck.left = duck.art.home.x < duck.position.x;
        SetState(duck, State.Fly);
    }

    private void FlyHome(Duck duck)
    {
        float t = Mathf.Clamp01(duck.timer / duck.flyDuration);
        if (t >= 1f)
        {
            duck.position = duck.art.home;
            duck.left = duck.art.facesLeft;
            duck.splashTimer = 0f;
            SetState(duck, State.Water);
            return;
        }

        Vector2 position = Vector2.Lerp(duck.flyFrom, duck.art.home, Mathf.SmoothStep(0f, 1f, t));
        position.y = Mathf.Max(CanvasMargin, position.y - Mathf.Sin(Mathf.PI * t) * duck.flyLift);
        duck.position = position;
    }

    private void SetState(Duck duck, State state)
    {
        duck.state = state;
        duck.timer = 0f;

        bool inWater = state == State.Water;
        duck.renderer.sortingLayerID = inWater ? tintSource.sortingLayerID : airSortingLayerId;
        duck.renderer.sortingOrder = inWater ? tintSource.sortingOrder + waterSortingOffset : airSortingOrder;
    }

    // ── Dibujo ──

    private void Apply(Duck duck)
    {
        Color tint = tintSource.color;
        duck.renderer.sprite = CurrentSprite(duck);
        duck.renderer.flipX = duck.left;
        duck.renderer.color = tint;
        duck.renderer.transform.localPosition = ToLocal(duck.position);

        int splashFrame = duck.splashTimer < splashFrameDuration * splashFrames.Length
            ? (int)(duck.splashTimer / splashFrameDuration)
            : splashFrames.Length;
        bool splashing = splashFrame < splashFrames.Length;
        duck.splash.enabled = splashing;
        if (splashing)
        {
            duck.splash.sprite = splashFrames[splashFrame];
            duck.splash.color = tint;
        }
    }

    private Sprite CurrentSprite(Duck duck)
    {
        switch (duck.state)
        {
            case State.Held:
                return Loop(duck.art.heldFrames, duck.timer, heldFrameDuration);
            case State.Fly:
                bool landing = duck.timer > duck.flyDuration * LandingStart;
                return Loop(landing ? duck.art.heldFrames : duck.art.flyFrames, duck.timer, flyFrameDuration);
            default:
                return Loop(duck.art.idleFrames, idleClock, idleFrameDuration);
        }
    }

    private static Sprite Loop(Sprite[] frames, float time, float frameDuration)
        => frames[(int)(time / frameDuration) % frames.Length];

    /// <summary>
    /// Píxel entero del lienzo → unidades locales del Paisaje (pivote abajo al centro). El pivote de los
    /// sprites es el centro del cuerpo, en el borde entre dos píxeles.
    /// </summary>
    private Vector3 ToLocal(Vector2 canvasPosition)
    {
        float x = Mathf.Round(canvasPosition.x);
        float y = Mathf.Round(canvasPosition.y);
        return new Vector3((x - CanvasWidth * 0.5f) / pixelsPerUnit, (CanvasHeight - y) / pixelsPerUnit, 0f);
    }
}
