using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Кімната в грі: плитки на двох Tilemap і живі об'єкти, створені з префабів.
/// Кімната завжди стоїть у (0, 0), бо параметри об'єктів (кажани, платформи, вороги) задані у світових координатах.
/// Перехід в іншу кімнату прибирає поточну і будує нову на тому самому місці.
/// Пам'ятає стан кімнат на час проходження рівня: підібрані предмети, вбиті вороги й відчинені двері
/// не повертаються, коли кімнату перебудовують. Цей стан не зберігається у файл.
/// На відміну від RoomView, нічого не заморожує: скрипти об'єктів працюють.
/// </summary>
public class GameRoom : MonoBehaviour
{
    private const float WallThickness = 2f;
    private const byte Removed = 255; // стан об'єкта, якого вже немає (підібрано або вбито); для дверей стан — це Door.State

    [SerializeField] private LevelCatalog catalog;
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap backgroundMap;
    [SerializeField] private Tilemap groundMap;
    [SerializeField] private Transform entitiesParent;

    private class Spawned
    {
        public EntityData entity;
        public GameObject instance;
        public Door door; // null, якщо це не двері
    }

    // Невидимі стіни по краях кімнати: 0 = ліва, 1 = права, 2 = нижня, 3 = верхня.
    // Увімкнені там, де немає сусідньої кімнати, щоб гравець не вийшов за межі рівня.
    private readonly BoxCollider2D[] edgeWalls = new BoxCollider2D[4];

    // Об'єкти поточної кімнати, щоб перед її прибиранням запам'ятати, що з ними сталося
    private readonly List<Spawned> spawned = new List<Spawned>();

    // Кімната -> (id об'єкта -> стан). Id в межах кімнати не повторюються, тож стан завжди вказує на правильний об'єкт.
    private readonly Dictionary<RoomData, Dictionary<int, byte>> states = new Dictionary<RoomData, Dictionary<int, byte>>();

    public RoomData Current { get; private set; }

    // Будує кімнату. Якщо така вже стояла (відродження), її перебудовують із запам'ятованим станом.
    public void Load(LevelData level, RoomData room)
    {
        CaptureState();
        Current = room;
        Clear();

        for (int y = 0; y < level.roomHeight; y++)
        {
            for (int x = 0; x < level.roomWidth; x++)
            {
                int index = y * level.roomWidth + x;
                SetMapTile(backgroundMap, false, x, y, room.backgroundTiles[index]);
                SetMapTile(groundMap, true, x, y, room.groundTiles[index]);
            }
        }

        SpawnEntities(room, GetState(room));

        UpdateEdgeWalls(level, room);
        RefreshGroundColliders();

        // Щоб нові колайдери (плитки й об'єкти) одразу були доступні для фізичних запитів
        Physics2D.SyncTransforms();
    }

    // Світова точка внизу посередині ділянки об'єкта (там, де гравець стає на старті)
    public Vector2 BottomCenterOf(EntityData entity)
    {
        Vector2Int size = catalog.FindObject(entity.typeId).GetSize(entity.param);
        Vector3 center = FootprintCenter(entity.x, entity.y, size.x, size.y);
        return new Vector2(center.x, center.y - size.y * 0.5f);
    }

    // ---------- Стан кімнат ----------

    private Dictionary<int, byte> GetState(RoomData room)
    {
        if (!states.TryGetValue(room, out Dictionary<int, byte> state))
        {
            state = new Dictionary<int, byte>();
            states[room] = state;
        }
        return state;
    }

    // Записує, що сталося з об'єктами поточної кімнати. Викликається перед тим, як вона зникне.
    // Знищений або вимкнений об'єкт (підібраний предмет, вбитий ворог) більше не з'являється,
    // а двері пам'ятають, відчинені вони й в який бік.
    private void CaptureState()
    {
        if (Current == null) return;

        Dictionary<int, byte> state = GetState(Current);
        foreach (Spawned s in spawned)
        {
            if (s.instance == null || !s.instance.activeSelf)
                state[s.entity.id] = Removed;
            else if (s.door != null && s.door.State != 0)
                state[s.entity.id] = s.door.State;
        }
    }

    // ---------- Створення й прибирання ----------

    private void Clear()
    {
        backgroundMap.ClearAllTiles();
        groundMap.ClearAllTiles();

        foreach (Transform child in entitiesParent)
        {
            child.gameObject.SetActive(false); // Destroy спрацьовує лише в кінці кадру, а старі колайдери не мають лишатися
            Destroy(child.gameObject);
        }
        spawned.Clear();
    }

    private void Spawn(EntityData entity, ObjectTypeDef def, Dictionary<int, byte> saved)
    {
        saved.TryGetValue(entity.id, out byte state);
        if (state == Removed) return; // підібрано або вбито раніше

        Vector2Int size = def.GetSize(entity.param);

        // Позицію передаємо в Instantiate, щоб колайдери одразу стояли на правильному місці
        GameObject instance = Instantiate(def.prefab, FootprintCenter(entity.x, entity.y, size.x, size.y), Quaternion.identity, entitiesParent);

        // Параметри застосовуються одразу після Instantiate, до запуску Start
        foreach (IEntityParams receiver in instance.GetComponentsInChildren<IEntityParams>(true))
            receiver.ApplyParams(entity.param);

        // Двері, які вже відчинили, показуються відчиненими без анімації
        Door door = instance.GetComponentInChildren<Door>(true);
        if (door != null && state != 0)
            door.SetState(state);

        spawned.Add(new Spawned { entity = entity, instance = instance, door = door });
    }

