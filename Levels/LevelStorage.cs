using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Зберігає рівень у JSON-файл і завантажує його назад.
/// Файли лежать у Application.persistentDataPath/Levels. Файл називається за fileId рівня,
/// а не за його назвою, тож рівень можна вільно перейменовувати.
/// </summary>
public static class LevelStorage
{
    public static string Folder => Path.Combine(Application.persistentDataPath, "Levels");

    public static string GetPath(string fileId)
    {
        string fileName = fileId;
        foreach (char c in Path.GetInvalidFileNameChars())
            fileName = fileName.Replace(c, '_');

        return Path.Combine(Folder, fileName + ".json");
    }

    public static bool Exists(string fileId)
    {
        return File.Exists(GetPath(fileId));
    }

    // Повертає false (і пише в лог причину), якщо файл не вдалося записати
    public static bool Save(LevelData level)
    {
        if (string.IsNullOrWhiteSpace(level.fileId))
        {
            Debug.LogError("Can't save: the level has no file id.");
            return false;
        }

        string path = GetPath(level.fileId);
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Folder);
            level.revision = Guid.NewGuid().ToString("N");

            // Спочатку записується поруч зі справжнім файлом, щоб збій під час запису не зіпсував старе збереження
            File.WriteAllText(temp, JsonUtility.ToJson(level, true));
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"Could not save the level to {path}: {e.Message}");
            return false;
        }
    }

    // Повертає null (і пише в лог причину), якщо файлу немає, він пошкоджений або створений новішою версією гри
    public static LevelData Load(string fileId)
    {
        string path = GetPath(fileId);
        if (!File.Exists(path))
        {
            Debug.LogError($"Level file not found: {path}");
            return null;
        }

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"Could not read the level {path}: {e.Message}");
            return null;
        }

        return Parse(json, fileId, path);
    }

    // Розбирає текст рівня: з файлу гравця або з ассета, вбудованого в гру (кампанія).
    // source потрібен лише для повідомлень у лозі. Повертає null, якщо рівень пошкоджений або створений новішою версією гри.
    public static LevelData Parse(string json, string fileId, string source)
    {
        LevelData level;
        try
        {
            level = JsonUtility.FromJson<LevelData>(json);
        }
        catch (ArgumentException e)
        {
            Debug.LogError($"Could not read the level {source}: {e.Message}");
            return null;
        }

        if (level == null || level.LoadedWithErrors)
        {
            Debug.LogError($"The level file is damaged: {source}");
            return null;
        }
        if (level.formatVersion > LevelData.CurrentVersion)
        {
            Debug.LogError($"The level {source} was made by a newer version of the game.");
            return null;
        }

        level.fileId = fileId;
        return level;
    }

    // Усі рівні гравця за алфавітом назв. Пошкоджені файли пропускаються (Load пише причину в лог).
    public static List<LevelData> LoadAll()
    {
        List<LevelData> levels = new List<LevelData>();
        if (!Directory.Exists(Folder)) return levels;

        foreach (string path in Directory.GetFiles(Folder, "*.json"))
        {
            LevelData level = Load(Path.GetFileNameWithoutExtension(path));
            if (level != null) levels.Add(level);
        }

        levels.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.CurrentCultureIgnoreCase));
        return levels;
    }
}
