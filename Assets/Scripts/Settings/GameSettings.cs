using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>Valores de configuración del jugador. Es un struct: el menú edita una copia y la aplica entera.</summary>
[Serializable]
public struct SettingsData
{
    public int resolutionWidth;
    public int resolutionHeight;
    public FullScreenMode displayMode;
    /// <summary>FPS máximos. &lt;= 0 = sin límite. Se ignora con VSync.</summary>
    public int targetFps;
    public bool vSync;
    public InputMode inputMode;
    /// <summary>Código de idioma de las tablas de <see cref="Loc"/> ("es", "en").</summary>
    public string language;
    /// <summary>Carteles del tutorial en la partida. Volver a prenderlos reinicia lo aprendido.</summary>
    public bool tutorialHints;
    /// <summary>Volumen de la música, de 0 a 1 (menú principal y radio).</summary>
    public float musicVolume;
    /// <summary>Volumen de los efectos, de 0 a 1 (todo lo que no es música).</summary>
    public float sfxVolume;

    public static SettingsData Defaults
    {
        get
        {
            Resolution native = Screen.currentResolution;
            return new SettingsData
            {
                resolutionWidth = native.width > 0 ? native.width : 1920,
                resolutionHeight = native.height > 0 ? native.height : 1080,
                displayMode = FullScreenMode.FullScreenWindow,
                targetFps = 120,
                vSync = true,
                inputMode = InputMode.Auto,
                language = Loc.DetectSystemLanguage(),
                tutorialHints = true,
                musicVolume = 1f,
                sfxVolume = 1f,
            };
        }
    }

    public bool Equals(SettingsData other)
    {
        return resolutionWidth == other.resolutionWidth && resolutionHeight == other.resolutionHeight
            && displayMode == other.displayMode && targetFps == other.targetFps && vSync == other.vSync
            && inputMode == other.inputMode && language == other.language && tutorialHints == other.tutorialHints
            && Mathf.Approximately(musicVolume, other.musicVolume) && Mathf.Approximately(sfxVolume, other.sfxVolume);
    }
}

/// <summary>
/// Configuración del jugador (pantalla, FPS, tipo de control, idioma, ayudas) y los carteles del tutorial ya
/// aprendidos. Se persiste en <c>persistentDataPath/init.cfg</c> como líneas <c>Clave=Valor</c>; las claves que no
/// conoce se conservan al reescribir el archivo. Carga perezosa: el primer acceso a <see cref="Current"/> lee el disco.
///
/// <see cref="Init"/> la aplica al arrancar y el menú de opciones (<see cref="OptionsMenuPanel"/>)
/// la cambia con <see cref="ApplyAndSave"/>.
/// </summary>
public static class GameSettings
{
    private const string FileName = "init.cfg";

    private const string KeyTargetFps = "TargetFPS";
    private const string KeyResolutionX = "ResolutionX";
    private const string KeyResolutionY = "ResolutionY";
    private const string KeyLegacyFullscreen = "Fullscreen";
    private const string KeyDisplayMode = "DisplayMode";
    private const string KeyVSync = "VSync";
    private const string KeyInputMode = "InputMode";
    private const string KeyLanguage = "Language";
    private const string KeyTutorialHints = "TutorialHints";
    private const string KeyTutorialDone = "TutorialDone";
    private const string KeyMusicVolume = "MusicVolume";
    private const string KeySfxVolume = "SfxVolume";

    /// <summary>Se aplicó una configuración nueva.</summary>
    public static event Action<SettingsData> OnApplied;

    private static SettingsData current;
    private static bool loaded;
    private static bool volumesDirty;
    private static readonly Dictionary<string, string> extraKeys = new Dictionary<string, string>();
    private static readonly List<string> learnedHints = new List<string>();

    /// <summary>
    /// Ids de los carteles del tutorial ya aprendidos. Es progreso, no una opción: no pasa por
    /// <see cref="SettingsData"/> ni por el menú. Lo maneja <see cref="TutorialProgress"/>.
    /// </summary>
    public static IReadOnlyList<string> LearnedHints
    {
        get
        {
            EnsureLoaded();
            return learnedHints;
        }
    }

