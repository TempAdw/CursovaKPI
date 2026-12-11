using System;
using UnityEngine;

// Інвентар гравця (потребує Rigidbody2D і колайдера, які в гравця вже є).
public class Inventory : MonoBehaviour
{
    public const int SlotCount = 5;

    private readonly string[] slots = new string[SlotCount]; // null = порожній слот
    private readonly Sprite[] icons = new Sprite[SlotCount];

    public int Score { get; private set; }

    // Спрацьовує щоразу, коли змінюються слоти або рахунок (на це підписується HUD).
    public event Action Changed;

    public string GetSlot(int index) => slots[index];

    public Sprite GetIcon(int index) => icons[index];

    public bool Has(string itemName) => Array.IndexOf<string>(slots, itemName) >= 0;

    // Витрачає один предмет із цією назвою (наприклад, ключ на двері). Повертає false, якщо у гравця його немає.
    public bool Remove(string itemName)
    {
        int index = Array.IndexOf<string>(slots, itemName);
        if (index < 0) return false;

        slots[index] = null;
        icons[index] = null;
        Changed?.Invoke();
        return true;
    }

    // Додає очки до рахунку (наприклад, за вбивство ворога).
    public void AddScore(int points)
    {
        Score += points;
        Changed?.Invoke();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out Item item)) return;

        // Кілька колайдерів гравця можуть торкнутися того самого предмета за один кадр; ігноруємо його, якщо його вже підібрано.
        if (!item.gameObject.activeInHierarchy) return;

        if (item.requiresSlot)
        {
            int free = Array.IndexOf<string>(slots, null);
            if (free < 0) return; // інвентар повний: предмет залишається на землі
            slots[free] = item.itemName;
            icons[free] = item.icon;
        }

        Score += item.points;
        AudioManager.Instance.PlaySfx(AudioManager.Sfx.PickUp);
        item.gameObject.SetActive(false);
        Destroy(item.gameObject);
        Changed?.Invoke();
    }

}