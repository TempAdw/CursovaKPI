using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Кімната, яку редагують: її плитки на двох Tilemap, її об'єкти, створені з префабів,
/// та правила, що де може стояти. Кожна зміна одночасно записується в RoomData,
/// тож дані завжди готові до збереження.
/// </summary>
public class RoomView : MonoBehaviour
{
    [SerializeField] private LevelCatalog catalog;
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap backgroundMap;
    [SerializeField] private Tilemap groundMap;
    [SerializeField] private GridOverlay gridLines;

    [Header("Parents of the spawned objects")]
    [SerializeField] private Transform pickUps;
    [SerializeField] private Transform objects;
    [SerializeField] private Transform enemies;

    private static readonly Color SelectionColor = new Color(1f, 1f, 0f, 0.3f);

    private class Placed
    {
        public ObjectTypeDef def;
        public GameObject instance;
        public int width;
        public int height;
    }

    private readonly Dictionary<EntityData, Placed> placed = new Dictionary<EntityData, Placed>();
    private OccupancyGrid occupancy;
    private RoomData room;
    private LevelData currentLevel;
    private int roomWidth;
    private int roomHeight;
    private CellOverlay cursor;
    private CellOverlay selectionBox;
    private EntityData selected;

    private void Awake()
    {
        selectionBox = CellOverlay.Create(transform, "SelectionBox", 1000);
        cursor = CellOverlay.Create(transform, "Cursor", 1001);
    }

    // ---------- Показ кімнати ----------

    public void Show(LevelData level, RoomData roomToShow)
    {
        currentLevel = level;
        room = roomToShow;
        roomWidth = level.roomWidth;
        roomHeight = level.roomHeight;
        occupancy = new OccupancyGrid(roomWidth, roomHeight);
        gridLines.Build(roomWidth, roomHeight);

        foreach (Placed p in placed.Values)
            Destroy(p.instance);
        placed.Clear();
        selected = null;
        selectionBox.Hide();
        cursor.Hide();

        backgroundMap.ClearAllTiles();
        groundMap.ClearAllTiles();
        for (int y = 0; y < roomHeight; y++)
        {
            for (int x = 0; x < roomWidth; x++)
            {
                int index = y * roomWidth + x;
                SetMapTile(false, x, y, room.backgroundTiles[index]);
                SetMapTile(true, x, y, room.groundTiles[index]);
            }
        }

        foreach (EntityData entity in room.entities)
        {
            ObjectTypeDef def = catalog.FindObject(entity.typeId);
            if (def == null)
            {
                // Лишається в даних кімнати, щоб збереження його не втратило
                Debug.LogWarning($"Unknown object type '{entity.typeId}' in room ({room.x}, {room.y}): not shown.");
                continue;
            }
            Spawn(entity, def);
        }
    }

    // ---------- Запитання ----------

    public bool InRoom(int x, int y)
    {
        return occupancy.Contains(x, y);
    }

    public Vector3Int WorldToCell(Vector3 world)
    {
        return grid.WorldToCell(world);
    }

    public EntityData EntityAt(int x, int y)
    {
        return occupancy.At(x, y);
    }

    public ObjectTypeDef DefOf(EntityData entity)
    {
        return placed[entity].def;
    }

    // Розмір об'єкта в клітинках зараз (він може залежати від параметрів)
    public Vector2Int SizeOf(EntityData entity)
    {
        Placed p = placed[entity];
        return new Vector2Int(p.width, p.height);
    }

    // Чи вільна ділянка (w x h клітинок від x, y) для цього об'єкта? Плитки землі блокують її, окрім
    // типів, яким дозволено перекривати землю. 'ignore' — сам об'єкт, коли йому змінюють розмір.
    public bool CanPlace(ObjectTypeDef def, int x, int y, int w, int h, EntityData ignore = null)
    {
        if (!occupancy.IsFree(x, y, w, h, ignore)) return false;

        // Унікальний об'єкт уже є десь на рівні (сам 'ignore' не рахується, тож його можна пересувати)
        if (def.unique && currentLevel.HasEntity(def.typeId, ignore)) return false;

        if (def.canOverlapGround) return true;

        for (int cy = y; cy < y + h; cy++)
            for (int cx = x; cx < x + w; cx++)
                if (room.groundTiles[cy * roomWidth + cx] != 0) return false;
        return true;
    }

    // Плитку землі не можна ставити під об'єкт, який не має права перекривати землю
    public bool CanPaintGround(int x, int y)
    {
        EntityData holder = occupancy.At(x, y);
        return holder == null || placed[holder].def.canOverlapGround;
    }

    // ---------- Зміни ----------

    // Ставить плитку (id 0 = стерти її). Повертає false, якщо нічого не змінилося.
    public bool PaintTile(bool ground, int x, int y, int id)
    {
        if (!occupancy.Contains(x, y)) return false;

        int[] tiles = ground ? room.groundTiles : room.backgroundTiles;
        int index = y * roomWidth + x;
        if (tiles[index] == id) return false;
        if (ground && id != 0 && !CanPaintGround(x, y)) return false;

        tiles[index] = id;
        SetMapTile(ground, x, y, id);
        return true;
    }

