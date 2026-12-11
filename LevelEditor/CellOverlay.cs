using UnityEngine;

/// <summary>
/// Кольоровий напівпрозорий прямокутник над кількома клітинками кімнати (курсор і рамка виділення).
/// </summary>
public class CellOverlay : MonoBehaviour
{
    private static Sprite whiteSquare;

    private SpriteRenderer spriteRenderer;

    public static CellOverlay Create(Transform parent, string name, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        CellOverlay overlay = go.AddComponent<CellOverlay>();
        overlay.spriteRenderer = go.AddComponent<SpriteRenderer>();
        overlay.spriteRenderer.sprite = GetWhiteSquare();
        overlay.spriteRenderer.sortingOrder = sortingOrder;
        overlay.spriteRenderer.enabled = false;
        return overlay;
    }

    // center: світова позиція середини ділянки, w і h: її розмір у клітинках
    public void Show(Vector3 center, int w, int h, Color color)
    {
        transform.position = center;
        transform.localScale = new Vector3(w, h, 1f);
        spriteRenderer.color = color;
        spriteRenderer.enabled = true;
    }

    public void Hide()
    {
        spriteRenderer.enabled = false;
    }

    // Білий квадрат 1 x 1 одиниця, створений у коді, щоб не треба було налаштовувати ассет
    private static Sprite GetWhiteSquare()
    {
        if (whiteSquare == null)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            whiteSquare = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
        return whiteSquare;
    }
}
