using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Панель "Карти": список усіх рівнів гравця за алфавітом, кнопка "Новий рівень".
/// Список будується заново щоразу, коли панель відкривається.
/// </summary>
public class MapsPanel : MonoBehaviour
{
    [SerializeField] private Transform content;          // Content всередині Scroll View
    [SerializeField] private LevelRow rowPrefab;
    [SerializeField] private UnityEngine.UI.Button newLevelButton;
    [SerializeField] private GameObject emptyText;       // напис "Рівнів ще немає", видно лише коли список порожній
    [SerializeField] private string editorScene = "LevelEditor";
    [SerializeField] private string gameScene = "Game";

    private void Awake()
    {
        newLevelButton.onClick.AddListener(NewLevel);
    }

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

        List<LevelData> levels = LevelStorage.LoadAll();
        Dictionary<string, LevelRecord> records = RecordStorage.LoadAll();
        emptyText.SetActive(levels.Count == 0);

        foreach (LevelData level in levels)
        {
            string fileId = level.fileId;
            records.TryGetValue(level.revision ?? "", out LevelRecord record);

            Instantiate(rowPrefab, content).Setup(level, record, level.IsPlayable(out _), () => Play(fileId), () => Edit(fileId));
        }
    }

    // Новий рівень: файлу ще немає, тож редактор сам створить порожній рівень із цим id
    private void NewLevel()
    {
        Edit(Guid.NewGuid().ToString("N"));
    }

    private void Edit(string fileId)
    {
        LevelSession.ChoosePlayerLevel(fileId);
        SceneManager.LoadScene(editorScene);
    }

    private void Play(string fileId)
    {
        if (!Application.CanStreamedLevelBeLoaded(gameScene))
        {
            Debug.Log($"Scene '{gameScene}' does not exist yet: can't play {fileId}.");
            return;
        }

        LevelSession.ChoosePlayerLevel(fileId);
        SceneManager.LoadScene(gameScene);
    }
}
