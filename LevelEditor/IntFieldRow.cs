using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Один рядок панелі параметрів: підпис і поле для введення цілого числа.
/// </summary>
public class IntFieldRow : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_InputField input;

    public void Setup(ParamDef def, int value, Action<int> onChanged)
    {
        label.text = def.label;
        input.contentType = TMP_InputField.ContentType.IntegerNumber;
        input.text = value.ToString();

        // Кінець редагування, а не кожне натискання клавіші: під час набору текст може бути порожнім або лише "-"
        input.onEndEdit.AddListener(text =>
        {
            // Некоректний текст залишає останнє коректне значення
            if (int.TryParse(text, out int parsed))
                value = Mathf.Clamp(parsed, def.min, def.max);

            input.text = value.ToString();
            onChanged(value);
        });
    }
}
