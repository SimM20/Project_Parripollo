using UnityEngine;

/// <summary>
/// Aviso de que un carbón se hizo ceniza. Varios jugadores tardaban en notar que el carbón se había
/// agotado: el sprite de ceniza se parece mucho al del carbón en Fase 3.
///
/// Va en un hijo del prefab Coal con su propio SpriteRenderer y el material del shader
/// "Parripollo/Sprites/Ash Alert" (SH_AshAlert): dibuja el mismo sprite que el carbón con un contorno
/// claro y un brillo interior que laten, sin iluminación. Mientras el carbón no es ceniza el
/// renderer queda apagado.
///
/// Al pasar a ceniza (<see cref="Play"/>, lo llama <see cref="Coal"/>) hay un destello fuerte que
/// baja hasta el latido normal.
///
/// GrillSystem y GrillLayerToggle prenden, apagan y desvanecen todos los SpriteRenderer hijos del
/// carbón. Por eso este renderer se reescribe en cada LateUpdate desde el del carbón: sigue su
/// visibilidad y su alfa, y el resto de lo que le hagan desde afuera no cuenta.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AshAlert : MonoBehaviour
{
    private static readonly int FlashId = Shader.PropertyToID("_Flash");

    [Tooltip("Carbón a vigilar. Si queda vacío se busca en los padres.")]
    [SerializeField] private Coal coal;

    [Header("Destello al apagarse")]
    [Tooltip("Segundos que tarda el destello en bajar al latido normal.")]
    [Min(0.01f)] [SerializeField] private float flashDuration = 0.6f;

    [Header("Aparición")]
    [Tooltip("Segundos en que el aviso llega a su intensidad plena.")]
    [Min(0.01f)] [SerializeField] private float fadeInDuration = 0.15f;

    [Header("Orden de dibujo")]
    [Tooltip("Orden relativo al carbón: por encima, así el brillo interior se ve sobre la ceniza.")]
    [SerializeField] private int sortingOrderOffset = 1;

    private SpriteRenderer alertRenderer;
    private MaterialPropertyBlock block;
    private float flash;
    private float intensity;
    private float lastFlashWritten = -1f;

    void Awake()
    {
        alertRenderer = GetComponent<SpriteRenderer>();
        if (coal == null) coal = GetComponentInParent<Coal>();
        block = new MaterialPropertyBlock();
        alertRenderer.enabled = false;
    }

    /// <summary>El carbón se acaba de hacer ceniza: destello y aparición.</summary>
    public void Play()
    {
        flash = 1f;
        intensity = 0f;
    }

    void LateUpdate()
    {
        SpriteRenderer source = coal != null ? coal.VisualRenderer : null;
        bool isAsh = source != null && coal.state == CoalStates.Ceniza;
        bool shown = isAsh && source.enabled && source.sprite != null;

        alertRenderer.enabled = shown;
        if (!shown) return;

        intensity = Mathf.MoveTowards(intensity, 1f, Time.deltaTime / fadeInDuration);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / flashDuration);

        alertRenderer.sprite = source.sprite;
        alertRenderer.flipX = source.flipX;
        alertRenderer.flipY = source.flipY;
        alertRenderer.sortingLayerID = source.sortingLayerID;
        alertRenderer.sortingOrder = source.sortingOrder + sortingOrderOffset;

        // El alfa del carbón trae el desvanecido de la capa de la parrilla.
        alertRenderer.color = new Color(1f, 1f, 1f, source.color.a * intensity);

        // Curva de salida: el destello se sostiene un instante y después cae.
        float shaped = flash * flash;
        if (!Mathf.Approximately(shaped, lastFlashWritten))
        {
            alertRenderer.GetPropertyBlock(block);
            block.SetFloat(FlashId, shaped);
            alertRenderer.SetPropertyBlock(block);
            lastFlashWritten = shaped;
        }
    }

    void OnValidate()
    {
        if (coal == null) coal = GetComponentInParent<Coal>();
    }
}
