using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Спливаюче вікно з глобальними налаштуваннями рівня: назва, складність і музична композиція.
/// Висить на кореневому об'єкті вікна, який спочатку вимкнений. Відкриває його RoomEditor.
/// OK записує значення в рівень, Скасувати їх відкидає.
/// </summary>
public class GlobalSettingsWindow : MonoBehaviour
{
    public const int MaxNameLength = 50;

    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_Dropdown difficultyDropdown;
    [SerializeField] private TMP_InputField musicInput;
    [SerializeField] private UnityEngine.UI.Button okButton;
    [SerializeField] private UnityEngine.UI.Button cancelButton;

    private LevelData level;

    private void Awake()
    {
        nameInput.characterLimit = MaxNameLength;

        difficultyDropdown.ClearOptions();
        difficultyDropdown.AddOptions(new List<string> { "1", "2", "3", "4", "5" });

        // Рівень без назви підтвердити не можна
        nameInput.onValueChanged.AddListener(text => okButton.interactable = !string.IsNullOrWhiteSpace(text));
        okButton.onClick.AddListener(Apply);
        cancelButton.onClick.AddListener(Close);
    }

    public void Open(LevelData levelToEdit)
    {
        level = levelToEdit;
        gameObject.SetActive(true); // спочатку, щоб Awake вже виконався

        nameInput.text = level.name;
        difficultyDropdown.SetValueWithoutNotify(level.difficulty - 1);
        musicInput.text = level.music;
        okButton.interactable = !string.IsNullOrWhiteSpace(level.name);
    }

    private void Apply()
    {
        level.name = nameInput.text.Trim();
        level.difficulty = difficultyDropdown.value + 1;
        level.music = musicInput.text.Trim();
        Close();
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
