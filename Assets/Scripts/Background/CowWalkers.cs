using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

/// <summary>
/// Vacas que pastan en la tierra de <c>PaisajeRuta</c>, en el menú principal: caminan, se quedan
/// quietas, bajan la cabeza a comer y después mastican, con duraciones y ritmos al azar para que nunca
/// vayan sincronizadas. Nunca salen de la pantalla ni desaparecen.
///
/// Va como hijo de la capa <c>Paisaje</c>: las posiciones están en píxeles del dibujo del artista
/// (lienzo 480x270, origen arriba a la izquierda) y se convierten a unidades locales del padre, que
/// tiene el pivote abajo al centro. Toma el tinte (hora del día) y el material del SpriteRenderer del
/// padre. La que está más abajo tapa a las de atrás. El dibujo mira a la derecha; para ir a la
/// izquierda se espeja (flipX).
///
/// Caminando avanzan exactamente un píxel por cuadro: es lo que retroceden las patas apoyadas en el
/// dibujo, así no patinan. La velocidad se cambia con la duración del cuadro.
///
/// Corre con Time.deltaTime: la pausa (<see cref="GamePause"/>) las frena.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SortingGroup))]
public class CowWalkers : MonoBehaviour
{
    [Serializable]
    private class Breed
    {
        public string name;
        [Tooltip("Los 21 cuadros de la fila de la raza en Vaca_Sheet.png, en orden: idle 0-4, caminata 5-12, " +
                 "bajar la cabeza 13-14, comer 15-18, masticar 19-20.")]
        public Sprite[] frames;
    }

    [Header("Vacas")]
    [Tooltip("Cantidad de vacas.")]
    [Range(0, 16)]
    [SerializeField] private int count = 8;
    [Tooltip("Razas disponibles. Se reparten parejo: no se repite una hasta haber usado todas.")]
    [SerializeField] private Breed[] breeds;

    [Header("Tierra (píxeles del lienzo 480x270)")]
    [Tooltip("X mínima y máxima del centro de una vaca.")]
    [SerializeField] private Vector2 rangeX = new Vector2(26f, 454f);
    [Tooltip("Fila de las pezuñas de la vaca de más atrás y de la de más adelante.")]
    [SerializeField] private Vector2Int rangeRow = new Vector2Int(138, 232);

    [Header("Comportamiento (segundos: mín, máx)")]
    [Tooltip("Duración de cada cuadro de la caminata; cada vaca sortea la suya. Más alto = más lenta.")]
    [SerializeField] private Vector2 walkFrameDuration = new Vector2(0.12f, 0.16f);
    [SerializeField] private Vector2 walkTime = new Vector2(3f, 8f);
    [SerializeField] private Vector2 idleTime = new Vector2(1.2f, 3.5f);
    [SerializeField] private Vector2 eatTime = new Vector2(3.5f, 8f);
    [SerializeField] private Vector2 chewTime = new Vector2(1.5f, 3f);
    [Tooltip("Probabilidad de darse vuelta al arrancar a caminar.")]
    [Range(0f, 1f)]
    [SerializeField] private float turnChance = 0.35f;
    [Tooltip("Probabilidad de ponerse a comer cuando termina de caminar.")]
    [Range(0f, 1f)]
    [SerializeField] private float eatChance = 0.65f;
    [Tooltip("Distancia mínima a la vaca que tiene adelante, en píxeles.")]
    [SerializeField] private float minGap = 46f;
    [Tooltip("Solo se frenan por otra vaca si sus filas difieren en menos que esto.")]
    [SerializeField] private int gapRows = 14;

    private const float CanvasWidth = 480f;
    private const float CanvasHeight = 270f;
    private const int FramesPerBreed = 21;

    private enum State { Idle, Walk, Lower, Eat, Raise, Chew }

    // Cuadros de cada estado dentro de la fila de la raza.
    private static readonly int[][] StateFrames =
    {
        new[] { 0, 1, 2, 3, 4 },
        new[] { 5, 6, 7, 8, 9, 10, 11, 12 },
        new[] { 13, 14 },
        new[] { 15, 16, 17, 18 },
        new[] { 14, 13 },
        new[] { 19, 20 },
    };

    private static readonly float[] IdleDurations = { 1.1f, 0.35f, 0.5f, 0.18f, 0.12f };
    private const float HeadMoveDuration = 0.14f;
    private const float EatDuration = 0.28f;
    private const float ChewDuration = 0.22f;

    private class Cow
    {
        public SpriteRenderer renderer;
        public Sprite[] frames;
        public float x;
        public int row;
        public int dir;              // +1 derecha, -1 izquierda
        public float walkFrame;
        public State state;
        public bool blocked;         // frenó por el borde o por otra vaca: el próximo tramo va al revés
        public float stateTimer;
        public int frame;
        public float frameTimer;
    }

    private readonly List<Cow> cows = new List<Cow>();
    private SpriteRenderer tintSource;
    private Color tint;
    private float pixelsPerUnit = 25f;

    private void Awake()
    {
        tintSource = transform.parent != null ? transform.parent.GetComponent<SpriteRenderer>() : null;
        if (tintSource == null || !HasValidBreeds())
        {
            Debug.LogWarning("[CowWalkers] '" + name + "' necesita el Paisaje como padre y razas con " + FramesPerBreed + " cuadros.", this);
            enabled = false;
            return;
        }

        pixelsPerUnit = breeds[0].frames[0].pixelsPerUnit;
        tint = tintSource.color;

        int[] breedOrder = Shuffled(breeds.Length);
        int[] columns = Shuffled(count);

        for (int i = 0; i < count; i++)
            cows.Add(CreateCow(i, breeds[breedOrder[i % breeds.Length]], columns[i]));
    }

