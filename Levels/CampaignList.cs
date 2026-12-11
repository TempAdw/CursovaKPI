using System;
using UnityEngine;

/// <summary>
/// Рівні кампанії за порядком проходження. Кожен рівень — JSON-файл, доданий у проєкт як ассет,
/// тож він вбудований у гру і гравець не може його змінити. Нові палаци додаються записами в кінець списку.
/// </summary>
[CreateAssetMenu(menuName = "Montezuma/Campaign List", fileName = "CampaignList")]
public class CampaignList : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("Назва під значком, наприклад «Нефритовий палац».")]
        public string title;
        [Tooltip("Значок палацу на екрані вибору.")]
        public Sprite sprite;
        [Tooltip("JSON рівня (файл із папки Levels, скопований у проєкт).")]
        public TextAsset level;
    }

    public Entry[] entries;
}
