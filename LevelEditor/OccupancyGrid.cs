/// <summary>
/// Який об'єкт стоїть на якій клітинці кімнати. У клітинці не більше одного об'єкта,
/// а предмети, об'єкти та вороги використовують цю одну сітку на всіх.
/// </summary>
public class OccupancyGrid
{
    private readonly EntityData[] cells;
    private readonly int width;
    private readonly int height;

    public OccupancyGrid(int width, int height)
    {
        this.width = width;
        this.height = height;
        cells = new EntityData[width * height];
    }

    // Чи вся ділянка (w x h клітинок, від x, y) лежить усередині кімнати?
    public bool Contains(int x, int y, int w = 1, int h = 1)
    {
        return x >= 0 && y >= 0 && x + w <= width && y + h <= height;
    }

    public EntityData At(int x, int y)
    {
        return Contains(x, y) ? cells[y * width + x] : null;
    }

    // True, якщо ділянка всередині кімнати і кожна клітинка порожня (клітинки, зайняті 'ignore', вважаються порожніми)
    public bool IsFree(int x, int y, int w, int h, EntityData ignore = null)
    {
        if (!Contains(x, y, w, h)) return false;

        for (int cy = y; cy < y + h; cy++)
        {
            for (int cx = x; cx < x + w; cx++)
            {
                EntityData holder = cells[cy * width + cx];
                if (holder != null && holder != ignore) return false;
            }
        }
        return true;
    }

    public void Place(EntityData entity, int x, int y, int w, int h)
    {
        for (int cy = y; cy < y + h; cy++)
            for (int cx = x; cx < x + w; cx++)
                cells[cy * width + cx] = entity;
    }

    // Очищає лише клітинки, які справді належать цьому об'єкту
    public void Remove(EntityData entity, int x, int y, int w, int h)
    {
        for (int cy = y; cy < y + h; cy++)
        {
            for (int cx = x; cx < x + w; cx++)
            {
                if (cells[cy * width + cx] == entity)
                    cells[cy * width + cx] = null;
            }
        }
    }
}
