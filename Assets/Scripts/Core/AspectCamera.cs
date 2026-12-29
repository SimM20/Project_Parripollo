using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adapta la cámara a pantallas más cuadradas que 16:9 (16:10, Mac, 4:3). Las escenas están armadas para
/// 16:9 y la cámara tiene la altura fija, así que en esas pantallas se perdían los costados. Acá se abre
/// lo justo para que entre siempre el mismo ancho; en 16:9 no toca nada.
///
/// El borde de abajo queda donde estaba y todo lo que se ve de más es cielo
/// (<see cref="DayCycleBackground.ExtendSkyTo"/>). Lo que va pegado arriba se corre con <see cref="TopEdgeAnchor"/>.
/// Los canvas de pantalla hacen lo mismo con <c>Screen Match Mode = Expand</c>.
///
/// Más anchas que 16:9 (21:9) no llegan acá: <see cref="GameSettings"/> dibuja en 16:9 con barras negras.
///
/// Se agrega solo a la cámara principal de cada escena: no hay que ponerlo a mano.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class AspectCamera : MonoBehaviour
{
    private const float DesignAspect = 16f / 9f;

    /// <summary>Cuánto subió el borde de arriba respecto de 16:9, en unidades de mundo (plano z = 0).</summary>
    public static float ExtraTop { get; private set; }

    public static event Action OnChanged;

    private Camera cam;
    private DayCycleBackground background;
    private Vector3 designPosition;
    private float designHalfHeight;
    private float appliedAspect;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ExtraTop = 0f;
        OnChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Camera main = Camera.main;
        if (main != null && !main.TryGetComponent(out AspectCamera _))
            main.gameObject.AddComponent<AspectCamera>();
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        designPosition = transform.position;
        designHalfHeight = cam.orthographic
            ? cam.orthographicSize
            : Distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }

    // En Start el fondo ya es el de la parada: LocationEnvironment lo cambia al cargar la escena.
    private void Start()
    {
        background = FindFirstObjectByType<DayCycleBackground>();
        Apply();
    }

    // La proporción cambia al elegir otra resolución en Opciones.
    private void Update()
    {
        if (!Mathf.Approximately(cam.aspect, appliedAspect))
            Apply();
    }

    private float Distance => Mathf.Abs(designPosition.z);

    private void Apply()
    {
        appliedAspect = cam.aspect;

        float halfHeight = designHalfHeight * Mathf.Max(1f, DesignAspect / appliedAspect);
        float extraHalf = halfHeight - designHalfHeight;

        if (cam.orthographic)
            cam.orthographicSize = halfHeight;
        else
            cam.fieldOfView = 2f * Mathf.Atan(halfHeight / Distance) * Mathf.Rad2Deg;

        // Sin fondo con cielo (el logo del estudio) se abre parejo, centrado.
        float shift = background != null ? extraHalf : 0f;
        transform.position = designPosition + Vector3.up * shift;

        ExtraTop = extraHalf + shift;
        if (background != null)
            background.ExtendSkyTo(transform.position.y + halfHeight);

        OnChanged?.Invoke();
    }
}
