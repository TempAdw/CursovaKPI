using UnityEngine;

/// <summary>
/// Меню паузи: Esc ставить гру на паузу й знімає її. Три кнопки: Продовжити, Налаштування, Вийти
/// (вихід спершу питає підтвердження). Висить на об'єкті, який завжди увімкнений (не на самій панелі паузи).
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameController game;
    [SerializeField] private GameObject pausePanel;        // затемнення і три кнопки, спочатку вимкнена
    [SerializeField] private SettingsPanel settingsPanel;  // спочатку вимкнена
    [SerializeField] private ExitConfirmWindow exitWindow; // спочатку вимкнене
    [SerializeField] private UnityEngine.UI.Button continueButton;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button exitButton;

    private bool paused;

    private void Awake()
    {
        continueButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(OpenSettings);
        exitButton.onClick.AddListener(exitWindow.Open);
        settingsPanel.BackButton.onClick.AddListener(CloseSettings);

        pausePanel.SetActive(false);
        settingsPanel.gameObject.SetActive(false);
    }

    // Update працює і при Time.timeScale = 0, тож Esc знімає паузу
    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (!paused)
        {
            if (game.CanPause) Pause();
        }
        else if (settingsPanel.gameObject.activeSelf)
        {
            CloseSettings();
        }
        else if (!exitWindow.gameObject.activeSelf)
        {
            Resume(); // поки відкрите вікно підтвердження, Esc нічого не робить: там є кнопка "Ні"
        }
    }

    private void Pause()
    {
        paused = true;
        game.SetPaused(true);
        pausePanel.SetActive(true);
    }

    private void Resume()
    {
        paused = false;
        pausePanel.SetActive(false);
        game.SetPaused(false);
    }

    private void OpenSettings()
    {
        pausePanel.SetActive(false);
        settingsPanel.gameObject.SetActive(true);
    }

    private void CloseSettings()
    {
        settingsPanel.gameObject.SetActive(false);
        pausePanel.SetActive(true);
    }
}
