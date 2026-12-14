using UnityEngine;

/// <summary>
/// Bandada de pájaros que cruza el fondo de Bariloche cada tanto: pasa por delante de las montañas y por
/// detrás de los pinos. La espera entre una pasada y la siguiente es al azar, y en cada pasada también
/// cambian el lado de entrada, la cantidad, la altura, la velocidad y la forma de la V, para que no se
/// repita. Cada pájaro alterna aleteo y planeo a su propio ritmo, así nunca van sincronizados. El dibujo
/// mira a la derecha; para ir a la izquierda se espeja (flipX).
///
/// Va como hijo de la capa <c>Paisaje</c>, igual que <see cref="PenguinWalkers"/>: las posiciones están en
/// píxeles del dibujo del artista (lienzo 480x270, origen arriba a la izquierda) y se convierten a
/// unidades locales del padre, que tiene el pivote abajo al centro. Toma el tinte (hora del día) y el
/// material del SpriteRenderer del padre.
///
/// Los pájaros se crean una sola vez y se reusan. Corre con Time.deltaTime: la pausa
/// (<see cref="GamePause"/>) los frena.
/// </summary>
[DisallowMultipleComponent]
public class BirdFlock : MonoBehaviour
{
    [Header("Arte")]
    [Tooltip("Cuadros de un aleteo, en orden (Pajaro_Sheet.png, cuadros 0-6).")]
    [SerializeField] private Sprite[] flapFrames;
    [Tooltip("Cuadro de planeo (Pajaro_Sheet.png, cuadro 7).")]
    [SerializeField] private Sprite glideFrame;

    [Header("Cuándo pasan")]
    [Tooltip("Espera antes de la primera bandada, en segundos (mín, máx).")]
    [SerializeField] private Vector2 firstWait = new Vector2(3f, 15f);
    [Tooltip("Espera entre que sale una bandada y entra la siguiente, en segundos (mín, máx). Se sortea en cada pasada.")]
    [SerializeField] private Vector2 waitBetween = new Vector2(15f, 40f);

    [Header("Bandada")]
    [Tooltip("Cantidad de pájaros (mín, máx, ambos incluidos).")]
    [SerializeField] private Vector2Int flockSize = new Vector2Int(4, 8);
    [Tooltip("Velocidad, en píxeles por segundo (mín, máx).")]
    [SerializeField] private Vector2 speed = new Vector2(42f, 58f);
    [Tooltip("Fila del lienzo a la que entra el primero (mín, máx). Más chico = más alto; el HUD tapa hasta la 20.")]
    [SerializeField] private Vector2 entryRow = new Vector2(32f, 44f);
    [Tooltip("Cuánto sube o baja la bandada a lo largo del cruce, en píxeles (máximo para cada lado).")]
    [SerializeField] private float maxRowDrift = 6f;
    [Tooltip("Separación entre un pájaro y el siguiente del mismo brazo de la V, en píxeles (a lo largo, a lo alto).")]
    [SerializeField] private Vector2 spacing = new Vector2(14f, 4.5f);
    [Tooltip("Desprolijidad de la V: cuánto se corre cada pájaro de su lugar, en píxeles.")]
    [SerializeField] private float spacingJitter = 2f;

    [Header("Vuelo")]
    [Tooltip("Duración de cada cuadro del aleteo, en segundos (mín, máx). Se sortea por pájaro.")]
    [SerializeField] private Vector2 flapFrameDuration = new Vector2(0.085f, 0.105f);
    [Tooltip("Aleteos seguidos antes de planear (mín, máx, ambos incluidos).")]
    [SerializeField] private Vector2Int flapsInARow = new Vector2Int(3, 5);
    [Tooltip("Cuánto planea, en segundos (mín, máx).")]
    [SerializeField] private Vector2 glideTime = new Vector2(0.5f, 1.1f);
    [Tooltip("Cuánto sube y baja cada pájaro por su cuenta, en píxeles.")]
    [SerializeField] private float wobble = 1.4f;

    [Tooltip("Orden dentro de la capa respecto del paisaje (-2 = detrás de los pinos, delante de las montañas).")]
    [SerializeField] private int sortingOffset = -2;

    private const float CanvasWidth = 480f;
    private const float CanvasHeight = 270f;
    private const float OffscreenMargin = 10f;

    private class Bird
    {
        public SpriteRenderer renderer;
        public float behind;         // píxeles detrás del primero
        public float rowOffset;
        public float wobblePhase;
        public float wobbleSpeed;
        public float frameDuration;
        public int frame;
        public int flapsLeft;        // 0 = planeando
        public float timer;
    }

    private Bird[] birds;
    private SpriteRenderer tintSource;
    private float pixelsPerUnit = 25f;

    private float wait;
    private int flying;              // pájaros de la bandada actual; 0 = cielo vacío
    private int dir = 1;             // +1 derecha, -1 izquierda
    private float travelled;         // píxeles que recorrió el primero desde el borde por el que entró
    private float crossing;          // píxeles hasta que sale el último
    private float flockSpeed;
    private float startRow;
    private float rowDrift;

