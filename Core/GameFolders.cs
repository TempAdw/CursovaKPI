using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Папки гри в Application.persistentDataPath (на Windows це AppData/LocalLow/назва компанії/назва гри).
/// </summary>
public static class GameFolders
{
    public static string Root => Application.persistentDataPath;
    public static string Levels => LevelStorage.Folder;
    public static string Music => Path.Combine(Root, "Music");

    // Відкриває в провіднику головну папку гри, де лежать папки рівнів і музики.
    // Обидві папки створюються заздалегідь, щоб гравець їх бачив, навіть якщо ще нічого не зберігав.
    public static void OpenRoot()
    {
        try
        {
            Directory.CreateDirectory(Levels);
            Directory.CreateDirectory(Music);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogError($"Could not create the game folders in {Root}: {e.Message}");
        }

        Application.OpenURL("file://" + Root);
    }
}
