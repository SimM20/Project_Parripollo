using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Persistencia binaria cifrada y firmada de récords personales del Modo Contrarreloj por dificultad
/// dentro del archivo único <c>Application.persistentDataPath/save.dat</c> (<see cref="GameSaveFile"/>).
/// Solo registra jornadas completadas hasta el cierre (los intentos fallidos por strikes o abandonados no cuentan).
/// </summary>
public static class TimeAttackRecords
{
    private const int BinarySchemaVersion = 1;
    private const int MaxEntries = 64;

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

    private static List<RecordEntry> Store => GameSaveFile.Data.timeAttackEntries;

    public static string FilePath => GameSaveFile.FilePath;

    /// <summary>Permite redirigir el archivo en tests para no ensuciar los récords reales del usuario.</summary>
    public static void SetCustomFilePathForTesting(string path)
    {
        GameSaveFile.SetCustomFilePathForTesting(path);
    }

    public static RecordEntry GetRecord(TimeAttackDifficulty difficulty)
    {
        List<RecordEntry> entries = Store;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].difficulty == difficulty)
                return entries[i];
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
        // Si el guardado estaba tomado al abrirlo, el récord se compara contra el de disco y no contra uno vacío.
        GameSaveFile.ResolveBlockedLoad();
        List<RecordEntry> entries = Store;

        int clampedServed = Mathf.Max(0, served);
        float clampedIncome = Mathf.Max(0f, totalIncome);
        int clampedStreak = Mathf.Max(0, bestPerfectStreak);

        int index = FindIndex(entries, difficulty);
        RecordEntry current = index >= 0
            ? entries[index]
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

        if (clampedStreak > current.bestPerfectStreak)
            current.bestPerfectStreak = clampedStreak;

        current.completedRuns++;

        if (index >= 0)
            entries[index] = current;
        else
            entries.Add(current);

        GameSaveFile.Save();
        return isNewPrimaryRecord;
    }

    public static void Reload()
    {
        GameSaveFile.Reload();
    }

    /// <summary>Suma a <paramref name="target"/> lo jugado aparte, quedándose con la mejor marca de cada dificultad.</summary>
    internal static void MergeInto(List<RecordEntry> target, List<RecordEntry> played)
    {
        if (target == null || played == null)
            return;

        for (int i = 0; i < played.Count; i++)
        {
            RecordEntry other = played[i];
            int index = FindIndex(target, other.difficulty);
            if (index < 0)
            {
                target.Add(other);
                continue;
            }

            RecordEntry merged = target[index];
            if (other.bestServed > merged.bestServed ||
                (other.bestServed == merged.bestServed && other.bestIncome > merged.bestIncome))
            {
                merged.bestServed = other.bestServed;
                merged.bestIncome = other.bestIncome;
            }

            merged.bestPerfectStreak = Mathf.Max(merged.bestPerfectStreak, other.bestPerfectStreak);
            merged.completedRuns += other.completedRuns;
            target[index] = merged;
        }
    }

    private static int FindIndex(List<RecordEntry> entries, TimeAttackDifficulty difficulty)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].difficulty == difficulty)
                return i;
        }
        return -1;
    }

    internal static void WriteBinary(BinaryWriter writer, List<RecordEntry> entries)
    {
        writer.Write(BinarySchemaVersion);
        int count = entries != null ? entries.Count : 0;
        writer.Write(count);
        for (int i = 0; i < count; i++)
        {
            RecordEntry e = entries[i];
            writer.Write((int)e.difficulty);
            writer.Write(e.bestServed);
            writer.Write(e.bestIncome);
            writer.Write(e.bestPerfectStreak);
            writer.Write(e.completedRuns);
        }
    }

    internal static List<RecordEntry> ReadBinary(BinaryReader reader)
    {
        int version = reader.ReadInt32();
        if (version < 1 || version > BinarySchemaVersion)
            throw new InvalidDataException("Versión de récords desconocida: " + version);

        var entries = new List<RecordEntry>();
        int count = Mathf.Clamp(reader.ReadInt32(), 0, MaxEntries);
        for (int i = 0; i < count; i++)
        {
            entries.Add(new RecordEntry
            {
                difficulty = (TimeAttackDifficulty)reader.ReadInt32(),
                bestServed = reader.ReadInt32(),
                bestIncome = reader.ReadSingle(),
                bestPerfectStreak = reader.ReadInt32(),
                completedRuns = reader.ReadInt32()
            });
        }

        return entries;
    }
}
