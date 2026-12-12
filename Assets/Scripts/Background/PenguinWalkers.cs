using System.Collections.Generic;
using UnityEngine;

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
/// Corre con Time.deltaTime: la pausa (<see cref="GamePause"/>) los frena.
/// </summary>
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

    private const float CanvasWidth = 480f;
    private const float CanvasHeight = 270f;

    private class Penguin
    {
        public SpriteRenderer renderer;
        public float x;
        public int row;
        public int dir = 1;          // +1 derecha, -1 izquierda
        public float speed;
        public bool walking;
        public bool blocked;         // frenó por tener a otro adelante: el próximo tramo va al revés
        public float stateTimer;
        public int frame;
        public float frameTimer;
    }

    private readonly List<Penguin> penguins = new List<Penguin>();
    private SpriteRenderer tintSource;
    private float pixelsPerUnit = 25f;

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

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        foreach (Penguin p in penguins)
        {
            p.stateTimer -= dt;
            if (p.stateTimer <= 0f)
                StartState(p, !p.walking);

            if (p.walking)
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
        p.walking = walk;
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
        if (p.walking)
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

    private void Apply()
    {
        Color tint = tintSource != null ? tintSource.color : Color.white;
        foreach (Penguin p in penguins)
        {
            Sprite[] frames = p.walking ? walkFrames : idleFrames;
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
