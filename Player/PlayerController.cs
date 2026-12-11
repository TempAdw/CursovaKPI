using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public enum State { Standing, Walking, MidJump, Falling, OnRope, OnPole, OnLadder }

    [Header("Colliders")]
    [SerializeField] Collider2D bodyCollider;    // суцільний колайдер; береться з цього об'єкта, якщо поле порожнє
    [SerializeField] BoxCollider2D feetSensor;   // тонкий тригерний бокс по центру нижнього краю тіла
    [SerializeField] BoxCollider2D climbSensor;  // "особливий" тригерний колайдер, що торкається мотузок, жердин і драбин

    [Header("Layers")]
    [SerializeField] LayerMask groundMask;
    [SerializeField] LayerMask climbableMask;

    [Header("Ground and air")]
    [SerializeField] float walkSpeed = 4f;
    [SerializeField] float jumpSpeed = 9f;
    [SerializeField] float gravityScale = 3f;
    [SerializeField] float maxFallSpeed = 12f;
    [SerializeField] bool steerWhileFalling = false;   // MidJump завжди можна керувати

    [Header("Stairs")]
    [SerializeField] float stepHeight = 1.1f;   // максимальна висота, на яку гравець піднімається або спускається, не стрибаючи й не падаючи

    [Header("Climbing")]
    [SerializeField] float ropeSpeed = 3f;
    [SerializeField] float poleSpeed = 4f;
    [SerializeField] float ladderSpeed = 3f;
    [SerializeField] float ladderEntryZone = 0.2f;     // наскільки близько до краю драбини мають бути ноги, щоб на неї вчепитись
    [SerializeField] float ladderEndTolerance = 0.05f; // наскільки близько до краю драбини вважається "дісталися кінця"
    [SerializeField] int ropeRegrabDelay = 15;         // кроки фізики після зістрибування з мотузки, перш ніж можна схопити будь-яку мотузку

    [Header("Animation")]
    [SerializeField] Animator animator;   // на дочірньому об'єкті зі спрайтом; шукається серед дочірніх, якщо поле порожнє
    [SerializeField] SpriteRenderer sprite;   // віддзеркалюється, щоб дивитися вліво / вправо; шукається серед дочірніх, якщо поле порожнє
    [SerializeField] bool spriteFacesRight = true;   // вимкнено, якщо спрайт намальований обличчям уліво

    const float StepProbe = 0.1f;        // наскільки близько до стіни має бути гравець, щоб піднятися на сходинку
    const float MinStep = 0.02f;         // менші горбки ігноруються
    const float StepAhead = 0.1f;        // наскільки далеко за сходинкою перевіряється наявність місця при підйомі
    const float StepRaySpacing = 0.5f;   // промені для спуску розташовані не далі за цю відстань один від одного по ширині тіла
    const float RayInset = 0.05f;        // промені для спуску починаються на цій висоті над низом тіла

    static readonly int ClimbSpeedParam = Animator.StringToHash("climb_speed");

    public State CurrentState => state;

    // Для звуків: початок стрибка і приземлення (після стрибка чи падіння, але не після підйому на сходинку)
    public event System.Action Jumped;
    public event System.Action Landed;

    // Поки true, гравець не керує персонажем (під час смерті)
    public bool ControlLocked { get; set; }

    // Прозорість спрайта від 0 (невидимий) до 1
    public void SetOpacity(float opacity)
    {
        if (sprite == null) return;

        Color color = sprite.color;
        color.a = opacity;
        sprite.color = color;
    }

    public Bounds BodyBounds => bodyCollider.bounds;
    public Vector2 CurrentVelocity => rb.linearVelocity;

    Rigidbody2D rb;
    State state = State.Standing;
    Vector2 input;
    bool jumpPressed;
    bool quietLanding;   // гравця піднято на сходинку: його приземлення на неї без звуку

    int ropeCooldown;    // скільки кроків фізики лишилось, перш ніж знову можна схопити мотузку (задається при зістрибуванні з неї)
    ContactFilter2D climbFilter;
    ContactFilter2D groundFilter;
    readonly Collider2D[] hits = new Collider2D[8];
    readonly RaycastHit2D[] castHits = new RaycastHit2D[8];
    readonly List<Climbable> touching = new List<Climbable>();

    Vector2 Velocity
    {
        get => rb.linearVelocity;
        set => rb.linearVelocity = value;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = gravityScale;

        if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();

        climbFilter = new ContactFilter2D { useTriggers = true };
        climbFilter.SetLayerMask(climbableMask);

        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetLayerMask(groundMask);
    }

    void Start() => PlayAnimation();

    void OnDisable() => SetGroundCollision(true);

    void Update()
    {
        // Під час смерті ввід ігнорується
        input = ControlLocked ? Vector2.zero : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (!ControlLocked && Input.GetButtonDown("Jump")) jumpPressed = true;

        UpdateFacing();
    }

    void FixedUpdate()
    {
        if (ropeCooldown > 0) ropeCooldown--;

        bool grounded = IsGrounded();
        ScanClimbables();

        switch (state)
        {
            case State.Standing:
            case State.Walking: UpdateGround(grounded); break;
            case State.MidJump:
            case State.Falling: UpdateAir(grounded); break;
            case State.OnRope: UpdateRope(grounded); break;
            case State.OnPole: UpdatePole(grounded); break;
            case State.OnLadder: UpdateLadder(grounded); break;
        }

        jumpPressed = false;
    }

    // Для відродження та зміни кімнат: поставити гравця в задане місце в заданому стані й з заданою швидкістю.
    // Для OnRope / OnPole / OnLadder не потрібно вказувати, що саме це за об'єкт: його буде знайдено за тим,
    // чого торкається сенсор лазіння гравця на наступному кроці фізики, тож кімнату треба збудувати заздалегідь.
    public void Place(Vector2 position, State newState, Vector2 velocity = default)
    {
        transform.position = new Vector3(position.x, position.y, -3f);
        Physics2D.SyncTransforms();   // щоб нові колайдери та нова позиція гравця одразу були доступні для запитів
        Velocity = velocity;
        jumpPressed = false;
        ropeCooldown = 0;
        SetState(newState);
    }


    // ---------- Стани ----------

    void UpdateGround(bool grounded)
    {
        // Гравець зійшов з краю: якщо земля близько внизу, спускаємося на неї замість падіння.
        // Лише під час руху, щоб платформа, яка зникає під нерухомим гравцем, усе ж змушувала його падати.
        bool moving = Mathf.Abs(Velocity.x) > 0.01f;
        if (!grounded && !(moving && TrySnapDown())) { SetState(State.Falling); return; }

        if (jumpPressed) { Jump(); return; }
        if (TryEnterLadder() || TryEnterRopeFromGround()) return;

        Velocity = new Vector2(input.x * walkSpeed, Velocity.y);

        bool pressingX = Mathf.Abs(input.x) > 0.01f;
        if (pressingX && TryStepUp(Mathf.Sign(input.x))) return;   // піднятий на сходинку, тепер у стані MidJump
        SetState(pressingX ? State.Walking : State.Standing);
    }

    void UpdateAir(bool grounded)
    {
        if (grounded && Velocity.y <= 0.01f)   // приземлився
        {
            bool quiet = quietLanding;
            SetState(State.Standing);
            if (!quiet) Landed?.Invoke();
            return;
        }
        if (!grounded && TryGrabRopeOrPole()) return;

        bool steer = state == State.MidJump || steerWhileFalling;
        float x = steer ? input.x * walkSpeed : 0f;
        Velocity = new Vector2(x, Mathf.Max(Velocity.y, -maxFallSpeed));
    }

    void UpdateRope(bool grounded)
    {
        Climbable rope = FindCurrent();
        if (rope == null) { SetState(State.Falling); return; }   // зісковзнув з кінця мотузки

        if (jumpPressed)
        {
            ropeCooldown = ropeRegrabDelay;   // на мить жодну мотузку схопити не можна
            Jump();
            return;
        }

        float y = input.y;
        if (y > 0f && climbSensor.bounds.max.y >= rope.Bounds.max.y) y = 0f;   // не можна лізти вище верхівки мотузки
        Velocity = new Vector2(0f, y * ropeSpeed);
        SetClimbAnimation(y);

        if (grounded && y < 0f) SetState(State.Standing);   // спустився до землі
    }

    void UpdatePole(bool grounded)
    {
        Climbable pole = FindCurrent();
        Velocity = new Vector2(0f, -poleSpeed);   // тут немає вводу: по жердині можна лише сповзати вниз
        SetClimbAnimation(1f);                    // гравець сповзає вниз, але кліп програється зі звичайною швидкістю

        if (grounded) SetState(State.Standing);
        else if (pole == null) SetState(State.Falling);   // зісковзнув з нижнього кінця
    }

    void UpdateLadder(bool grounded)
    {
        Climbable ladder = FindCurrent();
        if (ladder == null) { SetState(State.Falling); return; }   // під сенсором немає драбини (запобіжник)

        float y = input.y;
        Velocity = new Vector2(0f, y * ladderSpeed);
        SetClimbAnimation(y);

        float feetY = feetSensor.bounds.center.y;
        bool atTop = feetY >= ladder.GroundTopY - ladderEndTolerance;
        bool atBottom = feetY <= ladder.GroundBottomY + ladderEndTolerance;

        // Єдиний спосіб зійти: ноги торкаються землі на тому кінці, до якого рухається гравець.
        if (grounded && ((y > 0f && atTop) || (y < 0f && atBottom)))
            SetState(State.Standing);
    }

    // ---------- Сходинки ----------

    // Земля внизу в межах stepHeight? Опускаємо гравця на неї.
    // Промені спрямовуються вниз по всій ширині тіла (не далі за StepRaySpacing один від одного),
    // тож вузький блок під будь-якою частиною тіла буде знайдено.
    bool TrySnapDown()
    {
        Bounds body = bodyCollider.bounds;
        float y = body.min.y + RayInset;
        float width = body.size.x - 0.04f;
        int rays = Mathf.CeilToInt(width / StepRaySpacing) + 1;

        float nearest = float.MaxValue;
        for (int i = 0; i < rays; i++)
        {
            float x = body.min.x + 0.02f + width * i / (rays - 1);
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, y), Vector2.down, stepHeight + RayInset, groundMask);
            if (hit.collider != null && hit.normal.y > 0.7f)   // лише поверхні, схожі на підлогу
                nearest = Mathf.Min(nearest, hit.distance - RayInset);
        }

        if (nearest > stepHeight) return false;

        rb.position += Vector2.down * Mathf.Max(nearest, 0f);
        Velocity = new Vector2(Velocity.x, 0f);
        return true;
    }

    // Іде в стіну, нижчу за stepHeight? Піднімаємо гравця біля неї й даємо йому зійти на неї
    // у стані MidJump (повне керування в повітрі, тож швидкість не змінюється). Повертає true, якщо гравця піднято.
    bool TryStepUp(float dir)
    {
        // 1. Чи є прямо перед нами стіна?
        int count = rb.Cast(Vector2.right * dir, groundFilter, castHits, StepProbe);
        RaycastHit2D wall = default;
        for (int i = 0; i < count; i++)
        {
            if (Mathf.Abs(castHits[i].normal.x) > 0.9f) { wall = castHits[i]; break; }
        }
        if (wall.collider == null) return false;

        // 2. Яка вона висока? Перевіряємо з висоти stepHeight над ногами, трохи всередині стіни.
        Bounds body = bodyCollider.bounds;
        float feetY = body.min.y;
        Vector2 probe = new Vector2(wall.point.x + dir * 0.05f, feetY + stepHeight);
        if (Physics2D.OverlapPoint(probe, groundMask) != null) return false;   // стіна вища за stepHeight

        RaycastHit2D top = Physics2D.Raycast(probe, Vector2.down, stepHeight, groundMask);
        if (top.collider == null) return false;

        float rise = top.point.y - feetY;
        if (rise < MinStep) return false;

        // 3. Чи є місце — і там, куди гравця підніме, і трохи далі за сходинкою?
        float lift = rise + 0.02f;   // трохи із запасом, щоб гравець обминув кут сходинки
        Vector2 up = new Vector2(0f, lift);
        Vector2 ahead = new Vector2(dir * (wall.distance + StepAhead), lift);
        if (!HasRoom(body, up) || !HasRoom(body, ahead)) return false;

        // 4. Піднімаємо гравця прямо вгору й переходимо в MidJump: він зберігає горизонтальну швидкість,
        // переносить гравця на сходинку й приземляє його там, щойно ноги торкнуться її.
        rb.position += up;
        Velocity = new Vector2(Velocity.x, 0f);
        SetState(State.MidJump);
        quietLanding = true;
        return true;
    }

    bool HasRoom(Bounds body, Vector2 offset)
    {
        Vector2 size = body.size - new Vector3(0.04f, 0.04f, 0f);
        return Physics2D.OverlapBox(body.center + (Vector3)offset, size, 0f, groundMask) == null;
    }

    // ---------- Переходи ----------

    void Jump()
    {
        SetState(State.MidJump);
        Velocity = new Vector2(input.x * walkSpeed, jumpSpeed);
        Jumped?.Invoke();
    }

    // Мотузка, яку гравець може схопити просто зараз: жодної на мить після зістрибування з мотузки, і жодної, поки
    // його сенсор виступає над верхівкою мотузки (гравець висів би вище, ніж будь-коли зможе піднятися).
    Climbable GrabbableRope()
    {
        if (ropeCooldown > 0) return null;

        Climbable rope = Touching(ClimbableType.Rope);
        if (rope != null && climbSensor.bounds.max.y > rope.Bounds.max.y) return null;
        return rope;
    }

    bool TryGrabRopeOrPole()
    {
        Climbable rope = GrabbableRope();
        if (rope != null) { EnterClimb(rope, State.OnRope); return true; }

        Climbable pole = Touching(ClimbableType.Pole);
        if (pole != null) { EnterClimb(pole, State.OnPole); return true; }

        return false;
    }

    bool TryEnterRopeFromGround()
    {
        Climbable rope = GrabbableRope();
        if (rope == null || input.y < 0.01f) return false;   // лише натисканням вгору

        EnterClimb(rope, State.OnRope);
        return true;
    }

    bool TryEnterLadder()
    {
        Climbable ladder = Touching(ClimbableType.Ladder);
        if (ladder == null || Mathf.Abs(input.y) < 0.01f) return false;

        float feetY = feetSensor.bounds.center.y;
        bool atBottom = Mathf.Abs(feetY - ladder.GroundBottomY) <= ladderEntryZone;
        bool atTop = Mathf.Abs(feetY - ladder.GroundTopY) <= ladderEntryZone;

        // Лише з нижнього сегмента вгору або з верхнього сегмента вниз.
        if ((input.y > 0f && atBottom) || (input.y < 0f && atTop))
        {
            EnterClimb(ladder, State.OnLadder);
            return true;
        }
        return false;
    }

    void EnterClimb(Climbable target, State next)
    {
        rb.position = new Vector2(target.CenterX, rb.position.y);   // висимо на центральній лінії
        Velocity = Vector2.zero;
        SetState(next);
    }

    void SetState(State next)
    {
        if (next == state) return;

        if (state == State.OnLadder) SetGroundCollision(true);
        if (next == State.OnLadder) SetGroundCollision(false);   // проходити крізь стіни по вертикалі

        if (next != State.MidJump) quietLanding = false;

        bool climbing = next == State.OnRope || next == State.OnPole || next == State.OnLadder;
        rb.gravityScale = climbing ? 0f : gravityScale;
        state = next;
        PlayAnimation();
    }

    // Кожен стан має анімацію з такою самою назвою в Animator (Standing, Walking, MidJump...).
    void PlayAnimation()
    {
        if (animator != null) animator.Play("player_" + state.ToString());
    }

    // Кліпи лазіння відтворюються вперед при русі вгору, назад при русі вниз і завмирають, коли гравець не рухається:
    // параметр Animator "climb_speed" дорівнює 1, -1 або 0.
    void SetClimbAnimation(float y)
    {
        if (animator != null)
            animator.SetFloat(ClimbSpeedParam, Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y));
    }

    // Дивитися в той бік, куди керує гравець, але лише поки він справді може рухатися вбік.
    void UpdateFacing()
    {
        bool canTurn = state == State.Standing || state == State.Walking || state == State.MidJump
                       || (state == State.Falling && steerWhileFalling);
        if (sprite == null || !canTurn || Mathf.Abs(input.x) < 0.01f) return;

        bool left = input.x < 0f;
        sprite.flipX = !spriteFacesRight ? left : !left;
    }

    // ---------- Сенсори ----------

    bool IsGrounded()
    {
        Bounds b = feetSensor.bounds;
        return Physics2D.OverlapBox(b.center, b.size, 0f, groundMask) != null;
    }

    void ScanClimbables()
    {
        touching.Clear();

        Bounds b = climbSensor.bounds;
        int count = Physics2D.OverlapBox(b.center, b.size, 0f, climbFilter, hits);
        for (int i = 0; i < count; i++)
        {
            Climbable c = hits[i].GetComponentInParent<Climbable>();
            if (c != null && !touching.Contains(c)) touching.Add(c);
        }
    }

    // Найближчий (по горизонталі) об'єкт для лазіння цього типу під сенсором або null.
    Climbable Touching(ClimbableType type)
    {
        Climbable best = null;
        float bestDistance = float.MaxValue;
        foreach (Climbable c in touching)
        {
            if (c.type != type) continue;

            float distance = Mathf.Abs(c.CenterX - rb.position.x);
            if (distance < bestDistance) { best = c; bestDistance = distance; }
        }
        return best;
    }

    // Мотузка / жердина / драбина, на якій перебуває гравець: знаходиться заново на кожному кроці за тим, чого торкається сенсор
    // (нічого не запам'ятовується), і утримує гравця на своїй центральній лінії. Завдяки цьому працює однаково
    // після зміни кімнати чи відродження. Null, якщо такого немає.
    Climbable FindCurrent()
    {
        ClimbableType type = state == State.OnRope ? ClimbableType.Rope
                           : state == State.OnPole ? ClimbableType.Pole
                           : ClimbableType.Ladder;

        Climbable c = Touching(type);
        if (c != null && Mathf.Abs(c.CenterX - rb.position.x) > 0.001f)
            rb.position = new Vector2(c.CenterX, rb.position.y);
        return c;
    }

    void SetGroundCollision(bool enabled)
    {
        for (int layer = 0; layer < 32; layer++)
            if ((groundMask.value & (1 << layer)) != 0)
                Physics2D.IgnoreLayerCollision(gameObject.layer, layer, !enabled);
    }

    public event System.Action Died;

    public void Death()
    {
        Died?.Invoke();
    }


}