using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Підсумковий екран після проходження рівня: рахунок, час і позначки про новий рекорд.
/// Розміщується на кореневому об'єкті вікна, який спочатку вимкнений. Відкриває його GameController.
/// </summary>
public class LevelCompleteWindow : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private GameObject scoreRecordMark; // напис "Новий рекорд!" біля рахунку
    [SerializeField] private GameObject timeRecordMark;  // напис "Новий рекорд!" біля часу
    [SerializeField] private UnityEngine.UI.Button retryButton;
    [SerializeField] private UnityEngine.UI.Button menuButton;
    [SerializeField] private string mainMenuScene = "MainMenu";

    private void Awake()
    {
        // Сцену перезавантажуємо з тим самим LevelSession.FileId, тож рівень починається спочатку
        retryButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        menuButton.onClick.AddListener(() => SceneManager.LoadScene(mainMenuScene));
    }

    public void Show(int score, float time, bool newScoreRecord, bool newTimeRecord)
    {
        gameObject.SetActive(true); // спочатку, щоб Awake вже виконався

        scoreText.text = "Рахунок: " + score;
        timeText.text = "Час: " + TimeFormat.Format(time);
        scoreRecordMark.SetActive(newScoreRecord);
        timeRecordMark.SetActive(newTimeRecord);
    }
}