    private void Awake()
    {
        tintSource = transform.parent != null ? transform.parent.GetComponent<SpriteRenderer>() : null;
        if (flapFrames == null || flapFrames.Length == 0 || glideFrame == null)
        {
            Debug.LogWarning("[BirdFlock] '" + name + "' no tiene cuadros asignados.", this);
            enabled = false;
            return;
        }
        pixelsPerUnit = glideFrame.pixelsPerUnit;

        birds = new Bird[Mathf.Max(1, flockSize.y)];
        for (int i = 0; i < birds.Length; i++)
        {
            var go = new GameObject("Pajaro " + (i + 1));
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (tintSource != null)
            {
                sr.sharedMaterial = tintSource.sharedMaterial;
                sr.sortingLayerID = tintSource.sortingLayerID;
                sr.sortingOrder = tintSource.sortingOrder + sortingOffset;
            }
            sr.enabled = false;
            birds[i] = new Bird { renderer = sr };
        }

        wait = Random.Range(firstWait.x, firstWait.y);
    }

    // LateUpdate: el DayCycleBackground ya tiñó el paisaje en este mismo cuadro.
    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        if (flying == 0)
        {
            wait -= dt;
            if (wait > 0f)
                return;
            Launch();
        }

        travelled += flockSpeed * dt;
        if (travelled >= crossing)
        {
            Land();
            return;
        }

        Color tint = tintSource != null ? tintSource.color : Color.white;
        float row = startRow + rowDrift * (travelled / crossing);
        for (int i = 0; i < flying; i++)
        {
            Bird b = birds[i];
            Animate(b, dt);

            b.wobblePhase += b.wobbleSpeed * dt;
            float along = travelled - b.behind - OffscreenMargin;
            float x = dir > 0 ? along : CanvasWidth - along;
            float y = row + b.rowOffset + Mathf.Sin(b.wobblePhase) * wobble;

            // Píxel del lienzo → unidades locales del Paisaje (pivote abajo al centro).
            b.renderer.transform.localPosition = new Vector3(
                (x - CanvasWidth * 0.5f) / pixelsPerUnit,
                (CanvasHeight - y) / pixelsPerUnit, 0f);
            b.renderer.color = tint;
        }
    }

    /// <summary>Sortea una bandada nueva y la pone justo afuera del borde por el que entra.</summary>
    private void Launch()
    {
        flying = Mathf.Clamp(Random.Range(flockSize.x, flockSize.y + 1), 1, birds.Length);
        dir = Random.value < 0.5f ? 1 : -1;
        flockSpeed = Mathf.Max(1f, Random.Range(speed.x, speed.y));
        startRow = Random.Range(entryRow.x, entryRow.y);
        rowDrift = Random.Range(-maxRowDrift, maxRowDrift);
        travelled = 0f;

        int firstSide = Random.value < 0.5f ? 1 : -1;
        float last = 0f;
        for (int i = 0; i < flying; i++)
        {
            Bird b = birds[i];

            // 0 = punta de la V; después uno para cada brazo, cada vez más atrás.
            int rank = (i + 1) / 2;
            int side = i % 2 == 0 ? firstSide : -firstSide;
            b.behind = 0f;
            b.rowOffset = 0f;
            if (i > 0)
            {
                // El segundo brazo va un poco más atrás: la V queda despareja.
                float lag = i % 2 == 0 ? spacing.x * 0.3f : 0f;
                b.behind = Mathf.Max(0f, rank * spacing.x + lag + Random.Range(-spacingJitter, spacingJitter));
                b.rowOffset = side * rank * spacing.y + Random.Range(-spacingJitter, spacingJitter) * 0.5f;
            }
            last = Mathf.Max(last, b.behind);

            b.wobblePhase = Random.Range(0f, 2f * Mathf.PI);
            b.wobbleSpeed = Random.Range(1.6f, 2.3f);
            b.frameDuration = Mathf.Max(0.02f, Random.Range(flapFrameDuration.x, flapFrameDuration.y));
            StartFlapping(b);
            b.frame = Random.Range(0, flapFrames.Length);   // que no arranquen todos a la vez
            b.renderer.sprite = flapFrames[b.frame];
            b.renderer.flipX = dir < 0;
            b.renderer.enabled = true;
        }

        crossing = CanvasWidth + OffscreenMargin * 2f + last;
    }

    private void Land()
    {
        for (int i = 0; i < flying; i++)
            birds[i].renderer.enabled = false;

        flying = 0;
        wait = Random.Range(waitBetween.x, waitBetween.y);
    }

    private void StartFlapping(Bird b)
    {
        b.flapsLeft = Mathf.Max(1, Random.Range(flapsInARow.x, flapsInARow.y + 1));
        b.frame = 0;
        b.timer = b.frameDuration;
    }

    private void Animate(Bird b, float dt)
    {
        b.timer -= dt;
        if (b.timer > 0f)
            return;

        // Tras un tirón de frames no se recupera lo perdido: si cada pájaro se pusiera al día y frenara
        // en el cuadro 0, quedarían todos sincronizados.
        float late = Mathf.Max(b.timer, -b.frameDuration);

        if (b.flapsLeft == 0)
        {
            StartFlapping(b);
        }
        else if (++b.frame < flapFrames.Length)
        {
            b.timer = late + b.frameDuration;
        }
        else
        {
            b.frame = 0;
            b.flapsLeft--;
            b.timer = b.flapsLeft > 0 ? late + b.frameDuration : Random.Range(glideTime.x, glideTime.y);
        }

        b.renderer.sprite = b.flapsLeft > 0 ? flapFrames[b.frame] : glideFrame;
    }
}
