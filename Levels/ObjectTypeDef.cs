using UnityEngine;

/// <summary>
/// Один ассет на кожен об'єкт, який можна розмістити: як він виглядає на панелі об'єктів, який префаб створює гра,
/// скільки місця він займає і які параметри показує для нього панель параметрів.
/// </summary>
[CreateAssetMenu(menuName = "Montezuma/Object Type", fileName = "NewObjectType")]
public class ObjectTypeDef : ScriptableObject
{
    [Tooltip("Saved in level files. Changing it breaks existing levels.")]
    public string typeId;
    [Tooltip("Tab of the object panel: 1 = pick ups, 2 = objects, 3 = enemies (tab 0 holds the tiles).")]
    [Range(1, 3)] public int tab = 2;
    [Tooltip("Shown on the palette button. Empty = the first sprite found in the prefab.")]
    public Sprite icon;
    [Tooltip("Only if the prefab gets its look from a special material (a hue shift shader, for example). Used on the palette icon.")]
    public Material iconMaterial;
    public GameObject prefab;

    [Header("Placing")]
    [Tooltip("Size in cells. Parameters named width / height / length override it (see GetSize).")]
    public Vector2Int size = new Vector2Int(1, 1);
    [Tooltip("May share a cell with a ground tile (ladders, chains, moving platforms, bats).")]
    public bool canOverlapGround;
    [Tooltip("Clicking it selects it and shows its parameters. Off for pick ups.")]
    public bool selectable = true;
    [Tooltip("Лише один на рівень (у всіх кімнатах разом): старт і фініш рівня.")]
    public bool unique;

    public ParamDef[] parameters;

    // Вигляд іконки палітри. Без явної іконки беруться спрайт і колір із SpriteRenderer префаба,
    // тож пофарбовані двері в палітрі також пофарбовані.
    public void GetIconLook(out Sprite sprite, out Color color)
    {
        sprite = icon;
        color = Color.white;
        if (icon != null) return;

        SpriteRenderer found = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (found == null) return;

        sprite = found.sprite;
        color = found.color;
    }

    // Розмір у клітинках для заданих значень параметрів. Параметр із назвою "width" або "height" задає відповідну сторону;
    // "length" задає сторону, яку обирає параметр "orientation" (0 = горизонтально, 1 = вертикально).
    public Vector2Int GetSize(ParamSet p)
    {
        int w = p.Get("width", size.x);
        int h = p.Get("height", size.y);

        int length = p.Get("length", 0);
        if (length > 0)
        {
            if (p.Get("orientation") == 1) h = length;
            else w = length;
        }

        return new Vector2Int(Mathf.Max(1, w), Mathf.Max(1, h));
    }

    // Значення щойно розміщеного об'єкта
    public ParamSet CreateDefaults()
    {
        ParamSet set = new ParamSet();
        foreach (ParamDef p in parameters)
            set.Set(p.key, p.defaultValue);
        return set;
    }
}
