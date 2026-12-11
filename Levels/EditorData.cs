using System;
using System.Collections.Generic;
using UnityEngine;

public enum ParamType { Int, Dropdown }

/// <summary>
/// Опис одного поля панелі параметрів. Заповнюється в інспекторі на ObjectTypeDef.
/// </summary>
[Serializable]
public class ParamDef
{
    [Tooltip("Name the game script reads the value by, e.g. framesAtoB. Saved in level files, so renaming it breaks saved levels.")]
    public string key;
    [Tooltip("Text shown next to the field.")]
    public string label;
    public ParamType type;
    [Tooltip("Int: the value. Dropdown: the index of the selected option.")]
    public int defaultValue;

    [Header("Int only")]
    public int min = 0;
    public int max = 999;

    [Header("Dropdown only")]
    public string[] options;
}

/// <summary>
/// Значення одного об'єкта, що зберігаються за назвою. Обидва типи полів — цілі числа
/// (випадаючий список зберігає індекс вибраного варіанта).
/// </summary>
[Serializable]
public class ParamSet
{
    public List<string> keys = new List<string>();
    public List<int> values = new List<int>();

    public int Get(string key, int fallback = 0)
    {
        int i = keys.IndexOf(key);
        return i < 0 ? fallback : values[i];
    }

    public bool Has(string key)
    {
        return keys.Contains(key);
    }

    public ParamSet Clone()
    {
        return new ParamSet { keys = new List<string>(keys), values = new List<int>(values) };
    }

    public void Set(string key, int value)
    {
        int i = keys.IndexOf(key);
        if (i < 0)
        {
            keys.Add(key);
            values.Add(value);
        }
        else
        {
            values[i] = value;
        }
    }
}

/// <summary>
/// Один об'єкт, розміщений у кімнаті. Саме це зберігається у списку об'єктів кімнати у файлі.
/// </summary>
[Serializable]
public class EntityData
{
    public string typeId; // якому ObjectTypeDef відповідає
    public int id;        // сталий id у межах кімнати, ніколи не використовується повторно
    public int x;         // клітинка
    public int y;         // клітинка
    public ParamSet param = new ParamSet();
}

/// <summary>
/// Реалізується ігровими скриптами, які мають параметри редактора.
/// Завантажувач кімнат викликає його одразу після Instantiate, до запуску Start.
/// </summary>
public interface IEntityParams
{
    void ApplyParams(ParamSet p);
}
