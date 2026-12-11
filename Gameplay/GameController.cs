using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// «Мозок» сцени гри: бере рівень, який вибрали в меню (LevelSession), ще раз перевіряє,
/// що в нього можна грати, будує кімнату зі стартом, ставить туди гравця, запускає таймер,
/// переносить гравця між кімнатами, коли він підходить до краю, і веде смерть та відродження.
/// </summary>
public class GameController : MonoBehaviour
{
    // Перехід відбувається, коли колайдер гравця ближче за стільки до краю кімнати
    private const float TriggerDistance = 0.5f;
    // На такій відстані від протилежного краю гравець з'являється. Вона більша за TriggerDistance,
    // тож він не повертається назад у кімнату, з якої щойно вийшов.
    private const float ArrivalDistance = 0.6f;

    // Смерть триває три етапи по стільки кадрів (FixedUpdate): згасання гравця, поява чорного екрана, його зникнення.
    // Гравець не керує персонажем лише до відродження (кінець другого етапу), а чорний екран зникає вже під його керуванням.
    private const int FadeFrames = 10;

    // Після появи екрана завершення гри стільки секунд будь-яке натискання ще ігнорується
    private const float GameOverDelay = 1f;

    // За кожні стільки очок гравець отримує додаткове життя
    private const int PointsPerLife = 1000;

    [SerializeField] private GameRoom room;
    [SerializeField] private GameCamera gameCamera;
    [SerializeField] private PlayerController player;
    [SerializeField] private LevelTimer timer;
    [SerializeField] private UnityEngine.UI.Image fadeImage; // чорне зображення на весь екран, спочатку прозоре
    [SerializeField] private LevelCompleteWindow completeWindow;
    [SerializeField] private GameObject gameOverScreen; // необов'язково: напис поверх чорного екрана, спочатку вимкнений
    [SerializeField] private int startLives = 5;
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Level (used when the Game scene is started directly)")]
    [Tooltip("Name of the level's file, without .json. Used only when no level was chosen in the main menu.")]
    [SerializeField] private string levelFile = "Test level";

    // Стан гравця на вході в кімнату: за ним він відродиться після смерті
    private struct Snapshot
    {
        public RoomData room;
        public Vector2 position;
        public Vector2 velocity;
        public PlayerController.State state;
    }

    private LevelData level;
    private Snapshot respawn;
    private bool ready;
    private bool dying;
    private bool gameOver;
    private bool completed;
    private bool leaving;
    private float gameOverTime;
    private Inventory inventory;
    private int rewardedThousands; // скільки тисяч очок уже оплачено життями
    private bool fadingOut; // чорний екран зникає (триває і тоді, коли гравець уже керує персонажем)
    private int deathFrame;
    private int fadeOutFrame;
    private int lives;

    public int Lives => lives;

    // Спрацьовує, коли змінюється кількість життів (на це підписується HUD)
    public event System.Action LivesChanged;

    // Відстані від позиції гравця до країв його колайдера. Зчитуються один раз, тож зміна розміру
    // чи зсуву колайдера не вимагає правок у коді.
    private float left;
    private float right;
    private float bottom;
    private float top;

    private void Start()
    {
        // Рівень кампанії вбудований у гру (TextAsset), рівень гравця лежить файлом у папці Levels
        TextAsset campaignLevel = LevelSession.CampaignLevel;
        string fileId;
        if (campaignLevel != null)
        {
            fileId = campaignLevel.name;
            level = LevelStorage.Parse(campaignLevel.text, fileId, fileId);
        }
        else
        {
            fileId = string.IsNullOrEmpty(LevelSession.FileId) ? levelFile : LevelSession.FileId;
            level = LevelStorage.Load(fileId);
        }

        if (level == null)
        {
            ExitToMenu($"The level '{fileId}' could not be loaded.");
            return;
        }

        // Меню вже не дає запустити такий рівень, але сцену можна відкрити й іншим шляхом
        if (!level.IsPlayable(out string problem))
        {
            ExitToMenu($"The level '{fileId}' can't be played: {problem}");
            return;
        }

        // IsPlayable гарантує рівно один старт
        EntityData start = level.FindEntity(LevelData.StartTypeId, out RoomData startRoom);

        MeasureCollider();
        gameCamera.Fit(level.roomWidth, level.roomHeight);
        room.Load(level, startRoom);

        // Колайдер гравця стає нижньою межею на нижню межу старту, а центром у центр старту
        Vector2 bottomCenter = room.BottomCenterOf(start);
        Vector2 position = new Vector2(bottomCenter.x - (right - left) / 2f, bottomCenter.y + bottom);
        player.Place(position, PlayerController.State.Standing);
        SaveRespawnPoint(); // поки гравець не вийшов із першої кімнати, він відроджується тут, де з'явився

        lives = startLives;
        LivesChanged?.Invoke();

        inventory = player.GetComponent<Inventory>();
        rewardedThousands = inventory.Score / PointsPerLife;
        inventory.Changed += OnScoreChanged;
        SetFade(0f);
        player.Died += OnPlayerDied;
        LevelFinish.Reached += OnLevelFinished;

        AudioManager.Instance.PlayLevelMusic(level.music);

        timer.Begin();
        ready = true;
    }

