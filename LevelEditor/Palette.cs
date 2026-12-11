using System;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Заповнює чотири сторінки вкладок панелі об'єктів кнопками, створеними з каталогу,
/// і повідомляє, яку плитку чи об'єкт вибрав дизайнер.
/// </summary>
public class Palette : MonoBehaviour
{
    [SerializeField] private LevelCatalog catalog;
    [SerializeField] private Transform[] pages; // чотири сторінки вкладок у порядку вкладок
    [SerializeField] private PaletteButton buttonPrefab;

    public event Action<bool, int> TileChosen;       // (чи це земля, id плитки)
    public event Action<ObjectTypeDef> ObjectChosen;

    private void Start()
    {
        AddTileButtons(false, catalog.backgroundTiles, "BG");
        AddTileButtons(true, catalog.groundTiles, "G");

        foreach (ObjectTypeDef def in catalog.objects)
        {
            def.GetIconLook(out Sprite sprite, out Color color);
            Instantiate(buttonPrefab, pages[def.tab]).Setup(sprite, color, def.iconMaterial, "", () => ObjectChosen?.Invoke(def));
        }
    }

    private void AddTileButtons(bool ground, Tile[] tiles, string prefix)
    {
        for (int i = 0; i < tiles.Length; i++)
        {
            int id = i + 1;
            Instantiate(buttonPrefab, pages[0]).Setup(tiles[i].sprite, tiles[i].color, null, prefix + " " + id, () => TileChosen?.Invoke(ground, id));
        }
    }
}
