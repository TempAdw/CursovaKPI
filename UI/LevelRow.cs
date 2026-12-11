using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Один рядок списку рівнів: назва, складність, статус, кращий рахунок, кращий час, кнопки Грати і Редагувати.
/// </summary>
public class LevelRow : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private UnityEngine.UI.Button playButton;
    [SerializeField] private UnityEngine.UI.Button editButton;

    // record = null, якщо рівень ще не пройдено. playable = false вимикає кнопку Грати (у рівні немає старту або фінішу).
    public void Setup(LevelData level, LevelRecord record, bool playable, Action onPlay, Action onEdit)
    {
        nameText.text = level.name;
        difficultyText.text = level.difficulty + " / 5";

        if (!playable) statusText.text = "Неповний";
        else statusText.text = record != null ? "Пройдено" : "Не пройдено";

        scoreText.text = record != null ? record.bestScore.ToString() : "-";
        timeText.text = record != null ? TimeFormat.Format(record.bestTime) : "-";

        playButton.interactable = playable;
        playButton.onClick.AddListener(() => onPlay());
        editButton.onClick.AddListener(() => onEdit());
    }
}
