using UnityEngine;

/// <summary>
/// Mantiene pegado al borde de arriba de la pantalla un objeto de la escena (el HUD es un canvas de mundo)
/// cuando <see cref="AspectCamera"/> muestra más cielo. En 16:9 queda donde se lo puso.
/// </summary>
public sealed class TopEdgeAnchor : MonoBehaviour
{
    private Vector3 designPosition;

    private void Awake() => designPosition = transform.position;

    private void OnEnable()
    {
        AspectCamera.OnChanged += Apply;
        Apply();
    }

    private void OnDisable() => AspectCamera.OnChanged -= Apply;

    private void Apply() => transform.position = designPosition + Vector3.up * AspectCamera.ExtraTop;
}
