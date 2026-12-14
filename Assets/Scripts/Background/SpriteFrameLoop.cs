using UnityEngine;

/// <summary>
/// Parte del fondo animada con un spritesheet que se repite: los árboles con viento de
/// <c>PaisajeRuta</c> y el agua de <c>PaisajeRioGallegos</c>.
///
/// Va como hijo de la capa <c>Paisaje</c>, con un sortingOrder menor: el paisaje (dibujado sin esa
/// parte) la tapa donde corresponde. Toma el tinte de la hora del SpriteRenderer del padre, así
/// anochece junto con el resto.
///
/// ⚠️ Los cuadros corresponden a un paisaje puntual: en las variantes del fondo que cambian el sprite
/// de <c>Paisaje</c>, este objeto tiene que estar desactivado.
///
/// Corre con Time.deltaTime: la pausa (<see cref="GamePause"/>) lo frena.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameLoop : MonoBehaviour
{
    [Tooltip("Cuadros del loop, en orden.")]
    [SerializeField] private Sprite[] frames;

    [Tooltip("Duración de cada cuadro, en segundos. Más alto = movimiento más lento.")]
    [Min(0.02f)]
    [SerializeField] private float frameDuration = 0.13f;

    [Tooltip("Renderer del que toma el tinte de la hora (el Paisaje).")]
    [SerializeField] private SpriteRenderer tintSource;

    private SpriteRenderer spriteRenderer;
    private float time;
    private int frame = -1;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (frames == null || frames.Length == 0 || tintSource == null)
        {
            Debug.LogWarning("[SpriteFrameLoop] '" + name + "' no tiene cuadros o tintSource asignados.", this);
            enabled = false;
        }
    }

    // LateUpdate: el DayCycleBackground ya tiñó el paisaje en este mismo cuadro.
    private void LateUpdate()
    {
        time = Mathf.Repeat(time + Time.deltaTime, frameDuration * frames.Length);

        int next = Mathf.Min((int)(time / frameDuration), frames.Length - 1);
        if (next != frame)
        {
            frame = next;
            spriteRenderer.sprite = frames[frame];
        }

        Color tint = tintSource.color;
        if (spriteRenderer.color != tint)
            spriteRenderer.color = tint;
    }
}
