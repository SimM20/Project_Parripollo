using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Catálogo central de modos de juego ubicado en <c>Resources/GameModeCatalog</c>.
/// Permite resolver presets y configuraciones tanto entrando desde MainMenuScene como dando Play directo en GameScene.
/// </summary>
[CreateAssetMenu(fileName = "GameModeCatalog", menuName = "Asado/Modos/Catalogo de Modos")]
public class GameModeCatalogSO : ScriptableObject
{
    public const string ResourcePath = "GameModeCatalog";

    [Header("Referencias base")]
    public FoodCatalogSO foodCatalog;
    public CoalSO defaultCoal;

    [Header("Modos")]
    public StoryModeConfigSO storyConfig;
    public List<TimeAttackPresetSO> timeAttackPresets = new List<TimeAttackPresetSO>();

    private static GameModeCatalogSO cached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        cached = null;
    }

    public static GameModeCatalogSO Load()
    {
        if (cached == null)
            cached = Resources.Load<GameModeCatalogSO>(ResourcePath);

        return cached;
    }

    public TimeAttackPresetSO GetPreset(TimeAttackDifficulty difficulty)
    {
        if (timeAttackPresets == null)
            return null;

        for (int i = 0; i < timeAttackPresets.Count; i++)
        {
            TimeAttackPresetSO preset = timeAttackPresets[i];
            if (preset != null && preset.difficulty == difficulty)
                return preset;
        }

        return timeAttackPresets.Count > 0 ? timeAttackPresets[0] : null;
    }
}
