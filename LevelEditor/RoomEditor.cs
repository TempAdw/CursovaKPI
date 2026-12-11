using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// «Мозок» редактора рівнів: ввід мишею в панелі кімнати, активний інструмент, виділення,
/// перемикання між кімнатами та збереження. Сама кімната — справа RoomView.
/// </summary>
public class RoomEditor : MonoBehaviour
{
    private enum Mode { Select, PaintTile, PlaceObject, Erase }

    [Header("Scene")]
    [SerializeField] private Camera editorCamera;
    [SerializeField] private RoomView roomView;
    [SerializeField] private RoomViewport viewport;
    [SerializeField] private Palette palette;
    [SerializeField] private ParameterPanel parameterPanel;

    [Header("Control panel")]
    [SerializeField] private UnityEngine.UI.Button upButton;
    [SerializeField] private UnityEngine.UI.Button downButton;
    [SerializeField] private UnityEngine.UI.Button leftButton;
    [SerializeField] private UnityEngine.UI.Button rightButton;
    [SerializeField] private UnityEngine.UI.Button eraseButton;
    [SerializeField] private UnityEngine.UI.Button saveButton;
    [SerializeField] private UnityEngine.UI.Button globalSettingsButton;
    [SerializeField] private UnityEngine.UI.Button exitButton;
    [SerializeField] private TMP_Text roomLabel;
    [SerializeField] private TMP_Text cellLabel; // координати клітинки під курсором

    [Header("Popup windows")]
    [SerializeField] private GlobalSettingsWindow settingsWindow;
    [SerializeField] private ExitConfirmWindow exitWindow;

    [Header("Level (used when the editor scene is started directly)")]
    [Tooltip("Used only when the editor scene is started directly, without the main menu.")]
    [SerializeField] private string levelFile = "Test level";
    [SerializeField] private int roomWidth = 32;
    [SerializeField] private int roomHeight = 16;

    private static readonly Color ValidColor = new Color(0f, 1f, 0f, 0.35f);
    private static readonly Color InvalidColor = new Color(1f, 0f, 0f, 0.35f);
    private static readonly Color EraseColor = new Color(1f, 0.6f, 0f, 0.45f);

    private LevelData level;
    private RoomData room;
    private Mode mode = Mode.Select;
    private bool brushIsGround;
    private int brushTileId;
    private ObjectTypeDef brushObject;
    private Vector2Int brushSize;
    private EntityData selected;
    private ParamSet lastValidParams;
    private bool dragging; // кнопку миші натиснули всередині кімнати (щоб малювання не починалося з кнопки)
    private EntityData dragged;     // об'єкт, який зараз тягнуть мишею (null, якщо нікого)
    private Vector2Int dragOffset;  // за яку клітинку об'єкта його схопили (відносно його нижньої лівої клітинки)
    private Vector2Int dragStart;   // де об'єкт стояв до початку перетягування (для скасування)
    private Vector2Int shownCell = new Vector2Int(-1, -1); // що зараз написано в cellLabel

    private void Start()
    {
        AudioManager.Instance.StopMusic(); // у редакторі музики немає

        // Меню передає id рівня через LevelSession; якщо сцену запущено напряму, береться levelFile
        string fileId = string.IsNullOrEmpty(LevelSession.FileId) ? levelFile : LevelSession.FileId;

        if (LevelStorage.Exists(fileId))
        {
            level = LevelStorage.Load(fileId);
        }
        else
        {
            level = LevelData.Create("New level", roomWidth, roomHeight);
            level.fileId = fileId;
        }

        if (level == null)
        {
            enabled = false; // файл пошкоджений: не редагуємо його (збереження перезаписало б його)
            return;
        }

        viewport.Fit(level.roomWidth, level.roomHeight);
        ShowRoom(level.rooms.Count > 0 ? level.rooms[0] : level.GetOrCreateRoom(0, 0));

        palette.TileChosen += OnTileChosen;
        palette.ObjectChosen += OnObjectChosen;
        parameterPanel.Changed += OnParametersChanged;

        upButton.onClick.AddListener(() => GoToRoom(0, 1));
        downButton.onClick.AddListener(() => GoToRoom(0, -1));
        leftButton.onClick.AddListener(() => GoToRoom(-1, 0));
        rightButton.onClick.AddListener(() => GoToRoom(1, 0));
        eraseButton.onClick.AddListener(ToggleErase);
        saveButton.onClick.AddListener(Save);
        globalSettingsButton.onClick.AddListener(() => settingsWindow.Open(level));
        exitButton.onClick.AddListener(exitWindow.Open);
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            CancelDrag();
            SetMode(Mode.Select);
        }

