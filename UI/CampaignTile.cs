using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Один палац на екрані вибору рівня кампанії: значок, назва і ромб над значком, коли палац вибрано
/// (мишею або клавіатурою). Кнопка вимкнена, поки попередній рівень не пройдено.
/// </summary>
public class CampaignTile : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    [SerializeField] private UnityEngine.UI.Button button; // Target Graphic кнопки — значок, тож вимкнена кнопка тьмянішає разом із ним
    [SerializeField] private UnityEngine.UI.Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private GameObject marker;            // ромб над значком

    private Action<CampaignTile> onSelected;

    // Рекорд цього рівня; null, якщо його ще не пройдено
    public LevelRecord Record { get; private set; }
    public bool Unlocked { get; private set; }

    public void Setup(string title, Sprite sprite, LevelRecord record, bool unlocked, Action<CampaignTile> selected, Action play)
    {
        nameText.text = title;
        icon.sprite = sprite;
        icon.preserveAspect = true;

        Record = record;
        Unlocked = unlocked;
        button.interactable = unlocked;

        onSelected = selected;
        button.onClick.AddListener(() => play());
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        marker.SetActive(selected);
    }

    // Наведення миші. Вимкнена кнопка теж його отримує, тож рекорди закритого рівня теж видно.
    public void OnPointerEnter(PointerEventData eventData)
    {
        onSelected?.Invoke(this);
    }

    // Вибір клавіатурою чи геймпадом
    public void OnSelect(BaseEventData eventData)
    {
        onSelected?.Invoke(this);
    }
}
