/// <summary>Para qué app de Steam es la build. Cada una tiene su propio App ID.</summary>
public enum SteamBuildVariant
{
    /// <summary>El juego que se vende. Es también lo que corre en el editor.</summary>
    Release,
    Playtest,
    Demo,
}

/// <summary>
/// Datos fijos de la integración con Steam. Los App ID viven acá y en ningún otro lado: el
/// bootstrap usa <see cref="AppId"/> para <c>RestartAppIfNecessary</c> y el editor lo copia a
/// <c>steam_appid.txt</c> (raíz del proyecto, solo para desarrollo). Ver STEAMWORKS.md en la raíz del repo.
///
/// La variante la elige el menú <c>Parripollo → Steam → SteamBuild</c> con un define que vale solo para
/// esa build. No agregar <c>STEAM_PLAYTEST</c> ni <c>STEAM_DEMO</c> a Player Settings.
/// </summary>
public static class SteamConfig
{
    /// <summary>App ID de Parrilla 40 (el número de la URL de la página de la tienda).</summary>
    public const uint ReleaseAppId = 5636520;

    public const uint PlaytestAppId = 6022500;

    /// <summary>0 = la app de la demo todavía no está creada en Steamworks: esa build no se puede hacer.</summary>
    public const uint DemoAppId = 0;

    public const string PlaytestDefine = "STEAM_PLAYTEST";
    public const string DemoDefine = "STEAM_DEMO";

#if STEAM_PLAYTEST
    public const SteamBuildVariant Variant = SteamBuildVariant.Playtest;
    public const uint AppId = PlaytestAppId;
#elif STEAM_DEMO
    public const SteamBuildVariant Variant = SteamBuildVariant.Demo;
    public const uint AppId = DemoAppId;
#else
    public const SteamBuildVariant Variant = SteamBuildVariant.Release;

    /// <summary>
    /// App ID de esta build. En 0 el juego corre igual, pero no reinicia por Steam y una build
    /// de release falla a propósito (<c>SteamBuildGuard</c>) hasta que se complete.
    /// </summary>
    public const uint AppId = ReleaseAppId;
#endif

    /// <summary>
    /// Los logros y stats están cargados solo en la app del juego. En el Playtest y la demo van al
    /// backend local: Steam rechazaría cada uno por no conocerlo.
    /// </summary>
    public static bool UsesSteamAchievements => Variant == SteamBuildVariant.Release;

    /// <summary>
    /// Build de release sin Steam (no abierto, sin licencia o sin DLL): mensaje y se cierra.
    /// En el editor y en las Development Build nunca se cierra: el juego sigue sin logros.
    /// </summary>
    public static readonly bool QuitWhenSteamUnavailableInRelease = true;

    public static bool IsAppIdConfigured => AppId != 0;
}