    // Екран завершення гри: через секунду після появи будь-яка клавіша чи кнопка миші веде в головне меню
    private void Update()
    {
        if (!gameOver || leaving) return;

        if (Time.unscaledTime - gameOverTime >= GameOverDelay && Input.anyKeyDown)
        {
            leaving = true;
            SceneManager.LoadScene(mainMenuScene);
        }
    }

    private void FixedUpdate()
    {
        if (!ready || gameOver || completed) return;

        UpdateFadeOut();

        if (dying)
        {
            UpdateDeath();
            return; // під час смерті переходів між кімнатами немає, щоб не перезаписати точку відродження
        }

        Vector3 p = player.transform.position;
        int dx = 0;
        int dy = 0;
        if (p.x + right >= level.roomWidth - TriggerDistance) dx = 1;
        else if (p.x - left <= TriggerDistance) dx = -1;
        else if (p.y + top >= level.roomHeight - TriggerDistance) dy = 1;
        else if (p.y - bottom <= TriggerDistance) dy = -1;
        if (dx == 0 && dy == 0) return;

        // Немає сусідньої кімнати: гравця тримає невидима стіна, переходу немає
        RoomData next = level.GetRoom(room.Current.x + dx, room.Current.y + dy);
        if (next == null) return;

        ChangeRoom(next, dx, dy, p);
    }

    // ---------- Переходи між кімнатами ----------

    // Гравець зберігає швидкість і стан, а друга координата лишається такою самою
    private void ChangeRoom(RoomData next, int dx, int dy, Vector3 p)
    {
        Vector2 position = p;
        if (dx == 1) position.x = ArrivalDistance + left;
        else if (dx == -1) position.x = level.roomWidth - ArrivalDistance - right;
        else if (dy == 1) position.y = ArrivalDistance + bottom;
        else position.y = level.roomHeight - ArrivalDistance - top;

        PlayerController.State state = player.CurrentState;
        Vector2 velocity = player.CurrentVelocity;

        // Кімнату треба збудувати до Place: за тим, чого торкається гравець, він знаходить мотузку чи драбину
        room.Load(level, next);
        player.Place(position, state, velocity);
        SaveRespawnPoint();
    }

    private void SaveRespawnPoint()
    {
        respawn = new Snapshot
        {
            room = room.Current,
            position = player.transform.position,
            velocity = player.CurrentVelocity,
            state = player.CurrentState
        };
    }

    // ---------- Смерть і відродження ----------

    private void OnPlayerDied()
    {
        if (!ready || dying || completed) return; // кілька небезпек можуть вбити гравця в одному кадрі

        dying = true;
        deathFrame = 0;
        player.ControlLocked = true;
        AudioManager.Instance.PlaySfx(AudioManager.Sfx.Death);
    }

    // Кадри смерті: 1-10 гравець згасає на 10% за кадр, 11-20 чорний екран з'являється на 10% за кадр.
    // На 20-му життя забирається, кімната перебудовується, гравець відроджується і знову керує персонажем.
    // Чорний екран після цього ще 10 кадрів зникає (UpdateFadeOut).
    private void UpdateDeath()
    {
        deathFrame++;

        if (deathFrame <= FadeFrames)
        {
            player.SetOpacity(1f - deathFrame / (float)FadeFrames);
        }
        else
        {
            SetFade((deathFrame - FadeFrames) / (float)FadeFrames);
            if (deathFrame == 2 * FadeFrames) LoseLife();
        }
    }