    // Створює всі об'єкти кімнати. Мотузки, жердини й драбини з однаковим типом, однаковим X і сусідніми Y
    // зливаються в один довгий об'єкт (один колайдер і один спрайт, що тайлиться): на стиках окремих шматків
    // логіка лазіння працює нестабільно. Решта об'єктів створюється по одному.
    private void SpawnEntities(RoomData room, Dictionary<int, byte> saved)
    {
        List<EntityData> climbables = new List<EntityData>();

        foreach (EntityData entity in room.entities)
        {
            ObjectTypeDef def = catalog.FindObject(entity.typeId);
            if (def == null)
            {
                Debug.LogWarning($"Unknown object type '{entity.typeId}' in room ({room.x}, {room.y}): skipped.");
                continue;
            }

            if (CanMerge(def, entity)) climbables.Add(entity);
            else Spawn(entity, def, saved);
        }

        SpawnMerged(climbables);
    }

    // Зливаються лише об'єкти заввишки в одну клітинку (мотузка 2 x 1), у префабі яких є Climbable з BoxCollider2D
    private bool CanMerge(ObjectTypeDef def, EntityData entity)
    {
        if (def.GetSize(entity.param).y != 1) return false;

        Climbable climbable = def.prefab.GetComponentInChildren<Climbable>(true);
        return climbable != null && climbable.GetComponent<BoxCollider2D>() != null;
    }

    // Розбиває об'єкти на стовпчики (той самий тип і X, Y підряд) і створює по одному об'єкту на стовпчик
    private void SpawnMerged(List<EntityData> list)
    {
        list.Sort((a, b) =>
        {
            int byType = string.CompareOrdinal(a.typeId, b.typeId);
            if (byType != 0) return byType;
            return a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);
        });

        int i = 0;
        while (i < list.Count)
        {
            EntityData first = list[i];
            int length = 1;
            while (i + length < list.Count
                   && list[i + length].typeId == first.typeId
                   && WidthOf(list[i + length]) == WidthOf(first)
                   && list[i + length].x == first.x
                   && list[i + length].y == first.y + length)
                length++;

            SpawnColumn(first, length);
            i += length;
        }
    }

    // Один об'єкт заввишки length клітинок, нижній ряд якого — first
    private void SpawnColumn(EntityData first, int length)
    {
        ObjectTypeDef def = catalog.FindObject(first.typeId);
        int width = def.GetSize(first.param).x;

        // Параметр height підхоплює Climbable.ApplyParams і розтягує колайдер та спрайт на всю довжину.
        // Окрема клітинка лишається такою, як у префабі.
        ParamSet param = first.param.Clone();
        if (length > 1) param.Set("height", length);

        GameObject instance = Instantiate(def.prefab, FootprintCenter(first.x, first.y, width, length), Quaternion.identity, entitiesParent);
        foreach (IEntityParams receiver in instance.GetComponentsInChildren<IEntityParams>(true))
            receiver.ApplyParams(param);
    }

    private int WidthOf(EntityData entity)
    {
        return catalog.FindObject(entity.typeId).GetSize(entity.param).x;
    }

    private void SetMapTile(Tilemap map, bool ground, int x, int y, int id)
    {
        map.SetTile(new Vector3Int(x, y, 0), id == 0 ? null : catalog.GetTile(ground, id));
    }

    // Колайдер плиток сам оновлюється лише під час наступного кроку фізики, а гравець може потрапити
    // в нову кімнату вже в цьому кадрі, тому оновлюємо його одразу
    private void RefreshGroundColliders()
    {
        TilemapCollider2D tileCollider = groundMap.GetComponent<TilemapCollider2D>();
        if (tileCollider != null) tileCollider.ProcessTilemapChanges();

        CompositeCollider2D composite = groundMap.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
    }

    // ---------- Стіни по краях ----------

    private void UpdateEdgeWalls(LevelData level, RoomData room)
    {
        if (edgeWalls[0] == null) CreateEdgeWalls(level.roomWidth, level.roomHeight);

        edgeWalls[0].enabled = level.GetRoom(room.x - 1, room.y) == null;
        edgeWalls[1].enabled = level.GetRoom(room.x + 1, room.y) == null;
        edgeWalls[2].enabled = level.GetRoom(room.x, room.y - 1) == null;
        edgeWalls[3].enabled = level.GetRoom(room.x, room.y + 1) == null;
    }

    private void CreateEdgeWalls(int width, int height)
    {
        Vector2[] centers =
        {
            new Vector2(-WallThickness / 2f, height / 2f),
            new Vector2(width + WallThickness / 2f, height / 2f),
            new Vector2(width / 2f, -WallThickness / 2f),
            new Vector2(width / 2f, height + WallThickness / 2f)
        };
        Vector2[] sizes =
        {
            new Vector2(WallThickness, height + 2f * WallThickness),
            new Vector2(WallThickness, height + 2f * WallThickness),
            new Vector2(width + 2f * WallThickness, WallThickness),
            new Vector2(width + 2f * WallThickness, WallThickness)
        };

        for (int i = 0; i < edgeWalls.Length; i++)
        {
            GameObject wall = new GameObject("EdgeWall" + i);
            wall.layer = groundMap.gameObject.layer; // на шарі землі, щоб гравець стикався з ними як із землею
            wall.transform.SetParent(transform);
            wall.transform.position = centers[i];

            BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
            box.size = sizes[i];
            edgeWalls[i] = box;
        }
    }

    // Світова позиція середини ділянки w x h клітинок, нижня ліва клітинка якої — (x, y).
    // Так само рахує RoomView, тому об'єкти в грі стоять там, де їх поставили в редакторі.
    private Vector3 FootprintCenter(int x, int y, int w, int h)
    {
        return grid.GetCellCenterWorld(new Vector3Int(x, y, 0)) + new Vector3((w - 1) * 0.5f, (h - 1) * 0.5f, 0f);
    }
}