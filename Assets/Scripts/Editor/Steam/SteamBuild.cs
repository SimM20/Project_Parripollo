using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds de Windows para subir a Steam, una por app: el juego (Release), el Playtest y la demo.
/// Cada una sale con su App ID (<see cref="SteamConfig"/>) por un define que vale solo para esa
/// build: no toca Player Settings. Son todas de release, sin marca de Development Build.
///
/// Para pasarle el juego a alguien sin Steam está <see cref="NoSteamBuild"/>.
/// </summary>
public static class SteamBuild
{
    private const string Title = "Build de Steam";
    private const string LastFolderKey = "Parripollo.SteamBuild.LastFolder.";
    private const string MenuRoot = "Parripollo/Steam/SteamBuild/";

    [MenuItem(MenuRoot + "Playtest")]
    private static void BuildPlaytest() => BuildFromMenu(SteamBuildVariant.Playtest);

    [MenuItem(MenuRoot + "Demo")]
    private static void BuildDemo() => BuildFromMenu(SteamBuildVariant.Demo);

    [MenuItem(MenuRoot + "Release")]
    private static void BuildRelease() => BuildFromMenu(SteamBuildVariant.Release);

    private static void BuildFromMenu(SteamBuildVariant variant)
    {
        string problem = GetProblem(variant, BuildTarget.StandaloneWindows64);
        if (problem != null)
        {
            EditorUtility.DisplayDialog(Title, problem, "OK");
            return;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string defaultFolder = EditorPrefs.GetString(LastFolderKey + variant,
            Path.Combine(projectRoot, "Builds", "Steam", variant.ToString()));

        string folder = EditorUtility.SaveFolderPanel("Carpeta de la build de Steam (" + variant + ")", defaultFolder, "");
        if (string.IsNullOrEmpty(folder))
            return; // cancelado

        EditorPrefs.SetString(LastFolderKey + variant, folder);

        BuildSummary summary = Build(variant, BuildTarget.StandaloneWindows64,
            Path.Combine(folder, PlayerSettings.productName + ".exe")).summary;

        if (summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog(Title,
                "La build falló (" + summary.result + "). Mirá la consola para el detalle.", "OK");
            return;
        }

        Debug.Log("[Steam] Build de " + variant + " lista: App ID " + GetAppId(variant) + ", versión " +
                  PlayerSettings.bundleVersion + ", " + folder + " (" + (summary.totalSize / (1024 * 1024)) + " MB).");
        EditorUtility.RevealInFinder(summary.outputPath);
    }

    /// <summary>Por qué no se puede hacer la build, o null si está todo.</summary>
    private static string GetProblem(SteamBuildVariant variant, BuildTarget target)
    {
        if (GetAppId(variant) == 0)
            return "Falta el App ID de " + variant + ".\n\nCreá la app en Steamworks y cargá el número en " +
                   variant + "AppId, en Assets/Scripts/Platform/Steam/SteamConfig.cs.";

        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            return "Este Unity no tiene instalado el módulo de Windows.\n\nSe agrega desde Unity Hub → Installs → " +
                   "Add modules, o hacé la build en una PC con Windows.";

        // Un define que haya quedado en Player Settings se sumaría al de esta build y ganaría el equivocado.
        PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Standalone, out string[] defines);
        string leftover = defines.FirstOrDefault(d => d == SteamConfig.PlaytestDefine || d == SteamConfig.DemoDefine ||
                                                      d == "DISABLESTEAMWORKS");
        if (leftover != null)
            return "Sacá " + leftover + " de Player Settings → Scripting Define Symbols: estas builds lo ponen solas cuando hace falta.";

        if (GetScenes().Length == 0)
            return "No hay escenas activas en Build Settings.";

        return null;
    }

    private static BuildReport Build(SteamBuildVariant variant, BuildTarget target, string outputPath)
    {
        return BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = GetScenes(),
            locationPathName = outputPath,
            target = target,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
            extraScriptingDefines = GetDefines(variant),
        });
    }

    private static string[] GetScenes() => EditorBuildSettings.scenes
        .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
        .Select(s => s.path)
        .ToArray();

    private static uint GetAppId(SteamBuildVariant variant)
    {
        switch (variant)
        {
            case SteamBuildVariant.Playtest: return SteamConfig.PlaytestAppId;
            case SteamBuildVariant.Demo: return SteamConfig.DemoAppId;
            default: return SteamConfig.ReleaseAppId;
        }
    }

    private static string[] GetDefines(SteamBuildVariant variant)
    {
        switch (variant)
        {
            case SteamBuildVariant.Playtest: return new[] { SteamConfig.PlaytestDefine };
            case SteamBuildVariant.Demo: return new[] { SteamConfig.DemoDefine };
            default: return new string[0];
        }
    }
}
