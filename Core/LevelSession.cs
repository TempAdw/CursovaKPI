using UnityEngine;

/// <summary>
/// Передає вибір з меню в іншу сцену: який рівень відкрити. Редактор і гра читають ці поля.
/// Статичні поля переживають завантаження сцени. Рівень або лежить файлом у папці гравця (FileId),
/// або вбудований у гру як частина кампанії (CampaignLevel); задавати їх треба методами нижче.
/// </summary>
public static class LevelSession
{
    public static string FileId;
    public static TextAsset CampaignLevel;

    public static void ChoosePlayerLevel(string fileId)
    {
        FileId = fileId;
        CampaignLevel = null;
    }

    public static void ChooseCampaignLevel(TextAsset level)
    {
        FileId = null;
        CampaignLevel = level;
    }
}
