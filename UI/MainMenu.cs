using UnityEngine;

/// <summary>
/// Головне меню: показує одну панель із чотирьох, решту ховає.
/// Висить на об'єкті, який завжди увімкнений (не на самій панелі).
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject playPanel;
    [SerializeField] private GameObject mapsPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Main panel buttons")]
    [SerializeField] private UnityEngine.UI.Button playButton;
    [SerializeField] private UnityEngine.UI.Button mapsButton;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button quitButton;

    [Header("Back buttons of the other panels")]
    [SerializeField] private UnityEngine.UI.Button[] backButtons;

    private GameObject[] panels;

    private void Awake()
    {
        panels = new[] { mainPanel, playPanel, mapsPanel, settingsPanel };

        playButton.onClick.AddListener(() => Show(playPanel));
        mapsButton.onClick.AddListener(() => Show(mapsPanel));
        settingsButton.onClick.AddListener(() => Show(settingsPanel));
        quitButton.onClick.AddListener(Quit);

        foreach (UnityEngine.UI.Button back in backButtons)
            back.onClick.AddListener(() => Show(mainPanel));

        Show(mainPanel);
        AudioManager.Instance.PlayMenuTheme();
    }

    private void Show(GameObject panel)
    {
        Debug.Log($"Show {panel.name}");
        foreach (GameObject p in panels)
            p.SetActive(p == panel);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // у редакторі Application.Quit нічого не робить
#else
        Application.Quit();
#endif
    }
}
