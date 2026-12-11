using UnityEngine;

/// <summary>
/// Панель "Налаштування": гучність ефектів, гучність музики і кнопка відкриття папки ресурсів.
/// Використовується і в головному меню, і в меню паузи (по екземпляру префаба в кожній сцені).
/// Кнопку "Назад" підключає той, хто показує панель (BackButton).
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Slider sfxSlider;
    [SerializeField] private UnityEngine.UI.Slider musicSlider;
    [SerializeField] private UnityEngine.UI.Button openFolderButton;
    [SerializeField] private UnityEngine.UI.Button backButton;

    public UnityEngine.UI.Button BackButton => backButton;

    private void Awake()
    {
        foreach (UnityEngine.UI.Slider slider in new[] { sfxSlider, musicSlider })
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
        }

        sfxSlider.onValueChanged.AddListener(value => GameSettings.SfxVolume = value);
        musicSlider.onValueChanged.AddListener(value => GameSettings.MusicVolume = value);
        openFolderButton.onClick.AddListener(GameFolders.OpenRoot);
    }

    // Показує збережені значення щоразу, коли панель відкривається
    private void OnEnable()
    {
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
    }

    private void OnDisable()
    {
        GameSettings.Save();
    }
}