        Vector3 world = editorCamera.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cell = roomView.WorldToCell(new Vector3(world.x, world.y, 0f));
        ShowCellCoordinates(cell);
        bool overRoom = !EventSystem.current.IsPointerOverGameObject() && roomView.InRoom(cell.x, cell.y);

        if (Input.GetMouseButtonDown(0)) dragging = overRoom;
        if (Input.GetMouseButtonUp(0))
        {
            dragging = false;
            dragged = null; // кнопку відпустили: об'єкт уже стоїть там, де його залишили
        }

        if (!overRoom)
        {
            roomView.HideCursor();
            return;
        }

        UpdateCursor(cell);
        HandleMouse(cell);
    }

    // ---------- Миша ----------

    private void HandleMouse(Vector3Int cell)
    {
        switch (mode)
        {
            case Mode.Select:
                if (Input.GetMouseButtonDown(0)) SelectAt(cell);
                else if (dragged != null && Input.GetMouseButton(0)) DragTo(cell);
                break;

            case Mode.PaintTile:
                // Утримання кнопки малює цілу лінію плиток
                if (dragging && Input.GetMouseButton(0))
                    roomView.PaintTile(brushIsGround, cell.x, cell.y, brushTileId);
                break;

            case Mode.PlaceObject:
                if (Input.GetMouseButtonDown(0))
                    roomView.TryPlace(brushObject, cell.x, cell.y);
                break;

            case Mode.Erase:
                if (Input.GetMouseButtonDown(0))
                    Erase(cell);
                break;
        }
    }

    // Зелений = тут можна розмістити, червоний = не можна. Помаранчевий = гумка.
    private void UpdateCursor(Vector3Int cell)
    {
        switch (mode)
        {
            case Mode.PaintTile:
                bool canPaint = !brushIsGround || roomView.CanPaintGround(cell.x, cell.y);
                roomView.ShowCursor(cell.x, cell.y, 1, 1, canPaint ? ValidColor : InvalidColor);
                break;

            case Mode.PlaceObject:
                bool canPlace = roomView.CanPlace(brushObject, cell.x, cell.y, brushSize.x, brushSize.y);
                roomView.ShowCursor(cell.x, cell.y, brushSize.x, brushSize.y, canPlace ? ValidColor : InvalidColor);
                break;

            case Mode.Erase:
                roomView.ShowCursor(cell.x, cell.y, 1, 1, EraseColor);
                break;

            default:
                ShowDragCursor(cell); // у режимі вибору курсор видно лише під час перетягування
                break;
        }
    }

    // Під час перетягування показує, де об'єкт стане, якщо відпустити кнопку (зелений — є місце, червоний — немає)
    private void ShowDragCursor(Vector3Int cell)
    {
        if (dragged == null)
        {
            roomView.HideCursor();
            return;
        }

        Vector2Int size = roomView.SizeOf(dragged);
        int x = cell.x - dragOffset.x;
        int y = cell.y - dragOffset.y;
        bool canStand = roomView.CanPlace(roomView.DefOf(dragged), x, y, size.x, size.y, dragged);
        roomView.ShowCursor(x, y, size.x, size.y, canStand ? ValidColor : InvalidColor);
    }

    // Одна річ за клік: спочатку об'єкт, потім плитка землі, потім плитка фону
    private void Erase(Vector3Int cell)
    {
        EntityData entity = roomView.EntityAt(cell.x, cell.y);
        if (entity != null)
        {
            if (entity == selected) Select(null);
            roomView.RemoveEntity(entity);
            return;
        }

        if (roomView.PaintTile(true, cell.x, cell.y, 0)) return;
        roomView.PaintTile(false, cell.x, cell.y, 0);
    }

    // Координати клітинки під курсором, обмежені межами кімнати (також коли курсор поза кімнатою).
    // Текст змінюється лише тоді, коли клітинка інша, щоб не створювати рядок щокадру.
    private void ShowCellCoordinates(Vector3Int cell)
    {
        if (cellLabel == null) return;

        Vector2Int clamped = new Vector2Int(
            Mathf.Clamp(cell.x, 0, level.roomWidth - 1) + 1,
            Mathf.Clamp(cell.y, 0, level.roomHeight - 1) + 1);
        if (clamped == shownCell) return;

        shownCell = clamped;
        cellLabel.text = clamped.x + ", " + clamped.y;
    }

    // ---------- Інструменти ----------

    private void SetMode(Mode newMode)
    {
        mode = newMode;
        if (newMode != Mode.Select) Select(null);
    }

    private void OnTileChosen(bool ground, int id)
    {
        brushIsGround = ground;
        brushTileId = id;
        SetMode(Mode.PaintTile);
    }

    private void OnObjectChosen(ObjectTypeDef def)
    {
        brushObject = def;
        brushSize = def.GetSize(def.CreateDefaults());
        SetMode(Mode.PlaceObject);
    }

    private void ToggleErase()
    {
        SetMode(mode == Mode.Erase ? Mode.Select : Mode.Erase);
    }

    // ---------- Виділення та параметри ----------

    private void SelectAt(Vector3Int cell)
    {
        EntityData entity = roomView.EntityAt(cell.x, cell.y);
        bool canSelect = entity != null && roomView.DefOf(entity).selectable;
        Select(canSelect ? entity : null);

        // Затиснута кнопка миші на вибраному об'єкті починає його перетягування
        if (canSelect)
        {
            dragged = entity;
            dragOffset = new Vector2Int(cell.x - entity.x, cell.y - entity.y);
            dragStart = new Vector2Int(entity.x, entity.y);
        }
    }

    // Об'єкт іде за мишею клітинка за клітинкою, а туди, де немає місця, не заходить
    private void DragTo(Vector3Int cell)
    {
        roomView.TryMove(dragged, cell.x - dragOffset.x, cell.y - dragOffset.y);
    }

    // Права кнопка або Esc під час перетягування повертають об'єкт на місце
    private void CancelDrag()
    {
        if (dragged == null) return;

        roomView.TryMove(dragged, dragStart.x, dragStart.y);
        dragged = null;
    }

    private void Select(EntityData entity)
    {
        selected = entity;
        roomView.Select(entity);

        if (entity == null)
        {
            parameterPanel.Show(null, null);
            return;
        }

        lastValidParams = entity.param.Clone();
        parameterPanel.Show(entity, roomView.DefOf(entity));
    }

    private void OnParametersChanged()
    {
        if (selected == null) return;

        if (roomView.Refit(selected))
        {
            lastValidParams = selected.param.Clone();
        }
        else
        {
            // Новий розмір там не вміщається: повертаємо останні значення, які вміщалися
            selected.param = lastValidParams.Clone();
            parameterPanel.Show(selected, roomView.DefOf(selected));
        }
    }

    // ---------- Кімнати та збереження ----------

    private void GoToRoom(int dx, int dy)
    {
        ShowRoom(level.GetOrCreateRoom(room.x + dx, room.y + dy));
    }

    private void ShowRoom(RoomData target)
    {
        Select(null);
        room = target;
        roomView.Show(level, room);
        roomLabel.text = room.x + ", " + room.y;
    }

    private void Save()
    {
        level.RemoveEmptyRooms(); // у файл порожні кімнати не потрапляють
        bool saved = LevelStorage.Save(level);

        // Кімната, яка відкрита зараз, могла бути порожньою й зникнути зі списку: повертаємо її,
        // щоб редагування продовжилося і все, що в ній намалюють, збереглося наступного разу
        if (level.GetRoom(room.x, room.y) == null) level.rooms.Add(room);

        if (saved)
            Debug.Log("Level saved to " + LevelStorage.GetPath(level.fileId));
    }
}
