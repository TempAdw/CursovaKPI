using UnityEngine;

/// <summary>
/// Тонкі лінії між клітинками кімнати, щоб дизайнер бачив сітку.
/// Висить на порожньому дочірньому об'єкті об'єкта кімнати. Лівий нижній кут кімнати лежить у (0, 0).
/// </summary>
public class GridOverlay : MonoBehaviour
{
    [SerializeField] private Color lineColor = new Color(1f, 1f, 1f, 0.2f);

    private const int CellPixels = 32;

    private int builtWidth;
    private int builtHeight;

    public void Build(int width, int height)
    {
        if (width == builtWidth && height == builtHeight) return;
        builtWidth = width;
        builtHeight = height;

        // Одна клітинка: прозора, з лінією вздовж лівого та нижнього країв
        Texture2D texture = new Texture2D(CellPixels, CellPixels) { filterMode = FilterMode.Point };
        for (int y = 0; y < CellPixels; y++)
            for (int x = 0; x < CellPixels; x++)
                texture.SetPixel(x, y, x == 0 || y == 0 ? lineColor : Color.clear);
        texture.Apply();

        if (!TryGetComponent(out SpriteRenderer spriteRenderer))
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

        // Центральний pivot, щоб тайловий спрайт покривав рівно кімнату
        spriteRenderer.sprite = Sprite.Create(texture, new Rect(0, 0, CellPixels, CellPixels), new Vector2(0.5f, 0.5f), CellPixels, 0, SpriteMeshType.FullRect);
        spriteRenderer.drawMode = SpriteDrawMode.Tiled;
        spriteRenderer.size = new Vector2(width, height);
        spriteRenderer.sortingOrder = 500;
        transform.position = new Vector3(width / 2f, height / 2f, 0f);
    }
}
