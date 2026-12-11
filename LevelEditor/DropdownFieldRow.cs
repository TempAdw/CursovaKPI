using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Один рядок панелі параметрів: підпис і випадаючий список. Значення — індекс вибраного варіанта.
/// </summary>
public class DropdownFieldRow : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Dropdown dropdown;

    public void Setup(ParamDef def, int value, Action<int> onChanged)
    {
        label.text = def.label;
        dropdown.ClearOptions();
        dropdown.AddOptions(new List<string>(def.options));
        dropdown.SetValueWithoutNotify(Mathf.Clamp(value, 0, def.options.Length - 1));
        dropdown.onValueChanged.AddListener(index => onChanged(index));
    }
}
