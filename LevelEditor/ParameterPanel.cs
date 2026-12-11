using System;
using UnityEngine;

/// <summary>
/// Нижня панель редактора рівнів. Створює по одному рядку на кожен параметр вибраного об'єкта
/// і записує кожну зміну прямо в дані цього об'єкта.
/// </summary>
public class ParameterPanel : MonoBehaviour
{
    [SerializeField] private Transform content; // об'єкт із Grid Layout Group
    [SerializeField] private IntFieldRow intRowPrefab;
    [SerializeField] private DropdownFieldRow dropdownRowPrefab;

    // Спрацьовує після зміни будь-якого значення (панель кімнати може використати це для оновлення прев'ю)
    public event Action Changed;

    // Викликається з null, коли нічого не вибрано
    public void Show(EntityData entity, ObjectTypeDef def)
    {
        Clear();
        if (entity == null || def == null) return;

        foreach (ParamDef p in def.parameters)
        {
            string key = p.key;
            int current = entity.param.Get(key, p.defaultValue);
            Action<int> onChanged = value =>
            {
                entity.param.Set(key, value);
                Changed?.Invoke();
            };

            if (p.type == ParamType.Int)
                Instantiate(intRowPrefab, content).Setup(p, current, onChanged);
            else
                Instantiate(dropdownRowPrefab, content).Setup(p, current, onChanged);
        }
    }

    public void Clear()
    {
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false); // щоб розкладка одразу його ігнорувала
            Destroy(child.gameObject);
        }
    }
}
