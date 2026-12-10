using UnityEngine;

/// <summary>
/// Música del menú principal: un tema en loop que arranca con la escena.
/// Entra con un fundido corto y se apaga junto con el fundido a negro de <see cref="SceneFadeIn"/>
/// al salir del menú (Jugar), así no se corta en seco con la carga de la escena.
/// Vive en <c>MainMenuScene</c>: al volver al menú arranca otra vez desde el principio.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class MainMenuMusic : MonoBehaviour
{
    [Tooltip("Tema del menú. Tiene que estar cortado para loopear sin costura.")]
    [SerializeField] private AudioClip clip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.6f;
    [Tooltip("Segundos que tarda en subir el volumen al entrar al menú.")]
    [SerializeField, Min(0f)] private float fadeInDuration = 1f;

    private AudioSource source;
    private float fadeIn;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    private void Start()
    {
        if (clip == null) return;

        source.clip = clip;
        source.Play();
    }

    private void Update()
    {
        if (!source.isPlaying) return;

        // Tiempo sin escalar: el menú no depende del timeScale.
        fadeIn = fadeInDuration > 0f ? Mathf.Min(1f, fadeIn + Time.unscaledDeltaTime / fadeInDuration) : 1f;
        source.volume = volume * fadeIn * (1f - SceneFadeIn.FadeOutProgress);
    }
}
