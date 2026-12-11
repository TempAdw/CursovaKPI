using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Спливаюче вікно "Ви впевнені, що хочете вийти?". Висить на кореневому об'єкті вікна, який спочатку вимкнений.
/// Ні закриває його, Так завантажує сцену головного меню (сцена має бути у списку Build Settings).
/// </summary>
public class ExitConfirmWindow : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Button yesButton;
    [SerializeField] private UnityEngine.UI.Button noButton;
    [SerializeField] private string mainMenuScene = "MainMenu";

    private void Awake()
    {
        yesButton.onClick.AddListener(() => SceneManager.LoadScene(mainMenuScene));
        noButton.onClick.AddListener(Close);
    }

    public void Open()
    {
        gameObject.SetActive(true);
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