    public static void SaveLearnedHints(IEnumerable<string> hintIds)
    {
        EnsureLoaded();
        learnedHints.Clear();
        learnedHints.AddRange(hintIds);
        Save();
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static SettingsData Current
    {
        get
        {
            EnsureLoaded();
            return current;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = false;
        volumesDirty = false;
        extraKeys.Clear();
        learnedHints.Clear();
        OnApplied = null;
    }

    /// <summary>Aplica la configuración guardada (pantalla, FPS, tipo de control).</summary>
    public static void ApplyCurrent() => Apply(Current);

    /// <summary>Reemplaza la configuración, la aplica y la guarda en disco.</summary>
    public static void ApplyAndSave(SettingsData data)
    {
        EnsureLoaded();
        bool hintsTurnedOn = !current.tutorialHints && data.tutorialHints;
        current = data;
        Apply(current);

        // Volver a prender las ayudas es pedir el tutorial de nuevo.
        if (hintsTurnedOn)
            TutorialProgress.Reset();

        Save();
    }

    /// <summary>
    /// Volúmenes de los sliders de la pausa: se escuchan en el acto pero no tocan el disco, porque el
    /// slider llama en cada paso del arrastre. Al cerrar la pausa se guardan con <see cref="SaveVolumes"/>.
    /// </summary>
    public static void SetVolumes(float music, float sfx)
    {
        EnsureLoaded();
        music = Mathf.Clamp01(music);
        sfx = Mathf.Clamp01(sfx);
        if (Mathf.Approximately(music, current.musicVolume) && Mathf.Approximately(sfx, current.sfxVolume)) return;

        current.musicVolume = music;
        current.sfxVolume = sfx;
        volumesDirty = true;
        GameAudio.ApplyVolumes(music, sfx);
    }

    /// <summary>Vuelve a mandar al mixer los volúmenes guardados. Lo llama <c>Init</c> en su Start.</summary>
    public static void ApplyVolumes() => GameAudio.ApplyVolumes(Current.musicVolume, Current.sfxVolume);

    /// <summary>Escribe los volúmenes en init.cfg si cambiaron desde la última vez.</summary>
    public static void SaveVolumes()
    {
        if (volumesDirty) Save();
    }

    private static void Apply(SettingsData data)
    {
        Vector2Int size = LimitToDesignAspect(data.resolutionWidth, data.resolutionHeight);

        // Las barras las pone Unity solo en ventana sin bordes: en exclusiva el monitor podría estirar la imagen.
        FullScreenMode displayMode = data.displayMode;
        if (size.x != data.resolutionWidth && displayMode == FullScreenMode.ExclusiveFullScreen)
            displayMode = FullScreenMode.FullScreenWindow;

        // Sin cambios no se reaplica: SetResolution puede parpadear la ventana (Init corre en cada vuelta al menú).
        bool screenChanged = Screen.width != size.x || Screen.height != size.y || Screen.fullScreenMode != displayMode;
        if (screenChanged && size.x > 0 && size.y > 0)
            Screen.SetResolution(size.x, size.y, displayMode);

        // Con VSync Unity ignora targetFrameRate: el tope lo pone el monitor.
        QualitySettings.vSyncCount = data.vSync ? 1 : 0;
        Application.targetFrameRate = data.vSync || data.targetFps <= 0 ? -1 : data.targetFps;

        InputManager.SetInputMode(data.inputMode);

        GameAudio.ApplyVolumes(data.musicVolume, data.sfxVolume);

        Loc.SetLanguage(data.language);

        OnApplied?.Invoke(data);
    }

    /// <summary>
    /// Resolución a la que se dibuja. El juego está armado para 16:9: si la elegida es más ancha (21:9, 32:9)
    /// se usa el 16:9 de esa altura y Unity completa los costados con barras negras. Las más cuadradas quedan
    /// igual, las resuelve <see cref="AspectCamera"/>. La opción elegida se guarda sin tocar.
    /// </summary>
    public static Vector2Int LimitToDesignAspect(int width, int height)
    {
        const float designAspect = 16f / 9f;
        const float tolerance = 1.01f; // 1366x768 y parecidas son 16:9 con redondeo.

        return height > 0 && width > height * designAspect * tolerance
            ? new Vector2Int(Mathf.RoundToInt(height * designAspect), height)
            : new Vector2Int(width, height);
    }

    // ── Archivo ──

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        LoadFromDisk();

        // Si GameSettings se leyó antes que las tablas, Loc tomó el idioma a mitad de la carga
        // (los defaults le preguntan el idioma del sistema): se lo confirma con el valor final.
        Loc.SetLanguage(current.language);
    }

    private static void LoadFromDisk()
    {
        current = SettingsData.Defaults;
        extraKeys.Clear();
        learnedHints.Clear();

        if (!File.Exists(FilePath))
        {
            Save();
            return;
        }

        var values = new Dictionary<string, string>();
        try
        {
            foreach (string line in File.ReadAllLines(FilePath))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

                int separator = line.IndexOf('=');
                if (separator <= 0) continue;
                values[line.Substring(0, separator).Trim()] = line.Substring(separator + 1).Trim();
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameSettings] No se pudo leer {FilePath}: {e.Message}. Se usan los valores por defecto.");
            return;
        }

        if (TryGetInt(values, KeyResolutionX, out int width) && TryGetInt(values, KeyResolutionY, out int height)
            && width > 0 && height > 0)
        {
            current.resolutionWidth = width;
            current.resolutionHeight = height;
        }

        if (values.TryGetValue(KeyDisplayMode, out string modeText) && Enum.TryParse(modeText, out FullScreenMode mode))
            current.displayMode = mode;
        else if (values.TryGetValue(KeyLegacyFullscreen, out string fsText) && bool.TryParse(fsText, out bool fullscreen))
            current.displayMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        if (TryGetInt(values, KeyTargetFps, out int fps))
            current.targetFps = fps;
        if (values.TryGetValue(KeyVSync, out string vSyncText) && bool.TryParse(vSyncText, out bool vSync))
            current.vSync = vSync;
        if (values.TryGetValue(KeyInputMode, out string inputText) && Enum.TryParse(inputText, out InputMode inputMode))
            current.inputMode = inputMode;
        // Loc.Resolve también entiende los valores viejos del enum ("Spanish", "English").
        if (values.TryGetValue(KeyLanguage, out string languageText) && !string.IsNullOrWhiteSpace(languageText))
            current.language = Loc.Resolve(languageText);
        if (values.TryGetValue(KeyTutorialHints, out string hintsText) && bool.TryParse(hintsText, out bool hints))
            current.tutorialHints = hints;
        if (TryGetVolume(values, KeyMusicVolume, out float music))
            current.musicVolume = music;
        if (TryGetVolume(values, KeySfxVolume, out float sfx))
            current.sfxVolume = sfx;
        if (values.TryGetValue(KeyTutorialDone, out string doneText))
        {
            foreach (string hintId in doneText.Split(','))
            {
                string trimmed = hintId.Trim();
                if (trimmed.Length > 0 && !learnedHints.Contains(trimmed))
                    learnedHints.Add(trimmed);
            }
        }

        foreach (var pair in values)
        {
            if (!IsKnownKey(pair.Key))
                extraKeys[pair.Key] = pair.Value;
        }
    }

