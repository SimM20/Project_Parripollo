using System;
using UnityEngine;

public enum UIClickSound { Press, Back }

/// <summary>
/// Reproduce los sonidos de los botones de UI (hover, press y back) con una leve variación de pitch.
/// Se crea solo desde Resources/UISfxPlayer.prefab y sobrevive a los cambios de escena, así el sonido
/// de un botón que carga otra escena no se corta. Suena también con el juego en pausa.
/// Los dispara <see cref="UIButtonSound"/>, que va en cada botón.
/// </summary>
public sealed class UISfxPlayer : MonoBehaviour
{
    private const string ResourcePath = "UISfxPlayer";

    // Cada sonido toma una fuente distinta: cambiar el pitch no deforma al que todavía está sonando.
    private const int VoiceCount = 4;

    [Serializable]
    private struct Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume;
        [Tooltip("Variación máxima del pitch para arriba o para abajo. 0.05 = entre 0.95 y 1.05.")]
        [Range(0f, 0.5f)] public float pitchVariation;
    }

    [SerializeField] private Sound hover = new Sound { volume = 1f, pitchVariation = 0.05f };
    [SerializeField] private Sound press = new Sound { volume = 1f, pitchVariation = 0.05f };
    [SerializeField] private Sound back = new Sound { volume = 1f, pitchVariation = 0.05f };
    [Tooltip("Segundos sin hover después de un click: un botón que aparece justo debajo del puntero " +
             "(al abrir un panel) no pisa el sonido del click.")]
    [SerializeField] [Min(0f)] private float hoverMuteAfterClick = 0.1f;

    private static UISfxPlayer instance;

    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private int nextVoice;
    private float lastClickTime = float.NegativeInfinity;
    private float lastPressPitch = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;

        UISfxPlayer prefab = Resources.Load<UISfxPlayer>(ResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"[UISfxPlayer] Falta Resources/{ResourcePath}.prefab: los botones no van a sonar.");
            return;
        }

        instance = Instantiate(prefab);
        instance.name = prefab.name;
        DontDestroyOnLoad(instance.gameObject);
    }

    private void Awake()
    {
        for (int i = 0; i < voices.Length; i++)
        {
            AudioSource voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.outputAudioMixerGroup = GameAudio.SfxGroup;
            voice.ignoreListenerPause = true; // el menú de pausa pausa el AudioListener
            voices[i] = voice;
        }

        // Los clips no se precargan al importarse: sin esto el primer click sale con retraso.
        Preload(hover.clip);
        Preload(press.clip);
        Preload(back.clip);
    }

    public static void PlayHover()
    {
        if (instance == null) return;
        if (Time.unscaledTime - instance.lastClickTime < instance.hoverMuteAfterClick) return;
        instance.Play(instance.hover, RandomPitch(instance.hover));
    }

    public static void PlayClick(UIClickSound click)
    {
        if (instance == null) return;
        Sound sound = instance.ClickSound(click);
        instance.PlayClick(click, RandomPitch(sound));
    }

    /// <summary>Click afinado a <paramref name="semitones"/> sobre el pitch normal, sin variación al azar.</summary>
    public static void PlayClick(UIClickSound click, int semitones)
    {
        if (instance == null) return;
        instance.PlayClick(click, SemitonesToPitch(semitones));
    }

    /// <summary>
    /// Click siempre más agudo que el último Press: <paramref name="semitones"/> por encima de él, o del
    /// pitch normal si aquel sonó más grave. No cuenta como último Press, así repetirlo no sube sin fin.
    /// </summary>
    public static void PlayClickAboveLastPress(UIClickSound click, int semitones)
    {
        if (instance == null) return;
        float reference = Mathf.Max(1f, instance.lastPressPitch);
        instance.lastClickTime = Time.unscaledTime;
        instance.Play(instance.ClickSound(click), reference * SemitonesToPitch(semitones));
    }

    private static float SemitonesToPitch(int semitones) => Mathf.Pow(2f, semitones / 12f);

    private Sound ClickSound(UIClickSound click) => click == UIClickSound.Back ? back : press;

    private static float RandomPitch(Sound sound) =>
        1f + UnityEngine.Random.Range(-sound.pitchVariation, sound.pitchVariation);

    private void PlayClick(UIClickSound click, float pitch)
    {
        lastClickTime = Time.unscaledTime;
        if (click == UIClickSound.Press) lastPressPitch = pitch;
        Play(ClickSound(click), pitch);
    }

    private void Play(Sound sound, float pitch)
    {
        if (sound.clip == null) return;

        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;

        voice.clip = sound.clip;
        voice.volume = sound.volume;
        voice.pitch = pitch;
        voice.Play();
    }

    private static void Preload(AudioClip clip)
    {
        if (clip != null) clip.LoadAudioData();
    }
}