    // Чорний екран вже повністю з'явився: забираємо життя. Якщо воно було останнім, гра закінчується,
    // інакше кімната перебудовується (вбиті вороги й підібрані предмети лишаються такими),
    // гравець повертається туди, де був при вході в кімнату, і одразу отримує керування.
    private void LoseLife()
    {
        lives--;
        LivesChanged?.Invoke();
        if (lives < 0)
        {
            gameOver = true;
            gameOverTime = Time.unscaledTime;
            timer.Stop();
            if (gameOverScreen != null) gameOverScreen.SetActive(true);
            return;
        }

        room.Load(level, respawn.room);
        player.Place(respawn.position, respawn.state, respawn.velocity);
        player.SetOpacity(1f);

        dying = false;
        player.ControlLocked = false;
        fadingOut = true;
        fadeOutFrame = 0;
    }

    // Чорний екран зникає на 10% за кадр. Триває незалежно від смерті: якщо гравець помре знову,
    // поява нового чорного екрана починається з 11-го кадру, коли цей уже зник.
    private void UpdateFadeOut()
    {
        if (!fadingOut) return;

        fadeOutFrame++;
        SetFade(1f - fadeOutFrame / (float)FadeFrames);
        if (fadeOutFrame == FadeFrames) fadingOut = false;
    }

    // Кожна нова тисяча очок дає життя. Якщо за раз набрано кілька тисяч (наприклад, 950 -> 3100), життів буде стільки ж.
    // Inventory.Changed спрацьовує й від слотів, але повторна перевірка нічого не додає.
    private void OnScoreChanged()
    {
        int thousands = inventory.Score / PointsPerLife;
        if (thousands <= rewardedThousands) return;

        lives += thousands - rewardedThousands;
        rewardedThousands = thousands;
        LivesChanged?.Invoke();
    }

    private void SetFade(float opacity)
    {
        fadeImage.color = new Color(0f, 0f, 0f, opacity);
    }

    // ---------- Пауза ----------

    // Паузу дозволено лише тоді, коли гра йде: не під час смерті, не після фінішу чи кінця гри
    public bool CanPause => ready && !dying && !gameOver && !completed;

    // Пауза зупиняє фізику й усі об'єкти (Time.timeScale = 0) і блокує керування гравцем.
    // Блокування потрібне, бо Update гравця працює і на паузі, а натиснутий там стрибок спрацював би після неї.
    public void SetPaused(bool paused)
    {
        Time.timeScale = paused ? 0f : 1f;
        player.ControlLocked = paused;
        AudioManager.Instance.SetPaused(paused);
    }

    // ---------- Фініш ----------

    // Гравець торкнувся фінішу: таймер зупиняється, світ завмирає, результат записується в рекорди,
    // і показується підсумковий екран з рахунком і часом
    private void OnLevelFinished()
    {
        if (!ready || dying || gameOver || completed) return; // кілька колайдерів гравця можуть торкнутися фінішу за один кадр

        completed = true;
        timer.Stop();
        player.ControlLocked = true;

        AudioManager.Instance.StopMusic();
        AudioManager.Instance.PlaySfx(AudioManager.Sfx.Win);

        // Чорний екран, що ще зникав після відродження, не має лишитися над підсумком (FixedUpdate вже не працюватиме)
        fadingOut = false;
        SetFade(0f);

        int score = inventory.Score;
        float time = timer.Elapsed;

        // Попередній рекорд беремо до запису нового, щоб побачити, чи його побито
        bool newScoreRecord = true;
        bool newTimeRecord = true;
        if (!string.IsNullOrEmpty(level.revision))
        {
            if (RecordStorage.LoadAll().TryGetValue(level.revision, out LevelRecord previous))
            {
                newScoreRecord = score > previous.bestScore;
                newTimeRecord = time < previous.bestTime;
            }
            RecordStorage.Submit(level.revision, score, time);
        }

        Time.timeScale = 0f; // фізика й об'єкти завмирають; повертається в OnDestroy
        completeWindow.Show(score, time, newScoreRecord, newTimeRecord);
    }

    private void OnDestroy()
    {
        LevelFinish.Reached -= OnLevelFinished; // статична подія пережила б сцену
        if (inventory != null) inventory.Changed -= OnScoreChanged;
        Time.timeScale = 1f;
    }

    // ---------- Службове ----------

    private void MeasureCollider()
    {
        Physics2D.SyncTransforms();

        Bounds body = player.BodyBounds;
        Vector3 position = player.transform.position;
        left = position.x - body.min.x;
        right = body.max.x - position.x;
        bottom = position.y - body.min.y;
        top = body.max.y - position.y;
    }

    private void ExitToMenu(string reason)
    {
        Debug.LogError(reason);
        SceneManager.LoadScene(mainMenuScene);
    }
}
