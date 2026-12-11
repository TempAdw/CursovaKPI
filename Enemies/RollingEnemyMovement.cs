using UnityEngine;

/// <summary>
/// Ворог, що котиться туди й назад між minX та maxX, слідуючи за землею.
/// Долає перепади висоти менші за maxStepHeight і розвертається на
/// minX/maxX, біля стін і біля обривів, більших за maxStepHeight.
/// Потребує ввімкненого параметра Physics2D "Queries Start In Colliders" (за замовчуванням він увімкнений).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class RollingEnemyMovement : MonoBehaviour, IEntityParams
{
    [Header("Roll range (world X)")]
    [SerializeField] private float minX = -3f;
    [SerializeField] private float maxX = 3f;

    [Header("Movement")]
    [Tooltip("How many FixedUpdate steps it takes to get from one end to the other.")]
    [SerializeField, Min(1)] private int framesToCross = 120;
    [SerializeField] private bool startMovingRight = true;

    [Header("Terrain")]
    [Tooltip("Layers treated as ground; the enemy's own layer is not among them.")]
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float maxStepHeight = 1.1f;

    private const float Skin = 0.02f;
    private const float LimitTolerance = 0.001f;

    private Rigidbody2D rb;
    private float width;
    private float bottomOffset; // від pivot до низу колайдера
    private int direction;      // 1 = вправо, -1 = вліво
    private Animator animator;

    // Застосовує цілочисельні параметри з редактора; maxStepHeight та groundMask лишаються з префаба
    public void ApplyParams(ParamSet p)
    {
        if (p.Has("minX")) minX = p.Get("minX");
        if (p.Has("maxX")) maxX = p.Get("maxX");
        if (p.Has("framesToCross")) framesToCross = Mathf.Max(1, p.Get("framesToCross"));
        if (p.Has("startMovingRight")) startMovingRight = p.Get("startMovingRight") != 0;
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        Bounds bounds = GetComponent<Collider2D>().bounds;
        width = bounds.size.x;
        bottomOffset = bounds.min.y - transform.position.y;
        animator = GetComponentInChildren<Animator>();

        direction = startMovingRight ? 1 : -1;
        animator.SetFloat("speed", direction);
    }

    private void FixedUpdate()
    {
        float speed = (maxX - minX) / framesToCross; // одиниць за крок
        Vector2 pos = rb.position;
        float bottom = pos.y + bottomOffset;

        // Наступний X, обмежений діапазоном руху
        float nextX = pos.x + direction * speed;
        bool reachedEnd = false;
        if (direction > 0 && nextX >= maxX - LimitTolerance) { nextX = maxX; reachedEnd = true; }
        else if (direction < 0 && nextX <= minX + LimitTolerance) { nextX = minX; reachedEnd = true; }

        // Найвища земля під усім тілом (не вдається біля стіни, вищої за maxStepHeight)
        bool bodyOk = TryFindGround(nextX, width - Skin, bottom, out float groundTop);

        // Земля під центром (не вдається над ямою, глибшою за maxStepHeight)
        bool centerOk = TryFindGround(nextX, Skin, bottom, out _);

        if (!bodyOk || !centerOk)
        {
            direction = -direction;
            animator.SetFloat("speed", direction);
            return;
        }

        rb.MovePosition(new Vector2(nextX, groundTop - bottomOffset));

        if (reachedEnd)
        {
            direction = -direction;
            animator.SetFloat("speed", direction);
        }
    }

    // Кидає тонкий бокс вниз від (bottom + maxStepHeight) і повертає верх першої землі, в яку влучив.
    // Повертає false, якщо в межах maxStepHeight під низом немає землі або якщо кидок
    // починається всередині землі (= стіна, вища за maxStepHeight).
    private bool TryFindGround(float x, float castWidth, float bottom, out float groundTop)
    {
        float castTop = bottom + maxStepHeight;
        Vector2 size = new Vector2(castWidth, Skin);
        Vector2 origin = new Vector2(x, castTop + Skin * 0.5f);

        RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, 2f * maxStepHeight, groundMask);

        groundTop = castTop - hit.distance;
        return hit.collider != null && hit.distance > 0f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 p = transform.position;
        Gizmos.DrawLine(new Vector3(minX, p.y - 2f, p.z), new Vector3(minX, p.y + 2f, p.z));
        Gizmos.DrawLine(new Vector3(maxX, p.y - 2f, p.z), new Vector3(maxX, p.y + 2f, p.z));
    }
}