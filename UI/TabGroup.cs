using UnityEngine;

/// <summary>
/// Показує сторінку вибраної вкладки й ховає інші.
/// Висить на панелі об'єктів; вкладки й сторінки йдуть в однаковому порядку.
/// </summary>
public class TabGroup : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Toggle[] tabs;
    [SerializeField] private GameObject[] pages;

    private void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            GameObject page = pages[i];
            tabs[i].onValueChanged.AddListener(isOn => page.SetActive(isOn));
            page.SetActive(tabs[i].isOn);
        }
    }
}
