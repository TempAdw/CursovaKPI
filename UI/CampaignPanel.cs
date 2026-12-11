using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Екран вибору рівня кампанії ("Грати" в головному меню): сітка палаців зі значками.
/// Наведення на палац показує вгорі його рекорди. Перший рівень завжди відкритий,
/// кожен наступний відкривається, коли пройдено попередній. Список будується заново щоразу, коли панель відкривається.
/// </summary>
public class CampaignPanel : MonoBehaviour
{
    [SerializeField] private CampaignList campaign;
    [SerializeField] private Transform content;   // об'єкт із Grid Layout Group
    [SerializeField] private CampaignTile tilePrefab;
    [SerializeField] private TMP_Text timeText;   // кращий час вибраного рівня (лише значення, без підпису)
    [SerializeField] private TMP_Text scoreText;  // кращий рахунок вибраного рівня (лише значення, без підпису)
    [SerializeField] private string gameScene = "Game";

    private readonly List<CampaignTile> tiles = new List<CampaignTile>();
    private CampaignTile selected;

    private void OnEnable()
    {
        Refresh();
    }

    private void Refresh()
    {
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false); // щоб розкладка одразу його ігнорувала
            Destroy(child.gameObject);
        }
        tiles.Clear();
        selected = null;

        Dictionary<string, LevelRecord> records = RecordStorage.LoadAll();
        bool previousCompleted = true; // перший рівень завжди відкритий

        foreach (CampaignList.Entry entry in campaign.entries)
        {
            // Рівень розбирається, щоб дізнатися його revision (за ним зберігаються рекорди) і чи можна в нього грати
            LevelData level = entry.level != null ? LevelStorage.Parse(entry.level.text, entry.level.name, entry.level.name) : null;
            bool playable = level != null && level.IsPlayable(out _);

            LevelRecord record = null;
            if (level != null && !string.IsNullOrEmpty(level.revision))
                records.TryGetValue(level.revision, out record);

            TextAsset file = entry.level;
            CampaignTile tile = Instantiate(tilePrefab, content);
            tile.Setup(entry.title, entry.sprite, record, previousCompleted && playable, Select, () => Play(file));
            tiles.Add(tile);

            previousCompleted = record != null; // наступний рівень відкривається, коли цей пройдено
        }

        // Спочатку вибраний перший відкритий рівень, який ще не пройдено; якщо пройдено все, то останній
        CampaignTile start = null;
        foreach (CampaignTile tile in tiles)
        {
            if (tile.Unlocked && tile.Record == null)
            {
                start = tile;
                break;
            }
        }
        if (start == null && tiles.Count > 0) start = tiles[tiles.Count - 1];
        Select(start);
    }

    // Рекорди показуються для палацу, на який навели (або вибрали клавіатурою)
    private void Select(CampaignTile tile)
    {
        if (selected != null) selected.SetSelected(false);
        selected = tile;

        LevelRecord record = tile != null ? tile.Record : null;
        timeText.text = record != null ? TimeFormat.Format(record.bestTime) : "-";
        scoreText.text = record != null ? record.bestScore.ToString() : "-";

        if (tile != null) tile.SetSelected(true);
    }

    private void Play(TextAsset level)
    {
        if (!Application.CanStreamedLevelBeLoaded(gameScene))
        {
            Debug.Log($"Scene '{gameScene}' does not exist: can't play {level.name}.");
            return;
        }

        LevelSession.ChooseCampaignLevel(level);
        SceneManager.LoadScene(gameScene);
    }
}
