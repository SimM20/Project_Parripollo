using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Pingüinos que pasean por la playa del fondo de Río Gallegos: van y vuelven entre las dos puntas de
/// la playa, alternando tramos caminando y pausas en idle con duraciones, velocidades y direcciones al
/// azar, así nunca van sincronizados. Nunca salen de la playa ni desaparecen. Si en su camino tienen a
/// otro pingüino demasiado cerca, frenan y en el próximo tramo salen para el otro lado. El dibujo mira
/// a la derecha; para ir a la izquierda se espeja (flipX).
///
/// Va como hijo de la capa <c>Paisaje</c>: las posiciones están en píxeles del dibujo del artista
/// (lienzo 480x270, origen arriba a la izquierda) y se convierten a unidades locales del padre, que
/// tiene el pivote abajo al centro. Así sigue al paisaje aunque otro encuadre lo mueva.
/// Toma el tinte (hora del día) y el material del SpriteRenderer del padre.
///
/// Con un click se caen de espaldas, quedan un rato en el piso y se levantan solos. No tienen collider
/// a propósito: solo reciben el click si no le toca a nada del juego (<see cref="CanClick"/>).
///
/// Corre con Time.deltaTime: la pausa (<see cref="GamePause"/>) los frena. Corre antes que los modos de
/// colocación, para verlos todavía activos en el frame del click que los cierra.
/// </summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public class PenguinWalkers : MonoBehaviour
{
    [Header("Arte")]
    [Tooltip("Cuadros del idle, en orden (Pinguino.png, cuadros 0-3).")]
    [SerializeField] private Sprite[] idleFrames;
    [Tooltip("Duración de cada cuadro del idle, en segundos (los del .ase: 0,6 / 0,35 / 0,8 / 0,12).")]
    [SerializeField] private float[] idleDurations = { 0.6f, 0.35f, 0.8f, 0.12f };
    [Tooltip("Cuadros de la caminata, en orden (Pinguino.png, cuadros 4-7).")]
    [SerializeField] private Sprite[] walkFrames;
    [Tooltip("Duración de cada cuadro de la caminata, en segundos (0,13 en el .ase).")]
    [SerializeField] private float walkFrameDuration = 0.13f;
    [Tooltip("Caída de espaldas (Pinguino_Caida_Sheet.png, cuadros 0-2).")]
    [SerializeField] private Sprite[] fallFrames;
    [SerializeField] private float fallFrameDuration = 0.1f;
    [Tooltip("Tirado en el piso, en loop (Pinguino_Caida_Sheet.png, cuadros 3-4).")]
    [SerializeField] private Sprite[] downFrames;
    [SerializeField] private float downFrameDuration = 0.2f;
    [Tooltip("Se levanta (Pinguino_Caida_Sheet.png, cuadros 5-6).")]
    [SerializeField] private Sprite[] getUpFrames;
    [SerializeField] private float getUpFrameDuration = 0.2f;

    [Header("Playa (píxeles del lienzo 480x270)")]
    [Tooltip("X mínima del centro de un pingüino (punta izquierda de la playa).")]
    [SerializeField] private float minX = 266f;
    [Tooltip("X máxima del centro de un pingüino (desde x ≈ 451 el panel lateral del juego los tapa: a propósito, parece que se meten detrás).")]
    [SerializeField] private float maxX = 462f;
    [Tooltip("Fila de los pies (la última fila pintada del pingüino). La baranda empieza en la 80.")]
    [SerializeField] private int feetRow = 77;
    [Tooltip("Cada pingüino pisa una fila entre feetRow y feetRow + este valor, para que no queden en fila india.")]
    [SerializeField] private int feetRowJitter = 1;
    [Tooltip("Posiciones X al arrancar la escena (las del dibujo de referencia). Su cantidad = cantidad de pingüinos.")]
    [SerializeField] private float[] startX = { 290f, 330f, 370f, 405f, 438f };

    [Header("Comportamiento")]
    [Tooltip("Velocidad caminando, en píxeles por segundo (mín, máx).")]
    [SerializeField] private Vector2 walkSpeed = new Vector2(6f, 9f);
    [Tooltip("Cuánto camina antes de frenar, en segundos (mín, máx).")]
    [SerializeField] private Vector2 walkTime = new Vector2(1.5f, 5f);
    [Tooltip("Cuánto se queda quieto, en segundos (mín, máx).")]
    [SerializeField] private Vector2 idleTime = new Vector2(1.2f, 5f);
    [Tooltip("Probabilidad de darse vuelta al arrancar un tramo (si no, sigue para el mismo lado).")]
    [Range(0f, 1f)]
    [SerializeField] private float turnChance = 0.4f;
    [Tooltip("Distancia mínima al pingüino que tiene adelante, en píxeles.")]
    [SerializeField] private float minGap = 13f;
    [Tooltip("Orden dentro de la capa respecto del paisaje (+1 = delante del dibujo, detrás del tránsito).")]
    [SerializeField] private int sortingOffset = 1;

    [Header("Click")]
    [Tooltip("Margen extra alrededor del pingüino para acertarle, en píxeles del lienzo.")]
    [SerializeField] private float clickPadding = 2f;
    [Tooltip("Cuánto queda tirado antes de levantarse, en segundos (mín, máx).")]
    [SerializeField] private Vector2 downTime = new Vector2(1.2f, 2f);

    private const float CanvasWidth = 480f;
    private const float CanvasHeight = 270f;

    private enum State { Idle, Walk, Fall, Down, GetUp }

    private class Penguin
    {
        public SpriteRenderer renderer;
        public float x;
        public int row;
        public int dir = 1;          // +1 derecha, -1 izquierda
        public float speed;
        public State state;
        public bool blocked;         // frenó por tener a otro adelante: el próximo tramo va al revés
        public float stateTimer;
        public int frame;
        public float frameTimer;

        public bool OnFeet => state == State.Idle || state == State.Walk;
    }

    private readonly List<Penguin> penguins = new List<Penguin>();
    private SpriteRenderer tintSource;
    private float pixelsPerUnit = 25f;
    private bool canFall;

    private void Awake()
    {
        tintSource = transform.parent != null ? transform.parent.GetComponent<SpriteRenderer>() : null;
        if (idleFrames == null || idleFrames.Length == 0 || walkFrames == null || walkFrames.Length == 0)
        {
            Debug.LogWarning("[PenguinWalkers] '" + name + "' no tiene cuadros asignados.", this);
            enabled = false;
            return;
        }
        pixelsPerUnit = idleFrames[0].pixelsPerUnit;
        canFall = HasFrames(fallFrames) && HasFrames(downFrames) && HasFrames(getUpFrames);

        for (int i = 0; i < startX.Length; i++)
        {
            var go = new GameObject("Pinguino " + (i + 1));
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (tintSource != null)
            {
                sr.sharedMaterial = tintSource.sharedMaterial;
                sr.sortingLayerID = tintSource.sortingLayerID;
                sr.sortingOrder = tintSource.sortingOrder + sortingOffset;
            }

            var p = new Penguin
            {
                renderer = sr,
                x = Mathf.Clamp(startX[i], minX, maxX),
                row = feetRow + Random.Range(0, feetRowJitter + 1),
                dir = Random.value < 0.5f ? 1 : -1,
            };
            StartState(p, Random.value < 0.5f);
            p.stateTimer *= Random.value;              // que no arranquen todos a la vez
            p.frame = Random.Range(0, idleFrames.Length);
            penguins.Add(p);
        }
        Apply();
    }

    private static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0;

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        HandleClick();

        foreach (Penguin p in penguins)
        {
            if (!p.OnFeet)
            {
                UpdateFall(p, dt);
                continue;
            }

            p.stateTimer -= dt;
            if (p.stateTimer <= 0f)
                StartState(p, p.state != State.Walk);

            if (p.state == State.Walk)
            {
                float nx = p.x + p.dir * p.speed * dt;

                if (nx <= minX || nx >= maxX)
                {
                    // Llegó a la punta de la playa: frena y después vuelve.
                    p.x = Mathf.Clamp(nx, minX, maxX);
                    p.blocked = true;
                    StartState(p, false);
                }
                else if (SomeoneAhead(p, nx))
                {
                    p.blocked = true;
                    StartState(p, false);
                }
                else
                {
                    p.x = nx;
                }
            }

            Animate(p, dt);
        }

        Apply();
    }

    // ── Click y caída ──

    private void HandleClick()
    {
        if (!InputManager.PrimaryPressed || !CanClick() || !TryGetPointer(out Vector2 point))
            return;

        Penguin p = FindAt(point);
        if (p != null)
            SetFallState(p, State.Fall);
    }

    /// <summary>El juego tiene prioridad: nada de UI, colliders ni modos de colocación bajo el puntero.</summary>
    private bool CanClick()
    {
        return canFall
            && !GamePause.IsPaused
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

    /// <summary>El pingüino parado más cercano bajo el punto (los que ya están en el piso no cuentan).</summary>
    private Penguin FindAt(Vector2 point)
    {
        const float HalfWidth = 5f;
        const float Height = 12f;

        Penguin best = null;
        float bestDistance = HalfWidth + clickPadding;
        foreach (Penguin p in penguins)
        {
            float feetY = p.row + 1;
            float dx = Mathf.Abs(point.x - p.x);
            if (!p.OnFeet || dx > bestDistance || point.y > feetY + clickPadding || point.y < feetY - Height - clickPadding)
                continue;
            best = p;
            bestDistance = dx;
        }
        return best;
    }

    private void SetFallState(Penguin p, State state)
    {
        p.state = state;
        p.frame = 0;
        p.frameTimer = 0f;
        if (state == State.Down)
            p.stateTimer = Random.Range(downTime.x, downTime.y);
    }

    /// <summary>Caída → en el piso → se levanta → idle.</summary>
    private void UpdateFall(Penguin p, float dt)
    {
        p.frameTimer += dt;
        switch (p.state)
        {
            case State.Fall:
                if (PlayOnce(p, fallFrames, fallFrameDuration))
                    SetFallState(p, State.Down);
                break;

            case State.Down:
                p.frame = (int)(p.frameTimer / Mathf.Max(0.01f, downFrameDuration)) % downFrames.Length;
                p.stateTimer -= dt;
                if (p.stateTimer <= 0f)
                    SetFallState(p, State.GetUp);
                break;

            case State.GetUp:
                if (PlayOnce(p, getUpFrames, getUpFrameDuration))
                    StartState(p, false);
                break;
        }
    }

    /// <summary>Avanza una animación sin loop. True cuando terminó el último cuadro.</summary>
    private static bool PlayOnce(Penguin p, Sprite[] frames, float frameDuration)
    {
        int frame = (int)(p.frameTimer / Mathf.Max(0.01f, frameDuration));
        p.frame = Mathf.Min(frame, frames.Length - 1);
        return frame >= frames.Length;
    }

    /// <summary>¿Hay otro pingüino en la dirección en que camina, a menos de minGap de la nueva posición?</summary>
    private bool SomeoneAhead(Penguin p, float nx)
    {
        foreach (Penguin q in penguins)
        {
            if (q == p)
                continue;
            float d = (q.x - nx) * p.dir;   // positivo = q está adelante
            if (d >= 0f && d < minGap)
                return true;
        }
        return false;
    }

    private void StartState(Penguin p, bool walk)
    {
        p.state = walk ? State.Walk : State.Idle;
        p.frame = 0;
        p.frameTimer = 0f;
        if (walk)
        {
            if (p.blocked || Random.value < turnChance)
                p.dir = -p.dir;
            p.blocked = false;
            // En las puntas siempre sale hacia adentro.
            if (p.x <= minX) p.dir = 1;
            else if (p.x >= maxX) p.dir = -1;

            p.speed = Random.Range(walkSpeed.x, walkSpeed.y);
            p.stateTimer = Random.Range(walkTime.x, walkTime.y);
        }
        else
        {
            p.stateTimer = Random.Range(idleTime.x, idleTime.y);
        }
    }

    private void Animate(Penguin p, float dt)
    {
        p.frameTimer += dt;
        if (p.state == State.Walk)
        {
            while (p.frameTimer >= walkFrameDuration)
            {
                p.frameTimer -= walkFrameDuration;
                p.frame = (p.frame + 1) % walkFrames.Length;
            }
        }
        else
        {
            float d = IdleDuration(p.frame);
            while (p.frameTimer >= d)
            {
                p.frameTimer -= d;
                p.frame = (p.frame + 1) % idleFrames.Length;
                d = IdleDuration(p.frame);
            }
        }
    }

    private float IdleDuration(int frame)
    {
        return idleDurations != null && idleDurations.Length > 0 ? Mathf.Max(0.05f, idleDurations[frame % idleDurations.Length]) : 0.5f;
    }

    private Sprite[] FramesOf(State state)
    {
        switch (state)
        {
            case State.Walk: return walkFrames;
            case State.Fall: return fallFrames;
            case State.Down: return downFrames;
            case State.GetUp: return getUpFrames;
            default: return idleFrames;
        }
    }

    private void Apply()
    {
        Color tint = tintSource != null ? tintSource.color : Color.white;
        foreach (Penguin p in penguins)
        {
            Sprite[] frames = FramesOf(p.state);
            p.renderer.sprite = frames[p.frame % frames.Length];
            p.renderer.flipX = p.dir < 0;
            p.renderer.color = tint;

            // Píxel entero del lienzo → unidades locales del Paisaje (pivote abajo al centro).
            // El pivote del sprite está en el borde de abajo de la fila de los pies.
            float px = Mathf.Round(p.x);
            float lx = (px - CanvasWidth * 0.5f) / pixelsPerUnit;
            float ly = (CanvasHeight - (p.row + 1)) / pixelsPerUnit;
            p.renderer.transform.localPosition = new Vector3(lx, ly, 0f);
        }
    }
}