    private static void Save()
    {
        try
        {
            using (var writer = new StreamWriter(FilePath))
            {
                writer.WriteLine("# Game config file");
                writer.WriteLine($"{KeyResolutionX}={current.resolutionWidth}");
                writer.WriteLine($"{KeyResolutionY}={current.resolutionHeight}");
                writer.WriteLine($"{KeyDisplayMode}={current.displayMode}");
                writer.WriteLine($"{KeyTargetFps}={current.targetFps}");
                writer.WriteLine($"{KeyVSync}={current.vSync.ToString().ToLowerInvariant()}");
                writer.WriteLine($"{KeyInputMode}={current.inputMode}");
                writer.WriteLine($"{KeyLanguage}={current.language}");
                writer.WriteLine($"{KeyTutorialHints}={current.tutorialHints.ToString().ToLowerInvariant()}");
                writer.WriteLine($"{KeyMusicVolume}={current.musicVolume.ToString("0.###", CultureInfo.InvariantCulture)}");
                writer.WriteLine($"{KeySfxVolume}={current.sfxVolume.ToString("0.###", CultureInfo.InvariantCulture)}");
                writer.WriteLine($"{KeyTutorialDone}={string.Join(",", learnedHints)}");

                foreach (var pair in extraKeys)
                    writer.WriteLine($"{pair.Key}={pair.Value}");
            }
            volumesDirty = false;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameSettings] No se pudo guardar {FilePath}: {e.Message}");
        }
    }

    private static bool IsKnownKey(string key)
    {
        return key == KeyTargetFps || key == KeyResolutionX || key == KeyResolutionY || key == KeyLegacyFullscreen
            || key == KeyDisplayMode || key == KeyVSync || key == KeyInputMode || key == KeyLanguage
            || key == KeyTutorialHints || key == KeyTutorialDone || key == KeyMusicVolume || key == KeySfxVolume;
    }

    // Con punto decimal siempre: la coma de un Windows en español no tiene que cambiar el archivo.
    private static bool TryGetVolume(Dictionary<string, string> values, string key, out float value)
    {
        value = 0f;
        if (!values.TryGetValue(key, out string text)
            || !float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            || float.IsNaN(value))
            return false;

        value = Mathf.Clamp01(value);
        return true;
    }

    private static bool TryGetInt(Dictionary<string, string> values, string key, out int value)
    {
        value = 0;
        return values.TryGetValue(key, out string text) && int.TryParse(text, out value);
    }
}
