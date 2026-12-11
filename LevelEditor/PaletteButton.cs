using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Одна кнопка панелі об'єктів: іконка і необов'язковий маленький підпис.
/// </summary>
public class PaletteButton : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Button button;
    [SerializeField] private UnityEngine.UI.Image icon;
    [SerializeField] private TMP_Text caption; // необов'язково

    // material: null = звичайний матеріал UI
    public void Setup(Sprite sprite, Color color, Material material, string text, UnityAction onClick)
    {
        icon.sprite = sprite;
        icon.color = color;
        icon.material = material;
        icon.preserveAspect = true;
        if (caption != null) caption.text = text;
        button.onClick.AddListener(onClick);
    }
}
