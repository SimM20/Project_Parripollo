using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Acceso al mixer del juego (<c>Resources/GameAudioMixer.mixer</c>): Master → Music (menú principal y
/// radio) y SFX (todo lo demás). Los volúmenes del jugador viven en <see cref="GameSettings"/>, que es
/// quien llama a <see cref="ApplyVolumes"/>.
///
/// Las fuentes de escenas y prefabs traen el grupo asignado en el Inspector; las que se crean por código
/// (<see cref="RadioStation"/>, <see cref="UISfxPlayer"/>) lo toman de acá.
/// </summary>
public static class GameAudio
{
    private const string ResourcePath = "GameAudioMixer";
    private const string MusicParameter = "MusicVolume";
    private const string SfxParameter = "SfxVolume";

    /// <summary>Piso del mixer: a este nivel el grupo no se escucha.</summary>
    private const float SilentDb = -80f;

    private static AudioMixer mixer;

    public static AudioMixerGroup MusicGroup => FindGroup("Master/Music");
    public static AudioMixerGroup SfxGroup => FindGroup("Master/SFX");

    private static AudioMixer Mixer
    {
        get
        {
            if (mixer == null)
            {
                mixer = Resources.Load<AudioMixer>(ResourcePath);
                if (mixer == null)
                    Debug.LogError($"[GameAudio] Falta Resources/{ResourcePath}.mixer: los volúmenes no van a funcionar.");
            }
            return mixer;
        }
    }

    /// <summary>Volúmenes de 0 a 1, tal como los dan los sliders.</summary>
    public static void ApplyVolumes(float music, float sfx)
    {
        if (Mixer == null) return;
        Mixer.SetFloat(MusicParameter, ToDecibels(music));
        Mixer.SetFloat(SfxParameter, ToDecibels(sfx));
    }

    private static float ToDecibels(float volume) =>
        volume <= 0.0001f ? SilentDb : Mathf.Max(SilentDb, 20f * Mathf.Log10(volume));

    private static AudioMixerGroup FindGroup(string path)
    {
        if (Mixer == null) return null;
        AudioMixerGroup[] groups = Mixer.FindMatchingGroups(path);
        return groups.Length > 0 ? groups[0] : null;
    }
}
