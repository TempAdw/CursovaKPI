using TMPro;
using UnityEngine;

/// <summary>
/// Верхня панель гри: рахунок, життя й час. Рахунок і життя оновлюються, коли змінюються,
/// час оновлюється на кожному кроці фізики. У текстах лише значення, без підписів.
/// </summary>
[DefaultExecutionOrder(10)] // після LevelTimer, щоб показаний час був свіжим
public class GameHud : MonoBehaviour
{
    [SerializeField] private Inventory inventory; // Inventory гравця
    [SerializeField] private GameController game;
    [SerializeField] private LevelTimer timer;

    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text timeText;

    private void OnEnable()
    {
        inventory.Changed += RefreshScore;
        game.LivesChanged += RefreshLives;

        RefreshScore();
        RefreshLives();
        RefreshTime();
    }

    private void OnDisable()
    {
        inventory.Changed -= RefreshScore;
        game.LivesChanged -= RefreshLives;
    }

    private void FixedUpdate()
    {
        RefreshTime();
    }

    private void RefreshScore()
    {
        scoreText.text = inventory.Score.ToString();
    }

    private void RefreshLives()
    {
        livesText.text = game.Lives.ToString();
    }

    private void RefreshTime()
    {
        timeText.text = TimeFormat.Format(timer.Elapsed);
    }
}
