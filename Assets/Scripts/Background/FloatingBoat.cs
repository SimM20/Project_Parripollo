using UnityEngine;

/// <summary>
/// Barco del fondo flotando: sube, baja y cabecea alrededor de la posición puesta en el prefab. Se
/// mueve de forma continua (no de a un píxel del dibujo) para que no se vea trabado.
///
/// Va como hijo de la capa <c>Paisaje</c>, entre el agua y el paisaje: la baranda y la vereda tapan la
/// base del casco, que sigue más abajo de lo visible para que no quede un hueco al subir. El pivote
/// del sprite está en la línea de flotación: es el punto alrededor del que cabecea.
///
/// Toma el tinte de la hora del SpriteRenderer del padre. Corre con Time.deltaTime: la pausa
/// (<see cref="GamePause"/>) lo frena.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class FloatingBoat : MonoBehaviour
{
    [Tooltip("Cuánto sube y baja desde el centro, en unidades (0,04 = 1 píxel del dibujo). El casco tiene 5 píxeles de sobra abajo.")]
    [Range(0f, 0.12f)]
    [SerializeField] private float bobHeight = 0.04f;

    [Tooltip("Cuánto se inclina para cada lado, en grados.")]
    [Range(0f, 3f)]
    [SerializeField] private float rollAngle = 1.2f;

    [Tooltip("Segundos de un vaivén completo. 3,12 = lo que dura el loop del agua.")]
    [Min(0.5f)]
    [SerializeField] private float period = 3.12f;

    [Tooltip("Retraso de la inclinación respecto de la subida, en fracción del vaivén.")]
    [Range(0f, 1f)]
    [SerializeField] private float rollDelay = 0.175f;

    [Tooltip("Renderer del que toma el tinte de la hora (el Paisaje).")]
    [SerializeField] private SpriteRenderer tintSource;

    private SpriteRenderer spriteRenderer;
    private Vector3 origin;
    private float phase;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        origin = transform.localPosition;

        if (tintSource == null)
        {
            Debug.LogWarning("[FloatingBoat] '" + name + "' no tiene tintSource asignado.", this);
            enabled = false;
        }
    }

    // LateUpdate: el DayCycleBackground ya tiñó el paisaje en este mismo cuadro.
    private void LateUpdate()
    {
        phase = Mathf.Repeat(phase + Time.deltaTime / period, 1f);

        float bob = Mathf.Sin(phase * 2f * Mathf.PI) * bobHeight;
        float roll = Mathf.Sin((phase - rollDelay) * 2f * Mathf.PI) * rollAngle;

        transform.localPosition = origin + new Vector3(0f, bob, 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, roll);

        Color tint = tintSource.color;
        if (spriteRenderer.color != tint)
            spriteRenderer.color = tint;
    }
}
