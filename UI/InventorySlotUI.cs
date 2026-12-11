using UnityEngine;
using UnityEngine.UI;

// Висить на кожному з 5 слотів; "index" — номер слота від 0 до 4.
public class InventorySlotUI : MonoBehaviour
{
    public Inventory inventory; // Inventory гравця
    public int index;           // який слот показує ця комірка
    public Image icon;          // дочірній Image, що показує предмет

    private void OnEnable()
    {
        inventory.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        inventory.Changed -= Refresh;
    }

    private void Refresh()
    {
        Sprite sprite = inventory.GetIcon(index);
        icon.sprite = sprite;
        icon.enabled = sprite != null; // порожній слот показує лише рамку
    }
}
