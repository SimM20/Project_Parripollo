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
///
/// Nunca pisa un guardado que no pudo leer: si el archivo está tomado por otro programa no se escribe hasta
/// poder leerlo, y si está dañado se aparta con otro nombre y se recupera <c>save.dat.bak</c> (el guardado anterior).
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

    /// <summary>Lo que el jugador tiene que saber sobre su guardado. Lo muestra <see cref="SaveNoticeToast"/>.</summary>
    public enum Notice
    {
        /// <summary>No se pudo escribir: el avance sigue en memoria y se reintenta en el próximo guardado.</summary>
        SaveFailed,
        /// <summary>El archivo existe pero otro programa lo tiene tomado.</summary>
        LoadBlocked,
        /// <summary>El archivo estaba dañado y se volvió al guardado anterior.</summary>
        RecoveredFromBackup,
        /// <summary>El archivo estaba dañado y no había respaldo: se apartó y se empieza de cero.</summary>
        Unrecoverable
    }

    public static event Action<Notice> NoticeRaised;

    private static UnifiedSaveData cache;
    private static string customFilePathOverride;

    // Hay un guardado en disco que no se pudo abrir: el cache vacío no representa al jugador.
    private static bool loadBlocked;
    // El cache tiene avance que todavía no llegó al disco.
    private static bool unsavedChanges;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        ClearCache();
        customFilePathOverride = null;
        NoticeRaised = null;

        Application.quitting -= FlushOnQuit;
        Application.quitting += FlushOnQuit;
    }

    private static void ClearCache()
    {
        cache = null;
        loadBlocked = false;
        unsavedChanges = false;
    }

    private static void FlushOnQuit()
    {
        if (unsavedChanges)
            Save();
    }

    public static bool HasCustomFilePathOverride => !string.IsNullOrEmpty(customFilePathOverride);

    public static string FilePath =>
        HasCustomFilePathOverride
            ? customFilePathOverride
            : Path.Combine(Application.persistentDataPath, DefaultFileName);

    public static void SetCustomFilePathForTesting(string path)
    {
        customFilePathOverride = path;
        ClearCache();
    }

    public static UnifiedSaveData Data
    {
        get
        {
            EnsureLoaded();
            return cache;
        }
    }

    /// <summary>Relee el disco. Si quedó avance sin guardar, primero reintenta escribirlo y no lo descarta.</summary>
    public static void Reload()
    {
        if (cache != null && unsavedChanges && !Save())
            return;

        ClearCache();
        EnsureLoaded();
    }

    /// <summary>Escribe el estado actual. Devuelve <c>false</c> (y avisa al jugador) si no llegó al disco.</summary>
    public static bool Save()
    {
        if (cache == null)
            return false;

        bool written = ResolveBlockedLoad() && WriteCache();
        unsavedChanges = !written;

        if (!written)
            NoticeRaised?.Invoke(Notice.SaveFailed);

        return written;
    }

    /// <summary>
    /// Si la última carga encontró el archivo tomado, vuelve a intentar leerlo y suma lo jugado mientras tanto.
    /// Devuelve <c>false</c> mientras siga sin poder leerse: en ese caso no hay que escribir.
    /// </summary>
    internal static bool ResolveBlockedLoad()
    {
        if (!loadBlocked)
            return true;

        UnifiedSaveData playedMeanwhile = cache;
        cache = null;
        EnsureLoaded(notifyBlocked: false);

        if (loadBlocked)
        {
            cache = playedMeanwhile;
            return false;
        }

        // El jugador vio el menú sin su campaña y pudo haber empezado otra: la de disco se conserva aparte.
        if (HasStoryProgress(cache.story))
            KeepCopy(FilePath, "previo");

        if (playedMeanwhile != null)
        {
            if (HasStoryProgress(playedMeanwhile.story))
                cache.story = playedMeanwhile.story;
            TimeAttackRecords.MergeInto(cache.timeAttackEntries, playedMeanwhile.timeAttackEntries);
        }

        return true;
    }

    private static bool HasStoryProgress(StorySaveSystem.StorySaveData story) =>
        story != null && (story.hasPendingShop || (story.dayCheckpoints != null && story.dayCheckpoints.Count > 0));

    private static bool WriteCache() =>
        BinarySaveCodec.WriteToFile(FilePath, writer =>
        {
            writer.Write(UnifiedSchemaVersion);
            StorySaveSystem.WriteBinary(writer, cache.story ?? new StorySaveSystem.StorySaveData());
            TimeAttackRecords.WriteBinary(writer, cache.timeAttackEntries ?? new List<TimeAttackRecords.RecordEntry>());
        });

    private static void EnsureLoaded(bool notifyBlocked = true)
    {
        if (cache != null)
            return;

        cache = new UnifiedSaveData();
        loadBlocked = false;

        string path = FilePath;
        string tempPath = path + ".tmp";

        switch (Load(path, out UnifiedSaveData loaded, out string error))
        {
            case SaveReadStatus.Ok:
                cache = loaded;
                AdoptNewerTempFile(tempPath, path);
                CleanupLegacyFiles();
                return;

            case SaveReadStatus.Unreadable:
                BlockLoad(path, error, notifyBlocked);
                return;

            case SaveReadStatus.Rejected:
                RecoverRejectedFile(path, tempPath, error, notifyBlocked);
                return;
        }

        SaveReadStatus tempStatus = Load(tempPath, out UnifiedSaveData fromTemp, out string tempError);
        if (tempStatus == SaveReadStatus.Ok)
        {
            cache = fromTemp;
            PromoteTempFile(tempPath, path);
            Debug.Log("[GameSaveFile] " + Path.GetFileName(path) + " restaurado desde .tmp.");
            CleanupLegacyFiles();
            return;
        }

        if (tempStatus == SaveReadStatus.Unreadable)
        {
            BlockLoad(tempPath, tempError, notifyBlocked);
            return;
        }

        TryDeleteFileQuietly(tempPath);

        // Migración automática de un único uso si había archivos previos de desarrollo (story_save / time_attack_records)
        if (!HasCustomFilePathOverride && TryMigrateLegacyFiles(cache) && Save())
        {
            Debug.Log("[GameSaveFile] Datos previos migrados a archivo único save.dat.");
            CleanupLegacyFiles();
        }
    }

    private static void BlockLoad(string path, string error, bool notify)
    {
        loadBlocked = true;
        Debug.LogWarning("[GameSaveFile] No se pudo abrir " + Path.GetFileName(path) + " (" + error +
                         "). No se va a sobrescribir hasta poder leerlo.");
        if (notify)
            NoticeRaised?.Invoke(Notice.LoadBlocked);
    }

    /// <summary>
    /// Un temporal completo que quedó en disco es un guardado posterior que no llegó a reemplazar al principal.
    /// </summary>
    private static void AdoptNewerTempFile(string tempPath, string path)
    {
        SaveReadStatus status = Load(tempPath, out UnifiedSaveData fromTemp, out _);
        if (status == SaveReadStatus.Missing || status == SaveReadStatus.Unreadable)
            return;

        // La fecha evita pisar un save.dat más nuevo que haya bajado de la nube.
        if (status == SaveReadStatus.Ok && File.GetLastWriteTimeUtc(tempPath) > File.GetLastWriteTimeUtc(path))
        {
            cache = fromTemp;
            PromoteTempFile(tempPath, path);
            Debug.Log("[GameSaveFile] Se recuperó un guardado posterior que había quedado en .tmp.");
            return;
        }

        TryDeleteFileQuietly(tempPath);
    }

    private static void RecoverRejectedFile(string path, string tempPath, string error, bool notifyBlocked)
    {
        string backupPath = path + ".bak";
        SaveReadStatus backupStatus = SaveReadStatus.Missing;

        SaveReadStatus tempStatus = Load(tempPath, out UnifiedSaveData recovered, out _);
        if (tempStatus != SaveReadStatus.Ok)
            backupStatus = Load(backupPath, out recovered, out _);

        // Con un respaldo que existe pero está tomado todavía hay de dónde recuperar: no se toca nada.
        if (recovered == null && (tempStatus == SaveReadStatus.Unreadable || backupStatus == SaveReadStatus.Unreadable))
        {
            BlockLoad(path, error, notifyBlocked);
            return;
        }

        string keptAs = MoveAside(path, "corrupto");
        if (keptAs == null)
        {
            BlockLoad(path, error, notifyBlocked);
            return;
        }

        Debug.LogWarning("[GameSaveFile] Se rechazó " + Path.GetFileName(path) + " (" + error + "). Se conservó como " +
                         Path.GetFileName(keptAs) + ".");

        if (recovered == null)
        {
            Debug.LogWarning("[GameSaveFile] No había respaldo utilizable. Se inicia estado limpio.");
            NoticeRaised?.Invoke(Notice.Unrecoverable);
            return;
        }

        cache = recovered;
        if (tempStatus == SaveReadStatus.Ok)
            PromoteTempFile(tempPath, path);
        else
            unsavedChanges = !WriteCache();

        Debug.LogWarning("[GameSaveFile] Guardado recuperado desde " + (tempStatus == SaveReadStatus.Ok ? ".tmp." : ".bak."));
        NoticeRaised?.Invoke(Notice.RecoveredFromBackup);
    }

    private static bool TryMigrateLegacyFiles(UnifiedSaveData target)
    {
        bool migrated = false;
        string dir = Application.persistentDataPath;

        string legacyStoryDat = Path.Combine(dir, "story_save.dat");
        if (File.Exists(legacyStoryDat))
        {
            if (BinarySaveCodec.ReadFromFile(legacyStoryDat, r => { target.story = StorySaveSystem.ReadBinary(r); }, out _) == SaveReadStatus.Ok)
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
            if (BinarySaveCodec.ReadFromFile(legacyTaDat, r => { target.timeAttackEntries = TimeAttackRecords.ReadBinary(r); }, out _) == SaveReadStatus.Ok)
                migrated = true;
        }

        return migrated;
    }

    private static SaveReadStatus Load(string path, out UnifiedSaveData loaded, out string error)
    {
        UnifiedSaveData parsed = null;
        SaveReadStatus status = BinarySaveCodec.ReadFromFile(path, reader =>
        {
            int version = reader.ReadInt32();
            if (version < 1 || version > UnifiedSchemaVersion)
                throw new InvalidDataException("Versión de save.dat no soportada: " + version);

            parsed = new UnifiedSaveData
            {
                story = StorySaveSystem.ReadBinary(reader),
                timeAttackEntries = TimeAttackRecords.ReadBinary(reader)
            };
        }, out error);

        loaded = status == SaveReadStatus.Ok ? parsed : null;
        return status;
    }

    private static void PromoteTempFile(string tempPath, string targetPath)
    {
        try
        {
            BinarySaveCodec.CommitTempFile(tempPath, targetPath);
        }
        catch (Exception)
        {
            // El temporal sigue en disco y el cache ya tiene sus datos: se reintenta en el próximo guardado.
            unsavedChanges = true;
        }
    }

    private static string AsidePath(string path, string tag) =>
        path + "." + tag + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture);

    private static string MoveAside(string path, string tag)
    {
        try
        {
            string target = AsidePath(path, tag);
            File.Move(path, target);
            return target;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void KeepCopy(string path, string tag)
    {
        try
        {
            File.Copy(path, AsidePath(path, tag));
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[GameSaveFile] No se pudo conservar una copia de " + Path.GetFileName(path) + ": " + ex.Message);
        }
    }

    private static void TryDeleteFileQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception) { }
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
