using UnityEngine;

/// <summary>
/// Кажан, що літає туди й назад між startPosition та endPosition.
/// Позиція обчислюється кожен фізичний кадр за лічильником кадрів
/// за допомогою синусоїди, тому на обох кінцях кажан плавно сповільнюється.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class BatMovement : MonoBehaviour, IEntityParams
{
    [Header("Path (world positions)")]
    [SerializeField] private Vector2 startPosition;
    [SerializeField] private Vector2 endPosition = new Vector2(3f, 0f);

    [Header("Timing")]
    [Tooltip("FixedUpdate steps for a full cycle: start -> end -> start.")]
    [SerializeField, Min(1)] private int framesPerCycle = 120;
    [Tooltip("Frame of the cycle the bat begins at. 0 = at startPosition.")]
    [SerializeField, Min(0)] private int startFrame = 0;

    private Rigidbody2D rb;
    private int frame;

    // Застосовує цілочисельні параметри з редактора до початку роботи циклу
    public void ApplyParams(ParamSet p)
    {
        if (p.Has("startX")) startPosition.x = p.Get("startX");
        if (p.Has("startY")) startPosition.y = p.Get("startY");
        if (p.Has("endX")) endPosition.x = p.Get("endX");
        if (p.Has("endY")) endPosition.y = p.Get("endY");
        if (p.Has("framesPerCycle")) framesPerCycle = Mathf.Max(1, p.Get("framesPerCycle"));
        if (p.Has("startFrame")) startFrame = Mathf.Max(0, p.Get("startFrame"));
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        frame = startFrame % framesPerCycle;
        rb.position = PositionAtFrame(frame);
    }

    private void FixedUpdate()
    {
        rb.MovePosition(PositionAtFrame(frame));
        frame = (frame + 1) % framesPerCycle;
    }

    private Vector2 PositionAtFrame(int f)
    {
        // Кут починається з -90 градусів, щоб кадр 0 давав t = 0 (startPosition),
        // а половина циклу давала t = 1 (endPosition).
        float angle = 2f * Mathf.PI * f / framesPerCycle - Mathf.PI * 0.5f;
        float t = Mathf.Sin(angle) * 0.5f + 0.5f;
        return Vector2.Lerp(startPosition, endPosition, t);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(startPosition, endPosition);
        Gizmos.DrawWireSphere(startPosition, 0.2f);
        Gizmos.DrawWireSphere(endPosition, 0.2f);
    }
}