    private bool HasValidBreeds()
    {
        if (breeds == null || breeds.Length == 0)
            return false;
        foreach (Breed b in breeds)
        {
            if (b.frames == null || b.frames.Length != FramesPerBreed)
                return false;
        }
        return true;
    }

    /// <summary>Una vaca por franja de profundidad y por columna: arrancan repartidas por toda la tierra.</summary>
    private Cow CreateCow(int index, Breed breed, int column)
    {
        var go = new GameObject("Vaca " + (index + 1) + " (" + breed.name + ")");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = tintSource.sharedMaterial;
        sr.color = tint;
        sr.sortingOrder = index;     // dentro del SortingGroup: más abajo = adelante

        float depth = count > 1 ? index / (count - 1f) : 0.5f;
        var c = new Cow
        {
            renderer = sr,
            frames = breed.frames,
            x = Mathf.Round(Mathf.Lerp(rangeX.x, rangeX.y, (column + Random.Range(0.25f, 0.75f)) / count)),
            row = Mathf.RoundToInt(Mathf.Lerp(rangeRow.x, rangeRow.y, depth)),
            dir = Random.value < 0.5f ? 1 : -1,
            walkFrame = Mathf.Max(0.02f, Random.Range(walkFrameDuration.x, walkFrameDuration.y)),
        };

        float roll = Random.value;
        StartState(c, roll < 0.4f ? State.Walk : roll < 0.75f ? State.Eat : State.Idle);
        c.stateTimer *= Random.Range(0.2f, 1f);      // que no cambien todas a la vez
        Place(c);
        return c;
    }

    private static int[] Shuffled(int length)
    {
        var result = new int[length];
        for (int i = 0; i < length; i++)
        {
            int j = Random.Range(0, i + 1);
            result[i] = result[j];
            result[j] = i;
        }
        return result;
    }

    // LateUpdate: el DayCycleBackground ya tiñó el paisaje en este mismo cuadro.
    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt > 0f)
        {
            foreach (Cow c in cows)
                Tick(c, dt);
        }

        if (tint != tintSource.color)
        {
            tint = tintSource.color;
            foreach (Cow c in cows)
                c.renderer.color = tint;
        }
    }

    private void Tick(Cow c, float dt)
    {
        c.stateTimer -= dt;
        c.frameTimer += dt;

        float duration = FrameDuration(c);
        if (c.frameTimer < duration)
            return;

        c.frameTimer = Mathf.Min(c.frameTimer - duration, duration);
        c.frame++;

        if (c.state == State.Walk)
            Advance(c);

        bool looped = c.frame >= StateFrames[(int)c.state].Length;
        if (looped)
            c.frame = 0;

        bool playsOnce = c.state == State.Lower || c.state == State.Raise;
        if (playsOnce ? looped : c.stateTimer <= 0f)
            StartState(c, NextState(c.state));

        Place(c);
    }

    private void Advance(Cow c)
    {
        float nx = c.x + c.dir;
        if (nx < rangeX.x || nx > rangeX.y || SomeoneAhead(c, nx))
        {
            c.blocked = true;
            c.stateTimer = 0f;
            return;
        }
        c.x = nx;
    }

    /// <summary>¿Hay otra vaca a su altura, en la dirección en que camina, a menos de minGap?</summary>
    private bool SomeoneAhead(Cow c, float nx)
    {
        foreach (Cow other in cows)
        {
            if (other == c || Mathf.Abs(other.row - c.row) >= gapRows)
                continue;
            float distance = (other.x - nx) * c.dir;   // positivo = está adelante
            if (distance >= 0f && distance < minGap)
                return true;
        }
        return false;
    }

    private State NextState(State state)
    {
        switch (state)
        {
            case State.Walk: return Random.value < eatChance ? State.Lower : State.Idle;
            case State.Lower: return State.Eat;
            case State.Eat: return State.Raise;
            case State.Raise: return State.Chew;
            case State.Chew: return Random.value < 0.3f ? State.Lower : State.Walk;
            default: return Random.value < 0.75f ? State.Walk : State.Lower;
        }
    }

    private void StartState(Cow c, State state)
    {
        c.state = state;
        c.frame = 0;
        c.frameTimer = 0f;

        switch (state)
        {
            case State.Walk:
                if (c.blocked || Random.value < turnChance)
                    c.dir = -c.dir;
                c.blocked = false;
                c.stateTimer = Random.Range(walkTime.x, walkTime.y);
                break;
            case State.Idle: c.stateTimer = Random.Range(idleTime.x, idleTime.y); break;
            case State.Eat: c.stateTimer = Random.Range(eatTime.x, eatTime.y); break;
            case State.Chew: c.stateTimer = Random.Range(chewTime.x, chewTime.y); break;
        }
    }

    private static float FrameDuration(Cow c)
    {
        switch (c.state)
        {
            case State.Walk: return c.walkFrame;
            case State.Eat: return EatDuration;
            case State.Chew: return ChewDuration;
            case State.Idle: return IdleDurations[c.frame];
            default: return HeadMoveDuration;
        }
    }

    private void Place(Cow c)
    {
        c.renderer.sprite = c.frames[StateFrames[(int)c.state][c.frame]];
        c.renderer.flipX = c.dir < 0;

        // Píxel entero del lienzo → unidades locales del Paisaje (pivote abajo al centro).
        // El pivote del sprite está en el borde de abajo de la fila de las pezuñas.
        c.renderer.transform.localPosition = new Vector3(
            (c.x - CanvasWidth * 0.5f) / pixelsPerUnit,
            (CanvasHeight - (c.row + 1)) / pixelsPerUnit,
            0f);
    }
}
