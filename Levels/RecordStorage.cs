using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Рекорд на одну версію рівня. Прив'язаний до revision, а не до файлу: після зміни рівня
/// revision новий, тож старий рекорд перестає збігатися (див. LevelData.revision).
/// </summary>
[Serializable]
public class LevelRecord
{
    public string revision;
    public int bestScore;
    public float bestTime; // секунд
}

/// <summary>
/// Файл рекордів Application.persistentDataPath/records.json. Запис в ньому з'являється лише коли рівень пройдено,
/// тож наявність запису означає "пройдено".
/// </summary>
public static class RecordStorage
{
    [Serializable]
    private class RecordFile
    {
        public List<LevelRecord> records = new List<LevelRecord>();
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, "records.json");

    // revision -> рекорд. Порожній словник, якщо файлу немає або його не вдалося прочитати
    public static Dictionary<string, LevelRecord> LoadAll()
    {
        Dictionary<string, LevelRecord> result = new Dictionary<string, LevelRecord>();
        RecordFile file = Read();
        if (file == null) return result;

        foreach (LevelRecord record in file.records)
            if (!string.IsNullOrEmpty(record.revision))
                result[record.revision] = record;
        return result;
    }

    // Викликається, коли гравець проходить рівень: зберігає кращий рахунок і кращий (найменший) час
    public static void Submit(string revision, int score, float time)
    {
        RecordFile file = Read();
        if (file == null) return; // файл не вдалося прочитати: не перезаписуємо його

        LevelRecord record = file.records.Find(r => r.revision == revision);
        if (record == null)
        {
            file.records.Add(new LevelRecord { revision = revision, bestScore = score, bestTime = time });
        }
        else
        {
            record.bestScore = Mathf.Max(record.bestScore, score);
            record.bestTime = Mathf.Min(record.bestTime, time);
        }

        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(file, true));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"Could not save the records to {FilePath}: {e.Message}");
        }
    }

    // Повертає null, якщо файл є, але його не вдалося прочитати
    private static RecordFile Read()
    {
        if (!File.Exists(FilePath)) return new RecordFile();

        try
        {
            return JsonUtility.FromJson<RecordFile>(File.ReadAllText(FilePath)) ?? new RecordFile();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            Debug.LogError($"Could not read the records {FilePath}: {e.Message}");
            return null;
        }
    }
}
