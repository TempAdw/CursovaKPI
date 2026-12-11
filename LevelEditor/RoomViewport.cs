using UnityEngine;

/// <summary>
/// Розміщує камеру всередині панелі кімнати (вона малює лише там) і вписує в цю область усю кімнату.
/// Висить на будь-якому об'єкті; лівий нижній кут кімнати лежить у (0, 0).
/// </summary>
public class RoomViewport : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private RectTransform roomPanel;

    private readonly Vector3[] corners = new Vector3[4];
    private Rect lastPixelRect;
    private int roomWidth = 32;
    private int roomHeight = 16;

    public void Fit(int width, int height)
    {
        roomWidth = width;
        roomHeight = height;
        Apply();
    }

    // Також спрацьовує, коли змінюється розмір вікна
    private void LateUpdate()
    {
        if (GetPanelPixelRect() != lastPixelRect)
            Apply();
    }

    private Rect GetPanelPixelRect()
    {
        roomPanel.GetWorldCorners(corners); // в Overlay-канвасі це пікселі екрана
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private void Apply()
    {
        lastPixelRect = GetPanelPixelRect();
        if (lastPixelRect.width <= 0f || lastPixelRect.height <= 0f) return;

        targetCamera.pixelRect = lastPixelRect;

        // Вписуємо за шириною або за висотою — за тим, що тісніше
        float aspect = lastPixelRect.width / lastPixelRect.height;
        targetCamera.orthographicSize = Mathf.Max(roomHeight / 2f, roomWidth / 2f / aspect);
        targetCamera.transform.position = new Vector3(roomWidth / 2f, roomHeight / 2f, targetCamera.transform.position.z);
    }
}
