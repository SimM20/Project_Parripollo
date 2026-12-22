using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Persistencia de récords personales del Modo Contrarreloj por dificultad en
/// <c>Application.persistentDataPath/time_attack_records.json</c>.
/// Solo registra jornadas completadas hasta el cierre (los intentos fallidos por strikes o abandonados no cuentan).
/// </summary>
public static class TimeAttackRecords
{
    private const string DefaultFileName = "time_attack_records.json";

    [Serializable]
    public struct RecordEntry
    {
        public TimeAttackDifficulty difficulty;
        public int bestServed;
        public float bestIncome;
        public int bestPerfectStreak;
        public int completedRuns;

        public bool HasRecord => completedRuns > 0;
    }

    [Serializable]
    private class RecordFileData
    {
        public List<RecordEntry> entries = new List<RecordEntry>();
    }

    private static RecordFileData cache;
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

    /// <summary>Permite redirigir el archivo en tests para no ensuciar los récords reales del usuario.</summary>
    public static void SetCustomFilePathForTesting(string path)
    {
        customFilePathOverride = path;
        cache = null;
    }

    public static RecordEntry GetRecord(TimeAttackDifficulty difficulty)
    {
        EnsureLoaded();

        for (int i = 0; i < cache.entries.Count; i++)
        {
            if (cache.entries[i].difficulty == difficulty)
                return cache.entries[i];
        }

        return new RecordEntry { difficulty = difficulty };
    }

    /// <summary>
    /// Registra una jornada de Contrarreloj completada entera. Devuelve <c>true</c> si estableció un nuevo
    /// récord principal (más clientes atendidos o, a igual cantidad de clientes, mayor recaudación total).
    /// </summary>
    public static bool RegisterCompletedRun(
        TimeAttackDifficulty difficulty,
        int served,
        float totalIncome,
        int bestPerfectStreak)
    {
        EnsureLoaded();

        int clampedServed = Mathf.Max(0, served);
        float clampedIncome = Mathf.Max(0f, totalIncome);
        int clampedStreak = Mathf.Max(0, bestPerfectStreak);

        int index = FindIndex(difficulty);
        RecordEntry current = index >= 0
            ? cache.entries[index]
            : new RecordEntry { difficulty = difficulty };

        bool isNewPrimaryRecord =
            !current.HasRecord ||
            clampedServed > current.bestServed ||
            (clampedServed == current.bestServed && clampedIncome > current.bestIncome + 0.01f);

        if (isNewPrimaryRecord)
        {
            current.bestServed = clampedServed;
            current.bestIncome = clampedIncome;
        }
        else
        {
            if (clampedServed > current.bestServed)
                current.bestServed = clampedServed;
            if (clampedIncome > current.bestIncome)
                current.bestIncome = clampedIncome;
        }

        if (clampedStreak > current.bestPerfectStreak)
            current.bestPerfectStreak = clampedStreak;

        current.completedRuns++;

        if (index >= 0)
            cache.entries[index] = current;
        else
            cache.entries.Add(current);

        Save();
        return isNewPrimaryRecord;
    }

    public static void Reload()
    {
        cache = null;
        EnsureLoaded();
    }

    private static int FindIndex(TimeAttackDifficulty difficulty)
    {
        for (int i = 0; i < cache.entries.Count; i++)
        {
            if (cache.entries[i].difficulty == difficulty)
                return i;
        }
        return -1;
    }

    private static void EnsureLoaded()
    {
        if (cache != null)
            return;

        cache = new RecordFileData();
        string path = FilePath;

        if (!File.Exists(path))
            return;

        try
        {
            string json = File.ReadAllText(path);
            if (!string.IsNullOrWhiteSpace(json))
            {
                RecordFileData parsed = JsonUtility.FromJson<RecordFileData>(json);
                if (parsed != null && parsed.entries != null)
                    cache = parsed;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[TimeAttackRecords] No se pudo leer el archivo de récords: " + ex.Message);
        }
    }

    private static void Save()
    {
        if (cache == null)
            return;

        try
        {
            string path = FilePath;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json = JsonUtility.ToJson(cache, true);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[TimeAttackRecords] No se pudo guardar el archivo de récords: " + ex.Message);
        }
    }
}
