using UnityEngine;

/// <summary>
/// Камера гри: вписує кімнату разом зі смугою HUD над нею. Для кімнати 32 x 16 і HUD 2 клітинки це видима
/// область 32 x 18, тобто рівно екран 16:9. Лівий нижній кут кімнати в (0, 0).
/// </summary>
[RequireComponent(typeof(Camera))]
public class GameCamera : MonoBehaviour
{
    [Tooltip("Скільки клітинок над кімнатою займає HUD.")]
    [SerializeField] private float hudHeight = 2f;

    private Camera cam;
    private int roomWidth = 32;
    private int roomHeight = 16;
    private int lastScreenWidth;
    private int lastScreenHeight;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    public void Fit(int width, int height)
    {
        roomWidth = width;
        roomHeight = height;
        Apply();
    }

    // Також спрацьовує, коли змінюється розмір вікна
    private void LateUpdate()
    {
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
            Apply();
    }

    private void Apply()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        // Вписуємо за шириною або за висотою — за тим, що тісніше
        float visibleHeight = roomHeight + hudHeight;
        cam.orthographicSize = Mathf.Max(visibleHeight / 2f, roomWidth / 2f / cam.aspect);
        cam.transform.position = new Vector3(roomWidth / 2f, visibleHeight / 2f, cam.transform.position.z);
    }
}
