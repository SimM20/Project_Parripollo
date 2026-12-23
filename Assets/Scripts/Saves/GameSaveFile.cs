using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Contenedor único de guardado en disco (<c>Application.persistentDataPath/save.dat</c>).
/// Agrupa dentro de un solo archivo binario cifrado y firmado (<see cref="BinarySaveCodec"/>) tanto
/// la campaña del Modo Historia (<see cref="StorySaveSystem"/>) como los récords personales del
/// Modo Contrarreloj (<see cref="TimeAttackRecords"/>), de modo que reiniciar una campaña de Historia
/// nunca borre los récords de Contrarreloj ni existan múltiples archivos sueltos.
/// </summary>
public static class GameSaveFile
{
    public const string DefaultFileName = "save.dat";
    private const int UnifiedSchemaVersion = 1;

    private static readonly string[] LegacyFileNames =
    {
        "story_save.dat",
        "time_attack_records.dat",
        "story_save.json",
        "time_attack_records.json"
    };

    public class UnifiedSaveData
    {
        public StorySaveSystem.StorySaveData story = new StorySaveSystem.StorySaveData();
        public List<TimeAttackRecords.RecordEntry> timeAttackEntries = new List<TimeAttackRecords.RecordEntry>();
    }

    private static UnifiedSaveData cache;
    private static string customFilePathOverride;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        cache = null;
        customFilePathOverride = null;
    }

    public static string FilePath =>
        !string.IsNullOrEmpty(customFilePathOverride)
            ? customFilePathOverride
            : Path.Combine(Application.persistentDataPath, DefaultFileName);

    public static void SetCustomFilePathForTesting(string path)
    {
        customFilePathOverride = path;
        cache = null;
    }

    public static UnifiedSaveData Data
    {
        get
        {
            EnsureLoaded();
            return cache;
        }
    }

    public static void Reload()
    {
        cache = null;
        EnsureLoaded();
    }

    public static void Save()
    {
        if (cache == null)
            return;

        BinarySaveCodec.WriteToFile(FilePath, writer =>
        {
            writer.Write(UnifiedSchemaVersion);
            StorySaveSystem.WriteBinary(writer, cache.story ?? new StorySaveSystem.StorySaveData());
            TimeAttackRecords.WriteBinary(writer, cache.timeAttackEntries ?? new List<TimeAttackRecords.RecordEntry>());
        });
    }

    private static void EnsureLoaded()
    {
        if (cache != null)
            return;

        cache = new UnifiedSaveData();
        string path = FilePath;

        if (File.Exists(path))
        {
            UnifiedSaveData loaded = null;
            bool ok = BinarySaveCodec.TryReadFromFile(path, reader =>
            {
                int version = reader.ReadInt32();
                if (version < 1 || version > UnifiedSchemaVersion)
                    throw new InvalidDataException("Versión de save.dat no soportada: " + version);

                loaded = new UnifiedSaveData
                {
                    story = StorySaveSystem.ReadBinary(reader),
                    timeAttackEntries = TimeAttackRecords.ReadBinary(reader)
                };
            }, out string error);

            if (ok && loaded != null)
                cache = loaded;
            else
                Debug.LogWarning("[GameSaveFile] Se rechazó save.dat (" + error + "). Se inicia estado limpio.");

            CleanupLegacyFiles();
            return;
        }

        // Migración automática de un único uso si había archivos previos de desarrollo (story_save / time_attack_records)
        if (string.IsNullOrEmpty(customFilePathOverride))
        {
            bool migratedAny = TryMigrateLegacyFiles(cache);
            if (migratedAny)
            {
                Save();
                Debug.Log("[GameSaveFile] Datos previos migrados a archivo único save.dat.");
            }

            CleanupLegacyFiles();
        }
    }

    private static bool TryMigrateLegacyFiles(UnifiedSaveData target)
    {
        bool migrated = false;
        string dir = Application.persistentDataPath;

        string legacyStoryDat = Path.Combine(dir, "story_save.dat");
        if (File.Exists(legacyStoryDat))
        {
            if (BinarySaveCodec.TryReadFromFile(legacyStoryDat, r => { target.story = StorySaveSystem.ReadBinary(r); }, out _))
                migrated = true;
        }
        else
        {
            string legacyStoryJson = Path.Combine(dir, "story_save.json");
            if (File.Exists(legacyStoryJson))
            {
                try
                {
                    string json = File.ReadAllText(legacyStoryJson);
                    var parsed = JsonUtility.FromJson<StorySaveSystem.StorySaveData>(json);
                    if (parsed != null)
                    {
                        if (parsed.dayCheckpoints == null) parsed.dayCheckpoints = new List<StorySaveSystem.StoryDaySnapshot>();
                        if (parsed.pendingShopSnapshot == null) parsed.pendingShopSnapshot = new StorySaveSystem.StoryDaySnapshot();
                        target.story = parsed;
                        migrated = true;
                    }
                }
                catch (Exception) { }
            }
        }

        string legacyTaDat = Path.Combine(dir, "time_attack_records.dat");
        if (File.Exists(legacyTaDat))
        {
            if (BinarySaveCodec.TryReadFromFile(legacyTaDat, r => { target.timeAttackEntries = TimeAttackRecords.ReadBinary(r); }, out _))
                migrated = true;
        }

        return migrated;
    }

    private static void CleanupLegacyFiles()
    {
        if (!string.IsNullOrEmpty(customFilePathOverride))
            return;

        string dir = Application.persistentDataPath;
        for (int i = 0; i < LegacyFileNames.Length; i++)
        {
            try
            {
                string legacyPath = Path.Combine(dir, LegacyFileNames[i]);
                if (File.Exists(legacyPath))
                    File.Delete(legacyPath);
            }
            catch (Exception)
            {
            }
        }
    }
}