    // Розміщує новий об'єкт зі стандартними параметрами. Повертає null, якщо він там не вміщається.
    public EntityData TryPlace(ObjectTypeDef def, int x, int y)
    {
        ParamSet param = def.CreateDefaults();
        Vector2Int size = def.GetSize(param);
        if (!CanPlace(def, x, y, size.x, size.y)) return null;

        EntityData entity = room.AddEntity(def.typeId, x, y, param);
        Spawn(entity, def);
        return entity;
    }

    public void RemoveEntity(EntityData entity)
    {
        Placed p = placed[entity];
        occupancy.Remove(entity, entity.x, entity.y, p.width, p.height);
        Destroy(p.instance);
        placed.Remove(entity);
        room.RemoveEntity(entity);

        if (entity == selected) Select(null);
    }

    // Викликається після зміни параметрів об'єкта. Повертає false (і нічого не змінює),
    // якщо новий розмір об'єкта не вміщається там, де він стоїть.
    public bool Refit(EntityData entity)
    {
        Placed p = placed[entity];
        Vector2Int size = p.def.GetSize(entity.param);

        if (size.x != p.width || size.y != p.height)
        {
            if (!CanPlace(p.def, entity.x, entity.y, size.x, size.y, entity)) return false;

            occupancy.Remove(entity, entity.x, entity.y, p.width, p.height);
            occupancy.Place(entity, entity.x, entity.y, size.x, size.y);
            p.width = size.x;
            p.height = size.y;
            p.instance.transform.position = FootprintCenter(entity.x, entity.y, size.x, size.y);
        }

        ApplyParams(p.instance, entity);
        if (entity == selected) ShowSelectionBox(entity);
        return true;
    }

    // Переносить об'єкт так, щоб його нижня ліва клітинка стала (x, y). Повертає false (і нічого не змінює),
    // якщо там немає місця. Дані й картинка змінюються разом, тож стан завжди узгоджений.
    public bool TryMove(EntityData entity, int x, int y)
    {
        if (x == entity.x && y == entity.y) return true;

        Placed p = placed[entity];
        if (!CanPlace(p.def, x, y, p.width, p.height, entity)) return false;

        occupancy.Remove(entity, entity.x, entity.y, p.width, p.height);
        entity.x = x;
        entity.y = y;
        occupancy.Place(entity, x, y, p.width, p.height);

        p.instance.transform.position = FootprintCenter(x, y, p.width, p.height);
        ApplyParams(p.instance, entity); // параметри, що залежать від позиції, треба порахувати наново
        if (entity == selected) ShowSelectionBox(entity);
        return true;
    }

    // ---------- Виділення та курсор ----------

    public void Select(EntityData entity)
    {
        selected = entity;
        if (entity == null) selectionBox.Hide();
        else ShowSelectionBox(entity);
    }

    public void ShowCursor(int x, int y, int w, int h, Color color)
    {
        cursor.Show(FootprintCenter(x, y, w, h), w, h, color);
    }

    public void HideCursor()
    {
        cursor.Hide();
    }

    // ---------- Усередині ----------

    private void Spawn(EntityData entity, ObjectTypeDef def)
    {
        Vector2Int size = def.GetSize(entity.param);
        occupancy.Place(entity, entity.x, entity.y, size.x, size.y);

        // Позицію передаємо в Instantiate (а не задаємо потім), щоб колайдери об'єкта одразу стояли на правильному місці
        GameObject instance = Instantiate(def.prefab, FootprintCenter(entity.x, entity.y, size.x, size.y), Quaternion.identity, ParentOf(def));
        EditorFreezer.Freeze(instance);
        ApplyParams(instance, entity);

        placed[entity] = new Placed { def = def, instance = instance, width = size.x, height = size.y };
    }

    // Ігрові скрипти з параметрами (IEntityParams) отримують їх і тут, тож, наприклад, тайловий блок може сам змінити розмір
    private void ApplyParams(GameObject instance, EntityData entity)
    {
        foreach (IEntityParams receiver in instance.GetComponentsInChildren<IEntityParams>(true))
            receiver.ApplyParams(entity.param);

        // Ланцюг створює свої ланки саме тут, тож заморожуємо ще раз: нові об'єкти теж мають стояти тихо
        EditorFreezer.Freeze(instance);
    }

    private Transform ParentOf(ObjectTypeDef def)
    {
        if (def.tab == 1) return pickUps;
        if (def.tab == 3) return enemies;
        return objects;
    }

    private void SetMapTile(bool ground, int x, int y, int id)
    {
        Tilemap map = ground ? groundMap : backgroundMap;
        map.SetTile(new Vector3Int(x, y, 0), id == 0 ? null : catalog.GetTile(ground, id));
    }

    // Світова позиція середини ділянки w x h клітинок, нижня ліва клітинка якої — (x, y).
    // Очікується, що pivot префабів знаходиться в центрі спрайта.
    private Vector3 FootprintCenter(int x, int y, int w, int h)
    {
        return grid.GetCellCenterWorld(new Vector3Int(x, y, 0)) + new Vector3((w - 1) * 0.5f, (h - 1) * 0.5f, 0f);
    }

    private void ShowSelectionBox(EntityData entity)
    {
        Placed p = placed[entity];
        selectionBox.Show(FootprintCenter(entity.x, entity.y, p.width, p.height), p.width, p.height, SelectionColor);
    }
}
