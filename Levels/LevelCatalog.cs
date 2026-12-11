using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Усе, що редактор і завантажувач кімнат (GameRoom) можуть розмістити в кімнаті.
/// Id плиток — це позиція в двох списках плиток + 1 (0 = порожньо): нові плитки додаються лише в КІНЕЦЬ списку,
/// інакше плитки збережених рівнів зміняться.
/// </summary>
[CreateAssetMenu(menuName = "Montezuma/Level Catalog", fileName = "LevelCatalog")]
public class LevelCatalog : ScriptableObject
{
    public Tile[] backgroundTiles;
    public Tile[] groundTiles;
    [Tooltip("Every object type of tabs 1-3. The order here is the order of the palette buttons.")]
    public ObjectTypeDef[] objects;

    public ObjectTypeDef FindObject(string typeId)
    {
        foreach (ObjectTypeDef def in objects)
            if (def.typeId == typeId) return def;
        return null;
    }

    public Tile GetTile(bool ground, int id)
    {
        Tile[] list = ground ? groundTiles : backgroundTiles;
        return id >= 1 && id <= list.Length ? list[id - 1] : null;
    }
}
