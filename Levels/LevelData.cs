using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Увесь рівень у вигляді, в якому він зберігається в JSON-файлі. Кімнати утворюють сітку:
/// стрілки панелі керування переходять до сусідньої кімнати (x +/- 1, y +/- 1).
/// Це лише опис рівня. Те, що гравець змінює під час гри
/// (відчинені двері, зібрані предмети), належить до збереження гри, а не до цього файлу.
/// </summary>
[Serializable]
public class LevelData : ISerializationCallbackReceiver
{
    public const int CurrentVersion = 1;

    public int formatVersion = CurrentVersion;
    public string name;                  // показується гравцеві, довільний текст (вікно налаштувань обмежує його 50 символами)
    public int difficulty = 1;           // від 1 до 5
    public string music = "";            // назва музичної композиції; рівень шукатиме її в папці з музикою
    public int roomWidth;   // клітинок, однакова для кожної кімнати
    public int roomHeight;  // клітинок

    // Нове при кожному збереженні. Рекорди (найкращий час, рахунок) зберігаються за ним, тож після зміни рівня старі рекорди перестають збігатися.
    public string revision;
    public List<RoomData> rooms = new List<RoomData>();

    // Назва файлу рівня в папці рівнів, без ".json". Усередині файлу вона не зберігається
    // (вона і є назвою файлу), тож перейменування рівня ніколи не переміщує і не дублює файл.
    [NonSerialized] public string fileId;

    // True, якщо якусь кімнату у файлі не вдалося прочитати (callback нижче сам не може повернути результат)
    public bool LoadedWithErrors { get; private set; }

    public static LevelData Create(string name, int roomWidth, int roomHeight)
    {
        return new LevelData
        {
            name = name,
            roomWidth = roomWidth,
            roomHeight = roomHeight,
            fileId = Guid.NewGuid().ToString("N")
        };
    }

    public RoomData GetRoom(int x, int y)
    {
        foreach (RoomData room in rooms)
            if (room.x == x && room.y == y) return room;
        return null;
    }

    // Для випадку, коли дизайнер заходить у кімнату, якої ще не існує
    public RoomData GetOrCreateRoom(int x, int y)
    {
        RoomData room = GetRoom(x, y);
        if (room == null)
        {
            room = RoomData.Create(x, y, roomWidth * roomHeight);
            rooms.Add(room);
        }
        return room;
    }
    // Прибирає з рівня порожні кімнати (вони з'являються просто від переходу стрілками в редакторі)
    public void RemoveEmptyRooms()
    {
        rooms.RemoveAll(r => r.IsEmpty);
    }

    // Чи є вже в рівні (в усіх кімнатах) об'єкт цього типу, окрім 'ignore'
    public bool HasEntity(string typeId, EntityData ignore = null)
    {
        foreach (RoomData room in rooms)
            foreach (EntityData entity in room.entities)
                if (entity.typeId == typeId && entity != ignore) return true;
        return false;
    }

    public EntityData FindEntity(string typeId, out RoomData room)
    {
        foreach (RoomData r in rooms)
        {
            foreach (EntityData entity in r.entities)
            {
                if (entity.typeId == typeId)
                {
                    room = r;
                    return entity;
                }
            }
        }
        room = null;
        return null;
    }

    public const string StartTypeId = "level_start";
    public const string FinishTypeId = "level_finish";

    // Рахує об'єкти цього типу в усіх кімнатах
    public int CountEntities(string typeId)
    {
        int count = 0;
        foreach (RoomData room in rooms)
            foreach (EntityData entity in room.entities)
                if (entity.typeId == typeId) count++;
        return count;
    }

    // Чи можна в цей рівень грати: рівно один старт і рівно один фініш.
    // Редактор відкриває й зберігає рівні без них, тож перевіряє це лише гра.
    public bool IsPlayable(out string problem)
    {
        int starts = CountEntities(StartTypeId);
        int finishes = CountEntities(FinishTypeId);

        if (starts != 1)
            problem = starts == 0 ? "У рівні немає старту." : "У рівні більше одного старту.";
        else if (finishes != 1)
            problem = finishes == 0 ? "У рівні немає фінішу." : "У рівні більше одного фінішу.";
        else
            problem = null;

        return problem == null;
    }
    // JsonUtility викликає ці два методи: сітки плиток перетворюються на текст безпосередньо перед збереженням і назад у сітки одразу після завантаження
    public void OnBeforeSerialize()
    {
        foreach (RoomData room in rooms)
            room.Pack();
    }

    public void OnAfterDeserialize()
    {
        // Файли, створені до появи цих налаштувань, їх не мають, а вручну відредагований файл може містити що завгодно
        difficulty = Math.Min(5, Math.Max(1, difficulty));
        if (music == null) music = "";

        LoadedWithErrors = false;
        foreach (RoomData room in rooms)
            if (!room.Unpack(roomWidth * roomHeight))
                LoadedWithErrors = true;
    }
}

/// <summary>
/// Одна кімната: два шари плиток і список об'єктів.
/// </summary>
[Serializable]
public class RoomData
{
    public int x;
    public int y;

    // Плитки в тому вигляді, в якому вони у файлі, по одному тексту на шар (див. TileCodec).
    // У клітинці можуть бути одночасно плитка землі та плитка фону.
    public string background;
    public string ground;

    // Об'єкти, по одному запису на кожен. Id видаються методом AddEntity і ніколи не використовуються повторно,
    // тож масив стану кімнати (відчинені двері, зібрані предмети...) завжди вказує на правильний об'єкт.
    public int nextEntityId = 1;
    public List<EntityData> entities = new List<EntityData>();

    // З чим працює редактор: id плиток, рядок за рядком, нижній рядок першим, індекс = y * roomWidth + x. 0 = порожньо.
    [NonSerialized] public int[] backgroundTiles;
    [NonSerialized] public int[] groundTiles;

    public static RoomData Create(int x, int y, int cellCount)
    {
        return new RoomData
        {
            x = x,
            y = y,
            backgroundTiles = new int[cellCount],
            groundTiles = new int[cellCount]
        };
    }

    public EntityData AddEntity(string typeId, int cellX, int cellY, ParamSet param)
    {
        EntityData entity = new EntityData { typeId = typeId, id = nextEntityId++, x = cellX, y = cellY, param = param };
        entities.Add(entity);
        return entity;
    }

    public void RemoveEntity(EntityData entity)
    {
        entities.Remove(entity); // його id повторно не видається
    }

    public void Pack()
    {
        background = TileCodec.Encode(backgroundTiles);
        ground = TileCodec.Encode(groundTiles);
    }
    // Порожня кімната: жодної плитки й жодного об'єкта
    public bool IsEmpty
    {
        get
        {
            if (entities.Count > 0) return false;
            foreach (int id in backgroundTiles) if (id != 0) return false;
            foreach (int id in groundTiles) if (id != 0) return false;
            return true;
        }
    }
    // Повертає false, якщо один із текстів плиток пошкоджено (тоді цей шар порожній)
    public bool Unpack(int cellCount)
    {
        bool backgroundOk = TileCodec.TryDecode(background, cellCount, out backgroundTiles);
        bool groundOk = TileCodec.TryDecode(ground, cellCount, out groundTiles);

        // У вручну відредагованому файлі id може дорівнювати лічильнику або бути більшим за нього
        foreach (EntityData entity in entities)
            nextEntityId = Math.Max(nextEntityId, entity.id + 1);

        return backgroundOk && groundOk;
    }
}
